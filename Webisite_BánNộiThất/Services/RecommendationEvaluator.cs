using Microsoft.ML;
using Microsoft.ML.Trainers;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.ML;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Đánh giá offline mô hình gợi ý trên dữ liệu thực tế (không dùng dữ liệu giả, không rò rỉ dữ liệu kiểm thử).
/// </summary>
internal static class RecommendationEvaluator
{
    public const int DefaultCvFolds = 5;
    public const byte PositiveRatingThreshold = 4;

    public static ModelEvaluationReportDto Evaluate(
        RecommendationModelSnapshot snapshot,
        string? lastError = null)
    {
        var activeProducts = snapshot.AllProducts.Where(p => p.IsRecommendable).ToList();
        var activeIds = activeProducts.Select(p => p.MaSanPham).ToHashSet();

        var report = new ModelEvaluationReportDto
        {
            IsTrained = true,
            TrainedAtUtc = snapshot.TrainedAtUtc,
            TrainingDurationMs = snapshot.TrainingDurationMs,
            ActiveAlgorithm = snapshot.CollaborativeFilteringEnabled
                ? "Hybrid (ML.NET Content-Based TF-IDF + ML.NET Matrix Factorization + Bayesian Popularity)"
                : "Content-Based (ML.NET TF-IDF + OneHot + MinMax) + Bayesian Popularity Fallback",
            CollaborativeFilteringEnabled = snapshot.CollaborativeFilteringEnabled,
            CollaborativeFilteringGateNote = snapshot.CollaborativeFilteringGateNote,
            ModelArtifactPath = snapshot.ModelArtifactPath,
            LastError = lastError,
            Dataset = snapshot.DatasetSummary,
            CrossValidationFolds = DefaultCvFolds,
            RelevanceRule = $"Sản phẩm được xem là phù hợp (relevant) khi khách hàng đánh giá SoSao >= {PositiveRatingThreshold}."
        };

        // 1. Đánh giá dự đoán điểm đánh giá (MAE / RMSE) bằng Stratified 5-Fold Cross-Validation theo người dùng
        var validRatings = snapshot.Ratings
            .Where(r => r.Rating is >= 1 and <= 5 && snapshot.ProductsById.ContainsKey(r.ProductId))
            .ToList();

        if (validRatings.Count >= 10)
        {
            report.RatingPredictionComparison = EvaluateRatingPredictionCv(validRatings, DefaultCvFolds);
        }

        // 2. Đánh giá xếp hạng Top-K (Precision@K, Recall@K, MAP@K, NDCG@K, Coverage@K)
        if (validRatings.Count >= 10 && activeProducts.Count >= 2)
        {
            report.RankingComparison.AddRange(
                EvaluateTopKHoldout(snapshot, validRatings, activeProducts));
            report.RankingComparison.AddRange(
                EvaluateTopKLeaveOneOut(snapshot, validRatings, activeProducts));
        }

        // 3. Đánh giá độ mạch lạc sản phẩm tương tự (Content-Based)
        report.SimilarItemsQuality = EvaluateSimilarItems(snapshot, activeProducts, activeIds);

        // 4. Ghi nhận hạn chế thực tế dựa trên số liệu đang có
        report.Limitations = BuildLimitations(snapshot.DatasetSummary, snapshot.CollaborativeFilteringEnabled);

        return report;
    }

