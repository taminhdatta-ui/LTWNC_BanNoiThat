using Microsoft.AspNetCore.Mvc.Rendering;

namespace Website_BánNộiThất.Areas.Admin.Helpers;

public static class OrderStatusHelper
{
    private static readonly (byte Value, string Text, string BadgeClass)[] OrderStatuses =
    [
        (0, "Chờ xác nhận", "bg-warning text-dark"),
        (1, "Đã xác nhận", "bg-primary"),
        (2, "Đang chuẩn bị hàng", "bg-info text-dark"),
        (3, "Sẵn sàng giao", "bg-info text-dark"),
        (4, "Đang giao", "bg-primary"),
        (5, "Hoàn thành", "bg-success"),
        (6, "Đã hủy", "bg-danger"),
        (7, "Hoàn trả", "bg-secondary")
    ];

    private static readonly (byte Value, string Text, string BadgeClass)[] PaymentStatuses =
    [
        (0, "Chưa thanh toán", "bg-warning text-dark"),
        (1, "Đã thanh toán", "bg-success"),
        (2, "Thanh toán thất bại", "bg-danger"),
        (3, "Đã hoàn tiền", "bg-secondary")
    ];

    public static bool IsValidOrderStatus(byte status)
        => OrderStatuses.Any(x => x.Value == status);

    public static bool IsValidPaymentStatus(byte status)
        => PaymentStatuses.Any(x => x.Value == status);

    public static string GetOrderStatusText(byte status)
        => OrderStatuses.FirstOrDefault(x => x.Value == status).Text ?? $"Không xác định ({status})";

    public static string GetOrderStatusBadgeClass(byte status)
        => OrderStatuses.FirstOrDefault(x => x.Value == status).BadgeClass ?? "bg-secondary";

    public static string GetPaymentStatusText(byte status)
        => PaymentStatuses.FirstOrDefault(x => x.Value == status).Text ?? $"Không xác định ({status})";

    public static string GetPaymentStatusBadgeClass(byte status)
        => PaymentStatuses.FirstOrDefault(x => x.Value == status).BadgeClass ?? "bg-secondary";

    public static List<SelectListItem> GetOrderStatusSelectList(byte? selected = null)
        => OrderStatuses.Select(x => new SelectListItem
        {
            Value = x.Value.ToString(),
            Text = x.Text,
            Selected = selected.HasValue && selected.Value == x.Value
        }).ToList();

    public static List<SelectListItem> GetPaymentStatusSelectList(byte? selected = null)
        => PaymentStatuses.Select(x => new SelectListItem
        {
            Value = x.Value.ToString(),
            Text = x.Text,
            Selected = selected.HasValue && selected.Value == x.Value
        }).ToList();
}
