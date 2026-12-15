
using Admin_BanNoiThat_MVC.Data;
using Admin_BanNoiThat_MVC.Models.Entities;
using Admin_BanNoiThat_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Admin_BanNoiThat_MVC.Controllers;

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

        if (await _context.NguoiDungs.AnyAsync(x =>
            x.Email == model.Email && x.MaNguoiDung != id))
        {
            ModelState.AddModelError(
                nameof(model.Email), "Email đã được sử dụng.");
        }

        if (await _context.NguoiDungs.AnyAsync(x =>
            x.SoDienThoai == model.SoDienThoai && x.MaNguoiDung != id))
        {
            ModelState.AddModelError(
                nameof(model.SoDienThoai), "Số điện thoại đã được sử dụng.");
        }

        if (!await _context.VaiTros.AnyAsync(x => x.MaVaiTro == model.MaVaiTro))
        {
            ModelState.AddModelError(
                nameof(model.MaVaiTro), "Vai trò không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await LoadEditRoles(model);
            return View(model);
        }

        user.HoTen = model.HoTen.Trim();
        user.Email = model.Email.Trim();
        user.SoDienThoai = model.SoDienThoai.Trim();
        user.MaVaiTro = model.MaVaiTro;
        user.TrangThai = model.TrangThai;
        user.AnhDaiDien = string.IsNullOrWhiteSpace(model.AnhDaiDien)
            ? null
            : model.AnhDaiDien.Trim();
        user.NgayCapNhat = DateTime.Now;

        await _context.SaveChangesAsync();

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

        ViewBag.HasOrders = await _context.DonHangs
            .AnyAsync(x => x.NguoiXacNhan == id);

        ViewBag.HasDeliveryAssignments = await _context.GiaoHangs
            .AnyAsync(x => x.NguoiPhanCong == id);

        ViewBag.HasHistory = await _context.LichSuTrangThaiDonHangs
            .AnyAsync(x => x.NguoiThayDoi == id);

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

        bool hasReferences =
            await _context.DonHangs.AnyAsync(x => x.NguoiXacNhan == id) ||
            await _context.GiaoHangs.AnyAsync(x => x.NguoiPhanCong == id) ||
            await _context.LichSuTrangThaiDonHangs.AnyAsync(x => x.NguoiThayDoi == id) ||
            await _context.LichSuTonKhos.AnyAsync(x => x.NguoiTao == id) ||
            await _context.NhatKyGiaoHangs.AnyAsync(x => x.NguoiTao == id) ||
            await _context.ThongBaos.AnyAsync(x => x.MaNguoiDung == id);

        if (hasReferences)
        {
            TempData["Error"] =
                "Không thể xóa người dùng vì tài khoản đã phát sinh dữ liệu liên quan.";

            return RedirectToAction(nameof(Index));
        }

        _context.NguoiDungs.Remove(user);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Xóa người dùng thành công.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> LoadRoleList(int? selectedId = null)
    {
        return await _context.VaiTros
            .AsNoTracking()
            .OrderBy(x => x.MaVaiTro)
            .Select(x => new SelectListItem
            {
                Value = x.MaVaiTro.ToString(),
                Text = "Vai trò " + x.MaVaiTro,
                Selected = selectedId == x.MaVaiTro
            })
            .ToListAsync();
    }

    private async Task LoadEditRoles(UserEditViewModel model)
    {
        model.DanhSachVaiTro = await LoadRoleList(model.MaVaiTro);
    }
}
