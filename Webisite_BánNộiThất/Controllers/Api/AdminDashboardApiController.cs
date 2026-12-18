using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Api.Admin;

namespace Website_BánNộiThất.Controllers.Api.Admin;

/// <summary>
/// RESTful API thống kê &amp; báo cáo dành cho Quản trị viên.
/// </summary>
[ApiController]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminDashboardApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminDashboardApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Thống kê tổng quan Dashboard quản trị.
    /// </summary>
    [HttpGet("api/admin/dashboard")]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard()
    {
        var dto = new AdminDashboardDto
        {
            TongSanPham = await _context.SanPhams.CountAsync(),
            TongDonHang = await _context.DonHangs.CountAsync(),
            TongNguoiDung = await _context.NguoiDungs.CountAsync(),
            SoMatHangSapHet = await _context.TonKhos.CountAsync(x => x.SoLuongTon <= x.MucTonToiThieu),
            TongGiaTriDonHang = await _context.DonHangs.SumAsync(x => (decimal?)x.TongTien) ?? 0m,
            DoanhThuHoanThanh = await _context.DonHangs.Where(x => x.TrangThaiDon == 5).SumAsync(x => (decimal?)x.TongTien) ?? 0m,
            DonChoXacNhan = await _context.DonHangs.CountAsync(x => x.TrangThaiDon == 0),
            DonHangGanDay = await _context.DonHangs
                .AsNoTracking()
                .OrderByDescending(x => x.NgayTao)
                .Take(10)
                .Select(x => new AdminRecentOrderDto
                {
                    MaDonHang = x.MaDonHang,
                    SoDonHang = x.SoDonHang,
                    TenNguoiNhan = x.TenNguoiNhan,
                    TongTien = x.TongTien,
                    TrangThaiDon = x.TrangThaiDon,
                    NgayTao = x.NgayTao
                })
                .ToListAsync()
        };

        return Ok(ApiResponse<AdminDashboardDto>.Ok(dto, "Lấy thống kê quản trị thành công."));
    }

    /// <summary>
    /// Báo cáo doanh thu theo ngày từ view vw_DoanhThuTheoNgay.
    /// </summary>
    [HttpGet("api/admin/reports/revenue")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRevenueReport([FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null)
    {
        var query = _context.VwDoanhThuTheoNgays.AsNoTracking().AsQueryable();
        if (fromDate.HasValue) query = query.Where(x => x.NgayDat >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(x => x.NgayDat <= toDate.Value);

        var rows = await query.OrderBy(x => x.NgayDat).ToListAsync();
        return Ok(ApiResponse<object>.Ok(rows, "Lấy báo cáo doanh thu thành công."));
    }

    /// <summary>
    /// Báo cáo hàng sắp hết từ view vw_HangSapHet.
    /// </summary>
    [HttpGet("api/admin/reports/inventory")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInventoryReport()
    {
        var lowStock = await _context.VwHangSapHets.AsNoTracking().OrderBy(x => x.SoLuongKhaDung).ToListAsync();
        return Ok(ApiResponse<object>.Ok(lowStock, "Lấy báo cáo tồn kho thành công."));
    }
}
