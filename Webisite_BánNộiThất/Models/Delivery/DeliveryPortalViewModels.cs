using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Models.ViewModels;

public class DeliveryDashboardDto
{
    public string ShipperName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public int TotalAssigned { get; set; }
    public int PendingCount { get; set; }
    public int DeliveringCount { get; set; }
    public int DeliveredCount { get; set; }
    public int IssueCount { get; set; }
    public decimal CodCollectedToday { get; set; }
    public decimal CodPendingRemit { get; set; }
    public decimal EstimatedDailyIncome { get; set; }
    public List<DeliveryOrderDto> PriorityOrders { get; set; } = new();
}

public class DeliveryOrderDto
{
    public string OrderCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public int RouteOrder { get; set; }
    public string ScheduledWindow { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public decimal CodAmount { get; set; }
    public bool IsCodRemitted { get; set; }
    public string? CodRemittanceId { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal InstallationFee { get; set; }
    public bool RequiresInstallation { get; set; }
    public bool AssemblyCompleted { get; set; }
    public string? ReceiverName { get; set; }
    public string? SignatureDataUrl { get; set; }
    public string? ProofImageUrl { get; set; }
    public string? DeliveryNote { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? RescheduledDate { get; set; }
    public List<DeliveryOrderItemDto> Items { get; set; } = new();
    public List<DeliveryTimelineDto> Timeline { get; set; } = new();
}

public class DeliveryOrderItemDto
{
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public bool RequiresAssembly { get; set; }
}

public class DeliveryTimelineDto
{
    public DateTime Timestamp { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}

public class UpdateDeliveryStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Note { get; set; }

    public DateTime? RescheduledDate { get; set; }
}

public class ConfirmDeliveryRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [StringLength(120)]
    public string ReceiverName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng ký nhận điện tử.")]
    public string SignatureDataUrl { get; set; } = string.Empty;

    [StringLength(500)]
    public string? DeliveryNote { get; set; }

    public bool AssemblyCompleted { get; set; }
}

public class ReorderRouteRequest
{
    [Required]
    public List<string> OrderedCodes { get; set; } = new();
}

public class CodSummaryDto
{
    public decimal CodCollectedToday { get; set; }
    public decimal CodPendingRemit { get; set; }
    public decimal CodRemittedTotal { get; set; }
    public int UnremittedOrderCount { get; set; }
    public List<DeliveryOrderDto> CodOrders { get; set; } = new();
    public List<CodRemittanceDto> Remittances { get; set; } = new();
}

public class CodRemittanceDto
{
    public string RemittanceId { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public List<string> OrderCodes { get; set; } = new();
}

public class SubmitCodRemittanceRequest
{
    public List<string>? OrderCodes { get; set; }

    [Required]
    [StringLength(80)]
    public string Method { get; set; } = "Tiền mặt tại kho";

    [StringLength(300)]
    public string? Note { get; set; }
}

public class DeliveryIncomeSummaryDto
{
    public string Month { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public decimal TotalShippingFee { get; set; }
    public decimal TotalInstallationFee { get; set; }
    public decimal Bonus { get; set; }
    public decimal TotalIncome { get; set; }
    public int CompletedOrdersCount { get; set; }
    public List<DeliveryIncomeRowDto> Rows { get; set; } = new();
}

public class DeliveryIncomeRowDto
{
    public string OrderCode { get; set; } = string.Empty;
    public DateTime DeliveredAt { get; set; }
    public string District { get; set; } = string.Empty;
    public decimal ShippingFee { get; set; }
    public decimal InstallationFee { get; set; }
    public decimal RowTotal { get; set; }
}

public class CreateIncidentRequest
{
    [Required]
    public string OrderCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại sự cố.")]
    [StringLength(100)]
    public string IncidentType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng mô tả chi tiết sự cố.")]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string NextAction { get; set; } = "Rescheduled";

    public DateTime? RescheduledDate { get; set; }
}

public class DeliveryIncidentDto
{
    public string IncidentId { get; set; } = string.Empty;
    public string OrderCode { get; set; } = string.Empty;
    public string IncidentType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string NextAction { get; set; } = string.Empty;
    public string NextActionLabel { get; set; } = string.Empty;
    public DateTime? RescheduledDate { get; set; }
    public DateTime ReportedAt { get; set; }
    public string ResolutionStatus { get; set; } = string.Empty;
}

public class ApiResult<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }

    public static ApiResult<T> Ok(T data, string message = "Thành công") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResult<T> Fail(string message) =>
        new() { Success = false, Message = message, Data = default };
}

public class DeliveryOperationResult<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; } = 200;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }

    public static DeliveryOperationResult<T> Ok(T data, string message = "Thành công", int statusCode = 200) =>
        new() { Success = true, StatusCode = statusCode, Message = message, Data = data };

    public static DeliveryOperationResult<T> Error(string message, int statusCode = 400) =>
        new() { Success = false, StatusCode = statusCode, Message = message };
}