    private static List<RatingErrorMetricsDto> EvaluateRatingPredictionCv(List<UserRatingRow> ratings, int folds)
    {
        var rng = new Random(42);
        var foldBuckets = Enumerable.Range(0, folds).Select(_ => new List<UserRatingRow>()).ToArray();

        // Chia phân tầng theo từng người dùng để tránh mất toàn bộ dữ liệu của 1 user trong tập train
        int cursor = 0;
        foreach (var group in ratings.GroupBy(r => r.UserId).OrderBy(g => g.Key))
        {
            var shuffled = group.OrderBy(r => r.ProductId).OrderBy(_ => rng.Next()).ToList();
            foreach (var row in shuffled)
            {
                foldBuckets[cursor % folds].Add(row);
                cursor++;
            }
        }

        double gmAbs = 0, gmSq = 0; int gmN = 0;
        double umAbs = 0, umSq = 0; int umN = 0;
        double mfAbs = 0, mfSq = 0; int mfN = 0, mfSkip = 0;
        double bmfAbs = 0, bmfSq = 0; int bmfN = 0, bmfSkip = 0;

        for (int f = 0; f < folds; f++)
        {
            var test = foldBuckets[f];
            if (test.Count == 0) continue;

            var train = new List<UserRatingRow>(ratings.Count - test.Count);
            for (int j = 0; j < folds; j++)
            {
                if (j != f) train.AddRange(foldBuckets[j]);
            }
            if (train.Count < 5) continue;

            double globalMean = train.Average(r => (double)r.Rating);
            var userStats = train.GroupBy(r => r.UserId)
                .ToDictionary(g => g.Key, g => (Sum: g.Sum(x => (double)x.Rating), Count: g.Count()));
            var itemStats = train.GroupBy(r => r.ProductId)
                .ToDictionary(g => g.Key, g => (Sum: g.Sum(x => (double)x.Rating), Count: g.Count()));

            // Damped user bias & item bias tính duy nhất trên tập train (tránh data leakage)
            const double damping = 2.0;
            var userBias = userStats.ToDictionary(
                kv => kv.Key,
                kv => (kv.Value.Sum - kv.Value.Count * globalMean) / (kv.Value.Count + damping));
            var itemBias = itemStats.ToDictionary(
                kv => kv.Key,
                kv => (kv.Value.Sum - kv.Value.Count * globalMean) / (kv.Value.Count + damping));

            var knownUsers = userStats.Keys.ToHashSet();
            var knownItems = itemStats.Keys.ToHashSet();

            // Train ML.NET Matrix Factorization trực tiếp trên thang điểm 1..5
            var (rawMl, rawModel) = TrainMatrixFactorization(
                train.Select(r => new RatingMlInput { UserId = r.UserId, ProductId = r.ProductId, Label = r.Rating }).ToList(),
                seed: 42 + f);
            var rawEngine = rawModel != null
                ? rawMl.Model.CreatePredictionEngine<RatingMlInput, RatingMlPrediction>(rawModel)
                : null;

            // Train ML.NET Matrix Factorization trên phần dư (residual) sau khi khử bias user/item
            var residualTrain = train.Select(r =>
            {
                var basePred = globalMean + userBias[r.UserId] + itemBias[r.ProductId];
                return new RatingMlInput
                {
                    UserId = r.UserId,
                    ProductId = r.ProductId,
                    Label = (float)(r.Rating - basePred)
                };
            }).ToList();
            var (resMl, resModel) = TrainMatrixFactorization(residualTrain, seed: 142 + f);
            var resEngine = resModel != null
                ? resMl.Model.CreatePredictionEngine<RatingMlInput, RatingMlPrediction>(resModel)
                : null;

            foreach (var row in test)
            {
                double actual = row.Rating;

                // 1. Global Mean baseline
                double gmErr = actual - globalMean;
                gmAbs += Math.Abs(gmErr);
                gmSq += gmErr * gmErr;
                gmN++;

                // 2. Damped User Mean baseline
                double uPred = userBias.TryGetValue(row.UserId, out var ub)
                    ? Math.Clamp(globalMean + ub, 1.0, 5.0)
                    : globalMean;
                double umErr = actual - uPred;
                umAbs += Math.Abs(umErr);
                umSq += umErr * umErr;
                umN++;

                bool seenPair = knownUsers.Contains(row.UserId) && knownItems.Contains(row.ProductId);

                // 3. Raw ML.NET Matrix Factorization
                if (rawEngine != null && seenPair)
                {
                    var pred = rawEngine.Predict(new RatingMlInput { UserId = row.UserId, ProductId = row.ProductId }).Score;
                    if (float.IsFinite(pred))
                    {
                        double clamped = Math.Clamp(pred, 1.0, 5.0);
                        double err = actual - clamped;
                        mfAbs += Math.Abs(err);
                        mfSq += err * err;
                        mfN++;
                    }
                    else mfSkip++;
                }
                else mfSkip++;

                // 4. Bias-Adjusted ML.NET Matrix Factorization
                if (resEngine != null && seenPair)
                {
                    var basePred = globalMean + userBias[row.UserId] + itemBias[row.ProductId];
                    var resPred = resEngine.Predict(new RatingMlInput { UserId = row.UserId, ProductId = row.ProductId }).Score;
                    if (float.IsFinite(resPred))
                    {
                        double clamped = Math.Clamp(basePred + resPred, 1.0, 5.0);
                        double err = actual - clamped;
                        bmfAbs += Math.Abs(err);
                        bmfSq += err * err;
                        bmfN++;
                    }
                    else bmfSkip++;
                }
                else bmfSkip++;
            }

            rawEngine?.Dispose();
            resEngine?.Dispose();
        }

        return new List<RatingErrorMetricsDto>
        {
            MakeErrorMetric("GlobalMean Baseline", gmAbs, gmSq, gmN, 0),
            MakeErrorMetric("UserMean Baseline (Damped)", umAbs, umSq, umN, 0),
            MakeErrorMetric("ML.NET MatrixFactorization (Raw)", mfAbs, mfSq, mfN, mfSkip),
            MakeErrorMetric("ML.NET MatrixFactorization (Bias-Adjusted)", bmfAbs, bmfSq, bmfN, bmfSkip)
        };
    }

