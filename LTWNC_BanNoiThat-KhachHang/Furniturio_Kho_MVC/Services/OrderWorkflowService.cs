namespace Furniturio_Kho_MVC.Services;

public static class OrderWorkflowService
{
    public static string GetOrderStatusLabel(byte status) => status switch
    {
        0 => "Chờ xác nhận",
        1 => "Đã xác nhận",
        2 => "Đang chuẩn bị",
        3 => "Sẵn sàng giao",
        4 => "Đang giao",
        5 => "Hoàn thành",
        6 => "Đã hủy",
        7 => "Hoàn trả",
        _ => "Không rõ"
    };

    public static string GetOrderStatusBadgeClass(byte status) => status switch
    {
        0 => "badge-warning",
        1 => "badge-info",
        2 => "badge-info",
        3 => "badge-purple",
        4 => "badge-purple",
        5 => "badge-success",
        6 => "badge-danger",
        7 => "badge-muted",
        _ => "badge-muted"
    };

    public static string GetPaymentStatusLabel(byte status) => status switch
    {
        0 => "Chưa thanh toán",
        1 => "Đã thanh toán",
        2 => "Thất bại",
        3 => "Đã hoàn tiền",
        _ => "Không rõ"
    };

    public static string GetReceiptStatusLabel(byte status) => status switch
    {
        0 => "Nháp",
        1 => "Hoàn tất",
        2 => "Đã hủy",
        _ => "Không rõ"
    };

    public static string GetReceiptStatusBadgeClass(byte status) => status switch
    {
        0 => "badge-warning",
        1 => "badge-success",
        2 => "badge-danger",
        _ => "badge-muted"
    };

    public static string GetIssueStatusLabel(byte status) => status switch
    {
        0 => "Đang chuẩn bị",
        1 => "Đã xuất kho",
        2 => "Đã hủy",
        _ => "Không rõ"
    };

    public static string GetIssueStatusBadgeClass(byte status) => status switch
    {
        0 => "badge-warning",
        1 => "badge-success",
        2 => "badge-danger",
        _ => "badge-muted"
    };
}
