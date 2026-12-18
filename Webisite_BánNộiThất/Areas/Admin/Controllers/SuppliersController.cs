using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Areas.Admin.ViewModels.Suppliers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class SuppliersController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public SuppliersController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Suppliers
    public async Task<IActionResult> Index(string? search, bool? isActive, int page = 1)
    {
        const int pageSize = 10;

        var query = _context.NhaCungCaps
            .AsNoTracking()
            .Include(x => x.SanPhams)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(x =>
                x.TenNhaCungCap.Contains(search) ||
                (x.NguoiLienHe != null && x.NguoiLienHe.Contains(search)) ||
                (x.SoDienThoai != null && x.SoDienThoai.Contains(search)) ||
                (x.Email != null && x.Email.Contains(search)) ||
                (x.DiaChi != null && x.DiaChi.Contains(search)));
        }

        if (isActive.HasValue)
            query = query.Where(x => x.HoatDong == isActive.Value);

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        page = Math.Max(1, page);
        if (totalPages > 0)
            page = Math.Min(page, totalPages);

        var suppliers = await query
            .OrderByDescending(x => x.MaNhaCungCap)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.IsActive = isActive;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        ViewBag.TotalSuppliers = await _context.NhaCungCaps.CountAsync();
        ViewBag.ActiveSuppliers = await _context.NhaCungCaps.CountAsync(x => x.HoatDong);
        ViewBag.InactiveSuppliers = await _context.NhaCungCaps.CountAsync(x => !x.HoatDong);

        return View(suppliers);
    }

    // GET: /Suppliers/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var supplier = await _context.NhaCungCaps
            .AsNoTracking()
            .Include(x => x.SanPhams)
                .ThenInclude(p => p.MaDanhMucNavigation)
            .FirstOrDefaultAsync(x => x.MaNhaCungCap == id);

        if (supplier == null) return NotFound();

        ViewBag.ImportReceiptCount = await _context.PhieuNhapKhos
            .CountAsync(x => x.MaNhaCungCap == id);

        return View(supplier);
    }

    // GET: /Suppliers/Create
    public IActionResult Create()
    {
        return View(new SupplierViewModel { HoatDong = true });
    }

    // POST: /Suppliers/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierViewModel model)
    {
        NormalizeAndValidate(model);

        if (await _context.NhaCungCaps.AnyAsync(
            x => x.TenNhaCungCap == model.TenNhaCungCap))
        {
            ModelState.AddModelError(
                nameof(model.TenNhaCungCap),
                "Tên nhà cung cấp này đã tồn tại.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var supplier = new NhaCungCap
        {
            TenNhaCungCap = model.TenNhaCungCap,
            NguoiLienHe = model.NguoiLienHe,
            SoDienThoai = model.SoDienThoai,
            Email = model.Email,
            DiaChi = model.DiaChi,
            HoatDong = model.HoatDong
        };

        _context.NhaCungCaps.Add(supplier);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            return View(model);
        }

        TempData["Success"] = "Thêm nhà cung cấp thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Suppliers/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var supplier = await _context.NhaCungCaps.FindAsync(id);
        if (supplier == null) return NotFound();

        var model = new SupplierViewModel
        {
            MaNhaCungCap = supplier.MaNhaCungCap,
            TenNhaCungCap = supplier.TenNhaCungCap,
            NguoiLienHe = supplier.NguoiLienHe,
            SoDienThoai = supplier.SoDienThoai,
            Email = supplier.Email,
            DiaChi = supplier.DiaChi,
            HoatDong = supplier.HoatDong
        };

        return View(model);
    }

    // POST: /Suppliers/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SupplierViewModel model)
    {
        if (id != model.MaNhaCungCap) return NotFound();

        var supplier = await _context.NhaCungCaps.FindAsync(id);
        if (supplier == null) return NotFound();

        NormalizeAndValidate(model);

        if (await _context.NhaCungCaps.AnyAsync(
            x => x.TenNhaCungCap == model.TenNhaCungCap && x.MaNhaCungCap != id))
        {
            ModelState.AddModelError(
                nameof(model.TenNhaCungCap),
                "Tên nhà cung cấp này đã được sử dụng.");
        }

        if (!ModelState.IsValid)
            return View(model);

        supplier.TenNhaCungCap = model.TenNhaCungCap;
        supplier.NguoiLienHe = model.NguoiLienHe;
        supplier.SoDienThoai = model.SoDienThoai;
        supplier.Email = model.Email;
        supplier.DiaChi = model.DiaChi;
        supplier.HoatDong = model.HoatDong;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            return View(model);
        }

        TempData["Success"] = "Cập nhật nhà cung cấp thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Suppliers/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var supplier = await _context.NhaCungCaps
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaNhaCungCap == id);

        if (supplier == null) return NotFound();

        var refs = await GetSupplierReferencesAsync(id.Value);
        ViewBag.HasReferences = refs.HasAny;
        ViewBag.ReferenceReasons = refs.Reasons;

        return View(supplier);
    }

    // POST: /Suppliers/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var supplier = await _context.NhaCungCaps.FindAsync(id);
        if (supplier == null) return NotFound();

        var refs = await GetSupplierReferencesAsync(id);
        if (refs.HasAny)
        {
            TempData["Error"] =
                $"Không thể xóa nhà cung cấp vì đang được tham chiếu bởi: {string.Join(", ", refs.Reasons)}.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.NhaCungCaps.Remove(supplier);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa nhà cung cấp do còn dữ liệu liên quan.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Xóa nhà cung cấp thành công.";
        return RedirectToAction(nameof(Index));
    }

    private static void NormalizeAndValidate(SupplierViewModel model)
    {
        model.TenNhaCungCap = model.TenNhaCungCap.Trim();
        model.NguoiLienHe = string.IsNullOrWhiteSpace(model.NguoiLienHe) ? null : model.NguoiLienHe.Trim();
        model.SoDienThoai = string.IsNullOrWhiteSpace(model.SoDienThoai) ? null : model.SoDienThoai.Trim();
        model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        model.DiaChi = string.IsNullOrWhiteSpace(model.DiaChi) ? null : model.DiaChi.Trim();
    }

    private async Task<(bool HasAny, List<string> Reasons)> GetSupplierReferencesAsync(int supplierId)
    {
        var reasons = new List<string>();

        var productCount = await _context.SanPhams.CountAsync(x => x.MaNhaCungCap == supplierId);
        if (productCount > 0)
            reasons.Add($"{productCount} sản phẩm");

        var receiptCount = await _context.PhieuNhapKhos.CountAsync(x => x.MaNhaCungCap == supplierId);
        if (receiptCount > 0)
            reasons.Add($"{receiptCount} phiếu nhập kho");

        return (reasons.Count > 0, reasons);
    }
}
