using System.Data;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Website_BánNộiThất.Services;

public class KhoOrderWorkflowService
{
    private readonly FurniturioDbContext _db;
    private readonly IDeliveryPortalService _deliveryPortal;

    public KhoOrderWorkflowService(FurniturioDbContext db, IDeliveryPortalService deliveryPortal)
    {
        _db = db;
        _deliveryPortal = deliveryPortal;
    }

    public async Task UpdateOrderStatusViaProcedureAsync(int maDonHang, byte trangThaiMoi, int nguoiThayDoi, string? ghiChu)
    {
        var conn = (SqlConnection)_db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "dbo.sp_CapNhatTrangThaiDon";
        cmd.CommandType = CommandType.StoredProcedure;
        if (_db.Database.CurrentTransaction != null)
            cmd.Transaction = (SqlTransaction)_db.Database.CurrentTransaction.GetDbTransaction();

        cmd.Parameters.AddWithValue("@MaDonHang", maDonHang);
        cmd.Parameters.AddWithValue("@TrangThaiMoi", trangThaiMoi);
        cmd.Parameters.AddWithValue("@NguoiThayDoi", nguoiThayDoi);
        cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(ghiChu) ? DBNull.Value : ghiChu.Trim());

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task CompleteStockReceiptViaProcedureAsync(int maPhieuNhap, int maNhanVienKho)
    {
        var conn = (SqlConnection)_db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "dbo.sp_HoanTatPhieuNhap";
        cmd.CommandType = CommandType.StoredProcedure;
        if (_db.Database.CurrentTransaction != null)
            cmd.Transaction = (SqlTransaction)_db.Database.CurrentTransaction.GetDbTransaction();

        cmd.Parameters.AddWithValue("@MaPhieuNhap", maPhieuNhap);
        cmd.Parameters.AddWithValue("@MaNhanVienKho", maNhanVienKho);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(bool Ok, string Message)> StartPreparingOrderAsync(int maDonHang, int maNhanVienKho, string? ghiChu)
    {
        var order = await _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.PhieuXuatKho)
            .FirstOrDefaultAsync(o => o.MaDonHang == maDonHang);

        if (order == null) return (false, "Không tìm thấy đơn hàng.");
        if (order.TrangThaiDon != 1) return (false, "Chỉ đơn hàng ở trạng thái 'Đã xác nhận' mới có thể tiếp nhận chuẩn bị.");

        var nvKho = await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == maNhanVienKho);
        if (nvKho == null) return (false, "Chưa có hồ sơ nhân viên kho để lập phiếu xuất.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            await UpdateOrderStatusViaProcedureAsync(maDonHang, 2, maNhanVienKho,
                string.IsNullOrWhiteSpace(ghiChu) ? "Kho tiếp nhận chuẩn bị hàng" : ghiChu);

            if (order.PhieuXuatKho == null)
            {
                var px = new PhieuXuatKho
                {
                    SoPhieuXuat = $"PX{DateTime.Now:yyMMddHHmmss}",
                    MaDonHang = maDonHang,
                    MaKho = nvKho.MaKho,
                    NguoiTao = nvKho.MaNguoiDung,
                    TrangThai = 0,
                    GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? $"Chuẩn bị xuất đơn {order.SoDonHang}" : ghiChu.Trim(),
                    NgayTao = DateTime.Now
                };
                _db.PhieuXuatKhos.Add(px);
                await _db.SaveChangesAsync();

                foreach (var ct in order.ChiTiets)
                {
                    _db.ChiTietPhieuXuats.Add(new ChiTietPhieuXuat
                    {
                        MaPhieuXuat = px.MaPhieuXuat,
                        MaSanPham = ct.MaSanPham,
                        SoLuong = ct.SoLuong
                    });
                }
                await _db.SaveChangesAsync();
            }

