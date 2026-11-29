using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Services;

public class OrderWorkflowService
{
    private readonly FurniturioDbContext _db;

    public OrderWorkflowService(FurniturioDbContext db)
    {
        _db = db;
    }

    public async Task<int> PlaceOrderViaProcedureAsync(
        int maKhachHang,
        int maDiaChi,
        string phuongThucThanhToan,
        string? maCode,
        string? ghiChu,
        decimal phiVanChuyen)
    {
        var conn = (SqlConnection)_db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "dbo.sp_DatHang";
        cmd.CommandType = CommandType.StoredProcedure;

        cmd.Parameters.AddWithValue("@MaKhachHang", maKhachHang);
        cmd.Parameters.AddWithValue("@MaDiaChi", maDiaChi);
        cmd.Parameters.AddWithValue("@PhuongThucThanhToan", phuongThucThanhToan);
        cmd.Parameters.AddWithValue("@MaCode", string.IsNullOrWhiteSpace(maCode) ? DBNull.Value : maCode.Trim());
        cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(ghiChu) ? DBNull.Value : ghiChu.Trim());
        cmd.Parameters.AddWithValue("@PhiVanChuyen", phiVanChuyen);

        var outParam = new SqlParameter("@MaDonHang", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outParam);

        await cmd.ExecuteNonQueryAsync();
        return (int)outParam.Value;
    }

    public async Task UpdateOrderStatusViaProcedureAsync(int maDonHang, byte trangThaiMoi, int nguoiThayDoi, string? ghiChu)
    {
        var conn = (SqlConnection)_db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "dbo.sp_CapNhatTrangThaiDon";
        cmd.CommandType = CommandType.StoredProcedure;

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

        cmd.Parameters.AddWithValue("@MaPhieuNhap", maPhieuNhap);
        cmd.Parameters.AddWithValue("@MaNhanVienKho", maNhanVienKho);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(bool Ok, string Message)> PrepareAndExportOrderAsync(int maDonHang, int maNhanVienKho, string? ghiChu)
    {
        var order = await _db.DonHangs
            .Include(o => o.ChiTiets)
            .Include(o => o.PhieuXuatKho)
            .FirstOrDefaultAsync(o => o.MaDonHang == maDonHang);

        if (order == null) return (false, "Không tìm thấy đơn hàng.");

        var nvKho = await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == maNhanVienKho);
        if (nvKho == null) return (false, "Tài khoản không có hồ sơ nhân viên kho.");

        if (order.TrangThaiDon == 1)
        {
            await UpdateOrderStatusViaProcedureAsync(maDonHang, 2, maNhanVienKho, "Kho tiếp nhận chuẩn bị hàng");
        }
        else if (order.TrangThaiDon != 2)
        {
            return (false, "Đơn hàng không ở trạng thái chờ chuẩn bị/xuất kho.");
        }

        // Check stock availability
        foreach (var ct in order.ChiTiets)
        {
            var tk = await _db.TonKhos.FirstOrDefaultAsync(t => t.MaKho == nvKho.MaKho && t.MaSanPham == ct.MaSanPham);
            if (tk == null || tk.SoLuongKhaDung < ct.SoLuong)
                return (false, $"Sản phẩm \"{ct.TenSanPham}\" không đủ tồn kho khả dụng để xuất.");
        }

        var px = order.PhieuXuatKho;
        if (px == null)
        {
            px = new PhieuXuatKho
            {
                SoPhieuXuat = $"PX{DateTime.Now:yyMMddHHmmss}",
                MaDonHang = maDonHang,
                MaKho = nvKho.MaKho,
                NguoiTao = maNhanVienKho,
                TrangThai = 1,
                GhiChu = ghiChu ?? "Xuất kho giao đơn hàng",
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

                var tk = await _db.TonKhos.FirstAsync(t => t.MaKho == nvKho.MaKho && t.MaSanPham == ct.MaSanPham);
                tk.SoLuongTon -= ct.SoLuong;
                tk.NgayCapNhat = DateTime.Now;

                _db.LichSuTonKhos.Add(new LichSuTonKho
                {
                    MaKho = nvKho.MaKho,
                    MaSanPham = ct.MaSanPham,
                    LoaiGiaoDich = "ISSUE",
                    SoLuongThayDoi = -ct.SoLuong,
                    LoaiThamChieu = "STOCK_ISSUE",
                    MaThamChieu = px.MaPhieuXuat,
                    NguoiTao = maNhanVienKho,
                    GhiChu = $"Xuất kho đơn {order.SoDonHang}",
                    NgayTao = DateTime.Now
                });
            }
            await _db.SaveChangesAsync();
        }
        else if (px.TrangThai == 0)
        {
            px.TrangThai = 1;
            px.NgayXuat = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        await UpdateOrderStatusViaProcedureAsync(maDonHang, 3, maNhanVienKho, "Đã xuất kho, sẵn sàng bàn giao vận chuyển");
        return (true, $"Đã xuất kho đơn {order.SoDonHang} thành công.");
    }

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
}