    private static List<AlgorithmRankingMetricsDto> EvaluateTopKHoldout(
        RecommendationModelSnapshot snapshot,
        List<UserRatingRow> allRatings,
        List<ProductProfileRecord> activeProducts)
    {
        const string protocol = "Per-User Holdout (80/20)";
        var rng = new Random(42);
        var trainRatings = new List<UserRatingRow>();
        var testByUser = new Dictionary<int, HashSet<int>>();

        foreach (var group in allRatings.GroupBy(r => r.UserId).OrderBy(g => g.Key))
        {
            var rows = group.OrderBy(r => r.ProductId).OrderBy(_ => rng.Next()).ToList();
            if (rows.Count < 3)
            {
                trainRatings.AddRange(rows);
                continue;
            }

            int holdoutCount = Math.Max(1, (int)Math.Round(rows.Count * 0.2));
            var positives = rows.Where(r => r.Rating >= PositiveRatingThreshold).ToList();
            var heldOut = new List<UserRatingRow>();

            if (positives.Count >= 2)
            {
                heldOut.Add(positives[0]);
                foreach (var r in rows)
                {
                    if (heldOut.Count >= holdoutCount) break;
                    if (r.ProductId != heldOut[0].ProductId) heldOut.Add(r);
                }
            }
            else
            {
                heldOut.AddRange(rows.Take(holdoutCount));
            }

            var heldIds = heldOut.Select(h => h.ProductId).ToHashSet();
            trainRatings.AddRange(rows.Where(r => !heldIds.Contains(r.ProductId)));

            var relIds = heldOut.Where(h => h.Rating >= PositiveRatingThreshold)
                .Select(h => h.ProductId)
                .ToHashSet();
            if (relIds.Count > 0)
                testByUser[group.Key] = relIds;
        }

        if (testByUser.Count == 0)
            return new List<AlgorithmRankingMetricsDto>();

        var heldPairs = testByUser.SelectMany(kv => kv.Value.Select(pid => (kv.Key, pid))).ToHashSet();
        var trainPurchases = snapshot.Purchases.Where(p => !heldPairs.Contains((p.UserId, p.ProductId))).ToList();
        var popScores = ComputeTrainPopularityScores(activeProducts, trainRatings, trainPurchases);
        var cfLookup = BuildBiasAdjustedCfLookup(trainRatings, activeProducts.Select(p => p.MaSanPham).ToList(), seed: 77);

        var accumulators = CreateAccumulators();
        foreach (var (userId, relevantSet) in testByUser.OrderBy(kv => kv.Key))
        {
            var userTrain = trainRatings.Where(r => r.UserId == userId).ToList();
            var seenTrainIds = userTrain.Select(r => r.ProductId).ToHashSet();
            var candidates = activeProducts.Where(p => !seenTrainIds.Contains(p.MaSanPham)).ToList();
            if (candidates.Count == 0) continue;

            ScoreAndAccumulate(snapshot, userId, userTrain, candidates, relevantSet, popScores, cfLookup, accumulators);
        }

        return FinalizeAccumulators(protocol, accumulators, activeProducts.Count);
    }

