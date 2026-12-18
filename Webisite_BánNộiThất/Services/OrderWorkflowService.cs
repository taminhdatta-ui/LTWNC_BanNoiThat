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
