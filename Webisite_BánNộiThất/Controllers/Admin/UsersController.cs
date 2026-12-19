using System.Security.Claims;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class UsersController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public UsersController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Users
    public async Task<IActionResult> Index(string? search, byte? status, int? roleId)
    {
        var query = _context.NguoiDungs
            .AsNoTracking()
            .Include(x => x.MaVaiTroNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.HoTen.Contains(search) ||
                x.Email.Contains(search) ||
                x.SoDienThoai.Contains(search));
        }

        if (status.HasValue)
            query = query.Where(x => x.TrangThai == status.Value);

        if (roleId.HasValue)
            query = query.Where(x => x.MaVaiTro == roleId.Value);

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.RoleId = roleId;
        ViewBag.Roles = await LoadRoleList(roleId);

        var users = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync();

        return View(users);
    }

    // GET: /Users/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .Include(x => x.MaVaiTroNavigation)
            .FirstOrDefaultAsync(x => x.MaNguoiDung == id);

        if (user == null)
            return NotFound();

        return View(user);
    }

    // GET: /Users/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
            return NotFound();

        var model = new UserEditViewModel
        {
            MaNguoiDung = user.MaNguoiDung,
            HoTen = user.HoTen,
            Email = user.Email,
            SoDienThoai = user.SoDienThoai,
            MaVaiTro = user.MaVaiTro,
            TrangThai = user.TrangThai,
            AnhDaiDien = user.AnhDaiDien
        };

        await LoadEditRoles(model);
        return View(model);
    }

    // POST: /Users/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserEditViewModel model)
    {
        if (id != model.MaNguoiDung)
            return NotFound();

        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
            return NotFound();

        model.HoTen = model.HoTen.Trim();
        model.Email = model.Email.Trim();
        model.SoDienThoai = model.SoDienThoai.Trim();

        if (model.TrangThai is not (0 or 1))
        {
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái tài khoản không hợp lệ.");
        }

        if (await _context.NguoiDungs.AnyAsync(x =>
            x.Email == model.Email && x.MaNguoiDung != id))
        {
            ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
        }

        if (await _context.NguoiDungs.AnyAsync(x =>
            x.SoDienThoai == model.SoDienThoai && x.MaNguoiDung != id))
        {
            ModelState.AddModelError(nameof(model.SoDienThoai), "Số điện thoại đã được sử dụng.");
        }

        var targetRole = await _context.VaiTros
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaVaiTro == model.MaVaiTro);

        if (targetRole == null)
        {
            ModelState.AddModelError(nameof(model.MaVaiTro), "Vai trò không tồn tại.");
        }

        if (GetCurrentAdminId() == id)
        {
            if (model.TrangThai != 1)
                ModelState.AddModelError(nameof(model.TrangThai), "Không thể tự khóa tài khoản quản trị đang đăng nhập.");

            if (targetRole != null && !string.Equals(targetRole.TenVaiTro, "QuanTri", StringComparison.OrdinalIgnoreCase))
                ModelState.AddModelError(nameof(model.MaVaiTro), "Không thể tự hạ quyền tài khoản quản trị đang đăng nhập.");
        }

        if (!ModelState.IsValid)
        {
            await LoadEditRoles(model);
            return View(model);
        }

        user.HoTen = model.HoTen;
        user.Email = model.Email;
        user.SoDienThoai = model.SoDienThoai;
        user.MaVaiTro = model.MaVaiTro;
        user.TrangThai = model.TrangThai;
        user.AnhDaiDien = string.IsNullOrWhiteSpace(model.AnhDaiDien)
            ? null
            : model.AnhDaiDien.Trim();
        user.NgayCapNhat = DateTime.Now;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            await LoadEditRoles(model);
            return View(model);
        }

        TempData["Success"] = "Cập nhật người dùng thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Users/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var user = await _context.NguoiDungs
            .AsNoTracking()
            .Include(x => x.MaVaiTroNavigation)
            .FirstOrDefaultAsync(x => x.MaNguoiDung == id);

        if (user == null)
            return NotFound();

        var refs = await GetUserReferencesAsync(id.Value);
        ViewBag.IsCurrentUser = GetCurrentAdminId() == id.Value;
        ViewBag.HasReferences = refs.HasAny;
        ViewBag.ReferenceReasons = refs.Reasons;

        return View(user);
    }

    // POST: /Users/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var user = await _context.NguoiDungs.FindAsync(id);
        if (user == null)
            return NotFound();

        if (GetCurrentAdminId() == id)
        {
            TempData["Error"] = "Không thể tự xóa tài khoản quản trị đang đăng nhập.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        var refs = await GetUserReferencesAsync(id);
        if (refs.HasAny)
        {
            TempData["Error"] =
                $"Không thể xóa người dùng vì tài khoản đang liên kết dữ liệu: {string.Join(", ", refs.Reasons)}.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.NguoiDungs.Remove(user);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa người dùng do còn dữ liệu tham chiếu trong hệ thống.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Xóa người dùng thành công.";
        return RedirectToAction(nameof(Index));
    }

    private int? GetCurrentAdminId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(rawId, out var adminId) ? adminId : null;
    }

    private async Task<(bool HasAny, List<string> Reasons)> GetUserReferencesAsync(int userId)
    {
        var reasons = new List<string>();

        if (await _context.KhachHangs.AnyAsync(x => x.MaNguoiDung == userId))
            reasons.Add("Hồ sơ khách hàng");
        if (await _context.NhanVienGiaoHangs.AnyAsync(x => x.MaNguoiDung == userId))
            reasons.Add("Hồ sơ nhân viên giao hàng");
        if (await _context.NhanVienKhos.AnyAsync(x => x.MaNguoiDung == userId))
            reasons.Add("Hồ sơ nhân viên kho");
        if (await _context.DonHangs.AnyAsync(x => x.NguoiXacNhan == userId))
            reasons.Add("Đơn hàng đã xác nhận");
        if (await _context.GiaoHangs.AnyAsync(x => x.NguoiPhanCong == userId))
            reasons.Add("Phân công giao hàng");
        if (await _context.LichSuTrangThaiDonHangs.AnyAsync(x => x.NguoiThayDoi == userId))
            reasons.Add("Lịch sử trạng thái đơn hàng");
        if (await _context.LichSuTonKhos.AnyAsync(x => x.NguoiTao == userId))
            reasons.Add("Lịch sử tồn kho");
        if (await _context.NhatKyGiaoHangs.AnyAsync(x => x.NguoiTao == userId))
            reasons.Add("Nhật ký giao hàng");
        if (await _context.ThongBaos.AnyAsync(x => x.MaNguoiDung == userId))
            reasons.Add("Thông báo");

        return (reasons.Count > 0, reasons);
    }

    private async Task<List<SelectListItem>> LoadRoleList(int? selectedId = null)
    {
        return await _context.VaiTros
            .AsNoTracking()
            .OrderBy(x => x.MaVaiTro)
            .Select(x => new SelectListItem
            {
                Value = x.MaVaiTro.ToString(),
                Text = string.IsNullOrWhiteSpace(x.MoTa) ? x.TenVaiTro : x.MoTa,
                Selected = selectedId == x.MaVaiTro
            })
            .ToListAsync();
    }

    private async Task LoadEditRoles(UserEditViewModel model)
    {
        model.DanhSachVaiTro = await LoadRoleList(model.MaVaiTro);
    }
}
