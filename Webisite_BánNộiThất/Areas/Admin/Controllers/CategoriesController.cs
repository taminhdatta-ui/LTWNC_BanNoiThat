using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class CategoriesController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public CategoriesController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Categories
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.DanhMucs
            .AsNoTracking()
            .Include(x => x.MaDanhMucChaNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.TenDanhMuc.Contains(search) ||
                x.DuongDan.Contains(search));
        }

        ViewBag.Search = search;

        var categories = await query
            .OrderBy(x => x.ThuTuHienThi)
            .ThenBy(x => x.MaDanhMuc)
            .ToListAsync();

        return View(categories);
    }

    // GET: /Categories/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var category = await _context.DanhMucs
            .AsNoTracking()
            .Include(x => x.MaDanhMucChaNavigation)
            .FirstOrDefaultAsync(x => x.MaDanhMuc == id);

        if (category == null) return NotFound();

        return View(category);
    }

    // GET: /Categories/Create
    public async Task<IActionResult> Create()
    {
        var model = new DanhMucViewModel
        {
            HoatDong = true,
            ThuTuHienThi = 0
        };

        await LoadParentCategories(model);
        return View(model);
    }

    // POST: /Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DanhMucViewModel model)
    {
        model.TenDanhMuc = model.TenDanhMuc.Trim();
        model.DuongDan = SlugHelper.GenerateSlug(
            string.IsNullOrWhiteSpace(model.DuongDan)
                ? model.TenDanhMuc
                : model.DuongDan);

        if (string.IsNullOrWhiteSpace(model.DuongDan))
        {
            ModelState.AddModelError(
                nameof(model.DuongDan),
                "Không thể tạo đường dẫn hợp lệ. Vui lòng nhập đường dẫn không dấu.");
        }
        else if (await _context.DanhMucs.AnyAsync(x => x.DuongDan == model.DuongDan))
        {
            ModelState.AddModelError(
                nameof(model.DuongDan),
                "Đường dẫn này đã tồn tại.");
        }

        if (model.MaDanhMucCha.HasValue &&
            !await _context.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.MaDanhMucCha.Value))
        {
            ModelState.AddModelError(
                nameof(model.MaDanhMucCha),
                "Danh mục cha không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await LoadParentCategories(model);
            return View(model);
        }

        var category = new DanhMuc
        {
            TenDanhMuc = model.TenDanhMuc,
            MaDanhMucCha = model.MaDanhMucCha,
            DuongDan = model.DuongDan,
            MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim(),
            DuongDanAnh = string.IsNullOrWhiteSpace(model.DuongDanAnh) ? null : model.DuongDanAnh.Trim(),
            ThuTuHienThi = model.ThuTuHienThi,
            HoatDong = model.HoatDong
        };

        _context.DanhMucs.Add(category);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            await LoadParentCategories(model);
            return View(model);
        }

        TempData["Success"] = "Thêm danh mục thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Categories/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var category = await _context.DanhMucs.FindAsync(id);
        if (category == null) return NotFound();

        var model = new DanhMucViewModel
        {
            MaDanhMuc = category.MaDanhMuc,
            MaDanhMucCha = category.MaDanhMucCha,
            TenDanhMuc = category.TenDanhMuc,
            DuongDan = category.DuongDan,
            MoTa = category.MoTa,
            DuongDanAnh = category.DuongDanAnh,
            ThuTuHienThi = category.ThuTuHienThi,
            HoatDong = category.HoatDong
        };

        await LoadParentCategories(model, category.MaDanhMuc);
        return View(model);
    }

    // POST: /Categories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DanhMucViewModel model)
    {
        if (id != model.MaDanhMuc) return NotFound();

        var category = await _context.DanhMucs.FindAsync(id);
        if (category == null) return NotFound();

        model.TenDanhMuc = model.TenDanhMuc.Trim();
        model.DuongDan = SlugHelper.GenerateSlug(
            string.IsNullOrWhiteSpace(model.DuongDan)
                ? model.TenDanhMuc
                : model.DuongDan);

        if (string.IsNullOrWhiteSpace(model.DuongDan))
        {
            ModelState.AddModelError(
                nameof(model.DuongDan),
                "Không thể tạo đường dẫn hợp lệ. Vui lòng nhập đường dẫn không dấu.");
        }
        else if (await _context.DanhMucs.AnyAsync(
            x => x.DuongDan == model.DuongDan && x.MaDanhMuc != id))
        {
            ModelState.AddModelError(
                nameof(model.DuongDan),
                "Đường dẫn này đã được sử dụng.");
        }

        if (model.MaDanhMucCha == id)
        {
            ModelState.AddModelError(
                nameof(model.MaDanhMucCha),
                "Không thể chọn chính danh mục này làm danh mục cha.");
        }
        else if (model.MaDanhMucCha.HasValue)
        {
            if (!await _context.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.MaDanhMucCha.Value))
            {
                ModelState.AddModelError(
                    nameof(model.MaDanhMucCha),
                    "Danh mục cha không tồn tại.");
            }
            else if (await WouldCreateCycleAsync(id, model.MaDanhMucCha.Value))
            {
                ModelState.AddModelError(
                    nameof(model.MaDanhMucCha),
                    "Không thể chọn danh mục con/cháu làm danh mục cha (tạo vòng lặp).");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadParentCategories(model, id);
            return View(model);
        }

        category.TenDanhMuc = model.TenDanhMuc;
        category.MaDanhMucCha = model.MaDanhMucCha;
        category.DuongDan = model.DuongDan;
        category.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();
        category.DuongDanAnh = string.IsNullOrWhiteSpace(model.DuongDanAnh) ? null : model.DuongDanAnh.Trim();
        category.ThuTuHienThi = model.ThuTuHienThi;
        category.HoatDong = model.HoatDong;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            await LoadParentCategories(model, id);
            return View(model);
        }

        TempData["Success"] = "Cập nhật danh mục thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Categories/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var category = await _context.DanhMucs
            .AsNoTracking()
            .Include(x => x.MaDanhMucChaNavigation)
            .FirstOrDefaultAsync(x => x.MaDanhMuc == id);

        if (category == null) return NotFound();

        ViewBag.HasChildren = await _context.DanhMucs.AnyAsync(x => x.MaDanhMucCha == id);
        ViewBag.HasProducts = await _context.SanPhams.AnyAsync(x => x.MaDanhMuc == id);

        return View(category);
    }

    // POST: /Categories/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.DanhMucs.FindAsync(id);
        if (category == null) return NotFound();

        bool hasChildren = await _context.DanhMucs.AnyAsync(x => x.MaDanhMucCha == id);
        bool hasProducts = await _context.SanPhams.AnyAsync(x => x.MaDanhMuc == id);

        if (hasChildren || hasProducts)
        {
            TempData["Error"] =
                "Không thể xóa danh mục đang có danh mục con hoặc sản phẩm.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.DanhMucs.Remove(category);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa danh mục do còn dữ liệu liên quan.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Xóa danh mục thành công.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> WouldCreateCycleAsync(int categoryId, int newParentId)
    {
        var parentMap = await _context.DanhMucs
            .AsNoTracking()
            .Select(x => new { x.MaDanhMuc, x.MaDanhMucCha })
            .ToDictionaryAsync(x => x.MaDanhMuc, x => x.MaDanhMucCha);

        var visited = new HashSet<int> { categoryId };
        int? current = newParentId;

        while (current.HasValue)
        {
            if (!visited.Add(current.Value))
                return true;

            if (!parentMap.TryGetValue(current.Value, out current))
                break;
        }

        return false;
    }

    private async Task LoadParentCategories(
        DanhMucViewModel model,
        int? excludeId = null)
    {
        var categories = await _context.DanhMucs
            .AsNoTracking()
            .Where(x => excludeId == null || x.MaDanhMuc != excludeId)
            .OrderBy(x => x.ThuTuHienThi)
            .ToListAsync();

        model.DanhSachDanhMucCha = categories
            .Select(x => new SelectListItem
            {
                Value = x.MaDanhMuc.ToString(),
                Text = x.TenDanhMuc,
                Selected = model.MaDanhMucCha == x.MaDanhMuc
            })
            .ToList();
    }
}
