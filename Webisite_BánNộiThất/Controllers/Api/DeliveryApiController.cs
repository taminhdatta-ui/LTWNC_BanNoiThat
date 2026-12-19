using System.Security.Claims;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Authorize(Roles = "NhanVienGiaoHang,QuanTri")]
[Route("api/delivery")]
public class DeliveryApiController : ControllerBase
{
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private const long MaxProofFileBytes = 5 * 1024 * 1024;

    private readonly IDeliveryPortalService _service;
    private readonly IWebHostEnvironment _env;

    public DeliveryApiController(IDeliveryPortalService service, IWebHostEnvironment env)
    {
        _service = service;
        _env = env;
    }

    private string CurrentShipperId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "demo-shipper";

    private string CurrentShipperName =>
        User.Identity?.Name ?? "Nhân viên giao hàng";

    [HttpGet("dashboard")]
    public ActionResult<ApiResult<DeliveryDashboardDto>> GetDashboard() =>
        Ok(ApiResult<DeliveryDashboardDto>.Ok(_service.GetDashboard(CurrentShipperId, CurrentShipperName)));

    [HttpGet("orders")]
    public ActionResult<ApiResult<List<DeliveryOrderDto>>> GetOrders(
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] bool codOnly = false) =>
        Ok(ApiResult<List<DeliveryOrderDto>>.Ok(_service.GetOrders(CurrentShipperId, status, search, codOnly)));

    [HttpGet("orders/{orderCode}")]
    public ActionResult<ApiResult<DeliveryOrderDto>> GetOrderDetail(string orderCode)
    {
        var data = _service.GetOrderByCode(CurrentShipperId, orderCode);
        return data is null
            ? NotFound(ApiResult<DeliveryOrderDto>.Fail($"Không tìm thấy đơn hàng {orderCode}."))
            : Ok(ApiResult<DeliveryOrderDto>.Ok(data));
    }

    [HttpPatch("orders/{orderCode}/status")]
    public ActionResult<ApiResult<DeliveryOrderDto>> UpdateStatus(
        string orderCode,
        [FromBody] UpdateDeliveryStatusRequest request)
    {
        var result = _service.UpdateStatus(CurrentShipperId, orderCode, request);
        return result.Success
            ? Ok(ApiResult<DeliveryOrderDto>.Ok(result.Data!, result.Message))
            : StatusCode(result.StatusCode, ApiResult<DeliveryOrderDto>.Fail(result.Message));
    }

    [HttpPost("orders/{orderCode}/confirm")]
    public ActionResult<ApiResult<DeliveryOrderDto>> ConfirmDelivery(
        string orderCode,
        [FromBody] ConfirmDeliveryRequest request)
    {
        var result = _service.ConfirmDelivery(CurrentShipperId, orderCode, request);
        return result.Success
            ? Ok(ApiResult<DeliveryOrderDto>.Ok(result.Data!, result.Message))
            : StatusCode(result.StatusCode, ApiResult<DeliveryOrderDto>.Fail(result.Message));
    }

    [HttpPost("orders/{orderCode}/proof")]
    [RequestSizeLimit(MaxProofFileBytes)]
    public async Task<ActionResult<ApiResult<DeliveryOrderDto>>> UploadProof(string orderCode, IFormFile? file)
    {
        if (_service.GetOrderByCode(CurrentShipperId, orderCode) is null)
            return NotFound(ApiResult<DeliveryOrderDto>.Fail("Không tìm thấy đơn hàng."));

        if (file is null || file.Length == 0)
            return BadRequest(ApiResult<DeliveryOrderDto>.Fail("Vui lòng chọn ảnh minh chứng."));

        if (file.Length > MaxProofFileBytes)
            return BadRequest(ApiResult<DeliveryOrderDto>.Fail("Dung lượng ảnh tối đa 5MB."));

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
            return BadRequest(ApiResult<DeliveryOrderDto>.Fail("Chỉ hỗ trợ ảnh .jpg, .jpeg, .png, .webp."));

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var folder = Path.Combine(webRoot, "uploads", "delivery");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var stream = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(stream);
        }

        var result = _service.SaveProofImage(CurrentShipperId, orderCode, $"/uploads/delivery/{fileName}");
        return result.Success
            ? Ok(ApiResult<DeliveryOrderDto>.Ok(result.Data!, result.Message))
            : StatusCode(result.StatusCode, ApiResult<DeliveryOrderDto>.Fail(result.Message));
    }

    [HttpGet("route")]
    public ActionResult<ApiResult<List<DeliveryOrderDto>>> GetRoute() =>
        Ok(ApiResult<List<DeliveryOrderDto>>.Ok(_service.GetRouteOrders(CurrentShipperId)));

    [HttpPut("route/reorder")]
    public ActionResult<ApiResult<List<DeliveryOrderDto>>> ReorderRoute([FromBody] ReorderRouteRequest request)
    {
        var result = _service.ReorderRoute(CurrentShipperId, request.OrderedCodes);
        return result.Success
            ? Ok(ApiResult<List<DeliveryOrderDto>>.Ok(result.Data!, result.Message))
            : StatusCode(result.StatusCode, ApiResult<List<DeliveryOrderDto>>.Fail(result.Message));
    }

    [HttpGet("cod")]
    public ActionResult<ApiResult<CodSummaryDto>> GetCodSummary() =>
        Ok(ApiResult<CodSummaryDto>.Ok(_service.GetCodSummary(CurrentShipperId)));

    [HttpPost("cod/remit")]
    public ActionResult<ApiResult<CodRemittanceDto>> SubmitCodRemittance([FromBody] SubmitCodRemittanceRequest request)
    {
        var result = _service.SubmitCodRemittance(CurrentShipperId, request);
        return result.Success
            ? StatusCode(result.StatusCode, ApiResult<CodRemittanceDto>.Ok(result.Data!, result.Message))
            : StatusCode(result.StatusCode, ApiResult<CodRemittanceDto>.Fail(result.Message));
    }

    [HttpGet("income")]
    public ActionResult<ApiResult<DeliveryIncomeSummaryDto>> GetIncome([FromQuery] string? month = null)
    {
        var selectedMonth = string.IsNullOrWhiteSpace(month) ? DateTime.Today.ToString("yyyy-MM") : month;
        return Ok(ApiResult<DeliveryIncomeSummaryDto>.Ok(_service.GetIncomeSummary(CurrentShipperId, selectedMonth)));
    }

    [HttpGet("incidents")]
    public ActionResult<ApiResult<List<DeliveryIncidentDto>>> GetIncidents() =>
        Ok(ApiResult<List<DeliveryIncidentDto>>.Ok(_service.GetIncidents(CurrentShipperId)));

    [HttpPost("incidents")]
    public ActionResult<ApiResult<DeliveryIncidentDto>> ReportIncident([FromBody] CreateIncidentRequest request)
    {
        var result = _service.ReportIncident(CurrentShipperId, request);
        return result.Success
            ? StatusCode(result.StatusCode, ApiResult<DeliveryIncidentDto>.Ok(result.Data!, result.Message))
            : StatusCode(result.StatusCode, ApiResult<DeliveryIncidentDto>.Fail(result.Message));
    }
}
