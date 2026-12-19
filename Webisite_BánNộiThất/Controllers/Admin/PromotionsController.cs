using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Areas.Admin.ViewModels.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class PromotionsController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public PromotionsController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Promotions
    public async Task<IActionResult> Index(
        string? search,
        string? discountType,
        string? statusFilter,
        int page = 1)
    {
        const int pageSize = 10;
        var now = DateTime.Now;

        var query = _context.KhuyenMais
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(x =>
                x.MaCode.Contains(search) ||
                (x.MoTa != null && x.MoTa.Contains(search)));
        }

        if (discountType is "PERCENT" or "AMOUNT")
        {
            query = query.Where(x => x.LoaiGiam == discountType);
        }
        else
        {
            discountType = null;
        }

        switch (statusFilter)
        {
            case "active":
                query = query.Where(x =>
                    x.HoatDong &&
                    x.NgayBatDau <= now &&
                    x.NgayKetThuc >= now &&
                    (!x.GioiHanSuDung.HasValue || x.DaSuDung < x.GioiHanSuDung.Value));
                break;
            case "upcoming":
                query = query.Where(x => x.HoatDong && x.NgayBatDau > now);
                break;
            case "expired":
                query = query.Where(x =>
                    x.HoatDong &&
                    (x.NgayKetThuc < now || (x.GioiHanSuDung.HasValue && x.DaSuDung >= x.GioiHanSuDung.Value)));
                break;
            case "inactive":
                query = query.Where(x => !x.HoatDong);
                break;
            default:
                statusFilter = null;
                break;
        }

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        page = Math.Max(1, page);
        if (totalPages > 0)
            page = Math.Min(page, totalPages);

        var promotions = await query
            .OrderByDescending(x => x.MaKhuyenMai)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.DiscountType = discountType;
        ViewBag.StatusFilter = statusFilter;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;
        ViewBag.Now = now;

        ViewBag.TotalPromotions = await _context.KhuyenMais.CountAsync();
        ViewBag.RunningPromotions = await _context.KhuyenMais.CountAsync(x =>
            x.HoatDong &&
            x.NgayBatDau <= now &&
            x.NgayKetThuc >= now &&
            (!x.GioiHanSuDung.HasValue || x.DaSuDung < x.GioiHanSuDung.Value));
        ViewBag.UpcomingPromotions = await _context.KhuyenMais.CountAsync(x => x.HoatDong && x.NgayBatDau > now);
        ViewBag.InactiveOrExpiredPromotions = await _context.KhuyenMais.CountAsync(x =>
            !x.HoatDong ||
            x.NgayKetThuc < now ||
            (x.GioiHanSuDung.HasValue && x.DaSuDung >= x.GioiHanSuDung.Value));

        return View(promotions);
    }

    // GET: /Promotions/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var promotion = await _context.KhuyenMais
            .AsNoTracking()
            .Include(x => x.DonHangs.OrderByDescending(d => d.NgayTao))
            .FirstOrDefaultAsync(x => x.MaKhuyenMai == id);

        if (promotion == null) return NotFound();

        return View(promotion);
    }

    // GET: /Promotions/Create
    public IActionResult Create()
    {
        var now = DateTime.Now;
        var model = new PromotionViewModel
        {
            LoaiGiam = "PERCENT",
            GiaTriGiam = 10,
            DonToiThieu = 0,
            NgayBatDau = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0),
            NgayKetThuc = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddDays(7),
            HoatDong = true
        };

        return View(model);
    }

    // POST: /Promotions/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PromotionViewModel model)
    {
        await ValidatePromotionModelAsync(model, currentId: null, currentUsedCount: 0);

        if (!ModelState.IsValid)
            return View(model);

        var entity = new KhuyenMai
        {
            MaCode = model.MaCode,
            MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim(),
            LoaiGiam = model.LoaiGiam,
            GiaTriGiam = model.GiaTriGiam,
            GiamToiDa = model.LoaiGiam == "PERCENT" ? model.GiamToiDa : null,
            DonToiThieu = model.DonToiThieu,
            NgayBatDau = TrimSeconds(model.NgayBatDau),
            NgayKetThuc = TrimSeconds(model.NgayKetThuc),
            GioiHanSuDung = model.GioiHanSuDung,
            DaSuDung = 0,
            HoatDong = model.HoatDong
        };

        _context.KhuyenMais.Add(entity);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            return View(model);
        }

        TempData["Success"] = $"Đã tạo mã khuyến mãi {entity.MaCode} thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Promotions/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var promotion = await _context.KhuyenMais.FindAsync(id);
        if (promotion == null) return NotFound();

        var model = new PromotionViewModel
        {
            MaKhuyenMai = promotion.MaKhuyenMai,
            MaCode = promotion.MaCode,
            MoTa = promotion.MoTa,
            LoaiGiam = promotion.LoaiGiam,
            GiaTriGiam = promotion.GiaTriGiam,
            GiamToiDa = promotion.GiamToiDa,
            DonToiThieu = promotion.DonToiThieu,
            NgayBatDau = promotion.NgayBatDau,
            NgayKetThuc = promotion.NgayKetThuc,
            GioiHanSuDung = promotion.GioiHanSuDung,
            DaSuDung = promotion.DaSuDung,
            HoatDong = promotion.HoatDong
        };

        return View(model);
    }

    // POST: /Promotions/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PromotionViewModel model)
    {
        if (id != model.MaKhuyenMai) return NotFound();

        var promotion = await _context.KhuyenMais.FindAsync(id);
        if (promotion == null) return NotFound();

        model.DaSuDung = promotion.DaSuDung;
        await ValidatePromotionModelAsync(model, currentId: id, currentUsedCount: promotion.DaSuDung);

        if (!ModelState.IsValid)
            return View(model);

        promotion.MaCode = model.MaCode;
        promotion.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();
        promotion.LoaiGiam = model.LoaiGiam;
        promotion.GiaTriGiam = model.GiaTriGiam;
        promotion.GiamToiDa = model.LoaiGiam == "PERCENT" ? model.GiamToiDa : null;
        promotion.DonToiThieu = model.DonToiThieu;
        promotion.NgayBatDau = TrimSeconds(model.NgayBatDau);
        promotion.NgayKetThuc = TrimSeconds(model.NgayKetThuc);
        promotion.GioiHanSuDung = model.GioiHanSuDung;
        promotion.HoatDong = model.HoatDong;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            return View(model);
        }

        TempData["Success"] = $"Đã cập nhật khuyến mãi {promotion.MaCode} thành công.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Promotions/ToggleStatus/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id, string? returnUrl = null)
    {
        var promotion = await _context.KhuyenMais.FindAsync(id);
        if (promotion == null)
        {
            TempData["Error"] = "Không tìm thấy chương trình khuyến mãi.";
            return RedirectToAction(nameof(Index));
        }

        promotion.HoatDong = !promotion.HoatDong;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = promotion.HoatDong
            ? $"Đã kích hoạt lại khuyến mãi {promotion.MaCode}."
            : $"Đã ngừng áp dụng khuyến mãi {promotion.MaCode}.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    // GET: /Promotions/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var promotion = await _context.KhuyenMais
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaKhuyenMai == id);

        if (promotion == null) return NotFound();

        int orderCount = await _context.DonHangs.CountAsync(x => x.MaKhuyenMai == id);
        ViewBag.OrderCount = orderCount;
        ViewBag.CanDelete = orderCount == 0;

        return View(promotion);
    }

    // POST: /Promotions/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var promotion = await _context.KhuyenMais.FindAsync(id);
        if (promotion == null) return NotFound();

        int orderCount = await _context.DonHangs.CountAsync(x => x.MaKhuyenMai == id);
        if (orderCount > 0)
        {
            TempData["Error"] =
                $"Không thể xóa mã khuyến mãi {promotion.MaCode} vì đã có {orderCount} đơn hàng áp dụng. Vui lòng sử dụng chức năng Ngừng áp dụng.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.KhuyenMais.Remove(promotion);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa khuyến mãi do đang có dữ liệu liên quan.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = $"Đã xóa mã khuyến mãi {promotion.MaCode} thành công.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidatePromotionModelAsync(
        PromotionViewModel model,
        int? currentId,
        int currentUsedCount)
    {
        model.MaCode = (model.MaCode ?? string.Empty).Trim().ToUpperInvariant();
        model.LoaiGiam = (model.LoaiGiam ?? string.Empty).Trim().ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(model.MaCode) &&
            await _context.KhuyenMais.AnyAsync(x =>
                x.MaCode == model.MaCode && (!currentId.HasValue || x.MaKhuyenMai != currentId.Value)))
        {
            ModelState.AddModelError(nameof(model.MaCode), "Mã khuyến mãi đã tồn tại.");
        }

        if (model.LoaiGiam is not ("PERCENT" or "AMOUNT"))
        {
            ModelState.AddModelError(nameof(model.LoaiGiam), "Loại giảm giá chỉ chấp nhận Phần trăm hoặc Số tiền cố định.");
        }

        if (model.LoaiGiam == "PERCENT" && model.GiaTriGiam > 100)
        {
            ModelState.AddModelError(nameof(model.GiaTriGiam), "Mức giảm theo phần trăm không được vượt quá 100%.");
        }

        if (model.LoaiGiam == "AMOUNT" && model.DonToiThieu > 0 && model.GiaTriGiam > model.DonToiThieu)
        {
            ModelState.AddModelError(nameof(model.GiaTriGiam), "Số tiền giảm cố định không nên vượt quá giá trị đơn tối thiểu.");
        }

        if (TrimSeconds(model.NgayKetThuc) <= TrimSeconds(model.NgayBatDau))
        {
            ModelState.AddModelError(nameof(model.NgayKetThuc), "Thời gian kết thúc phải sau thời gian bắt đầu.");
        }

        if (model.GioiHanSuDung.HasValue && model.GioiHanSuDung.Value < currentUsedCount)
        {
            ModelState.AddModelError(
                nameof(model.GioiHanSuDung),
                $"Giới hạn sử dụng không được nhỏ hơn số lượt đã dùng ({currentUsedCount}).");
        }
    }

    private static DateTime TrimSeconds(DateTime value)
        => new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);
}
