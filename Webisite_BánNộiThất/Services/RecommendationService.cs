using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.Text;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.ML;
using Website_BánNộiThất.Models.ViewModels;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Service Machine Learning gợi ý sản phẩm thông minh sử dụng ML.NET (thread-safe Singleton).
/// - Content-Based Filtering: OneHotEncoding (danh mục) + FeaturizeText TF-IDF 1-2 n-gram (tên, mô tả, chất liệu, màu sắc) + NormalizeMinMax (giá log, kích thước, trọng lượng).
/// - Collaborative Filtering: Matrix Factorization có điều chuẩn (bias-adjusted) khi dữ liệu đạt ngưỡng tối thiểu.
/// - Popularity Scoring: Bayesian weighted average kết hợp lượt mua thực tế và số đánh giá.
/// </summary>
public sealed class RecommendationService : IRecommendationService
{
    // Cổng kiểm tra dữ liệu tối thiểu cho Collaborative Filtering
    private const int MinUsersForCf = 5;
    private const int MinItemsForCf = 5;
    private const int MinRatingsForCf = 20;

    // Ngưỡng độ tương đồng tối thiểu mặc định cho gợi ý sản phẩm tương tự
    private const double DefaultMinSimilarity = 0.08;

    // Thời gian sống tối đa của ảnh chụp mô hình trong bộ nhớ
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    // Trọng số Content-Based similarity (tổng = 1.0)
    private const double WeightCat = 0.30;
    private const double WeightText = 0.25;
    private const double WeightAttr = 0.20;
    private const double WeightPrice = 0.15;
    private const double WeightDim = 0.10;

    // Trọng số Hybrid (tổng = 1.0)
    private const double HybridWeightCb = 0.55;
    private const double HybridWeightCf = 0.30;
    private const double HybridWeightPop = 0.15;

    // Trọng số Content-Based + Popularity khi thiếu CF cho item/user
    private const double CbOnlyWeightCb = 0.80;
    private const double CbOnlyWeightPop = 0.20;

    // Tham số làm mượt Bayesian rating (IMDB-style)
    private const double BayesianPriorM = 3.0;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<RecommendationService> _logger;
    private readonly SemaphoreSlim _trainLock = new(1, 1);

    private volatile RecommendationModelSnapshot? _snapshot;
    private volatile ModelEvaluationReportDto? _cachedEvaluation;
    private volatile string? _lastFingerprint;
    private volatile string? _lastError;
    private volatile bool _cacheInvalidated = true;

    public RecommendationService(
        IServiceScopeFactory scopeFactory,
        IWebHostEnvironment env,
        ILogger<RecommendationService> logger)
    {
        _scopeFactory = scopeFactory;
        _env = env;
        _logger = logger;
    }

    public void InvalidateCache()
    {
        _cacheInvalidated = true;
    }

    public async Task<bool> EnsureTrainedAsync(CancellationToken cancellationToken = default)
    {
        var snap = await GetFreshSnapshotAsync(forceRetrain: false, cancellationToken);
        return snap != null;
    }

    public async Task<ModelEvaluationReportDto> TrainAndEvaluateAsync(CancellationToken cancellationToken = default)
    {
        var snap = await GetFreshSnapshotAsync(forceRetrain: true, cancellationToken);
        if (snap == null)
        {
            return new ModelEvaluationReportDto
            {
                IsTrained = false,
                ActiveAlgorithm = "Unavailable",
                CollaborativeFilteringEnabled = false,
                CollaborativeFilteringGateNote = "Không thể huấn luyện mô hình do lỗi truy xuất hoặc xử lý dữ liệu.",
                LastError = _lastError ?? "Lỗi không xác định."
            };
        }

        var report = RecommendationEvaluator.Evaluate(snap, _lastError);
        _cachedEvaluation = report;
        return report;
    }

    public async Task<ModelEvaluationReportDto> GetEvaluationReportAsync(CancellationToken cancellationToken = default)
    {
        var snap = await GetFreshSnapshotAsync(forceRetrain: false, cancellationToken);
        if (snap == null)
        {
            return new ModelEvaluationReportDto
            {
                IsTrained = false,
                ActiveAlgorithm = "Unavailable",
                CollaborativeFilteringEnabled = false,
                CollaborativeFilteringGateNote = "Mô hình chưa sẵn sàng.",
                LastError = _lastError
            };
        }

        var cached = _cachedEvaluation;
        if (cached != null && cached.TrainedAtUtc == snap.TrainedAtUtc)
            return cached;

        var report = RecommendationEvaluator.Evaluate(snap, _lastError);
        _cachedEvaluation = report;
        return report;
    }

    public async Task<RecommendationResultDto> GetPopularProductsAsync(
        int limit = 8,
        bool includeBreakdown = false,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 20);
        try
        {
            var snap = await GetFreshSnapshotAsync(forceRetrain: false, cancellationToken);
            if (snap == null)
            {
                return new RecommendationResultDto
                {
                    Strategy = "None",
                    StrategyLabel = "Chưa có mô hình",
                    IsPersonalized = false,
                    IsModelTrained = false,
                    Notice = "Hệ thống gợi ý đang khởi tạo. Vui lòng thử lại sau ít phút."
                };
            }

            var liveAvailable = await QueryLiveRecommendableIdsAsync(cancellationToken);
            var candidates = snap.AllProducts
                .Where(p => p.IsRecommendable && liveAvailable.Contains(p.MaSanPham))
                .OrderByDescending(p => p.PopularityScore)
                .ThenByDescending(p => p.SoLuotMua)
                .ThenByDescending(p => p.SoDanhGia)
                .ThenByDescending(p => p.NgayTao)
                .Take(limit)
                .ToList();

            var items = candidates.Select(p => MapToRecommendedDto(
                p,
                score: p.PopularityScore,
                algorithm: "Popularity",
                reason: BuildPopularityReason(p),
                breakdown: includeBreakdown
                    ? new RecommendationScoreBreakdownDto
                    {
                        PopularityScore = Math.Round(p.PopularityScore, 4),
                        BayesianRating = Math.Round(p.BayesianRating, 2)
                    }
                    : null)).ToList();

            return new RecommendationResultDto
            {
                Strategy = items.Count > 0 ? "Popularity" : "None",
                StrategyLabel = "Sản phẩm phổ biến",
                IsPersonalized = false,
                IsModelTrained = true,
                TrainedAtUtc = snap.TrainedAtUtc,
                Notice = items.Count == 0 ? "Hiện chưa có sản phẩm khả dụng để hiển thị." : null,
                Items = items
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách sản phẩm phổ biến.");
            return new RecommendationResultDto
            {
                Strategy = "None",
                StrategyLabel = "Tạm thời gián đoạn",
                IsPersonalized = false,
                IsModelTrained = false,
                Notice = "Không thể tải danh sách sản phẩm phổ biến lúc này."
            };
        }
    }

    public async Task<RecommendationResultDto?> GetSimilarProductsAsync(
        int productId,
        int limit = 4,
        double? minSimilarity = null,
        bool includeBreakdown = false,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 20);
        double threshold = Math.Clamp(minSimilarity ?? DefaultMinSimilarity, 0.0, 1.0);

