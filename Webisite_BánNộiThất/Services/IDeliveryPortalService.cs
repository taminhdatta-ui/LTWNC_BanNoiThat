using Website_BánNộiThất.Models.ViewModels;

namespace Website_BánNộiThất.Services;

public interface IDeliveryPortalService
{
    DeliveryDashboardDto GetDashboard(string shipperId, string shipperName);
    List<DeliveryOrderDto> GetOrders(string shipperId, string? status, string? search, bool codOnly);
    DeliveryOrderDto? GetOrderByCode(string shipperId, string orderCode);
    DeliveryOperationResult<DeliveryOrderDto> UpdateStatus(string shipperId, string orderCode, UpdateDeliveryStatusRequest request);
    DeliveryOperationResult<DeliveryOrderDto> ConfirmDelivery(string shipperId, string orderCode, ConfirmDeliveryRequest request);
    DeliveryOperationResult<DeliveryOrderDto> SaveProofImage(string shipperId, string orderCode, string publicUrl);
    List<DeliveryOrderDto> GetRouteOrders(string shipperId);
    DeliveryOperationResult<List<DeliveryOrderDto>> ReorderRoute(string shipperId, List<string> orderedCodes);
    CodSummaryDto GetCodSummary(string shipperId);
    DeliveryOperationResult<CodRemittanceDto> SubmitCodRemittance(string shipperId, SubmitCodRemittanceRequest request);
    DeliveryIncomeSummaryDto GetIncomeSummary(string shipperId, string month);
    List<DeliveryIncidentDto> GetIncidents(string shipperId);
    DeliveryOperationResult<DeliveryIncidentDto> ReportIncident(string shipperId, CreateIncidentRequest request);
    Task SyncExportedOrderAsync(int maDonHang);
}
