using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class ReviewsController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public ReviewsController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Reviews
    public async Task<IActionResult> Index(
        string? search,
        int? productId,
        byte? rating,
        bool? hienThi,
        int page = 1)
    {
        const int pageSize = 10;

        var query = _context.DanhGia
            .AsNoTracking()
            .Include(x => x.MaSanPhamNavigation)
            .Include(x => x.MaKhachHangNavigation)
                .ThenInclude(k => k.MaNguoiDungNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(x =>
                (x.BinhLuan != null && x.BinhLuan.Contains(search)) ||
                x.MaSanPhamNavigation.TenSanPham.Contains(search) ||
                x.MaSanPhamNavigation.MaSku.Contains(search) ||
                x.MaKhachHangNavigation.MaNguoiDungNavigation.HoTen.Contains(search) ||
                x.MaKhachHangNavigation.MaNguoiDungNavigation.Email.Contains(search));
        }

        if (productId.HasValue && productId.Value > 0)
        {
            query = query.Where(x => x.MaSanPham == productId.Value);
        }
        else
        {
            productId = null;
        }

        if (rating.HasValue && rating.Value is >= 1 and <= 5)
        {
            query = query.Where(x => x.SoSao == rating.Value);
        }
        else
        {
            rating = null;
        }

        if (hienThi.HasValue)
            query = query.Where(x => x.HienThi == hienThi.Value);

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        page = Math.Max(1, page);
        if (totalPages > 0)
            page = Math.Min(page, totalPages);

        var reviews = await query
            .OrderByDescending(x => x.NgayTao)
            .ThenByDescending(x => x.MaDanhGia)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.ProductId = productId;
        ViewBag.Rating = rating;
        ViewBag.HienThi = hienThi;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        ViewBag.Products = await _context.SanPhams
            .AsNoTracking()
            .OrderBy(x => x.TenSanPham)
            .Select(x => new SelectListItem
            {
                Value = x.MaSanPham.ToString(),
                Text = $"{x.TenSanPham} ({x.MaSku})",
                Selected = productId.HasValue && x.MaSanPham == productId.Value
            })
            .ToListAsync();

        ViewBag.TotalReviews = await _context.DanhGia.CountAsync();
        ViewBag.VisibleReviews = await _context.DanhGia.CountAsync(x => x.HienThi);
        ViewBag.HiddenReviews = await _context.DanhGia.CountAsync(x => !x.HienThi);
        ViewBag.AverageRating = await _context.DanhGia.AnyAsync()
            ? await _context.DanhGia.AverageAsync(x => (double)x.SoSao)
            : 0.0;

        return View(reviews);
    }

    // GET: /Reviews/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var review = await _context.DanhGia
            .AsNoTracking()
            .Include(x => x.MaSanPhamNavigation)
                .ThenInclude(p => p.MaDanhMucNavigation)
            .Include(x => x.MaKhachHangNavigation)
                .ThenInclude(k => k.MaNguoiDungNavigation)
            .FirstOrDefaultAsync(x => x.MaDanhGia == id);

        if (review == null) return NotFound();

        return View(review);
    }

    // POST: /Reviews/ToggleVisibility/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVisibility(int id, string? returnUrl = null)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null)
        {
            TempData["Error"] = "Không tìm thấy đánh giá.";
            return RedirectToAction(nameof(Index));
        }

        review.HienThi = !review.HienThi;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = review.HienThi
            ? $"Đã chuyển đánh giá #{review.MaDanhGia} sang trạng thái Hiển thị."
            : $"Đã ẩn đánh giá #{review.MaDanhGia}.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    // GET: /Reviews/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var review = await _context.DanhGia
            .AsNoTracking()
            .Include(x => x.MaSanPhamNavigation)
            .Include(x => x.MaKhachHangNavigation)
                .ThenInclude(k => k.MaNguoiDungNavigation)
            .FirstOrDefaultAsync(x => x.MaDanhGia == id);

        if (review == null) return NotFound();

        return View(review);
    }

    // POST: /Reviews/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null) return NotFound();

        _context.DanhGia.Remove(review);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa đánh giá do ràng buộc dữ liệu.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = $"Đã xóa đánh giá #{id} thành công.";
        return RedirectToAction(nameof(Index));
    }
}
