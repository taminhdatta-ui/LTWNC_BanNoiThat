using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.ViewModels;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Service Machine Learning cung cấp gợi ý sản phẩm (Hybrid: Content-Based + Collaborative Filtering + Popularity Bayesian)
/// và đánh giá chất lượng mô hình trên dữ liệu thực tế.
/// </summary>
public interface IRecommendationService
{
    /// <summary>
    /// Gợi ý sản phẩm cá nhân hóa cho người dùng dựa trên lịch sử mua hàng, đánh giá, giỏ hàng và danh mục quan tâm.
    /// Tự động hạ cấp về sản phẩm phổ biến nếu người dùng mới chưa có lịch sử (khi includePopularFallback = true).
    /// </summary>
    Task<RecommendationResultDto> GetForUserAsync(
        int userId,
        int limit = 4,
        bool includePopularFallback = true,
        bool includeBreakdown = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gợi ý sản phẩm tương tự theo nội dung (danh mục, tên, mô tả, chất liệu, màu sắc, giá, kích thước).
    /// Trả về null nếu sản phẩm gốc không tồn tại hoặc đã ngừng kinh doanh.
    /// </summary>
    Task<RecommendationResultDto?> GetSimilarProductsAsync(
        int productId,
        int limit = 4,
        double? minSimilarity = null,
        bool includeBreakdown = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách sản phẩm phổ biến dựa trên lượt mua thực tế, số đánh giá và điểm sao trung bình Bayesian.
    /// </summary>
    Task<RecommendationResultDto> GetPopularProductsAsync(
        int limit = 8,
        bool includeBreakdown = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Đảm bảo mô hình đã được huấn luyện (tự động kiểm tra hết hạn bộ nhớ đệm hoặc thay đổi dữ liệu).
    /// Không ném ngoại lệ ra tầng UI nếu huấn luyện gặp sự cố tạm thời.
    /// </summary>
    Task<bool> EnsureTrainedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Huấn luyện lại mô hình từ dữ liệu hiện tại trong CSDL và chạy bộ đánh giá offline.
    /// </summary>
    Task<ModelEvaluationReportDto> TrainAndEvaluateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy báo cáo trạng thái và chỉ số đánh giá mô hình gần nhất.
    /// </summary>
    Task<ModelEvaluationReportDto> GetEvaluationReportAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Đánh dấu dữ liệu đã thay đổi (đơn hàng, đánh giá, sản phẩm mới) để huấn luyện lại ở lần truy vấn tiếp theo.
    /// </summary>
    void InvalidateCache();

    /// <summary>
    /// Chuyển đổi DTO gợi ý sang ProductCardVm để tái sử dụng component hiển thị sản phẩm hiện có.
    /// </summary>
    ProductCardVm MapToProductCard(RecommendedProductDto dto);
}