    private static List<AlgorithmRankingMetricsDto> EvaluateTopKLeaveOneOut(
        RecommendationModelSnapshot snapshot,
        List<UserRatingRow> allRatings,
        List<ProductProfileRecord> activeProducts)
    {
        const string protocol = "Leave-One-Out (Positive >= 4 sao)";
        var activeIds = activeProducts.Select(p => p.MaSanPham).ToList();
        var accumulators = CreateAccumulators();

        // Với mỗi người dùng có ít nhất 2 đánh giá tích cực (>= 4 sao), giữ lại đánh giá tích cực mới nhất làm test
        var userGroups = allRatings.GroupBy(r => r.UserId).OrderBy(g => g.Key).ToList();
        var eligibleTests = new List<(int UserId, UserRatingRow HeldOut)>();
        foreach (var g in userGroups)
        {
            var positives = g.Where(r => r.Rating >= PositiveRatingThreshold)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.ProductId)
                .ToList();
            if (positives.Count >= 2)
            {
                eligibleTests.Add((g.Key, positives[0]));
            }
        }

        if (eligibleTests.Count == 0)
            return new List<AlgorithmRankingMetricsDto>();

        int foldIdx = 0;
        foreach (var (userId, heldOut) in eligibleTests)
        {
            foldIdx++;
            var trainRatings = allRatings
                .Where(r => !(r.UserId == userId && r.ProductId == heldOut.ProductId))
                .ToList();

            var trainPurchases = snapshot.Purchases
                .Where(p => !(p.UserId == userId && p.ProductId == heldOut.ProductId))
                .ToList();
            var popScores = ComputeTrainPopularityScores(activeProducts, trainRatings, trainPurchases);
            var cfLookup = BuildBiasAdjustedCfLookup(trainRatings, activeIds, seed: 200 + foldIdx);

            var userTrain = trainRatings.Where(r => r.UserId == userId).ToList();
            var seenTrainIds = userTrain.Select(r => r.ProductId).ToHashSet();
            var candidates = activeProducts.Where(p => !seenTrainIds.Contains(p.MaSanPham)).ToList();
            if (candidates.Count == 0) continue;

            var relevantSet = new HashSet<int> { heldOut.ProductId };
            ScoreAndAccumulate(snapshot, userId, userTrain, candidates, relevantSet, popScores, cfLookup, accumulators);
        }