        try
        {
            var snap = await GetFreshSnapshotAsync(forceRetrain: false, cancellationToken);
            if (snap == null)
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();
                var exists = await db.SanPhams.AsNoTracking()
                    .Where(p => p.MaSanPham == productId && p.TrangThai == 1)
                    .Select(p => new { p.MaSanPham, p.TenSanPham })
                    .FirstOrDefaultAsync(cancellationToken);
                if (exists == null) return null;

                return new RecommendationResultDto
                {
                    Strategy = "None",
                    StrategyLabel = "Chưa có mô hình",
                    IsPersonalized = false,
                    IsModelTrained = false,
                    SourceProductId = exists.MaSanPham,
                    SourceProductName = exists.TenSanPham,
                    Notice = "Hệ thống gợi ý sản phẩm tương tự đang được cập nhật."
                };
            }

            if (!snap.ProductsById.TryGetValue(productId, out var source) || source.TrangThai != 1)
                return null;

            // Xác nhận trạng thái thực tế trong CSDL phòng trường hợp sản phẩm vừa ngừng kinh doanh
            var (sourceStillActive, liveAvailable) = await QueryLiveSourceAndRecommendableAsync(productId, cancellationToken);
            if (!sourceStillActive)
                return null;

            var scored = new List<(ProductProfileRecord Product, ContentSimilarityParts Parts)>();
            foreach (var cand in snap.AllProducts)
            {
                if (cand.MaSanPham == productId) continue;
                if (!cand.IsRecommendable || !liveAvailable.Contains(cand.MaSanPham)) continue;

                var parts = GetSimilarity(snap, productId, cand.MaSanPham);
                if (parts.Total >= threshold)
                {
                    scored.Add((cand, parts));
                }
            }

            var top = scored
                .OrderByDescending(x => x.Parts.Total)
                .ThenByDescending(x => x.Product.PopularityScore)
                .ThenBy(x => x.Product.MaSanPham)
                .Take(limit)
                .ToList();

            var items = top.Select(x => MapToRecommendedDto(
                x.Product,
                score: x.Parts.Total,
                algorithm: "ContentBased",
                reason: BuildSimilarReason(source, x.Product, x.Parts),
                breakdown: includeBreakdown
                    ? new RecommendationScoreBreakdownDto
                    {
                        ContentScore = Math.Round(x.Parts.Total, 4),
                        CategoryMatch = Math.Round(x.Parts.Category, 4),
                        TextSimilarity = Math.Round(x.Parts.Text, 4),
                        AttributeSimilarity = Math.Round(x.Parts.Attribute, 4),
                        PriceSimilarity = Math.Round(x.Parts.Price, 4),
                        DimensionSimilarity = Math.Round(x.Parts.Dimension, 4),
                        PopularityScore = Math.Round(x.Product.PopularityScore, 4)
                    }
                    : null)).ToList();

