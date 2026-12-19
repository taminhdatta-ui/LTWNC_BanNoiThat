using System.Text.Json;

namespace Website_BánNộiThất.Services;

public class StockCheckRequestRecord
{
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending | Confirmed | Insufficient
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public string? CheckedBy { get; set; }
    public DateTime? CheckedAt { get; set; }
    public string? Note { get; set; }
}

public class WarehouseStockCheckLineVm
{
    public string TenSanPham { get; set; } = string.Empty;
    public int SoLuongDat { get; set; }
    public int TonKhaDung { get; set; }
    public bool DuHang => TonKhaDung >= SoLuongDat;
}

public class WarehouseStockCheckItemVm
{
    public StockCheckRequestRecord Request { get; set; } = new();
    public string CustomerName { get; set; } = string.Empty;
    public byte TrangThaiDon { get; set; }
    public List<WarehouseStockCheckLineVm> Lines { get; set; } = new();
    public bool AllEnough => Lines.Count > 0 && Lines.All(l => l.DuHang);
}

/// <summary>
/// Quản lý yêu cầu kiểm tra đủ hàng từ Admin gửi sang Nhân viên kho.
/// </summary>
public static class WarehouseStockCheckHelper
{
    private static readonly object SyncLock = new();

    private static string GetFilePath(string contentRootPath)
        => Path.Combine(contentRootPath, "App_Data", "stock-check-requests.json");

    public static StockCheckRequestRecord? GetByOrderId(string contentRootPath, int orderId)
    {
        lock (SyncLock)
        {
            return ReadAllInternal(contentRootPath).FirstOrDefault(x => x.MaDonHang == orderId);
        }
    }

    public static List<StockCheckRequestRecord> GetPendingRequests(string contentRootPath)
    {
        lock (SyncLock)
        {
            return ReadAllInternal(contentRootPath)
                .Where(x => string.Equals(x.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.RequestedAt)
                .ToList();
        }
    }

    public static void RequestCheck(string contentRootPath, int orderId, string orderCode, string requestedBy)
    {
        lock (SyncLock)
        {
            var list = ReadAllInternal(contentRootPath);
            var existing = list.FirstOrDefault(x => x.MaDonHang == orderId);
            if (existing == null)
            {
                list.Add(new StockCheckRequestRecord
                {
                    MaDonHang = orderId,
                    SoDonHang = orderCode,
                    Status = "Pending",
                    RequestedBy = requestedBy,
                    RequestedAt = DateTime.Now
                });
            }
            else
            {
                existing.Status = "Pending";
                existing.RequestedBy = requestedBy;
                existing.RequestedAt = DateTime.Now;
                existing.CheckedBy = null;
                existing.CheckedAt = null;
                existing.Note = null;
            }

            WriteAllInternal(contentRootPath, list);
        }
    }

    public static void ConfirmCheck(string contentRootPath, int orderId, bool isEnough, string checkedBy, string? note)
    {
        lock (SyncLock)
        {
            var list = ReadAllInternal(contentRootPath);
            var existing = list.FirstOrDefault(x => x.MaDonHang == orderId);
            if (existing == null) return;

            existing.Status = isEnough ? "Confirmed" : "Insufficient";
            existing.CheckedBy = checkedBy;
            existing.CheckedAt = DateTime.Now;
            existing.Note = string.IsNullOrWhiteSpace(note)
                ? (isEnough ? "Kho đã kiểm tra: Đủ hàng." : "Kho đã kiểm tra: Thiếu hàng.")
                : note.Trim();

            WriteAllInternal(contentRootPath, list);
        }
    }

    private static List<StockCheckRequestRecord> ReadAllInternal(string contentRootPath)
    {
        var path = GetFilePath(contentRootPath);
        if (!File.Exists(path)) return new();
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<StockCheckRequestRecord>>(json) ?? new();
        }
        catch
        {
            return new();
        }
    }

    private static void WriteAllInternal(string contentRootPath, List<StockCheckRequestRecord> list)
    {
        var path = GetFilePath(contentRootPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }
}