        return FinalizeAccumulators(protocol, accumulators, activeProducts.Count);
    }

    private static SimilarItemsQualityDto EvaluateSimilarItems(
        RecommendationModelSnapshot snapshot,
        List<ProductProfileRecord> activeProducts,
        HashSet<int> activeIds)
    {
        if (activeProducts.Count <= 1)
            return new SimilarItemsQualityDto { EvaluatedProducts = activeProducts.Count };

        var catCounts = activeProducts.GroupBy(p => p.MaDanhMuc)
            .ToDictionary(g => g.Key, g => g.Count());

        int withPeer = 0;
        int hitAt1 = 0;
        double precAt2Sum = 0;
        double top1SimSum = 0;
        double top4SimSum = 0;
        var covered = new HashSet<int>();

        foreach (var src in activeProducts)
        {
            var ranked = activeProducts
                .Where(p => p.MaSanPham != src.MaSanPham && activeIds.Contains(p.MaSanPham))
                .Select(p => (Product: p, Sim: GetSim(snapshot, src.MaSanPham, p.MaSanPham).Total))
                .OrderByDescending(x => x.Sim)
                .ThenByDescending(x => x.Product.PopularityScore)
                .Take(4)
                .ToList();

            if (ranked.Count == 0) continue;

            top1SimSum += ranked[0].Sim;
            top4SimSum += ranked.Average(x => x.Sim);
            foreach (var r in ranked)
                covered.Add(r.Product.MaSanPham);

            int peerCount = catCounts.GetValueOrDefault(src.MaDanhMuc, 1) - 1;
            if (peerCount > 0)
            {
                withPeer++;
                if (ranked[0].Product.MaDanhMuc == src.MaDanhMuc)
                    hitAt1++;

                int denom = Math.Min(2, ranked.Count);
                int hits2 = ranked.Take(denom).Count(x => x.Product.MaDanhMuc == src.MaDanhMuc);
                precAt2Sum += (double)hits2 / denom;
            }
        }

        return new SimilarItemsQualityDto
        {
            EvaluatedProducts = activeProducts.Count,
            ProductsWithSameCategoryPeer = withPeer,
            SameCategoryHitAt1 = withPeer > 0 ? Math.Round((double)hitAt1 / withPeer, 4) : 0,
            SameCategoryPrecisionAt2 = withPeer > 0 ? Math.Round(precAt2Sum / withPeer, 4) : 0,
            AverageTop1Similarity = Math.Round(top1SimSum / activeProducts.Count, 4),
            AverageTop4Similarity = Math.Round(top4SimSum / activeProducts.Count, 4),
            CatalogCoverageAt4 = Math.Round((double)covered.Count / activeProducts.Count, 4)
        };
    }

    internal static (MLContext Ml, ITransformer? Model) TrainMatrixFactorization(List<RatingMlInput> rows, int seed)
    {
        var ml = new MLContext(seed);
        if (rows.Count < 4)
            return (ml, null);

        var distinctUsers = rows.Select(r => r.UserId).Distinct().Count();
        var distinctItems = rows.Select(r => r.ProductId).Distinct().Count();
        if (distinctUsers < 2 || distinctItems < 2)
            return (ml, null);

        var dataView = ml.Data.LoadFromEnumerable(rows);
        var pipeline = ml.Transforms.Conversion
            .MapValueToKey(outputColumnName: "UserIdEncoded", inputColumnName: nameof(RatingMlInput.UserId))
            .Append(ml.Transforms.Conversion.MapValueToKey(outputColumnName: "ProductIdEncoded", inputColumnName: nameof(RatingMlInput.ProductId)))
            .Append(ml.Recommendation().Trainers.MatrixFactorization(new MatrixFactorizationTrainer.Options
            {
                MatrixColumnIndexColumnName = "UserIdEncoded",
                MatrixRowIndexColumnName = "ProductIdEncoded",
                LabelColumnName = nameof(RatingMlInput.Label),
                NumberOfIterations = 40,
                ApproximationRank = 4,
                LearningRate = 0.05,
                Lambda = 0.2,
                NumberOfThreads = 1,
                Quiet = true
            }));

        var model = pipeline.Fit(dataView);
        return (ml, model);
    }

    internal static Dictionary<(int UserId, int ProductId), double> BuildBiasAdjustedCfLookup(
        List<UserRatingRow> trainRatings,
        List<int> productIds,
        int seed)
    {
        var result = new Dictionary<(int, int), double>();
        if (trainRatings.Count < 10)
            return result;

        double globalMean = trainRatings.Average(r => (double)r.Rating);
        const double damping = 2.0;

        var userStats = trainRatings.GroupBy(r => r.UserId)
            .ToDictionary(g => g.Key, g => (Sum: g.Sum(x => (double)x.Rating), Count: g.Count()));
        var itemStats = trainRatings.GroupBy(r => r.ProductId)
            .ToDictionary(g => g.Key, g => (Sum: g.Sum(x => (double)x.Rating), Count: g.Count()));

        var userBias = userStats.ToDictionary(
            kv => kv.Key,
            kv => (kv.Value.Sum - kv.Value.Count * globalMean) / (kv.Value.Count + damping));
        var itemBias = itemStats.ToDictionary(
            kv => kv.Key,
            kv => (kv.Value.Sum - kv.Value.Count * globalMean) / (kv.Value.Count + damping));

        var residuals = trainRatings.Select(r => new RatingMlInput
        {
            UserId = r.UserId,
            ProductId = r.ProductId,
            Label = (float)(r.Rating - (globalMean + userBias[r.UserId] + itemBias[r.ProductId]))
        }).ToList();

        var (ml, model) = TrainMatrixFactorization(residuals, seed);
        if (model == null)
            return result;

        using var engine = ml.Model.CreatePredictionEngine<RatingMlInput, RatingMlPrediction>(model);
        foreach (var uid in userStats.Keys)
        {
            foreach (var pid in productIds)
            {
                if (!itemStats.ContainsKey(pid)) continue;
                var resPred = engine.Predict(new RatingMlInput { UserId = uid, ProductId = pid }).Score;
                if (!float.IsFinite(resPred)) continue;
                var score = Math.Clamp(globalMean + userBias[uid] + itemBias[pid] + resPred, 1.0, 5.0);
                result[(uid, pid)] = score;
            }
        }

        return result;
    }

    private static Dictionary<int, double> ComputeTrainPopularityScores(
        List<ProductProfileRecord> activeProducts,
        List<UserRatingRow> trainRatings,
        List<UserPurchaseRow> purchases)
    {
        double globalMean = trainRatings.Count > 0 ? trainRatings.Average(r => (double)r.Rating) : 0.0;
        const double priorM = 3.0;

        var ratingByItem = trainRatings.GroupBy(r => r.ProductId)
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Avg: g.Average(x => (double)x.Rating)));

        // Chỉ tính lượt mua ngoài nhóm test (giữ trọng số mua hàng ổn định choPopularity baseline)
        var purchaseByItem = purchases.GroupBy(p => p.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.OrderStatus == 5 ? x.Quantity * 1.2 : x.Quantity * 0.9));

        double maxLogPurchase = activeProducts.Count > 0
            ? activeProducts.Max(p => Math.Log(1.0 + purchaseByItem.GetValueOrDefault(p.MaSanPham, 0.0)))
            : 0.0;
        double maxLogReviews = activeProducts.Count > 0
            ? activeProducts.Max(p => Math.Log(1.0 + (ratingByItem.TryGetValue(p.MaSanPham, out var s) ? s.Count : 0)))
            : 0.0;

        var scores = new Dictionary<int, double>();
        foreach (var p in activeProducts)
        {
            double wPurch = purchaseByItem.GetValueOrDefault(p.MaSanPham, 0.0);
            var (rc, rAvg) = ratingByItem.TryGetValue(p.MaSanPham, out var rs) ? rs : (0, 0.0);
            double bayes = (rc + priorM) > 0 && (rc > 0 || globalMean > 0)
                ? (rc * rAvg + priorM * globalMean) / (rc + priorM)
                : 0.0;

            double pNorm = maxLogPurchase > 0 ? Math.Log(1.0 + wPurch) / maxLogPurchase : 0.0;
            double rNorm = bayes / 5.0;
            double vNorm = maxLogReviews > 0 ? Math.Log(1.0 + rc) / maxLogReviews : 0.0;

            scores[p.MaSanPham] = 0.40 * pNorm + 0.35 * rNorm + 0.25 * vNorm;
        }
        return scores;
    }

    private static double ComputeContentProfileScore(
        RecommendationModelSnapshot snapshot,
        List<UserRatingRow> userTrain,
        int candidateId)
    {
        double posSum = 0, posW = 0;
        double negSum = 0, negW = 0;

        foreach (var r in userTrain)
        {
            double sim = GetSim(snapshot, r.ProductId, candidateId).Total;
            double w = RecommendationService.RatingToWeight(r.Rating);
            if (w > 0)
            {
                posSum += w * sim;
                posW += w;
            }
            else if (w < 0)
            {
                negSum += Math.Abs(w) * sim;
                negW += Math.Abs(w);
            }
        }

        if (posW > 0 && negW > 0)
            return Math.Clamp((posSum / posW) - 0.35 * (negSum / negW), 0.0, 1.0);
        if (posW > 0)
            return Math.Clamp(posSum / posW, 0.0, 1.0);
        if (negW > 0)
            return Math.Clamp(1.0 - (negSum / negW), 0.0, 1.0);
        return 0.0;
    }

    private static void ScoreAndAccumulate(
        RecommendationModelSnapshot snapshot,
        int userId,
        List<UserRatingRow> userTrain,
        List<ProductProfileRecord> candidates,
        HashSet<int> relevantSet,
        Dictionary<int, double> popScores,
        Dictionary<(int UserId, int ProductId), double> cfLookup,
        Dictionary<string, RankAcc> acc)
    {
        var popRanked = candidates
            .OrderByDescending(p => popScores.GetValueOrDefault(p.MaSanPham, 0))
            .ThenBy(p => p.MaSanPham)
            .Select(p => p.MaSanPham)
            .ToList();

        var cbRanked = candidates
            .OrderByDescending(p => ComputeContentProfileScore(snapshot, userTrain, p.MaSanPham))
            .ThenByDescending(p => popScores.GetValueOrDefault(p.MaSanPham, 0))
            .ThenBy(p => p.MaSanPham)
            .Select(p => p.MaSanPham)
            .ToList();

        var cfRanked = candidates
            .OrderByDescending(p => cfLookup.TryGetValue((userId, p.MaSanPham), out var pred) ? (pred - 1.0) / 4.0 : -1.0)
            .ThenByDescending(p => popScores.GetValueOrDefault(p.MaSanPham, 0))
            .ThenBy(p => p.MaSanPham)
            .Select(p => p.MaSanPham)
            .ToList();

        var hybridRanked = candidates
            .OrderByDescending(p =>
            {
                double cb = ComputeContentProfileScore(snapshot, userTrain, p.MaSanPham);
                double pop = popScores.GetValueOrDefault(p.MaSanPham, 0);
                if (cfLookup.TryGetValue((userId, p.MaSanPham), out var pred))
                {
                    double cf = Math.Clamp((pred - 1.0) / 4.0, 0.0, 1.0);
                    return 0.55 * cb + 0.30 * cf + 0.15 * pop;
                }
                return 0.80 * cb + 0.20 * pop;
            })
            .ThenBy(p => p.MaSanPham)
            .Select(p => p.MaSanPham)
            .ToList();

        Accumulate(acc["PopularityBaseline"], popRanked, relevantSet);
        Accumulate(acc["ContentBased"], cbRanked, relevantSet);
        Accumulate(acc["CollaborativeFiltering"], cfRanked, relevantSet);
        Accumulate(acc["Hybrid"], hybridRanked, relevantSet);
    }

    private static void Accumulate(RankAcc acc, List<int> ranked, HashSet<int> relevant)
    {
        acc.Users++;
        acc.TotalRelevant += relevant.Count;

        var (p3, r3, ap3, ndcg3) = ComputeMetricsAtK(ranked, relevant, 3);
        var (p5, r5, ap5, ndcg5) = ComputeMetricsAtK(ranked, relevant, 5);

        acc.P3 += p3; acc.R3 += r3; acc.Ap3 += ap3; acc.Ndcg3 += ndcg3;
        acc.P5 += p5; acc.R5 += r5; acc.Ap5 += ap5; acc.Ndcg5 += ndcg5;

        foreach (var id in ranked.Take(3)) acc.Covered3.Add(id);
        foreach (var id in ranked.Take(5)) acc.Covered5.Add(id);
    }

    private static (double Precision, double Recall, double Ap, double Ndcg) ComputeMetricsAtK(
        List<int> ranked,
        HashSet<int> relevant,
        int k)
    {
        if (k <= 0 || relevant.Count == 0 || ranked.Count == 0)
            return (0, 0, 0, 0);

        int effectiveK = Math.Min(k, ranked.Count);
        int hits = 0;
        double apSum = 0;
        double dcg = 0;

        for (int i = 0; i < effectiveK; i++)
        {
            if (relevant.Contains(ranked[i]))
            {
                hits++;
                apSum += (double)hits / (i + 1);
                dcg += 1.0 / Math.Log2(i + 2);
            }
        }

        int idealHits = Math.Min(effectiveK, relevant.Count);
        double idcg = 0;
        for (int i = 0; i < idealHits; i++)
            idcg += 1.0 / Math.Log2(i + 2);

        double precision = (double)hits / k;
        double recall = (double)hits / relevant.Count;
        double ap = apSum / Math.Min(k, relevant.Count);
        double ndcg = idcg > 0 ? dcg / idcg : 0;
        return (precision, recall, ap, ndcg);
    }

    private static Dictionary<string, RankAcc> CreateAccumulators() => new()
    {
        ["PopularityBaseline"] = new(),
        ["ContentBased"] = new(),
        ["CollaborativeFiltering"] = new(),
        ["Hybrid"] = new()
    };

    private static List<AlgorithmRankingMetricsDto> FinalizeAccumulators(
        string protocol,
        Dictionary<string, RankAcc> accs,
        int totalActiveItems)
    {
        var list = new List<AlgorithmRankingMetricsDto>();
        foreach (var (name, a) in accs)
        {
            if (a.Users == 0) continue;
            list.Add(new AlgorithmRankingMetricsDto
            {
                Protocol = protocol,
                Algorithm = name,
                EvaluatedUsers = a.Users,
                TotalRelevantTestItems = a.TotalRelevant,
                PrecisionAt3 = Math.Round(a.P3 / a.Users, 4),
                RecallAt3 = Math.Round(a.R3 / a.Users, 4),
                MapAt3 = Math.Round(a.Ap3 / a.Users, 4),
                NdcgAt3 = Math.Round(a.Ndcg3 / a.Users, 4),
                CoverageAt3 = totalActiveItems > 0 ? Math.Round((double)a.Covered3.Count / totalActiveItems, 4) : 0,
                PrecisionAt5 = Math.Round(a.P5 / a.Users, 4),
                RecallAt5 = Math.Round(a.R5 / a.Users, 4),
                MapAt5 = Math.Round(a.Ap5 / a.Users, 4),
                NdcgAt5 = Math.Round(a.Ndcg5 / a.Users, 4),
                CoverageAt5 = totalActiveItems > 0 ? Math.Round((double)a.Covered5.Count / totalActiveItems, 4) : 0
            });
        }
        return list;
    }

    private static ContentSimilarityParts GetSim(RecommendationModelSnapshot snapshot, int a, int b)
    {
        if (a == b) return new ContentSimilarityParts(1, 1, 1, 1, 1, 1);
        var key = a < b ? (a, b) : (b, a);
        return snapshot.SimilarityMatrix.TryGetValue(key, out var s) ? s : default;
    }

    private static RatingErrorMetricsDto MakeErrorMetric(string name, double absSum, double sqSum, int count, int skipped) => new()
    {
        ModelName = name,
        Mae = count > 0 ? Math.Round(absSum / count, 4) : 0,
        Rmse = count > 0 ? Math.Round(Math.Sqrt(sqSum / count), 4) : 0,
        EvaluatedCount = count,
        SkippedColdStartCount = skipped
    };

    private static List<string> BuildLimitations(DatasetSummaryDto ds, bool cfEnabled)
    {
        var list = new List<string>();
        if (ds.ActiveProducts < 30)
            list.Add($"Danh mục sản phẩm còn nhỏ ({ds.ActiveProducts} sản phẩm đang kinh doanh trên {ds.ActiveCategories} danh mục; nhiều danh mục chỉ có 1 sản phẩm), khiến không gian ứng viên sau khi loại trừ sản phẩm đã tương tác khá hẹp.");
        if (ds.ValidOrders < 20 || ds.CustomersWithValidOrders < 5)
            list.Add($"Dữ liệu lịch sử đơn hàng còn rất hạn chế ({ds.ValidOrders} đơn hợp lệ, {ds.ValidOrderLines} dòng chi tiết từ {ds.CustomersWithValidOrders} khách hàng), chưa đủ để huấn luyện Collaborative Filtering thuần theo hành vi mua.");
        if (ds.ProductsMissingDescription > 0)
            list.Add($"Có {ds.ProductsMissingDescription}/{ds.TotalProducts} sản phẩm chưa có mô tả chi tiết (MoTa = NULL), làm giảm lượng từ khóa TF-IDF; hệ thống đã bù bằng tên sản phẩm, danh mục, chất liệu và màu sắc.");
        if (ds.UnreviewedActiveProducts > 0)
            list.Add($"Có {ds.UnreviewedActiveProducts} sản phẩm đang bán chưa có đánh giá (item cold-start), nên Matrix Factorization không dự đoán trực tiếp được cho sản phẩm này và phải hạ cấp sang Content-Based + Popularity.");
        if (!ds.HasViewTracking)
            list.Add("CSDL hiện tại chưa có bảng theo dõi lượt xem/nhấp chuột (clickstream), nên độ phổ biến và sở thích chưa phản ánh hành vi duyệt trang.");
        if (cfEnabled && ds.VisibleReviews < 200)
            list.Add($"Tập đánh giá ({ds.VisibleReviews} lượt từ {ds.CustomersWithVisibleReviews} khách hàng) đạt ngưỡng tối thiểu để bật Matrix Factorization (rank = 4, lambda = 0.2), nhưng còn nhỏ nên phương sai kiểm thử chéo cao và dễ chịu ảnh hưởng thiên lệch thang điểm cá nhân.");
        if (!cfEnabled)
            list.Add("Collaborative Filtering đang tạm tắt do chưa đạt ngưỡng dữ liệu tối thiểu; hệ thống ưu tiên Content-Based Filtering kết hợp Popularity.");
        return list;
    }

    private sealed class RankAcc
    {
        public int Users;
        public int TotalRelevant;
        public double P3, R3, Ap3, Ndcg3;
        public double P5, R5, Ap5, Ndcg5;
        public readonly HashSet<int> Covered3 = new();
        public readonly HashSet<int> Covered5 = new();
    }
}
