using System.Data;
using System.Globalization;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Services;

public class SqlDeliveryPortalService : IDeliveryPortalService
{
    private const decimal MonthlyBaseSalary = 7_500_000m;
    private const int MaxSignatureLength = 400_000;

    private readonly DeliveryDbContext _db;
    private readonly FurniturioDbContext _mainDb;

    private static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new()
    {
        [DeliveryStatuses.Assigned] = new() { DeliveryStatuses.PickedUp, DeliveryStatuses.Delivering, DeliveryStatuses.Failed, DeliveryStatuses.Rescheduled },
        [DeliveryStatuses.PickedUp] = new() { DeliveryStatuses.Delivering, DeliveryStatuses.Failed, DeliveryStatuses.Rescheduled },
        [DeliveryStatuses.Delivering] = new() { DeliveryStatuses.Delivered, DeliveryStatuses.Failed, DeliveryStatuses.Rescheduled },
        [DeliveryStatuses.Rescheduled] = new() { DeliveryStatuses.PickedUp, DeliveryStatuses.Delivering, DeliveryStatuses.Failed },
        [DeliveryStatuses.Failed] = new() { DeliveryStatuses.Rescheduled, DeliveryStatuses.Delivering },
        [DeliveryStatuses.Delivered] = new()
    };

    public SqlDeliveryPortalService(DeliveryDbContext db, FurniturioDbContext mainDb)
    {
        _db = db;
        _mainDb = mainDb;
    }

    private Dictionary<string, string> LoadRemittanceMap(string shipperId)
    {
        return _db.ChiTietNopCods
            .AsNoTracking()
            .Where(c => c.PhieuNop != null && c.PhieuNop.ShipperId == shipperId)
            .ToDictionary(c => c.OrderCode, c => c.RemittanceId, StringComparer.OrdinalIgnoreCase);
    }

    public DeliveryDashboardDto GetDashboard(string shipperId, string shipperName)
    {
        SyncPendingOrdersFromMainDb(shipperId);
        var orders = _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .Where(o => o.ShipperId == shipperId)
            .ToList();

        var remitMap = LoadRemittanceMap(shipperId);
        var today = DateTime.Today;

        var deliveredToday = orders
            .Where(o => o.Status == DeliveryStatuses.Delivered && o.KyNhan?.DeliveredAt.Date == today)
            .ToList();

        return new DeliveryDashboardDto
        {
            ShipperName = shipperName,
            WorkDate = today,
            TotalAssigned = orders.Count,
            PendingCount = orders.Count(o => o.Status is DeliveryStatuses.Assigned or DeliveryStatuses.PickedUp),
            DeliveringCount = orders.Count(o => o.Status == DeliveryStatuses.Delivering),
            DeliveredCount = orders.Count(o => o.Status == DeliveryStatuses.Delivered),
            IssueCount = orders.Count(o => o.Status is DeliveryStatuses.Failed or DeliveryStatuses.Rescheduled),
            CodCollectedToday = deliveredToday.Sum(o => o.CodAmount),
            CodPendingRemit = orders
                .Where(o => o.Status == DeliveryStatuses.Delivered && o.CodAmount > 0 && !remitMap.ContainsKey(o.OrderCode))
                .Sum(o => o.CodAmount),
            EstimatedDailyIncome = deliveredToday.Sum(o => o.ShippingFee + o.InstallationFee),
            PriorityOrders = orders
                .Where(o => o.Status != DeliveryStatuses.Delivered)
                .OrderBy(o => o.RouteOrder)
                .Take(5)
                .Select(o => MapOrder(o, remitMap))
                .ToList()
        };
    }

    public List<DeliveryOrderDto> GetOrders(string shipperId, string? status, string? search, bool codOnly)
    {
        SyncPendingOrdersFromMainDb(shipperId);
        var query = _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .Where(o => o.ShipperId == shipperId);

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var statusFilter = status.Trim();
            query = query.Where(o => o.Status == statusFilter);
        }

        if (codOnly)
        {
            query = query.Where(o => o.CodAmount > 0);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(o =>
                o.OrderCode.Contains(keyword) ||
                o.CustomerName.Contains(keyword) ||
                o.CustomerPhone.Contains(keyword) ||
                o.DeliveryAddress.Contains(keyword));
        }

