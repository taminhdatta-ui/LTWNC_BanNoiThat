namespace Website_BánNộiThất.Models.Entities;

public static class DeliveryStatuses
{
    public const string Assigned = "Assigned";
    public const string PickedUp = "PickedUp";
    public const string Delivering = "Delivering";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string Rescheduled = "Rescheduled";

    public static string ToLabel(string status) => status switch
    {
        Assigned => "Chờ lấy hàng",
        PickedUp => "Đã nhận hàng",
        Delivering => "Đang giao",
        Delivered => "Đã giao thành công",
        Failed => "Giao thất bại",
        Rescheduled => "Hẹn giao lại",
        _ => status
    };
}

public class DeliveryOrderItemEntity
{
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public bool RequiresAssembly { get; set; }
}

public class DeliveryOrderEntity
{
    public string OrderCode { get; set; } = string.Empty;
    public string ShipperId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public int RouteOrder { get; set; }
    public string ScheduledWindow { get; set; } = string.Empty;
    public string Status { get; set; } = DeliveryStatuses.Assigned;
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
    public DateTime AssignedDate { get; set; } = DateTime.Today;
    public DateTime? DeliveredAt { get; set; }
    public DateTime? RescheduledDate { get; set; }
    public List<DeliveryOrderItemEntity> Items { get; set; } = new();
    public List<DeliveryTimelineEntry> Timeline { get; set; } = new();
}

public class DeliveryTimelineEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Status { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}

public class CodRemittanceEntity
{
    public string RemittanceId { get; set; } = string.Empty;
    public string ShipperId { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.Now;
    public decimal TotalAmount { get; set; }
    public string Method { get; set; } = "Tiền mặt tại kho";
    public string Status { get; set; } = "Chờ kế toán xác nhận";
    public string? Note { get; set; }
    public List<string> OrderCodes { get; set; } = new();
}

public class DeliveryIncidentEntity
{
    public string IncidentId { get; set; } = string.Empty;
    public string OrderCode { get; set; } = string.Empty;
    public string ShipperId { get; set; } = string.Empty;
    public string IncidentType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string NextAction { get; set; } = DeliveryStatuses.Rescheduled;
    public DateTime? RescheduledDate { get; set; }
    public DateTime ReportedAt { get; set; } = DateTime.Now;
    public string ResolutionStatus { get; set; } = "Đang xử lý";
}