            return new RecommendationResultDto
            {
                Strategy = items.Count > 0 ? "ContentBased" : "None",
                StrategyLabel = "Lọc theo nội dung (Content-Based ML)",
                IsPersonalized = false,
                IsModelTrained = true,
                SourceProductId = source.MaSanPham,
                SourceProductName = source.TenSanPham,
                TrainedAtUtc = snap.TrainedAtUtc,
                Notice = items.Count == 0
                    ? "Hiện chưa tìm thấy sản phẩm tương tự đạt ngưỡng phù hợp."
                    : null,
                Items = items
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gợi ý sản phẩm tương tự cho MaSanPham={ProductId}.", productId);
            return new RecommendationResultDto
            {
                Strategy = "None",
                StrategyLabel = "Tạm thời gián đoạn",
                IsPersonalized = false,
                IsModelTrained = false,
                SourceProductId = productId,
                Notice = "Không thể tải sản phẩm tương tự lúc này."
            };
        }
    }

    public async Task<RecommendationResultDto> GetForUserAsync(
        int userId,
        int limit = 4,
        bool includePopularFallback = true,
        bool includeBreakdown = false,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 20);
        try
        {
            var snap = await GetFreshSnapshotAsync(forceRetrain: false, cancellationToken);
            if (snap == null)
            {
                return new RecommendationResultDto
                {
                    Strategy = "None",
                    StrategyLabel = "Chưa có mô hình",
                    IsPersonalized = false,
                    IsModelTrained = false,
                    Notice = "Hệ thống gợi ý cá nhân hóa đang khởi tạo. Vui lòng thử lại sau."
                };
            }

            // Đọc tương tác trực tiếp của user để luôn phản ánh đơn hàng / đánh giá / giỏ hàng mới nhất
            var (purchases, reviews, cartItems, liveAvailable) = await LoadLiveUserSignalsAsync(userId, cancellationToken);

            var interactedIds = new HashSet<int>();
            var positiveSignals = new Dictionary<int, double>();
            var negativeSignals = new Dictionary<int, double>();
            var categoryAffinity = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

            var now = DateTime.Now;

            foreach (var p in purchases)
            {
                interactedIds.Add(p.ProductId);
                double baseW = p.OrderStatus == 5 ? 1.2 : 0.9;
                double qtyFactor = 1.0 + 0.2 * Math.Min(Math.Max(p.Quantity - 1, 0), 3);
                double daysAgo = Math.Max(0, (now - p.CreatedAt).TotalDays);
                double recency = 1.0 / (1.0 + daysAgo / 180.0);
                double w = baseW * qtyFactor * recency;

                positiveSignals[p.ProductId] = positiveSignals.GetValueOrDefault(p.ProductId) + w;
                if (snap.ProductsById.TryGetValue(p.ProductId, out var prod) && !string.IsNullOrWhiteSpace(prod.TenDanhMuc))
                    categoryAffinity[prod.TenDanhMuc] = categoryAffinity.GetValueOrDefault(prod.TenDanhMuc) + w;
            }

            int posReviewCount = 0;
            int negReviewCount = 0;
            foreach (var r in reviews)
            {
                interactedIds.Add(r.ProductId);
                double w = RatingToWeight(r.Rating);
                if (w > 0)
                {
                    if (r.Rating >= 4) posReviewCount++;
                    positiveSignals[r.ProductId] = positiveSignals.GetValueOrDefault(r.ProductId) + w;
                    if (snap.ProductsById.TryGetValue(r.ProductId, out var prod) && !string.IsNullOrWhiteSpace(prod.TenDanhMuc))
                        categoryAffinity[prod.TenDanhMuc] = categoryAffinity.GetValueOrDefault(prod.TenDanhMuc) + w;
                }
                else if (w < 0)
                {
                    negReviewCount++;
                    negativeSignals[r.ProductId] = negativeSignals.GetValueOrDefault(r.ProductId) + Math.Abs(w);
                }
            }

            foreach (var c in cartItems)
            {
                interactedIds.Add(c.ProductId);
                const double w = 0.4;
                positiveSignals[c.ProductId] = positiveSignals.GetValueOrDefault(c.ProductId) + w;
                if (snap.ProductsById.TryGetValue(c.ProductId, out var prod) && !string.IsNullOrWhiteSpace(prod.TenDanhMuc))
                    categoryAffinity[prod.TenDanhMuc] = categoryAffinity.GetValueOrDefault(prod.TenDanhMuc) + w;
            }

            var summary = new UserInteractionSummaryDto
            {
                ValidOrderCount = purchases.Select(p => p.OrderId).Distinct().Count(),
                PurchasedProductCount = purchases.Select(p => p.ProductId).Distinct().Count(),
                ReviewCount = reviews.Count,
                PositiveReviewCount = posReviewCount,
                NegativeReviewCount = negReviewCount,
                CartItemCount = cartItems.Sum(c => c.Quantity),
                TotalDistinctInteractedProducts = interactedIds.Count
            };

            var preferredCategories = categoryAffinity
                .OrderByDescending(kv => kv.Value)
                .Take(3)
                .Select(kv => kv.Key)
                .ToList();

            // Cold-start user: chưa có lịch sử mua hàng, đánh giá hay giỏ hàng
            if (interactedIds.Count == 0)
            {
                if (!includePopularFallback)
                {
                    return new RecommendationResultDto
                    {
                        Strategy = "None",
                        StrategyLabel = "Chưa có dữ liệu cá nhân hóa",
                        IsPersonalized = false,
                        IsModelTrained = true,
                        TrainedAtUtc = snap.TrainedAtUtc,
                        UserInteractionSummary = summary,
                        Notice = "Bạn chưa có lịch sử mua hàng hoặc đánh giá để tạo gợi ý cá nhân hóa."
                    };
                }

                var popular = await GetPopularProductsAsync(limit, includeBreakdown, cancellationToken);
                popular.Strategy = popular.Items.Count > 0 ? "PopularityFallback" : "None";
                popular.StrategyLabel = "Gợi ý phổ biến (Người dùng mới)";
                popular.IsPersonalized = false;
                popular.UserInteractionSummary = summary;
                popular.Notice = popular.Items.Count > 0
                    ? "Bạn chưa có lịch sử mua hàng hoặc đánh giá. Hiển thị các sản phẩm phổ biến được khách hàng ưa chuộng nhất."
                    : "Hiện chưa có sản phẩm khả dụng để gợi ý.";
                return popular;
            }

            // Ứng viên hợp lệ: đang kinh doanh, danh mục hoạt động, còn tồn kho và người dùng chưa mua/đánh giá/thêm giỏ
            var candidates = snap.AllProducts
                .Where(p => p.IsRecommendable && liveAvailable.Contains(p.MaSanPham) && !interactedIds.Contains(p.MaSanPham))
                .ToList();

            if (candidates.Count == 0)
            {
                return new RecommendationResultDto
                {
                    Strategy = "None",
                    StrategyLabel = "Đã trải nghiệm hết danh mục",
                    IsPersonalized = true,
                    IsModelTrained = true,
                    TrainedAtUtc = snap.TrainedAtUtc,
                    PreferredCategories = preferredCategories,
                    UserInteractionSummary = summary,
                    Notice = "Bạn đã mua hoặc đánh giá toàn bộ sản phẩm đang kinh doanh hiện có."
                };
            }

            bool userInCf = snap.CollaborativeFilteringEnabled && snap.CfKnownUsers.Contains(userId);
            bool anyHybridUsed = false;

            var ranked = new List<(
                ProductProfileRecord Product,
                double FinalScore,
                double CbScore,
                double? CfNorm,
                double? PredictedRating,
                string Algo,
                string Reason)>();

            double posTotalW = positiveSignals.Values.Sum();
            double negTotalW = negativeSignals.Values.Sum();

            foreach (var cand in candidates)
            {
                double posSimSum = 0;
                int? bestAnchorId = null;
                double bestAnchorContrib = -1;

                foreach (var (anchorId, w) in positiveSignals)
                {
                    if (!snap.ProductsById.ContainsKey(anchorId)) continue;
                    double sim = GetSimilarity(snap, anchorId, cand.MaSanPham).Total;
                    double contrib = w * sim;
                    posSimSum += contrib;
                    if (contrib > bestAnchorContrib)
                    {
                        bestAnchorContrib = contrib;
                        bestAnchorId = anchorId;
                    }
                }

                double negSimSum = 0;
                foreach (var (anchorId, w) in negativeSignals)
                {
                    if (!snap.ProductsById.ContainsKey(anchorId)) continue;
                    negSimSum += w * GetSimilarity(snap, anchorId, cand.MaSanPham).Total;
                }

                double cbScore;
                if (posTotalW > 0 && negTotalW > 0)
                    cbScore = Math.Clamp((posSimSum / posTotalW) - 0.35 * (negSimSum / negTotalW), 0.0, 1.0);
                else if (posTotalW > 0)
                    cbScore = Math.Clamp(posSimSum / posTotalW, 0.0, 1.0);
                else if (negTotalW > 0)
                    cbScore = Math.Clamp(1.0 - (negSimSum / negTotalW), 0.0, 1.0);
                else
                    cbScore = 0.0;

                double? predictedRating = null;
                double? cfNorm = null;
                if (userInCf && snap.CfKnownItems.Contains(cand.MaSanPham))
                {
                    if (snap.CfPredictions.TryGetValue((userId, cand.MaSanPham), out var pred))
                    {
                        predictedRating = pred;
                        cfNorm = Math.Clamp((pred - 1.0) / 4.0, 0.0, 1.0);
                    }
                }

                double finalScore;
                string itemAlgo;
                if (cfNorm.HasValue)
                {
                    finalScore = HybridWeightCb * cbScore + HybridWeightCf * cfNorm.Value + HybridWeightPop * cand.PopularityScore;
                    itemAlgo = "Hybrid";
                    anyHybridUsed = true;
                }
                else
                {
                    finalScore = CbOnlyWeightCb * cbScore + CbOnlyWeightPop * cand.PopularityScore;
                    itemAlgo = "ContentBased";
                }

                string? anchorName = bestAnchorId.HasValue && snap.ProductsById.TryGetValue(bestAnchorId.Value, out var anchorProd)
                    ? anchorProd.TenSanPham
                    : null;
                bool matchesPrefCat = preferredCategories.Contains(cand.TenDanhMuc, StringComparer.OrdinalIgnoreCase);

                var reason = BuildForUserReason(cand, matchesPrefCat, anchorName, predictedRating, posTotalW <= 0 && negTotalW > 0);
                ranked.Add((cand, finalScore, cbScore, cfNorm, predictedRating, itemAlgo, reason));
            }

            var top = ranked
                .OrderByDescending(x => x.FinalScore)
                .ThenByDescending(x => x.Product.PopularityScore)
                .ThenBy(x => x.Product.MaSanPham)
                .Take(limit)
                .ToList();

            var items = top.Select(x => MapToRecommendedDto(
                x.Product,
                score: x.FinalScore,
                algorithm: x.Algo,
                reason: x.Reason,
                breakdown: includeBreakdown
                    ? new RecommendationScoreBreakdownDto
                    {
                        ContentScore = Math.Round(x.CbScore, 4),
                        CollaborativeScore = x.CfNorm.HasValue ? Math.Round(x.CfNorm.Value, 4) : null,
                        PredictedRating = x.PredictedRating.HasValue ? Math.Round(x.PredictedRating.Value, 2) : null,
                        PopularityScore = Math.Round(x.Product.PopularityScore, 4),
                        BayesianRating = Math.Round(x.Product.BayesianRating, 2)
                    }
                    : null)).ToList();

            string strategy = anyHybridUsed ? "Hybrid" : "ContentBased";
            string label = anyHybridUsed
                ? "Gợi ý lai cá nhân hóa (Hybrid ML)"
                : "Gợi ý theo nội dung (Content-Based ML)";

            return new RecommendationResultDto
            {
                Strategy = strategy,
                StrategyLabel = label,
                IsPersonalized = true,
                IsModelTrained = true,
                TrainedAtUtc = snap.TrainedAtUtc,
                PreferredCategories = preferredCategories,
                UserInteractionSummary = summary,
                Notice = null,
                Items = items
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo gợi ý cá nhân hóa cho người dùng.");
            return new RecommendationResultDto
            {
                Strategy = "None",
                StrategyLabel = "Tạm thời gián đoạn",
                IsPersonalized = false,
                IsModelTrained = false,
                Notice = "Không thể tải gợi ý cá nhân hóa lúc này."
            };
        }
    }

    public ProductCardVm MapToProductCard(RecommendedProductDto dto) => new()
    {
        MaSanPham = dto.MaSanPham,
        MaSKU = dto.MaSKU,
        TenSanPham = dto.TenSanPham,
        DuongDan = dto.DuongDan,
        TenDanhMuc = dto.TenDanhMuc,
        ChatLieu = dto.ChatLieu,
        MauSac = dto.MauSac,
        KichThuoc = dto.KichThuoc,
        GiaBan = dto.GiaBan,
        PhanTramGiam = dto.PhanTramGiam,
        GiaBanCuoi = dto.GiaBanCuoi,
        AnhChinh = dto.AnhChinh,
        SaoTrungBinh = dto.SaoTrungBinh,
        SoDanhGia = dto.SoDanhGia,
        TongKhaDung = dto.TongKhaDung
    };

    internal static double RatingToWeight(byte soSao) => soSao switch
    {
        5 => 1.0,
        4 => 0.65,
        3 => 0.15,
        2 => -0.5,
        1 => -0.8,
        _ => 0.0
    };

    // ===================== Huấn luyện & Bộ nhớ đệm =====================

    private async Task<RecommendationModelSnapshot?> GetFreshSnapshotAsync(bool forceRetrain, CancellationToken ct)
    {
        var current = _snapshot;
        bool expired = current == null || (DateTime.UtcNow - current.TrainedAtUtc) > CacheTtl;

        if (!forceRetrain && !_cacheInvalidated && !expired)
        {
            var fp = await ComputeDataFingerprintAsync(ct);
            if (fp != null && fp == _lastFingerprint)
                return current;
        }

        await _trainLock.WaitAsync(ct);
        try
        {
            current = _snapshot;
            expired = current == null || (DateTime.UtcNow - current.TrainedAtUtc) > CacheTtl;
            var fp = await ComputeDataFingerprintAsync(ct);

            if (!forceRetrain && !_cacheInvalidated && !expired && fp != null && fp == _lastFingerprint)
                return current;

            var trained = await TrainSnapshotInternalAsync(ct);
            _snapshot = trained;
            _lastFingerprint = fp;
            _cacheInvalidated = false;
            _lastError = null;
            return trained;
        }
        catch (Exception ex)
        {
            _lastError = ex.Message;
            _logger.LogError(ex, "Huấn luyện mô hình ML gợi ý sản phẩm thất bại.");
            return _snapshot; // Giữ lại snapshot cũ nếu còn để không làm sập website
        }
        finally
        {
            _trainLock.Release();
        }
    }

    private async Task<string?> ComputeDataFingerprintAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();

            var prodTotal = await db.SanPhams.CountAsync(ct);
            var prodActive = await db.SanPhams.CountAsync(p => p.TrangThai == 1, ct);
            var prodUpdated = await db.SanPhams.MaxAsync(p => (DateTime?)p.NgayCapNhat, ct);
            var catActive = await db.DanhMucs.CountAsync(c => c.HoatDong, ct);
            var stockSum = await db.TonKhos.SumAsync(t => (long?)t.SoLuongTon - (long?)t.SoLuongGiuCho, ct) ?? 0;
            var revCount = await db.DanhGias.CountAsync(r => r.HienThi, ct);
            var revSum = await db.DanhGias.Where(r => r.HienThi).SumAsync(r => (int?)r.SoSao, ct) ?? 0;
            var revMaxId = await db.DanhGias.MaxAsync(r => (int?)r.MaDanhGia, ct) ?? 0;
            var ordValid = await db.DonHangs.CountAsync(o => o.TrangThaiDon <= 5, ct);
            var ordCompleted = await db.DonHangs.CountAsync(o => o.TrangThaiDon == 5, ct);
            var ordQty = await db.ChiTietDonHangs.Where(c => c.DonHang != null && c.DonHang.TrangThaiDon <= 5)
                .SumAsync(c => (int?)c.SoLuong, ct) ?? 0;

            return $"{prodTotal}|{prodActive}|{prodUpdated?.Ticks ?? 0}|{catActive}|{stockSum}|{revCount}|{revSum}|{revMaxId}|{ordValid}|{ordCompleted}|{ordQty}";
        }
        catch
        {
            return null;
        }
    }

    private async Task<RecommendationModelSnapshot> TrainSnapshotInternalAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();

        // 1. Tải dữ liệu thực tế từ SQL Server (AsNoTracking)
        var rawProducts = await db.SanPhams
            .AsNoTracking()
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.TonKhos)
            .OrderBy(p => p.MaSanPham)
            .ToListAsync(ct);

        var activeCategories = await db.DanhMucs.AsNoTracking().CountAsync(c => c.HoatDong, ct);
        var totalCustomers = await db.KhachHangs.AsNoTracking().CountAsync(ct);
        var totalOrders = await db.DonHangs.AsNoTracking().CountAsync(ct);

        var rawRatings = await db.DanhGias
            .AsNoTracking()
            .Where(r => r.HienThi && r.SoSao >= 1 && r.SoSao <= 5)
            .Select(r => new UserRatingRow
            {
                UserId = r.MaKhachHang,
                ProductId = r.MaSanPham,
                Rating = r.SoSao,
                CreatedAt = r.NgayTao
            })
            .ToListAsync(ct);

        var rawPurchases = await db.ChiTietDonHangs
            .AsNoTracking()
            .Where(c => c.DonHang != null && c.DonHang.TrangThaiDon <= 5 && c.SoLuong > 0)
            .Select(c => new UserPurchaseRow
            {
                UserId = c.DonHang!.MaKhachHang,
                OrderId = c.MaDonHang,
                ProductId = c.MaSanPham,
                Quantity = c.SoLuong,
                OrderStatus = c.DonHang.TrangThaiDon,
                CreatedAt = c.DonHang.NgayTao
            })
            .ToListAsync(ct);

        var rawCartItems = await db.ChiTietGioHangs
            .AsNoTracking()
            .Where(c => c.GioHang != null && c.SoLuong > 0)
            .Select(c => new UserCartRow
            {
                UserId = c.GioHang!.MaKhachHang,
                ProductId = c.MaSanPham,
                Quantity = c.SoLuong
            })
            .ToListAsync(ct);

        var validOrdersCount = rawPurchases.Select(p => p.OrderId).Distinct().Count();
        var completedOrdersCount = rawPurchases.Where(p => p.OrderStatus == 5).Select(p => p.OrderId).Distinct().Count();
        var customersWithOrders = rawPurchases.Select(p => p.UserId).Distinct().Count();
        var customersWithReviews = rawRatings.Select(r => r.UserId).Distinct().Count();
        var reviewedProductIds = rawRatings.Select(r => r.ProductId).Distinct().ToHashSet();
        double globalMeanRating = rawRatings.Count > 0 ? rawRatings.Average(r => (double)r.Rating) : 0.0;

        var activeProdList = rawProducts.Where(p => p.TrangThai == 1 && (p.DanhMuc?.HoatDong ?? true)).ToList();
        int inStockActive = activeProdList.Count(p => p.TonKhos.Sum(t => t.SoLuongKhaDung) > 0);
        int unreviewedActive = activeProdList.Count(p => !reviewedProductIds.Contains(p.MaSanPham));

        double fullDensity = (totalCustomers > 0 && rawProducts.Count > 0)
            ? (double)rawRatings.Count / (totalCustomers * rawProducts.Count)
            : 0.0;
        double subDensity = (customersWithReviews > 0 && reviewedProductIds.Count > 0)
            ? (double)rawRatings.Count / (customersWithReviews * reviewedProductIds.Count)
            : 0.0;

        var datasetSummary = new DatasetSummaryDto
        {
            TotalProducts = rawProducts.Count,
            ActiveProducts = activeProdList.Count,
            DiscontinuedProducts = rawProducts.Count(p => p.TrangThai != 1),
            InStockActiveProducts = inStockActive,
            OutOfStockActiveProducts = activeProdList.Count - inStockActive,
            ProductsMissingDescription = rawProducts.Count(p => string.IsNullOrWhiteSpace(p.MoTa)),
            ActiveCategories = activeCategories,
            TotalCustomers = totalCustomers,
            CustomersWithValidOrders = customersWithOrders,
            CustomersWithVisibleReviews = customersWithReviews,
            TotalOrders = totalOrders,
            ValidOrders = validOrdersCount,
            CompletedOrders = completedOrdersCount,
            ValidOrderLines = rawPurchases.Count,
            TotalUnitsPurchased = rawPurchases.Sum(p => p.Quantity),
            VisibleReviews = rawRatings.Count,
            ReviewedProducts = reviewedProductIds.Count,
            UnreviewedActiveProducts = unreviewedActive,
            ActiveCartItems = rawCartItems.Sum(c => c.Quantity),
            FullCustomerProductRatingDensity = Math.Round(fullDensity, 4),
            ActiveSubMatrixRatingDensity = Math.Round(subDensity, 4),
            GlobalAverageRating = Math.Round(globalMeanRating, 4),
            HasViewTracking = false
        };

        var mlContext = new MLContext(seed: 42);

        if (rawProducts.Count == 0)
        {
            sw.Stop();
            return new RecommendationModelSnapshot
            {
                TrainedAtUtc = DateTime.UtcNow,
                TrainingDurationMs = sw.ElapsedMilliseconds,
                CollaborativeFilteringEnabled = false,
                CollaborativeFilteringGateNote = "Chưa có sản phẩm nào trong CSDL.",
                GlobalAverageRating = 0,
                MlContext = mlContext,
                DatasetSummary = datasetSummary,
                Ratings = rawRatings,
                Purchases = rawPurchases,
                CartItems = rawCartItems
            };
        }

        // 2. Điền giá trị thiếu (imputation bằng trung vị) cho các thuộc tính số
        float medLength = ComputeMedian(rawProducts.Where(p => p.ChieuDaiCm.HasValue).Select(p => (float)p.ChieuDaiCm!.Value));
        float medWidth = ComputeMedian(rawProducts.Where(p => p.ChieuRongCm.HasValue).Select(p => (float)p.ChieuRongCm!.Value));
        float medHeight = ComputeMedian(rawProducts.Where(p => p.ChieuCaoCm.HasValue).Select(p => (float)p.ChieuCaoCm!.Value));
        float medWeight = ComputeMedian(rawProducts.Where(p => p.CanNangKg.HasValue).Select(p => (float)p.CanNangKg!.Value));

        var mlInputs = rawProducts.Select(p => new ProductContentMlInput
        {
            ProductId = p.MaSanPham,
            CategoryKey = $"cat_{p.MaDanhMuc}",
            ParentCategoryKey = p.DanhMuc?.MaDanhMucCha is int parentId ? $"pcat_{parentId}" : $"pcat_self_{p.MaDanhMuc}",
            TextCorpus = VietnameseTextPreprocessor.BuildProductTextCorpus(p.TenSanPham, p.DanhMuc?.TenDanhMuc, p.MoTa),
            AttributeCorpus = VietnameseTextPreprocessor.BuildAttributeCorpus(p.ChatLieu, p.MauSac),
            LogPrice = (float)Math.Log(1.0 + Math.Max(0.0, (double)p.GiaBanCuoi)),
            DiscountPct = (float)Math.Clamp((double)p.PhanTramGiam, 0.0, 100.0),
            LengthCm = p.ChieuDaiCm.HasValue ? (float)p.ChieuDaiCm.Value : medLength,
            WidthCm = p.ChieuRongCm.HasValue ? (float)p.ChieuRongCm.Value : medWidth,
            HeightCm = p.ChieuCaoCm.HasValue ? (float)p.ChieuCaoCm.Value : medHeight,
            WeightKg = p.CanNangKg.HasValue ? (float)p.CanNangKg.Value : medWeight,
            WarrantyMonths = Math.Max(0f, p.BaoHanhThang)
        }).ToList();

        bool hasAnyText = mlInputs.Any(x => !string.IsNullOrWhiteSpace(x.TextCorpus));
        bool hasAnyAttr = mlInputs.Any(x => !string.IsNullOrWhiteSpace(x.AttributeCorpus));

        // 3. Pipeline ML.NET trích xuất đặc trưng nội dung (OneHotEncoding + TF-IDF n-gram 1..2 + MinMax Normalization)
        var contentDataView = mlContext.Data.LoadFromEnumerable(mlInputs);
        IEstimator<ITransformer> contentPipeline = mlContext.Transforms.Categorical
            .OneHotEncoding("CategoryEncoded", nameof(ProductContentMlInput.CategoryKey))
            .Append(mlContext.Transforms.Categorical.OneHotEncoding("ParentCategoryEncoded", nameof(ProductContentMlInput.ParentCategoryKey)))
            .Append(mlContext.Transforms.NormalizeMinMax("LogPriceNorm", nameof(ProductContentMlInput.LogPrice), fixZero: false))
            .Append(mlContext.Transforms.NormalizeMinMax("DiscountPctNorm", nameof(ProductContentMlInput.DiscountPct), fixZero: false))
            .Append(mlContext.Transforms.NormalizeMinMax("LengthCmNorm", nameof(ProductContentMlInput.LengthCm), fixZero: false))
            .Append(mlContext.Transforms.NormalizeMinMax("WidthCmNorm", nameof(ProductContentMlInput.WidthCm), fixZero: false))
            .Append(mlContext.Transforms.NormalizeMinMax("HeightCmNorm", nameof(ProductContentMlInput.HeightCm), fixZero: false))
            .Append(mlContext.Transforms.NormalizeMinMax("WeightKgNorm", nameof(ProductContentMlInput.WeightKg), fixZero: false))
            .Append(mlContext.Transforms.NormalizeMinMax("WarrantyMonthsNorm", nameof(ProductContentMlInput.WarrantyMonths), fixZero: false));

        if (hasAnyText)
        {
            contentPipeline = contentPipeline.Append(mlContext.Transforms.Text.FeaturizeText(
                outputColumnName: "TextFeatures",
                options: new TextFeaturizingEstimator.Options
                {
                    WordFeatureExtractor = new WordBagEstimator.Options
                    {
                        NgramLength = 2,
                        UseAllLengths = true,
                        Weighting = NgramExtractingEstimator.WeightingCriteria.TfIdf
                    },
                    CharFeatureExtractor = null,
                    Norm = TextFeaturizingEstimator.NormFunction.L2,
                    CaseMode = TextNormalizingEstimator.CaseMode.Lower,
                    KeepDiacritics = true,
                    KeepPunctuations = false,
                    KeepNumbers = true,
                    OutputTokensColumnName = null
                },
                inputColumnNames: new[] { nameof(ProductContentMlInput.TextCorpus) }));
        }

        if (hasAnyAttr)
        {
            contentPipeline = contentPipeline.Append(mlContext.Transforms.Text.FeaturizeText(
                outputColumnName: "AttributeFeatures",
                options: new TextFeaturizingEstimator.Options
                {
                    WordFeatureExtractor = new WordBagEstimator.Options
                    {
                        NgramLength = 2,
                        UseAllLengths = true,
                        Weighting = NgramExtractingEstimator.WeightingCriteria.TfIdf
                    },
                    CharFeatureExtractor = null,
                    Norm = TextFeaturizingEstimator.NormFunction.L2,
                    CaseMode = TextNormalizingEstimator.CaseMode.Lower,
                    KeepDiacritics = true,
                    KeepPunctuations = false,
                    KeepNumbers = true,
                    OutputTokensColumnName = null
                },
                inputColumnNames: new[] { nameof(ProductContentMlInput.AttributeCorpus) }));
        }

        var contentTransformer = contentPipeline.Fit(contentDataView);
        var transformedView = contentTransformer.Transform(contentDataView);
        var mlOutputs = mlContext.Data
            .CreateEnumerable<ProductContentMlOutput>(transformedView, reuseRowObject: false, ignoreMissingColumns: true)
            .ToDictionary(o => o.ProductId);

        // 4. Tính thống kê độ phổ biến thực tế (Lượt mua + Số đánh giá + Bayesian rating)
        var ratingsByProduct = rawRatings.GroupBy(r => r.ProductId)
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Avg: g.Average(x => (double)x.Rating)));

        var purchasesByProduct = rawPurchases.GroupBy(p => p.ProductId)
            .ToDictionary(g => g.Key, g => (
                RawUnits: g.Sum(x => x.Quantity),
                WeightedUnits: g.Sum(x => x.OrderStatus == 5 ? x.Quantity * 1.2 : x.Quantity * 0.9)));

        double maxLogPurchase = rawProducts.Max(p =>
            Math.Log(1.0 + (purchasesByProduct.TryGetValue(p.MaSanPham, out var ps) ? ps.WeightedUnits : 0.0)));
        double maxLogReviews = rawProducts.Max(p =>
            Math.Log(1.0 + (ratingsByProduct.TryGetValue(p.MaSanPham, out var rs) ? rs.Count : 0)));

        var profiles = new List<ProductProfileRecord>(rawProducts.Count);
        foreach (var p in rawProducts)
        {
            var outRow = mlOutputs[p.MaSanPham];
            var (rawUnits, weightedUnits) = purchasesByProduct.TryGetValue(p.MaSanPham, out var ps) ? ps : (0, 0.0);
            var (revCount, revAvg) = ratingsByProduct.TryGetValue(p.MaSanPham, out var rs) ? rs : (0, 0.0);

            double bayesian = (revCount > 0 || globalMeanRating > 0)
                ? (revCount * revAvg + BayesianPriorM * globalMeanRating) / (revCount + BayesianPriorM)
                : 0.0;

            double purchNorm = maxLogPurchase > 0 ? Math.Log(1.0 + weightedUnits) / maxLogPurchase : 0.0;
            double ratingNorm = Math.Clamp(bayesian / 5.0, 0.0, 1.0);
            double reviewNorm = maxLogReviews > 0 ? Math.Log(1.0 + revCount) / maxLogReviews : 0.0;
            double popScore = Math.Clamp(0.40 * purchNorm + 0.35 * ratingNorm + 0.25 * reviewNorm, 0.0, 1.0);

            profiles.Add(new ProductProfileRecord
            {
                MaSanPham = p.MaSanPham,
                MaSKU = p.MaSKU,
                TenSanPham = p.TenSanPham,
                DuongDan = p.DuongDan,
                MaDanhMuc = p.MaDanhMuc,
                MaDanhMucCha = p.DanhMuc?.MaDanhMucCha,
                TenDanhMuc = p.DanhMuc?.TenDanhMuc ?? string.Empty,
                CategoryActive = p.DanhMuc?.HoatDong ?? true,
                MoTa = p.MoTa,
                ChatLieu = p.ChatLieu,
                MauSac = p.MauSac,
                KichThuoc = p.ChieuDaiCm.HasValue && p.ChieuRongCm.HasValue
                    ? $"{p.ChieuRongCm:0} × {p.ChieuDaiCm:0} cm"
                    : null,
                GiaBan = p.GiaBan,
                PhanTramGiam = p.PhanTramGiam,
                GiaBanCuoi = p.GiaBanCuoi,
                TrangThai = p.TrangThai,
                NgayTao = p.NgayTao,
                AnhChinh = ProductImageHelper.GetMainImage(p, _env.WebRootPath),
                Model3DUrl = ProductImageHelper.GetModel3DUrl(p, _env.WebRootPath),
                TongKhaDung = p.TonKhos.Sum(t => t.SoLuongKhaDung),
                SoLuotMua = rawUnits,
                WeightedPurchaseUnits = weightedUnits,
                SoDanhGia = revCount,
                SaoTrungBinh = revCount > 0 ? Math.Round(revAvg, 1) : 0.0,
                BayesianRating = bayesian,
                PopularityScore = popScore,
                CategoryVector = ToDenseSanitized(outRow.CategoryEncoded),
                ParentCategoryVector = ToDenseSanitized(outRow.ParentCategoryEncoded),
                TextVector = hasAnyText ? ToDenseSanitized(outRow.TextFeatures) : Array.Empty<float>(),
                AttributeVector = hasAnyAttr ? ToDenseSanitized(outRow.AttributeFeatures) : Array.Empty<float>(),
                LogPriceNorm = SanitizeFinite(outRow.LogPriceNorm),
                DimensionVector = new[]
                {
                    SanitizeFinite(outRow.LengthCmNorm),
                    SanitizeFinite(outRow.WidthCmNorm),
                    SanitizeFinite(outRow.HeightCmNorm),
                    SanitizeFinite(outRow.WeightKgNorm),
                    SanitizeFinite(outRow.DiscountPctNorm),
                    SanitizeFinite(outRow.WarrantyMonthsNorm)
                }
            });
        }

        // 5. Tính trước ma trận độ tương đồng nội dung giữa các cặp sản phẩm
        var simMatrix = new Dictionary<(int, int), ContentSimilarityParts>();
        for (int i = 0; i < profiles.Count; i++)
        {
            for (int j = i + 1; j < profiles.Count; j++)
            {
                var a = profiles[i];
                var b = profiles[j];
                var key = a.MaSanPham < b.MaSanPham ? (a.MaSanPham, b.MaSanPham) : (b.MaSanPham, a.MaSanPham);
                simMatrix[key] = ComputePairSimilarity(a, b);
            }
        }

        // 6. Cổng kiểm tra & huấn luyện Collaborative Filtering (ML.NET Matrix Factorization)
        bool cfEnabled = false;
        string cfGateNote;
        string? artifactRelPath = null;
        var cfKnownUsers = new HashSet<int>();
        var cfKnownItems = new HashSet<int>();
        var cfPredictions = new Dictionary<(int UserId, int ProductId), double>();
        ITransformer? cfModel = null;

        if (customersWithReviews >= MinUsersForCf &&
            reviewedProductIds.Count >= MinItemsForCf &&
            rawRatings.Count >= MinRatingsForCf)
        {
            var allProductIds = profiles.Select(p => p.MaSanPham).ToList();
            cfPredictions = RecommendationEvaluator.BuildBiasAdjustedCfLookup(rawRatings, allProductIds, seed: 42);
            if (cfPredictions.Count > 0)
            {
                cfEnabled = true;
                cfKnownUsers = rawRatings.Select(r => r.UserId).Distinct().ToHashSet();
                cfKnownItems = reviewedProductIds;
                cfGateNote = $"Đã kích hoạt Matrix Factorization (bias-adjusted, rank=4, lambda=0.2): {customersWithReviews} khách hàng (>= {MinUsersForCf}), {reviewedProductIds.Count} sản phẩm (>= {MinItemsForCf}), {rawRatings.Count} đánh giá (>= {MinRatingsForCf}).";

                // Lưu mô hình ML.NET đã huấn luyện xuống App_Data để kiểm chứng artifact
                try
                {
                    var (saveMl, saveModel) = RecommendationEvaluator.TrainMatrixFactorization(
                        rawRatings.Select(r => new RatingMlInput { UserId = r.UserId, ProductId = r.ProductId, Label = r.Rating }).ToList(),
                        seed: 42);
                    if (saveModel != null)
                    {
                        cfModel = saveModel;
                        var appDataDir = Path.Combine(_env.ContentRootPath, "App_Data");
                        Directory.CreateDirectory(appDataDir);
                        var fullPath = Path.Combine(appDataDir, "furniturio-mf-model.zip");
                        var schema = saveMl.Data.LoadFromEnumerable(Array.Empty<RatingMlInput>()).Schema;
                        saveMl.Model.Save(saveModel, schema, fullPath);
                        artifactRelPath = "App_Data/furniturio-mf-model.zip";
                    }
                }
                catch (Exception saveEx)
                {
                    _logger.LogWarning(saveEx, "Không thể ghi tệp model artifact xuống App_Data (tiếp tục sử dụng mô hình trong RAM).");
                }
            }
            else
            {
                cfGateNote = "Đủ số lượng tối thiểu nhưng Matrix Factorization không tạo được dự đoán hợp lệ; hạ cấp về Content-Based.";
            }
        }
        else
        {
            cfGateNote = $"Chưa kích hoạt CF (cần >= {MinUsersForCf} khách hàng, >= {MinItemsForCf} sản phẩm, >= {MinRatingsForCf} đánh giá; hiện có {customersWithReviews} / {reviewedProductIds.Count} / {rawRatings.Count}). Ưu tiên Content-Based Filtering.";
        }

        sw.Stop();
        _logger.LogInformation(
            "Đã huấn luyện xong mô hình ML gợi ý trong {Ms}ms | SP={Prod} (khả dụng={Avail}) | Đánh giá={Rev} | Đơn hợp lệ={Ord} | CF={Cf}.",
            sw.ElapsedMilliseconds, rawProducts.Count, inStockActive, rawRatings.Count, validOrdersCount, cfEnabled);

        return new RecommendationModelSnapshot
        {
            TrainedAtUtc = DateTime.UtcNow,
            TrainingDurationMs = sw.ElapsedMilliseconds,
            CollaborativeFilteringEnabled = cfEnabled,
            CollaborativeFilteringGateNote = cfGateNote,
            ModelArtifactPath = artifactRelPath,
            GlobalAverageRating = globalMeanRating,
            ProductsById = profiles.ToDictionary(p => p.MaSanPham),
            AllProducts = profiles,
            SimilarityMatrix = simMatrix,
            CfKnownUsers = cfKnownUsers,
            CfKnownItems = cfKnownItems,
            CfPredictions = cfPredictions,
            CfModel = cfModel,
            MlContext = mlContext,
            DatasetSummary = datasetSummary,
            Ratings = rawRatings,
            Purchases = rawPurchases,
            CartItems = rawCartItems
        };
    }

    // ===================== Truy vấn nhẹ kiểm tra trạng thái thực tế =====================

    private async Task<HashSet<int>> QueryLiveRecommendableIdsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();
        var ids = await db.SanPhams
            .AsNoTracking()
            .Where(p => p.TrangThai == 1
                        && p.DanhMuc != null && p.DanhMuc.HoatDong
                        && p.TonKhos.Sum(t => t.SoLuongTon - t.SoLuongGiuCho) > 0)
            .Select(p => p.MaSanPham)
            .ToListAsync(ct);
        return ids.ToHashSet();
    }

    private async Task<(bool SourceActive, HashSet<int> AvailableIds)> QueryLiveSourceAndRecommendableAsync(int sourceId, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();
        var sourceActive = await db.SanPhams
            .AsNoTracking()
            .AnyAsync(p => p.MaSanPham == sourceId && p.TrangThai == 1, ct);
        if (!sourceActive)
            return (false, new HashSet<int>());

        var ids = await db.SanPhams
            .AsNoTracking()
            .Where(p => p.TrangThai == 1
                        && p.DanhMuc != null && p.DanhMuc.HoatDong
                        && p.TonKhos.Sum(t => t.SoLuongTon - t.SoLuongGiuCho) > 0)
            .Select(p => p.MaSanPham)
            .ToListAsync(ct);
        return (true, ids.ToHashSet());
    }

    private async Task<(
        List<UserPurchaseRow> Purchases,
        List<UserRatingRow> Reviews,
        List<UserCartRow> CartItems,
        HashSet<int> LiveAvailable)> LoadLiveUserSignalsAsync(int userId, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();

        var purchases = await db.ChiTietDonHangs
            .AsNoTracking()
            .Where(c => c.DonHang != null && c.DonHang.MaKhachHang == userId && c.DonHang.TrangThaiDon <= 5 && c.SoLuong > 0)
            .Select(c => new UserPurchaseRow
            {
                UserId = userId,
                OrderId = c.MaDonHang,
                ProductId = c.MaSanPham,
                Quantity = c.SoLuong,
                OrderStatus = c.DonHang!.TrangThaiDon,
                CreatedAt = c.DonHang.NgayTao
            })
            .ToListAsync(ct);

        var reviews = await db.DanhGias
            .AsNoTracking()
            .Where(r => r.MaKhachHang == userId && r.HienThi && r.SoSao >= 1 && r.SoSao <= 5)
            .Select(r => new UserRatingRow
            {
                UserId = userId,
                ProductId = r.MaSanPham,
                Rating = r.SoSao,
                CreatedAt = r.NgayTao
            })
            .ToListAsync(ct);

        var cart = await db.ChiTietGioHangs
            .AsNoTracking()
            .Where(c => c.GioHang != null && c.GioHang.MaKhachHang == userId && c.SoLuong > 0)
            .Select(c => new UserCartRow
            {
                UserId = userId,
                ProductId = c.MaSanPham,
                Quantity = c.SoLuong
            })
            .ToListAsync(ct);

        var avail = await db.SanPhams
            .AsNoTracking()
            .Where(p => p.TrangThai == 1
                        && p.DanhMuc != null && p.DanhMuc.HoatDong
                        && p.TonKhos.Sum(t => t.SoLuongTon - t.SoLuongGiuCho) > 0)
            .Select(p => p.MaSanPham)
            .ToListAsync(ct);

        return (purchases, reviews, cart, avail.ToHashSet());
    }

    // ===================== Tính toán vector & giải thích =====================

    private static ContentSimilarityParts ComputePairSimilarity(ProductProfileRecord a, ProductProfileRecord b)
    {
        double catExact = CosineSimilarity(a.CategoryVector, b.CategoryVector);
        double catParent = (a.MaDanhMucCha.HasValue && a.MaDanhMucCha == b.MaDanhMucCha)
            ? CosineSimilarity(a.ParentCategoryVector, b.ParentCategoryVector) * 0.5
            : 0.0;
        double sCat = Math.Max(catExact, catParent);

        double sText = CosineSimilarity(a.TextVector, b.TextVector);
        double sAttr = CosineSimilarity(a.AttributeVector, b.AttributeVector);

        double priceDiff = Math.Abs(a.LogPriceNorm - b.LogPriceNorm);
        double sPrice = Math.Exp(-priceDiff / 0.45);

        double sDim = ComputeRbfSimilarity(a.DimensionVector, b.DimensionVector);

        double total = Math.Clamp(
            WeightCat * sCat +
            WeightText * sText +
            WeightAttr * sAttr +
            WeightPrice * sPrice +
            WeightDim * sDim,
            0.0, 1.0);

        return new ContentSimilarityParts(total, sCat, sText, sAttr, sPrice, sDim);
    }

    private static ContentSimilarityParts GetSimilarity(RecommendationModelSnapshot snap, int a, int b)
    {
        if (a == b) return new ContentSimilarityParts(1, 1, 1, 1, 1, 1);
        var key = a < b ? (a, b) : (b, a);
        return snap.SimilarityMatrix.TryGetValue(key, out var val) ? val : default;
    }

    private static double CosineSimilarity(float[] v1, float[] v2)
    {
        if (v1.Length == 0 || v1.Length != v2.Length)
            return 0.0;

        double dot = 0, n1 = 0, n2 = 0;
        for (int i = 0; i < v1.Length; i++)
        {
            double x = v1[i];
            double y = v2[i];
            dot += x * y;
            n1 += x * x;
            n2 += y * y;
        }

        if (n1 <= 1e-12 || n2 <= 1e-12)
            return 0.0;

        return Math.Clamp(dot / (Math.Sqrt(n1) * Math.Sqrt(n2)), 0.0, 1.0);
    }

    private static double ComputeRbfSimilarity(float[] v1, float[] v2)
    {
        if (v1.Length == 0 || v1.Length != v2.Length)
            return 0.0;

        double sq = 0;
        for (int i = 0; i < v1.Length; i++)
        {
            double d = v1[i] - v2[i];
            sq += d * d;
        }
        double dist = Math.Sqrt(sq / v1.Length);
        return Math.Exp(-dist / 0.55);
    }

    private static float[] ToDenseSanitized(VBuffer<float> buffer)
    {
        if (buffer.Length == 0)
            return Array.Empty<float>();

        var arr = new float[buffer.Length];
        foreach (var kv in buffer.Items())
        {
            arr[kv.Key] = SanitizeFinite(kv.Value);
        }
        return arr;
    }

    private static float SanitizeFinite(float v) => float.IsFinite(v) ? v : 0f;

    private static float ComputeMedian(IEnumerable<float> values)
    {
        var sorted = values.Where(float.IsFinite).OrderBy(v => v).ToList();
        if (sorted.Count == 0) return 0f;
        int mid = sorted.Count / 2;
        return sorted.Count % 2 == 1
            ? sorted[mid]
            : (sorted[mid - 1] + sorted[mid]) / 2f;
    }

    private static string BuildPopularityReason(ProductProfileRecord p)
    {
        if (p.SoLuotMua > 0 && p.SoDanhGia > 0)
            return $"Đã bán {p.SoLuotMua} · {p.SaoTrungBinh:0.0}★ ({p.SoDanhGia} đánh giá)";
        if (p.SoLuotMua > 0)
            return $"Được mua {p.SoLuotMua} lượt";
        if (p.SoDanhGia > 0)
            return $"Đánh giá {p.SaoTrungBinh:0.0}★ từ {p.SoDanhGia} khách hàng";
        return "Sản phẩm đang sẵn hàng";
    }

    private static string BuildSimilarReason(ProductProfileRecord source, ProductProfileRecord cand, ContentSimilarityParts parts)
    {
        var reasons = new List<string>(2);
        if (parts.Category >= 0.99)
            reasons.Add($"Cùng danh mục {cand.TenDanhMuc}");
        else if (parts.Category > 0)
            reasons.Add("Cùng nhóm danh mục");

        if (parts.Attribute >= 0.25)
            reasons.Add("tương đồng chất liệu/màu sắc");
        else if (parts.Text >= 0.18)
            reasons.Add("tương đồng phong cách & mô tả");
        else if (parts.Price >= 0.65)
            reasons.Add("cùng tầm giá");
        else if (parts.Dimension >= 0.65)
            reasons.Add("tương đồng kích thước");

        if (reasons.Count == 0)
            reasons.Add("Phù hợp theo đặc trưng sản phẩm");

        var text = string.Join(" · ", reasons);
        return char.ToUpper(text[0]) + text[1..];
    }

    private static string BuildForUserReason(
        ProductProfileRecord cand,
        bool matchesPrefCat,
        string? anchorName,
        double? predictedRating,
        bool negativeOnlyProfile)
    {
        if (negativeOnlyProfile)
            return "Khác biệt với mẫu bạn đánh giá thấp";
        if (matchesPrefCat && predictedRating.HasValue)
            return $"Thuộc danh mục {cand.TenDanhMuc} bạn thích · Dự đoán {predictedRating.Value:0.0}★";
        if (matchesPrefCat)
            return $"Phù hợp danh mục {cand.TenDanhMuc} bạn quan tâm";
        if (!string.IsNullOrWhiteSpace(anchorName) && predictedRating.HasValue)
            return $"Tương đồng {anchorName} · Dự đoán {predictedRating.Value:0.0}★";
        if (!string.IsNullOrWhiteSpace(anchorName))
            return $"Tương đồng với {anchorName}";
        if (predictedRating.HasValue)
            return $"Khách hàng tương đồng đánh giá cao (~{predictedRating.Value:0.0}★)";
        return BuildPopularityReason(cand);
    }

    private static RecommendedProductDto MapToRecommendedDto(
        ProductProfileRecord p,
        double score,
        string algorithm,
        string reason,
        RecommendationScoreBreakdownDto? breakdown) => new()
    {
        MaSanPham = p.MaSanPham,
        MaSKU = p.MaSKU,
        TenSanPham = p.TenSanPham,
        DuongDan = p.DuongDan,
        MaDanhMuc = p.MaDanhMuc,
        TenDanhMuc = p.TenDanhMuc,
        ChatLieu = p.ChatLieu,
        MauSac = p.MauSac,
        KichThuoc = p.KichThuoc,
        GiaBan = p.GiaBan,
        PhanTramGiam = p.PhanTramGiam,
        GiaBanCuoi = p.GiaBanCuoi,
        AnhChinh = p.AnhChinh,
        Model3DUrl = p.Model3DUrl,
        SaoTrungBinh = p.SaoTrungBinh,
        SoDanhGia = p.SoDanhGia,
        TongKhaDung = p.TongKhaDung,
        SoLuotMua = p.SoLuotMua,
        DiemGoiY = Math.Round(Math.Clamp(score, 0.0, 1.0), 4),
        DoTuongDongPhanTram = (int)Math.Round(Math.Clamp(score, 0.0, 1.0) * 100.0),
        ThuatToan = algorithm,
        LyDoGoiY = reason,
        ChiTietDiem = breakdown
    };
}