        var list = query.OrderBy(o => o.RouteOrder).ToList();
        var remitMap = LoadRemittanceMap(shipperId);
        return list.Select(o => MapOrder(o, remitMap)).ToList();
    }

    public DeliveryOrderDto? GetOrderByCode(string shipperId, string orderCode)
    {
        SyncPendingOrdersFromMainDb(shipperId);
        var code = orderCode.Trim();
        var order = _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .FirstOrDefault(o => o.ShipperId == shipperId && o.OrderCode == code);

        if (order is null) return null;
        var remitMap = LoadRemittanceMap(shipperId);
        return MapOrder(order, remitMap);
    }

    public DeliveryOperationResult<DeliveryOrderDto> UpdateStatus(string shipperId, string orderCode, UpdateDeliveryStatusRequest request)
    {
        var code = orderCode.Trim();
        var order = _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .FirstOrDefault(o => o.ShipperId == shipperId && o.OrderCode == code);

        if (order is null)
            return DeliveryOperationResult<DeliveryOrderDto>.Error("Không tìm thấy đơn hàng.", 404);

        if (!AllowedTransitions.TryGetValue(order.Status, out var nextSet) || !nextSet.Contains(request.Status))
        {
            return DeliveryOperationResult<DeliveryOrderDto>.Error(
                $"Không thể chuyển từ '{DeliveryStatuses.ToLabel(order.Status)}' sang '{DeliveryStatuses.ToLabel(request.Status)}'.", 409);
        }

        if (request.Status == DeliveryStatuses.Delivered && string.IsNullOrWhiteSpace(order.KyNhan?.SignatureDataUrl))
        {
            return DeliveryOperationResult<DeliveryOrderDto>.Error(
                "Vui lòng hoàn tất ký nhận điện tử trước khi đánh dấu đã giao.", 400);
        }

        var prevStatus = order.Status;
        order.Status = request.Status;
        if (request.Status == DeliveryStatuses.Rescheduled)
        {
            order.RescheduledDate = request.RescheduledDate?.Date ?? DateTime.Today.AddDays(1);
        }

        if (prevStatus == DeliveryStatuses.Assigned && request.Status == DeliveryStatuses.Delivering)
        {
            _db.LichSus.Add(new GiaoHangLichSuRecord
            {
                OrderCode = order.OrderCode,
                Timestamp = DateTime.Now,
                Status = DeliveryStatuses.PickedUp,
                Note = "Đã nhận hàng tại kho để giao"
            });
        }

        _db.LichSus.Add(new GiaoHangLichSuRecord
        {
            OrderCode = order.OrderCode,
            Timestamp = DateTime.Now,
            Status = request.Status,
            Note = string.IsNullOrWhiteSpace(request.Note)
                ? DeliveryStatuses.ToLabel(request.Status)
                : request.Note.Trim()
        });

        _db.SaveChanges();
        SyncDeliveryStatusToMainDb(order.OrderCode, shipperId, request.Status, request.Note);
        var remitMap = LoadRemittanceMap(shipperId);
        return DeliveryOperationResult<DeliveryOrderDto>.Ok(MapOrder(order, remitMap), "Cập nhật trạng thái thành công.");
    }

    public DeliveryOperationResult<DeliveryOrderDto> ConfirmDelivery(string shipperId, string orderCode, ConfirmDeliveryRequest request)
    {
        var code = orderCode.Trim();
        var order = _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .FirstOrDefault(o => o.ShipperId == shipperId && o.OrderCode == code);

        if (order is null)
            return DeliveryOperationResult<DeliveryOrderDto>.Error("Không tìm thấy đơn hàng.", 404);

        if (order.Status == DeliveryStatuses.Delivered)
            return DeliveryOperationResult<DeliveryOrderDto>.Error("Đơn hàng này đã được xác nhận giao trước đó.", 409);

        if (order.Status == DeliveryStatuses.Assigned)
            return DeliveryOperationResult<DeliveryOrderDto>.Error("Vui lòng cập nhật 'Đã nhận hàng' / 'Đang giao' trước khi xác nhận.", 409);

        if (string.IsNullOrWhiteSpace(request.SignatureDataUrl) ||
            !request.SignatureDataUrl.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase) ||
            request.SignatureDataUrl.Length > MaxSignatureLength)
        {
            return DeliveryOperationResult<DeliveryOrderDto>.Error("Dữ liệu chữ ký điện tử không hợp lệ.", 400);
        }

        var now = DateTime.Now;
        using var tx = _db.Database.BeginTransaction();

        if (order.KyNhan is null)
        {
            order.KyNhan = new GiaoHangKyNhanRecord
            {
                OrderCode = order.OrderCode,
                ShipperId = shipperId,
                ReceiverName = request.ReceiverName.Trim(),
                SignatureDataUrl = request.SignatureDataUrl,
                ProofImageUrl = order.ProofImageUrl,
                AssemblyCompleted = order.RequiresInstallation && request.AssemblyCompleted,
                DeliveryNote = request.DeliveryNote?.Trim(),
                DeliveredAt = now
            };
            _db.KyNhans.Add(order.KyNhan);
        }
        else
        {
            order.KyNhan.ReceiverName = request.ReceiverName.Trim();
            order.KyNhan.SignatureDataUrl = request.SignatureDataUrl;
            order.KyNhan.ProofImageUrl = order.ProofImageUrl ?? order.KyNhan.ProofImageUrl;
            order.KyNhan.AssemblyCompleted = order.RequiresInstallation && request.AssemblyCompleted;
            order.KyNhan.DeliveryNote = request.DeliveryNote?.Trim();
            order.KyNhan.DeliveredAt = now;
        }

        order.Status = DeliveryStatuses.Delivered;
        _db.LichSus.Add(new GiaoHangLichSuRecord
        {
            OrderCode = order.OrderCode,
            Timestamp = now,
            Status = DeliveryStatuses.Delivered,
            Note = $"Người nhận ký xác nhận: {order.KyNhan.ReceiverName}" +
                   (order.CodAmount > 0 ? $" | Đã thu COD {order.CodAmount:N0}đ" : "")
        });

        _db.SaveChanges();
        tx.Commit();

        SyncDeliveryStatusToMainDb(
            order.OrderCode,
            shipperId,
            DeliveryStatuses.Delivered,
            order.KyNhan.DeliveryNote ?? $"Đã giao hàng cho {order.KyNhan.ReceiverName}",
            order.KyNhan.ProofImageUrl);

        var remitMap = LoadRemittanceMap(shipperId);
        return DeliveryOperationResult<DeliveryOrderDto>.Ok(MapOrder(order, remitMap), "Xác nhận giao hàng & ký nhận thành công.");
    }

    public DeliveryOperationResult<DeliveryOrderDto> SaveProofImage(string shipperId, string orderCode, string publicUrl)
    {
        var code = orderCode.Trim();
        var order = _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .FirstOrDefault(o => o.ShipperId == shipperId && o.OrderCode == code);

        if (order is null)
            return DeliveryOperationResult<DeliveryOrderDto>.Error("Không tìm thấy đơn hàng.", 404);

        order.ProofImageUrl = publicUrl;
        if (order.KyNhan is not null)
        {
            order.KyNhan.ProofImageUrl = publicUrl;
        }

        _db.LichSus.Add(new GiaoHangLichSuRecord
        {
            OrderCode = order.OrderCode,
            Timestamp = DateTime.Now,
            Status = order.Status,
            Note = "Đã tải ảnh minh chứng giao hàng"
        });

        _db.SaveChanges();
        var remitMap = LoadRemittanceMap(shipperId);
        return DeliveryOperationResult<DeliveryOrderDto>.Ok(MapOrder(order, remitMap), "Đã lưu ảnh minh chứng.");
    }

    public List<DeliveryOrderDto> GetRouteOrders(string shipperId)
    {
        SyncPendingOrdersFromMainDb(shipperId);
        var orders = _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .Where(o => o.ShipperId == shipperId && o.Status != DeliveryStatuses.Delivered)
            .OrderBy(o => o.RouteOrder)
            .ToList();

        var remitMap = LoadRemittanceMap(shipperId);
        return orders.Select(o => MapOrder(o, remitMap)).ToList();
    }

    public DeliveryOperationResult<List<DeliveryOrderDto>> ReorderRoute(string shipperId, List<string> orderedCodes)
    {
        if (orderedCodes is null || orderedCodes.Count == 0)
            return DeliveryOperationResult<List<DeliveryOrderDto>>.Error("Danh sách lộ trình trống.", 400);

        var pending = _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .Where(o => o.ShipperId == shipperId && o.Status != DeliveryStatuses.Delivered)
            .ToList();

        var matched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int index = 1;

        foreach (var rawCode in orderedCodes.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var order = pending.FirstOrDefault(o => o.OrderCode.Equals(rawCode, StringComparison.OrdinalIgnoreCase));
            if (order is not null)
            {
                order.RouteOrder = index++;
                matched.Add(order.OrderCode);
            }
        }

        foreach (var remaining in pending.Where(o => !matched.Contains(o.OrderCode)).OrderBy(o => o.RouteOrder))
        {
            remaining.RouteOrder = index++;
        }

        _db.SaveChanges();
        var remitMap = LoadRemittanceMap(shipperId);
        var updated = pending.OrderBy(o => o.RouteOrder).Select(o => MapOrder(o, remitMap)).ToList();
        return DeliveryOperationResult<List<DeliveryOrderDto>>.Ok(updated, "Đã lưu thứ tự lộ trình vào SQL Server.");
    }

    public CodSummaryDto GetCodSummary(string shipperId)
    {
        var today = DateTime.Today;
        var codOrders = _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
            .Include(o => o.LichSus)
            .Include(o => o.KyNhan)
            .Where(o => o.ShipperId == shipperId && o.CodAmount > 0)
            .ToList()
            .OrderByDescending(o => o.KyNhan?.DeliveredAt ?? o.AssignedDate)
            .ToList();

        var remitMap = LoadRemittanceMap(shipperId);
        var remittances = _db.PhieuNopCods
            .AsNoTracking()
            .Include(r => r.ChiTiets)
            .Where(r => r.ShipperId == shipperId)
            .OrderByDescending(r => r.SubmittedAt)
            .ToList();

        return new CodSummaryDto
        {
            CodCollectedToday = codOrders
                .Where(o => o.Status == DeliveryStatuses.Delivered && o.KyNhan?.DeliveredAt.Date == today)
                .Sum(o => o.CodAmount),
            CodPendingRemit = codOrders
                .Where(o => o.Status == DeliveryStatuses.Delivered && !remitMap.ContainsKey(o.OrderCode))
                .Sum(o => o.CodAmount),
            CodRemittedTotal = codOrders
                .Where(o => remitMap.ContainsKey(o.OrderCode))
                .Sum(o => o.CodAmount),
            UnremittedOrderCount = codOrders
                .Count(o => o.Status == DeliveryStatuses.Delivered && !remitMap.ContainsKey(o.OrderCode)),
            CodOrders = codOrders.Select(o => MapOrder(o, remitMap)).ToList(),
            Remittances = remittances.Select(r => new CodRemittanceDto
            {
                RemittanceId = r.RemittanceId,
                SubmittedAt = r.SubmittedAt,
                TotalAmount = r.TotalAmount,
                Method = r.Method,
                Status = r.Status,
                Note = r.Note,
                OrderCodes = r.ChiTiets.Select(c => c.OrderCode).ToList()
            }).ToList()
        };
    }

    public DeliveryOperationResult<CodRemittanceDto> SubmitCodRemittance(string shipperId, SubmitCodRemittanceRequest request)
    {
        var remitMap = LoadRemittanceMap(shipperId);
        var eligibleOrders = _db.DonHangs
            .Where(o => o.ShipperId == shipperId && o.Status == DeliveryStatuses.Delivered && o.CodAmount > 0)
            .ToList()
            .Where(o => !remitMap.ContainsKey(o.OrderCode))
            .ToList();

        var requestedCodes = request.OrderCodes ?? new List<string>();
        if (requestedCodes.Count > 0)
        {
            var filterSet = new HashSet<string>(requestedCodes, StringComparer.OrdinalIgnoreCase);
            eligibleOrders = eligibleOrders.Where(o => filterSet.Contains(o.OrderCode)).ToList();
        }

        if (eligibleOrders.Count == 0)
            return DeliveryOperationResult<CodRemittanceDto>.Error("Không có đơn COD hợp lệ nào chờ nộp.", 400);

        var now = DateTime.Now;
        var remittance = new GiaoHangNopCodRecord
        {
            RemittanceId = $"COD-{now:yyyyMMddHHmmssfff}",
            ShipperId = shipperId,
            SubmittedAt = now,
            TotalAmount = eligibleOrders.Sum(o => o.CodAmount),
            Method = string.IsNullOrWhiteSpace(request.Method) ? "Tiền mặt tại kho" : request.Method.Trim(),
            Status = "Chờ kế toán xác nhận",
            Note = request.Note?.Trim()
        };

        try
        {
            using var tx = _db.Database.BeginTransaction();
            _db.PhieuNopCods.Add(remittance);

            foreach (var order in eligibleOrders)
            {
                _db.ChiTietNopCods.Add(new GiaoHangNopCodChiTietRecord
                {
                    RemittanceId = remittance.RemittanceId,
                    OrderCode = order.OrderCode,
                    CodAmount = order.CodAmount
                });

                _db.LichSus.Add(new GiaoHangLichSuRecord
                {
                    OrderCode = order.OrderCode,
                    Timestamp = now,
                    Status = order.Status,
                    Note = $"Đã tạo phiếu nộp tiền COD {remittance.RemittanceId}"
                });
            }

            _db.SaveChanges();
            tx.Commit();
        }
        catch (DbUpdateException)
        {
            return DeliveryOperationResult<CodRemittanceDto>.Error("Một hoặc nhiều đơn COD đã được nộp trước đó.", 409);
        }

        return DeliveryOperationResult<CodRemittanceDto>.Ok(new CodRemittanceDto
        {
            RemittanceId = remittance.RemittanceId,
            SubmittedAt = remittance.SubmittedAt,
            TotalAmount = remittance.TotalAmount,
            Method = remittance.Method,
            Status = remittance.Status,
            Note = remittance.Note,
            OrderCodes = eligibleOrders.Select(o => o.OrderCode).ToList()
        }, "Đã lưu phiếu nộp tiền COD vào SQL Server.", 201);
    }

    public DeliveryIncomeSummaryDto GetIncomeSummary(string shipperId, string month)
    {
        if (!DateTime.TryParseExact($"{month}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var monthStart))
        {
            monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        }
        var monthEnd = monthStart.AddMonths(1);

        var completed = _db.DonHangs
            .AsNoTracking()
            .Include(o => o.KyNhan)
            .Where(o => o.ShipperId == shipperId
                        && o.Status == DeliveryStatuses.Delivered
                        && o.KyNhan != null
                        && o.KyNhan.DeliveredAt >= monthStart
                        && o.KyNhan.DeliveredAt < monthEnd)
            .ToList()
            .OrderByDescending(o => o.KyNhan!.DeliveredAt)
            .ToList();

        var shippingTotal = completed.Sum(o => o.ShippingFee);
        var installationTotal = completed.Sum(o => o.InstallationFee);
        var bonus = completed.Count >= 20 ? 500_000m : 0m;

        return new DeliveryIncomeSummaryDto
        {
            Month = monthStart.ToString("yyyy-MM"),
            BaseSalary = MonthlyBaseSalary,
            TotalShippingFee = shippingTotal,
            TotalInstallationFee = installationTotal,
            Bonus = bonus,
            TotalIncome = MonthlyBaseSalary + shippingTotal + installationTotal + bonus,
            CompletedOrdersCount = completed.Count,
            Rows = completed.Select(o => new DeliveryIncomeRowDto
            {
                OrderCode = o.OrderCode,
                DeliveredAt = o.KyNhan!.DeliveredAt,
                District = o.District,
                ShippingFee = o.ShippingFee,
                InstallationFee = o.InstallationFee,
                RowTotal = o.ShippingFee + o.InstallationFee
            }).ToList()
        };
    }

    public List<DeliveryIncidentDto> GetIncidents(string shipperId)
    {
        return _db.SuCos
            .AsNoTracking()
            .Where(i => i.ShipperId == shipperId)
            .OrderByDescending(i => i.ReportedAt)
            .ToList()
            .Select(MapIncident)
            .ToList();
    }

    public DeliveryOperationResult<DeliveryIncidentDto> ReportIncident(string shipperId, CreateIncidentRequest request)
    {
        var code = request.OrderCode.Trim();
        var order = _db.DonHangs.FirstOrDefault(o => o.ShipperId == shipperId && o.OrderCode == code);

        if (order is null)
            return DeliveryOperationResult<DeliveryIncidentDto>.Error("Không tìm thấy mã đơn hàng.", 404);

        if (order.Status == DeliveryStatuses.Delivered)
            return DeliveryOperationResult<DeliveryIncidentDto>.Error("Không thể báo sự cố cho đơn đã giao thành công.", 409);

        var nextStatus = request.NextAction == DeliveryStatuses.Failed
            ? DeliveryStatuses.Failed
            : DeliveryStatuses.Rescheduled;

        var now = DateTime.Now;
        var incident = new GiaoHangSuCoRecord
        {
            IncidentId = $"INC-{now:yyyyMMddHHmmssfff}",
            OrderCode = order.OrderCode,
            ShipperId = shipperId,
            IncidentType = request.IncidentType.Trim(),
            Description = request.Description.Trim(),
            NextAction = nextStatus,
            RescheduledDate = nextStatus == DeliveryStatuses.Rescheduled
                ? request.RescheduledDate?.Date ?? DateTime.Today.AddDays(1)
                : null,
            ReportedAt = now,
            ResolutionStatus = "Đang xử lý"
        };

        using var tx = _db.Database.BeginTransaction();
        order.Status = nextStatus;
        order.RescheduledDate = incident.RescheduledDate;

        _db.SuCos.Add(incident);
        _db.LichSus.Add(new GiaoHangLichSuRecord
        {
            OrderCode = order.OrderCode,
            Timestamp = now,
            Status = nextStatus,
            Note = $"Báo cáo sự cố [{incident.IncidentType}]: {incident.Description}"
        });

        _db.SaveChanges();
        tx.Commit();

        SyncDeliveryStatusToMainDb(order.OrderCode, shipperId, nextStatus, $"Sự cố [{incident.IncidentType}]: {incident.Description}");

        return DeliveryOperationResult<DeliveryIncidentDto>.Ok(MapIncident(incident), "Đã lưu báo cáo sự cố vào SQL Server.", 201);
    }

    public async Task SyncExportedOrderAsync(int maDonHang)
    {
        var order = await _mainDb.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham)
            .Include(o => o.GiaoHang)
            .FirstOrDefaultAsync(o => o.MaDonHang == maDonHang);

        if (order == null || order.TrangThaiDon != 3)
            return;

        var defaultShipper = await ResolveTargetShipperAsync(order.GiaoHang?.MaNhanVienGiao, null);
        if (defaultShipper == null)
            return;

        await CreateDeliveryOrderFromMainAsync(order, defaultShipper.Value);
    }

    private void SyncPendingOrdersFromMainDb(string shipperId)
    {
        try
        {
            int? currentUserId = int.TryParse(shipperId, out var parsed) ? parsed : null;
            bool isCurrentShipper = currentUserId.HasValue &&
                _mainDb.NhanVienGiaoHangs.AsNoTracking().Any(n => n.MaNguoiDung == currentUserId.Value);

            var readyOrders = _mainDb.DonHangs
                .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham)
                .Include(o => o.GiaoHang)
                .Where(o => o.TrangThaiDon == 3)
                .OrderBy(o => o.NgayTao)
                .ToList();

            if (readyOrders.Count == 0)
                return;

            var existingCodes = _db.DonHangs
                .AsNoTracking()
                .Select(d => d.OrderCode)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var order in readyOrders)
            {
                if (existingCodes.Contains(order.SoDonHang))
                    continue;

                if (order.GiaoHang?.MaNhanVienGiao is int assignedId && currentUserId.HasValue && assignedId != currentUserId.Value)
                    continue;

                var targetShipperId = order.GiaoHang?.MaNhanVienGiao
                    ?? (isCurrentShipper ? currentUserId : ResolveTargetShipperAsync(null, null).GetAwaiter().GetResult());

                if (!targetShipperId.HasValue)
                    continue;

                CreateDeliveryOrderFromMainAsync(order, targetShipperId.Value).GetAwaiter().GetResult();
                existingCodes.Add(order.SoDonHang);
            }
        }
        catch
        {
            // Giữ ổn định portal nếu chưa có dữ liệu hoặc chưa cấu hình shipper
        }
    }

    private async Task<int?> ResolveTargetShipperAsync(int? assignedShipperId, int? preferredShipperId)
    {
        if (assignedShipperId.HasValue)
            return assignedShipperId.Value;

        if (preferredShipperId.HasValue &&
            await _mainDb.NhanVienGiaoHangs.AsNoTracking().AnyAsync(n => n.MaNguoiDung == preferredShipperId.Value))
        {
            return preferredShipperId.Value;
        }

        var defaultShipper = await _mainDb.NhanVienGiaoHangs
            .AsNoTracking()
            .Include(n => n.NguoiDung)
            .OrderByDescending(n => n.NguoiDung != null && n.NguoiDung.Email == "shipper1@noithat.vn")
            .ThenBy(n => n.MaNguoiDung)
            .Select(n => (int?)n.MaNguoiDung)
            .FirstOrDefaultAsync();

        return defaultShipper;
    }

    private async Task CreateDeliveryOrderFromMainAsync(DonHang order, int shipperUserId)
    {
        if (await _db.DonHangs.AnyAsync(d => d.OrderCode == order.SoDonHang))
            return;

        string shipperIdStr = shipperUserId.ToString();
        decimal codAmount = (order.PhuongThucThanhToan == "COD" && order.TrangThaiThanhToan == 0)
            ? order.TongTien
            : 0m;

        if (order.GiaoHang == null)
        {
            _mainDb.GiaoHangs.Add(new GiaoHang
            {
                MaDonHang = order.MaDonHang,
                MaNhanVienGiao = shipperUserId,
                TrangThai = 1,
                NgayPhanCong = DateTime.Now,
                TienThuHo = codAmount,
                DaThuHo = false,
                GhiChu = "Chuyển giao từ kho sau khi xuất hàng",
                NgayTao = DateTime.Now
            });
            await _mainDb.SaveChangesAsync();
        }

        int nextRoute = (await _db.DonHangs
            .Where(d => d.ShipperId == shipperIdStr && d.Status != DeliveryStatuses.Delivered)
            .MaxAsync(d => (int?)d.RouteOrder) ?? 0) + 1;

        var record = new GiaoHangDonHangRecord
        {
            OrderCode = order.SoDonHang,
            ShipperId = shipperIdStr,
            CustomerName = Truncate(order.TenNguoiNhan, 120),
            CustomerPhone = Truncate(order.SdtNguoiNhan, 30),
            DeliveryAddress = Truncate(order.DiaChiGiaoHang, 300),
            District = ExtractDistrict(order.DiaChiGiaoHang),
            RouteOrder = nextRoute,
            ScheduledWindow = "Trong ngày",
            Status = DeliveryStatuses.Assigned,
            CodAmount = codAmount,
            ShippingFee = order.PhiVanChuyen,
            InstallationFee = 0m,
            RequiresInstallation = false,
            AssignedDate = DateTime.Today,
            ChiTiets = order.ChiTiets.Select(c => new GiaoHangChiTietDonRecord
            {
                Sku = Truncate(c.SanPham?.MaSKU ?? $"SP-{c.MaSanPham}", 40),
                ProductName = Truncate(c.TenSanPham, 200),
                Quantity = c.SoLuong,
                RequiresAssembly = false
            }).ToList(),
            LichSus =
            [
                new GiaoHangLichSuRecord
                {
                    Timestamp = DateTime.Now,
                    Status = DeliveryStatuses.Assigned,
                    Note = "Kho đã xuất kho, sẵn sàng bàn giao cho nhân viên giao hàng."
                }
            ]
        };

        _db.DonHangs.Add(record);
        await _db.SaveChangesAsync();
    }

    private void SyncDeliveryStatusToMainDb(string orderCode, string shipperId, string deliveryStatus, string? note, string? proofImageUrl = null)
    {
        try
        {
            var mainOrder = _mainDb.DonHangs
                .Include(o => o.GiaoHang)
                .Include(o => o.ThanhToans)
                .FirstOrDefault(o => o.SoDonHang == orderCode);

            if (mainOrder == null)
                return;

            int actorId = ResolveActorUserId(shipperId);

            if (deliveryStatus is DeliveryStatuses.PickedUp or DeliveryStatuses.Delivering)
            {
                if (mainOrder.TrangThaiDon == 3)
                    ExecuteStatusProcedure(mainOrder.MaDonHang, 4, actorId, note ?? "Nhân viên giao hàng đã tiếp nhận và đang giao");

                if (mainOrder.GiaoHang != null)
                {
                    mainOrder.GiaoHang.TrangThai = 2;
                    mainOrder.GiaoHang.NgayLayHang ??= DateTime.Now;
                    _mainDb.SaveChanges();
                }
            }
            else if (deliveryStatus == DeliveryStatuses.Delivered)
            {
                if (mainOrder.TrangThaiDon == 3)
                    ExecuteStatusProcedure(mainOrder.MaDonHang, 4, actorId, "Nhân viên giao hàng đã tiếp nhận đơn");

                if (mainOrder.TrangThaiDon == 3 || mainOrder.TrangThaiDon == 4)
                    ExecuteStatusProcedure(mainOrder.MaDonHang, 5, actorId, note ?? "Giao hàng thành công");

                if (mainOrder.GiaoHang != null)
                {
                    mainOrder.GiaoHang.TrangThai = 3;
                    mainOrder.GiaoHang.NgayLayHang ??= DateTime.Now;
                    mainOrder.GiaoHang.NgayGiaoXong = DateTime.Now;
                    mainOrder.GiaoHang.DaThuHo = mainOrder.GiaoHang.TienThuHo > 0;
                    if (!string.IsNullOrWhiteSpace(proofImageUrl))
                        mainOrder.GiaoHang.AnhXacNhan = proofImageUrl;
                }

                if (mainOrder.PhuongThucThanhToan == "COD" || mainOrder.TrangThaiThanhToan == 0)
                {
                    mainOrder.TrangThaiThanhToan = 1;
                    var tt = mainOrder.ThanhToans.FirstOrDefault();
                    if (tt != null && tt.TrangThai != 1)
                    {
                        tt.TrangThai = 1;
                        tt.NgayThanhToan = DateTime.Now;
                    }
                }

                _mainDb.SaveChanges();
            }
            else if (deliveryStatus is DeliveryStatuses.Failed or DeliveryStatuses.Rescheduled)
            {
                if (mainOrder.GiaoHang != null)
                {
                    mainOrder.GiaoHang.TrangThai = 4;
                    mainOrder.GiaoHang.LyDoThatBai = Truncate(note ?? "Giao không thành công / hẹn giao lại", 500);
                    _mainDb.SaveChanges();
                }
            }
        }
        catch
        {
            // Không làm gián đoạn luồng giao hàng nếu đơn là dữ liệu mẫu độc lập của DeliveryDbContext
        }
    }

    private int ResolveActorUserId(string shipperId)
    {
        if (int.TryParse(shipperId, out var id) && _mainDb.NguoiDungs.AsNoTracking().Any(u => u.MaNguoiDung == id))
            return id;

        return _mainDb.NguoiDungs.AsNoTracking().Select(u => u.MaNguoiDung).FirstOrDefault();
    }

    private void ExecuteStatusProcedure(int maDonHang, byte trangThaiMoi, int nguoiThayDoi, string? ghiChu)
    {
        var conn = (SqlConnection)_mainDb.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "dbo.sp_CapNhatTrangThaiDon";
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.AddWithValue("@MaDonHang", maDonHang);
        cmd.Parameters.AddWithValue("@TrangThaiMoi", trangThaiMoi);
        cmd.Parameters.AddWithValue("@NguoiThayDoi", nguoiThayDoi);
        cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(ghiChu) ? DBNull.Value : ghiChu.Trim());
        cmd.ExecuteNonQuery();
    }

    private static string ExtractDistrict(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return "Đà Nẵng";
        var parts = address.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var district = parts.Length >= 2 ? parts[^2] : parts[^1];
        return Truncate(district, 80);
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static DeliveryOrderDto MapOrder(GiaoHangDonHangRecord o, Dictionary<string, string> remitMap)
    {
        var isRemitted = remitMap.TryGetValue(o.OrderCode, out var remitId);
        return new DeliveryOrderDto
        {
            OrderCode = o.OrderCode,
            CustomerName = o.CustomerName,
            CustomerPhone = o.CustomerPhone,
            DeliveryAddress = o.DeliveryAddress,
            District = o.District,
            RouteOrder = o.RouteOrder,
            ScheduledWindow = o.ScheduledWindow,
            Status = o.Status,
            StatusLabel = DeliveryStatuses.ToLabel(o.Status),
            CodAmount = o.CodAmount,
            IsCodRemitted = isRemitted,
            CodRemittanceId = remitId,
            ShippingFee = o.ShippingFee,
            InstallationFee = o.InstallationFee,
            RequiresInstallation = o.RequiresInstallation,
            AssemblyCompleted = o.KyNhan?.AssemblyCompleted ?? false,
            ReceiverName = o.KyNhan?.ReceiverName,
            SignatureDataUrl = o.KyNhan?.SignatureDataUrl,
            ProofImageUrl = o.KyNhan?.ProofImageUrl ?? o.ProofImageUrl,
            DeliveryNote = o.KyNhan?.DeliveryNote,
            DeliveredAt = o.KyNhan?.DeliveredAt,
            RescheduledDate = o.RescheduledDate,
            Items = o.ChiTiets
                .OrderBy(i => i.Id)
                .Select(i => new DeliveryOrderItemDto
                {
                    Sku = i.Sku,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    RequiresAssembly = i.RequiresAssembly
                }).ToList(),
            Timeline = o.LichSus
                .OrderByDescending(t => t.Timestamp)
                .Select(t => new DeliveryTimelineDto
                {
                    Timestamp = t.Timestamp,
                    Status = t.Status,
                    StatusLabel = DeliveryStatuses.ToLabel(t.Status),
                    Note = t.Note
                }).ToList()
        };
    }

    private static DeliveryIncidentDto MapIncident(GiaoHangSuCoRecord i) => new()
    {
        IncidentId = i.IncidentId,
        OrderCode = i.OrderCode,
        IncidentType = i.IncidentType,
        Description = i.Description,
        NextAction = i.NextAction,
        NextActionLabel = DeliveryStatuses.ToLabel(i.NextAction),
        RescheduledDate = i.RescheduledDate,
        ReportedAt = i.ReportedAt,
        ResolutionStatus = i.ResolutionStatus
    };
}