            await tx.CommitAsync();
            return (true, $"Đã tiếp nhận chuẩn bị đơn #{order.SoDonHang} và tạo phiếu xuất nháp.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"Lỗi tiếp nhận đơn: {ex.Message}");
        }
    }

    public async Task<(bool Ok, string Message)> PrepareAndExportOrderAsync(int maDonHang, int maNhanVienKho, string? ghiChu)
    {
        var order = await _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.PhieuXuatKho)
                .ThenInclude(p => p!.ChiTiets)
            .FirstOrDefaultAsync(o => o.MaDonHang == maDonHang);

        if (order == null) return (false, "Không tìm thấy đơn hàng.");

        var nvKho = await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == maNhanVienKho);
        if (nvKho == null) return (false, "Tài khoản không có hồ sơ nhân viên kho.");

        if (order.TrangThaiDon != 1 && order.TrangThaiDon != 2)
            return (false, "Đơn hàng không ở trạng thái chờ chuẩn bị/xuất kho.");

        foreach (var ct in order.ChiTiets)
        {
            var tk = await _db.TonKhos.FirstOrDefaultAsync(t => t.MaKho == nvKho.MaKho && t.MaSanPham == ct.MaSanPham);
            if (tk == null || tk.SoLuongKhaDung < ct.SoLuong)
                return (false, $"Sản phẩm \"{ct.TenSanPham}\" không đủ tồn kho khả dụng để xuất.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            if (order.TrangThaiDon == 1)
            {
                await UpdateOrderStatusViaProcedureAsync(maDonHang, 2, maNhanVienKho, "Kho tiếp nhận chuẩn bị hàng");
            }

            var px = order.PhieuXuatKho;
            if (px == null)
            {
                px = new PhieuXuatKho
                {
                    SoPhieuXuat = $"PX{DateTime.Now:yyMMddHHmmss}",
                    MaDonHang = maDonHang,
                    MaKho = nvKho.MaKho,
                    NguoiTao = nvKho.MaNguoiDung,
                    TrangThai = 1,
                    GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? "Xuất kho giao đơn hàng" : ghiChu.Trim(),
                    NgayTao = DateTime.Now,
                    NgayXuat = DateTime.Now
                };
                _db.PhieuXuatKhos.Add(px);
                await _db.SaveChangesAsync();

                foreach (var ct in order.ChiTiets)
                {
                    _db.ChiTietPhieuXuats.Add(new ChiTietPhieuXuat
                    {
                        MaPhieuXuat = px.MaPhieuXuat,
                        MaSanPham = ct.MaSanPham,
                        SoLuong = ct.SoLuong
                    });
                }
                await _db.SaveChangesAsync();

                await DeductInventoryForOrderAsync(order, px.MaPhieuXuat, nvKho.MaKho, nvKho.MaNguoiDung);
            }
            else if (px.TrangThai == 0)
            {
                if (!px.ChiTiets.Any())
                {
                    foreach (var ct in order.ChiTiets)
                    {
                        _db.ChiTietPhieuXuats.Add(new ChiTietPhieuXuat
                        {
                            MaPhieuXuat = px.MaPhieuXuat,
                            MaSanPham = ct.MaSanPham,
                            SoLuong = ct.SoLuong
                        });
                    }
                }

                px.TrangThai = 1;
                px.NgayXuat = DateTime.Now;
                if (!string.IsNullOrWhiteSpace(ghiChu))
                    px.GhiChu = ghiChu.Trim();

                await DeductInventoryForOrderAsync(order, px.MaPhieuXuat, px.MaKho, nvKho.MaNguoiDung);
            }

            await UpdateOrderStatusViaProcedureAsync(maDonHang, 3, maNhanVienKho, "Đã xuất kho, sẵn sàng bàn giao vận chuyển");
            await tx.CommitAsync();
            await _deliveryPortal.SyncExportedOrderAsync(maDonHang);
            return (true, $"Đã đóng gói và xuất kho đơn #{order.SoDonHang} thành công.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"Lỗi xuất kho: {ex.Message}");
        }
    }

    private async Task DeductInventoryForOrderAsync(DonHang order, int maPhieuXuat, int maKho, int nguoiTao)
    {
        foreach (var ct in order.ChiTiets)
        {
            var tk = await _db.TonKhos.FirstAsync(t => t.MaKho == maKho && t.MaSanPham == ct.MaSanPham);
            tk.SoLuongTon -= ct.SoLuong;
            tk.NgayCapNhat = DateTime.Now;

            _db.LichSuTonKhos.Add(new LichSuTonKho
            {
                MaKho = maKho,
                MaSanPham = ct.MaSanPham,
                LoaiGiaoDich = "ISSUE",
                SoLuongThayDoi = -ct.SoLuong,
                LoaiThamChieu = "STOCK_ISSUE",
                MaThamChieu = maPhieuXuat,
                NguoiTao = nguoiTao,
                GhiChu = $"Xuất kho đơn {order.SoDonHang}",
                NgayTao = DateTime.Now
            });
        }
        await _db.SaveChangesAsync();
    }
}
