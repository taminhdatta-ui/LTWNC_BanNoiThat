namespace Website_BánNộiThất.Models.Api;

/// <summary>
/// Chi tiết các thành phần điểm Machine Learning dùng để giải thích kết quả gợi ý.
/// </summary>
public class RecommendationScoreBreakdownDto
{
    public double? ContentScore { get; set; }
    public double? CollaborativeScore { get; set; }
    public double? PredictedRating { get; set; }
    public double? PopularityScore { get; set; }
    public double? BayesianRating { get; set; }
    public double? CategoryMatch { get; set; }
    public double? TextSimilarity { get; set; }
    public double? AttributeSimilarity { get; set; }
    public double? PriceSimilarity { get; set; }
    public double? DimensionSimilarity { get; set; }
}

/// <summary>
/// Sản phẩm được hệ thống Machine Learning đề xuất (kế thừa chuẩn ProductSummaryDto).
/// </summary>
public class RecommendedProductDto : ProductSummaryDto
{
    public string? KichThuoc { get; set; }
    public int SoLuotMua { get; set; }
    public double DiemGoiY { get; set; }
    public int DoTuongDongPhanTram { get; set; }
    public string ThuatToan { get; set; } = string.Empty;
    public string LyDoGoiY { get; set; } = string.Empty;
    public RecommendationScoreBreakdownDto? ChiTietDiem { get; set; }
}

/// <summary>
/// Tóm tắt số lượng tương tác ẩn danh của người dùng hiện tại (không chứa thông tin cá nhân).
/// </summary>
public class UserInteractionSummaryDto
{
    public int ValidOrderCount { get; set; }
    public int PurchasedProductCount { get; set; }
    public int ReviewCount { get; set; }
    public int PositiveReviewCount { get; set; }
    public int NegativeReviewCount { get; set; }
    public int CartItemCount { get; set; }
    public int TotalDistinctInteractedProducts { get; set; }
}

/// <summary>
/// Kết quả trả về thống nhất cho các endpoint gợi ý sản phẩm Machine Learning.
/// </summary>
public class RecommendationResultDto
{
    public string Strategy { get; set; } = "None";
    public string StrategyLabel { get; set; } = string.Empty;
    public bool IsPersonalized { get; set; }
    public bool IsModelTrained { get; set; }
    public int? SourceProductId { get; set; }
    public string? SourceProductName { get; set; }
    public DateTime? TrainedAtUtc { get; set; }
    public List<string> PreferredCategories { get; set; } = new();
    public UserInteractionSummaryDto? UserInteractionSummary { get; set; }
    public string? Notice { get; set; }
    public List<RecommendedProductDto> Items { get; set; } = new();
}

/// <summary>
/// Thống kê tổng hợp dữ liệu thực tế phục vụ huấn luyện (không chứa dữ liệu cá nhân).
/// </summary>
public class DatasetSummaryDto
{
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int DiscontinuedProducts { get; set; }
    public int InStockActiveProducts { get; set; }
    public int OutOfStockActiveProducts { get; set; }
    public int ProductsMissingDescription { get; set; }
    public int ActiveCategories { get; set; }
    public int TotalCustomers { get; set; }
    public int CustomersWithValidOrders { get; set; }
    public int CustomersWithVisibleReviews { get; set; }
    public int TotalOrders { get; set; }
    public int ValidOrders { get; set; }
    public int CompletedOrders { get; set; }
    public int ValidOrderLines { get; set; }
    public int TotalUnitsPurchased { get; set; }
    public int VisibleReviews { get; set; }
    public int ReviewedProducts { get; set; }
    public int UnreviewedActiveProducts { get; set; }
    public int ActiveCartItems { get; set; }
    public double FullCustomerProductRatingDensity { get; set; }
    public double ActiveSubMatrixRatingDensity { get; set; }
    public double GlobalAverageRating { get; set; }
    public bool HasViewTracking { get; set; }
}

/// <summary>
/// Chỉ số sai số dự đoán điểm đánh giá (MAE / RMSE) qua Cross-Validation.
/// </summary>
public class RatingErrorMetricsDto
{
    public string ModelName { get; set; } = string.Empty;
    public double Mae { get; set; }
    public double Rmse { get; set; }
    public int EvaluatedCount { get; set; }
    public int SkippedColdStartCount { get; set; }
}

/// <summary>
/// Chỉ số xếp hạng Top-K (Precision@K, Recall@K, MAP@K, NDCG@K, Coverage@K).
/// </summary>
public class AlgorithmRankingMetricsDto
{
    public string Protocol { get; set; } = string.Empty;
    public string Algorithm { get; set; } = string.Empty;
    public int EvaluatedUsers { get; set; }
    public int TotalRelevantTestItems { get; set; }
    public double PrecisionAt3 { get; set; }
    public double RecallAt3 { get; set; }
    public double MapAt3 { get; set; }
    public double NdcgAt3 { get; set; }
    public double CoverageAt3 { get; set; }
    public double PrecisionAt5 { get; set; }
    public double RecallAt5 { get; set; }
    public double MapAt5 { get; set; }
    public double NdcgAt5 { get; set; }
    public double CoverageAt5 { get; set; }
}

/// <summary>
/// Đánh giá độ mạch lạc nội dung cho chức năng gợi ý sản phẩm tương tự.
/// </summary>
public class SimilarItemsQualityDto
{
    public int EvaluatedProducts { get; set; }
    public int ProductsWithSameCategoryPeer { get; set; }
    public double SameCategoryHitAt1 { get; set; }
    public double SameCategoryPrecisionAt2 { get; set; }
    public double AverageTop1Similarity { get; set; }
    public double AverageTop4Similarity { get; set; }
    public double CatalogCoverageAt4 { get; set; }
}

/// <summary>
/// Báo cáo trạng thái huấn luyện và đánh giá mô hình Machine Learning (dành cho Quản trị viên).
/// </summary>
public class ModelEvaluationReportDto
{
    public bool IsTrained { get; set; }
    public DateTime? TrainedAtUtc { get; set; }
    public long TrainingDurationMs { get; set; }
    public string ActiveAlgorithm { get; set; } = string.Empty;
    public bool CollaborativeFilteringEnabled { get; set; }
    public string CollaborativeFilteringGateNote { get; set; } = string.Empty;
    public string? ModelArtifactPath { get; set; }
    public string? LastError { get; set; }
    public DatasetSummaryDto Dataset { get; set; } = new();
    public int CrossValidationFolds { get; set; }
    public string RelevanceRule { get; set; } = string.Empty;
    public List<RatingErrorMetricsDto> RatingPredictionComparison { get; set; } = new();
    public List<AlgorithmRankingMetricsDto> RankingComparison { get; set; } = new();
    public SimilarItemsQualityDto SimilarItemsQuality { get; set; } = new();
    public List<string> Limitations { get; set; } = new();
}
