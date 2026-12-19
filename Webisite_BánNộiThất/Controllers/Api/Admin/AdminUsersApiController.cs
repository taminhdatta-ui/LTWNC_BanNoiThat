using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Api.Admin;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api.Admin;

/// <summary>
/// RESTful API quản lý người dùng dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminUsersApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminUsersApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search = null, [FromQuery] byte? status = null, [FromQuery] int? roleId = null)
    {
        var query = _context.NguoiDungs.AsNoTracking().Include(x => x.MaVaiTroNavigation).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.HoTen.Contains(term) || x.Email.Contains(term) || x.SoDienThoai.Contains(term));
        }
        if (status.HasValue) query = query.Where(x => x.TrangThai == status.Value);
        if (roleId.HasValue) query = query.Where(x => x.MaVaiTro == roleId.Value);

        var items = await query.OrderByDescending(x => x.NgayTao)
            .Select(x => new AdminUserDto
            {
                MaNguoiDung = x.MaNguoiDung,
                MaVaiTro = x.MaVaiTro,
                TenVaiTro = x.MaVaiTroNavigation.TenVaiTro,
                Email = x.Email,
                HoTen = x.HoTen,
                SoDienThoai = x.SoDienThoai,
                TrangThai = x.TrangThai,
                NgayTao = x.NgayTao,
                LanDangNhapCuoi = x.LanDangNhapCuoi
            })
            .ToListAsync();

        return Ok(ApiResponse<List<AdminUserDto>>.Ok(items, "Lấy danh sách người dùng thành công."));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var x = await _context.NguoiDungs.AsNoTracking().Include(u => u.MaVaiTroNavigation).FirstOrDefaultAsync(u => u.MaNguoiDung == id);
        if (x == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy người dùng."));

        return Ok(ApiResponse<AdminUserDto>.Ok(new AdminUserDto
        {
            MaNguoiDung = x.MaNguoiDung,
            MaVaiTro = x.MaVaiTro,
            TenVaiTro = x.MaVaiTroNavigation.TenVaiTro,
            Email = x.Email,
            HoTen = x.HoTen,
            SoDienThoai = x.SoDienThoai,
            TrangThai = x.TrangThai,
            NgayTao = x.NgayTao,
            LanDangNhapCuoi = x.LanDangNhapCuoi
        }, "Lấy chi tiết người dùng thành công."));
    }

    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] AdminUpdateUserRequest request)
    {
        var user = await _context.NguoiDungs.Include(u => u.MaVaiTroNavigation).FirstOrDefaultAsync(u => u.MaNguoiDung == id);
        if (user == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy người dùng."));

        var role = await _context.VaiTros.AsNoTracking().FirstOrDefaultAsync(r => r.MaVaiTro == request.MaVaiTro);
        if (role == null) return BadRequest(ApiResponse<object>.Fail("Vai trò không tồn tại."));

        var currentAdminId = AuthService.GetCurrentUserId(User);
        if (currentAdminId == id)
        {
            if (request.TrangThai != 1)
                return BadRequest(ApiResponse<object>.Fail("Không thể tự khóa tài khoản quản trị đang đăng nhập."));
            if (!string.Equals(role.TenVaiTro, "QuanTri", StringComparison.OrdinalIgnoreCase))
                return BadRequest(ApiResponse<object>.Fail("Không thể tự hạ quyền tài khoản quản trị đang đăng nhập."));
        }

        var phone = request.SoDienThoai.Trim();
        if (await _context.NguoiDungs.AnyAsync(u => u.SoDienThoai == phone && u.MaNguoiDung != id))
            return Conflict(ApiResponse<object>.Fail("Số điện thoại đã được sử dụng."));

        user.HoTen = request.HoTen.Trim();
        user.SoDienThoai = phone;
        user.MaVaiTro = request.MaVaiTro;
        user.TrangThai = request.TrangThai;
        user.NgayCapNhat = DateTime.Now;

        await _context.SaveChangesAsync();

        return Ok(ApiResponse<AdminUserDto>.Ok(new AdminUserDto
        {
            MaNguoiDung = user.MaNguoiDung,
            MaVaiTro = user.MaVaiTro,
            TenVaiTro = role.TenVaiTro,
            Email = user.Email,
            HoTen = user.HoTen,
            SoDienThoai = user.SoDienThoai,
            TrangThai = user.TrangThai,
            NgayTao = user.NgayTao,
            LanDangNhapCuoi = user.LanDangNhapCuoi
        }, "Cập nhật người dùng thành công."));
    }
}
