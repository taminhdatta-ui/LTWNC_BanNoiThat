using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

/// <summary>
/// RESTful API gợi ý sản phẩm thông minh (Machine Learning - ML.NET).
/// </summary>
[ApiController]
[Route("api/recommendations")]
[Produces("application/json")]
public class RecommendationsApiController : ControllerBase
{
    private readonly IRecommendationService _recommendations;

    public RecommendationsApiController(IRecommendationService recommendations)
    {
        _recommendations = recommendations;
    }

    /// <summary>
    /// Gợi ý sản phẩm cá nhân hóa dành cho khách hàng hiện tại dựa trên lịch sử mua hàng, đánh giá và giỏ hàng.
    /// Yêu cầu xác thực vai trò Khách hàng (JWT Bearer hoặc Cookie). Không trả về thông tin cá nhân (PII).
    /// </summary>
    [HttpGet("for-you")]
    [Authorize(Roles = "KhachHang")]
    [ProducesResponseType(typeof(ApiResponse<RecommendationResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetForYou(
        [FromQuery] int limit = 4,
        [FromQuery] bool includePopularFallback = true,
        [FromQuery] bool includeBreakdown = false,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 20)
            return BadRequest(ApiResponse<object>.Fail("Tham số limit phải nằm trong khoảng từ 1 đến 20."));

        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue)
            return Unauthorized(ApiResponse<object>.Fail("Phiên đăng nhập không hợp lệ."));

        var result = await _recommendations.GetForUserAsync(
            userId.Value,
            limit,
            includePopularFallback,
            includeBreakdown,
            cancellationToken);

        var message = result.Items.Count > 0
            ? (result.IsPersonalized
                ? "Lấy danh sách gợi ý cá nhân hóa thành công."
                : "Chưa có lịch sử cá nhân; trả về danh sách sản phẩm phổ biến.")
            : (result.Notice ?? "Không tìm thấy sản phẩm gợi ý phù hợp.");

        return Ok(ApiResponse<RecommendationResultDto>.Ok(result, message));
    }

    /// <summary>
    /// Gợi ý sản phẩm tương tự theo nội dung (danh mục, tên, mô tả, chất liệu, màu sắc, giá bán, kích thước).
    /// </summary>
    [HttpGet("similar/{productId:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RecommendationResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSimilar(
        int productId,
        [FromQuery] int limit = 4,
        [FromQuery] double? minSimilarity = null,
        [FromQuery] bool includeBreakdown = false,
        CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
            return BadRequest(ApiResponse<object>.Fail("Mã sản phẩm phải là số nguyên dương."));

        if (limit is < 1 or > 20)
            return BadRequest(ApiResponse<object>.Fail("Tham số limit phải nằm trong khoảng từ 1 đến 20."));

        if (minSimilarity.HasValue && (!double.IsFinite(minSimilarity.Value) || minSimilarity.Value < 0.0 || minSimilarity.Value > 1.0))
            return BadRequest(ApiResponse<object>.Fail("Tham số minSimilarity phải nằm trong khoảng từ 0.0 đến 1.0."));

        var result = await _recommendations.GetSimilarProductsAsync(
            productId,
            limit,
            minSimilarity,
            includeBreakdown,
            cancellationToken);

        if (result == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm đang kinh doanh với mã {productId}."));

        var message = result.Items.Count > 0
            ? "Lấy danh sách sản phẩm tương tự thành công."
            : (result.Notice ?? "Không tìm thấy sản phẩm tương tự phù hợp.");

        return Ok(ApiResponse<RecommendationResultDto>.Ok(result, message));
    }

    /// <summary>
    /// Lấy danh sách sản phẩm phổ biến dựa trên lượt mua thực tế, số lượt đánh giá và điểm trung bình Bayesian.
    /// </summary>
    [HttpGet("popular")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RecommendationResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPopular(
        [FromQuery] int limit = 8,
        [FromQuery] bool includeBreakdown = false,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 20)
            return BadRequest(ApiResponse<object>.Fail("Tham số limit phải nằm trong khoảng từ 1 đến 20."));

        var result = await _recommendations.GetPopularProductsAsync(limit, includeBreakdown, cancellationToken);
        var message = result.Items.Count > 0
            ? "Lấy danh sách sản phẩm phổ biến thành công."
            : (result.Notice ?? "Hiện chưa có sản phẩm phổ biến khả dụng.");

        return Ok(ApiResponse<RecommendationResultDto>.Ok(result, message));
    }

    /// <summary>
    /// Xem trạng thái huấn luyện và báo cáo chỉ số đánh giá mô hình ML (MAE, RMSE, Precision@K, Recall@K, MAP, NDCG).
    /// Chỉ dành cho Quản trị viên.
    /// </summary>
    [HttpGet("model-info")]
    [Authorize(Roles = "QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<ModelEvaluationReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetModelInfo(CancellationToken cancellationToken = default)
    {
        var report = await _recommendations.GetEvaluationReportAsync(cancellationToken);
        return Ok(ApiResponse<ModelEvaluationReportDto>.Ok(report, "Lấy báo cáo đánh giá mô hình Machine Learning thành công."));
    }

    /// <summary>
    /// Huấn luyện lại mô hình Machine Learning từ dữ liệu mới nhất và tính lại các chỉ số đánh giá.
    /// Chỉ dành cho Quản trị viên.
    /// </summary>
    [HttpPost("retrain")]
    [Authorize(Roles = "QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<ModelEvaluationReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Retrain(CancellationToken cancellationToken = default)
    {
        var report = await _recommendations.TrainAndEvaluateAsync(cancellationToken);
        var msg = report.IsTrained
            ? "Huấn luyện và đánh giá lại mô hình Machine Learning thành công."
            : "Huấn luyện mô hình không thành công. Xem trường lastError để biết chi tiết.";
        return Ok(ApiResponse<ModelEvaluationReportDto>.Ok(report, msg));
    }
}
