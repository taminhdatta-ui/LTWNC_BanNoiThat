using Admin_BanNoiThat_MVC.Data;
using Admin_BanNoiThat_MVC.Helpers;
using Admin_BanNoiThat_MVC.Models.Entities;
using Admin_BanNoiThat_MVC.ViewModels.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Admin_BanNoiThat_MVC.Controllers;

[Authorize(Roles = "QuanTri")]
public class ProductsController : Controller
{
    private readonly QuanLyNoiThatContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductsController(
        QuanLyNoiThatContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // GET: /Products
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .Include(x => x.HinhAnhSanPhams)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.TenSanPham.Contains(search) ||
                x.MaSku.Contains(search) ||
                x.DuongDan.Contains(search));
        }

        ViewBag.Search = search;
        ViewBag.Total = await _context.SanPhams.CountAsync();
        ViewBag.Active = await _context.SanPhams.CountAsync(x => x.TrangThai == 1);
        ViewBag.Inactive = await _context.SanPhams.CountAsync(x => x.TrangThai != 1);

        var products = await query
            .OrderByDescending(x => x.MaSanPham)
            .ToListAsync();

        return View(products);
    }

    // GET: /Products/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .Include(x => x.HinhAnhSanPhams)
            .FirstOrDefaultAsync(x => x.MaSanPham == id);

        if (product == null) return NotFound();

        return View(product);
    }

    // GET: /Products/Images/5
    public async Task<IActionResult> Images(int? id)
    {
        if (id == null) return NotFound();

        var model = await BuildImagesViewModelAsync(id.Value);
        if (model == null) return NotFound();

        return View(model);
    }

    // POST: /Products/AddImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddImage(ProductImagesViewModel model)
    {
        var product = await _context.SanPhams
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaSanPham == model.MaSanPham);

        if (product == null) return NotFound();

        bool hasFile = model.UploadFile != null && model.UploadFile.Length > 0;
        bool hasUrl = !string.IsNullOrWhiteSpace(model.DuongDanAnh);

        if (!hasFile && !hasUrl)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng chọn file ảnh tải lên hoặc nhập đường dẫn URL.");
        }
        else if (hasFile && hasUrl)
        {
            ModelState.AddModelError(string.Empty, "Chỉ chọn tải file từ máy tính hoặc nhập URL, không nhập đồng thời cả hai.");
        }

        string? resolvedPath = null;
        bool uploadedToDisk = false;

        if (ModelState.IsValid && hasFile)
        {
            if (!ImageUploadHelper.ValidateUploadFile(model.UploadFile!, out var fileError))
                ModelState.AddModelError(nameof(model.UploadFile), fileError!);
        }
        else if (ModelState.IsValid && hasUrl)
        {
            if (!ImageUploadHelper.ValidateImageUrlOrPath(model.DuongDanAnh, out var normalizedUrl, out var urlError))
                ModelState.AddModelError(nameof(model.DuongDanAnh), urlError!);
            else
                resolvedPath = normalizedUrl;
        }

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildImagesViewModelAsync(model.MaSanPham);
            if (invalidModel == null) return NotFound();
            invalidModel.DuongDanAnh = model.DuongDanAnh;
            invalidModel.LaAnhChinh = model.LaAnhChinh;
            invalidModel.ThuTuHienThi = model.ThuTuHienThi;
            return View(nameof(Images), invalidModel);
        }

        if (hasFile)
        {
            resolvedPath = await ImageUploadHelper.SaveProductImageAsync(
                model.UploadFile!,
                _environment.WebRootPath,
                product.MaSku);
            uploadedToDisk = true;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var existingImages = await _context.HinhAnhSanPhams
                .Where(x => x.MaSanPham == model.MaSanPham)
                .ToListAsync();

            bool setAsMain = model.LaAnhChinh || existingImages.Count == 0;

            if (setAsMain)
            {
                var currentMains = existingImages.Where(x => x.LaAnhChinh).ToList();
                if (currentMains.Count > 0)
                {
                    foreach (var img in currentMains)
                        img.LaAnhChinh = false;

                    // Tắt ảnh chính cũ trước khi bật ảnh chính mới để tuân thủ UX_HinhAnhSanPham_AnhChinh_MoiSanPham
                    await _context.SaveChangesAsync();
                }
            }

            _context.HinhAnhSanPhams.Add(new HinhAnhSanPham
            {
                MaSanPham = model.MaSanPham,
                DuongDanAnh = resolvedPath!,
                LaAnhChinh = setAsMain,
                ThuTuHienThi = model.ThuTuHienThi
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            if (uploadedToDisk)
                ImageUploadHelper.DeleteLocalProductImageIfExists(resolvedPath, _environment.WebRootPath);

            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            var errorModel = await BuildImagesViewModelAsync(model.MaSanPham);
            if (errorModel == null) return NotFound();
            return View(nameof(Images), errorModel);
        }

        TempData["Success"] = "Thêm hình ảnh sản phẩm thành công.";
        return RedirectToAction(nameof(Images), new { id = model.MaSanPham });
    }

    // POST: /Products/SetMainImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMainImage(int id, int imageId)
    {
        var targetImage = await _context.HinhAnhSanPhams
            .FirstOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaSanPham == id);

        if (targetImage == null)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh cần đặt làm ảnh chính.";
            return RedirectToAction(nameof(Images), new { id });
        }

        if (targetImage.LaAnhChinh)
        {
            TempData["Success"] = "Hình ảnh này đã là ảnh chính.";
            return RedirectToAction(nameof(Images), new { id });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var currentMains = await _context.HinhAnhSanPhams
                .Where(x => x.MaSanPham == id && x.LaAnhChinh)
                .ToListAsync();

            foreach (var img in currentMains)
                img.LaAnhChinh = false;

            await _context.SaveChangesAsync();

            targetImage.LaAnhChinh = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectToAction(nameof(Images), new { id });
        }

        TempData["Success"] = "Đã cập nhật ảnh chính cho sản phẩm.";
        return RedirectToAction(nameof(Images), new { id });
    }

    // POST: /Products/UpdateImageOrder
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateImageOrder(int id, int imageId, int thuTuHienThi)
    {
        if (thuTuHienThi < 0)
        {
            TempData["Error"] = "Thứ tự hiển thị phải lớn hơn hoặc bằng 0.";
            return RedirectToAction(nameof(Images), new { id });
        }

        var image = await _context.HinhAnhSanPhams
            .FirstOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaSanPham == id);

        if (image == null)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh.";
            return RedirectToAction(nameof(Images), new { id });
        }

        image.ThuTuHienThi = thuTuHienThi;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectToAction(nameof(Images), new { id });
        }

        TempData["Success"] = "Đã cập nhật thứ tự hiển thị hình ảnh.";
        return RedirectToAction(nameof(Images), new { id });
    }

    // POST: /Products/DeleteImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int id, int imageId)
    {
        var image = await _context.HinhAnhSanPhams
            .FirstOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaSanPham == id);

        if (image == null)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh cần xóa.";
            return RedirectToAction(nameof(Images), new { id });
        }

        string deletedPath = image.DuongDanAnh;
        bool wasMain = image.LaAnhChinh;

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.HinhAnhSanPhams.Remove(image);
            await _context.SaveChangesAsync();

            if (wasMain)
            {
                var nextMain = await _context.HinhAnhSanPhams
                    .Where(x => x.MaSanPham == id)
                    .OrderBy(x => x.ThuTuHienThi)
                    .ThenBy(x => x.MaHinhAnh)
                    .FirstOrDefaultAsync();

                if (nextMain != null)
                {
                    nextMain.LaAnhChinh = true;
                    await _context.SaveChangesAsync();
                }
            }

            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectToAction(nameof(Images), new { id });
        }

        bool stillReferenced = await _context.HinhAnhSanPhams
            .AnyAsync(x => x.DuongDanAnh == deletedPath);

        if (!stillReferenced)
            ImageUploadHelper.DeleteLocalProductImageIfExists(deletedPath, _environment.WebRootPath);

        TempData["Success"] = "Đã xóa hình ảnh sản phẩm.";
        return RedirectToAction(nameof(Images), new { id });
    }

    // GET: /Products/Create
    public async Task<IActionResult> Create()
    {
        var model = new ProductViewModel
        {
            BaoHanhThang = 12,
            TrangThai = 1,
            PhanTramGiam = 0
        };

        await LoadSelectLists(model);
        return View(model);
    }

    // POST: /Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductViewModel model)
    {
        await ValidateProductModelAsync(model, currentProductId: null);

        if (!ModelState.IsValid)
        {
            await LoadSelectLists(model);
            return View(model);
        }

        var product = new SanPham
        {
            TenSanPham = model.TenSanPham,
            MaSku = model.MaSku,
            DuongDan = model.DuongDan,
            MaDanhMuc = model.MaDanhMuc,
            MaNhaCungCap = model.MaNhaCungCap,
            ChatLieu = string.IsNullOrWhiteSpace(model.ChatLieu) ? null : model.ChatLieu.Trim(),
            MauSac = string.IsNullOrWhiteSpace(model.MauSac) ? null : model.MauSac.Trim(),
            ChieuDaiCm = model.ChieuDaiCm,
            ChieuRongCm = model.ChieuRongCm,
            ChieuCaoCm = model.ChieuCaoCm,
            CanNangKg = model.CanNangKg,
            BaoHanhThang = model.BaoHanhThang,
            GiaNhap = model.GiaNhap,
            GiaBan = model.GiaBan,
            PhanTramGiam = model.PhanTramGiam,
            TrangThai = model.TrangThai,
            MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim()
        };

        _context.SanPhams.Add(product);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            await LoadSelectLists(model);
            return View(model);
        }

        TempData["Success"] = "Thêm sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Products/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams.FindAsync(id);
        if (product == null) return NotFound();

        var model = new ProductViewModel
        {
            MaSanPham = product.MaSanPham,
            TenSanPham = product.TenSanPham,
            MaSku = product.MaSku,
            DuongDan = product.DuongDan,
            MaDanhMuc = product.MaDanhMuc,
            MaNhaCungCap = product.MaNhaCungCap,
            ChatLieu = product.ChatLieu,
            MauSac = product.MauSac,
            ChieuDaiCm = product.ChieuDaiCm,
            ChieuRongCm = product.ChieuRongCm,
            ChieuCaoCm = product.ChieuCaoCm,
            CanNangKg = product.CanNangKg,
            BaoHanhThang = product.BaoHanhThang,
            GiaNhap = product.GiaNhap,
            GiaBan = product.GiaBan,
            PhanTramGiam = product.PhanTramGiam,
            TrangThai = product.TrangThai,
            MoTa = product.MoTa
        };

        await LoadSelectLists(model);
        return View(model);
    }

    // POST: /Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductViewModel model)
    {
        if (id != model.MaSanPham) return NotFound();

        var product = await _context.SanPhams.FindAsync(id);
        if (product == null) return NotFound();

        await ValidateProductModelAsync(model, currentProductId: id);

        if (!ModelState.IsValid)
        {
            await LoadSelectLists(model);
            return View(model);
        }

        product.TenSanPham = model.TenSanPham;
        product.MaSku = model.MaSku;
        product.DuongDan = model.DuongDan;
        product.MaDanhMuc = model.MaDanhMuc;
        product.MaNhaCungCap = model.MaNhaCungCap;
        product.ChatLieu = string.IsNullOrWhiteSpace(model.ChatLieu) ? null : model.ChatLieu.Trim();
        product.MauSac = string.IsNullOrWhiteSpace(model.MauSac) ? null : model.MauSac.Trim();
        product.ChieuDaiCm = model.ChieuDaiCm;
        product.ChieuRongCm = model.ChieuRongCm;
        product.ChieuCaoCm = model.ChieuCaoCm;
        product.CanNangKg = model.CanNangKg;
        product.BaoHanhThang = model.BaoHanhThang;
        product.GiaNhap = model.GiaNhap;
        product.GiaBan = model.GiaBan;
        product.PhanTramGiam = model.PhanTramGiam;
        product.TrangThai = model.TrangThai;
        product.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();
        product.NgayCapNhat = DateTime.Now;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            await LoadSelectLists(model);
            return View(model);
        }

        TempData["Success"] = "Cập nhật sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Products/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .FirstOrDefaultAsync(x => x.MaSanPham == id);

        if (product == null) return NotFound();

        var refs = await GetProductReferencesAsync(id.Value);
        ViewBag.HasReferences = refs.HasAny;
        ViewBag.ReferenceReasons = refs.Reasons;

        return View(product);
    }

    // POST: /Products/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.SanPhams.FindAsync(id);
        if (product == null) return NotFound();

        var refs = await GetProductReferencesAsync(id);
        if (refs.HasAny)
        {
            TempData["Error"] =
                $"Không thể xóa sản phẩm vì đang có dữ liệu liên quan: {string.Join(", ", refs.Reasons)}.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.SanPhams.Remove(product);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa sản phẩm do còn dữ liệu liên quan trong cơ sở dữ liệu.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Xóa sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProductImagesViewModel?> BuildImagesViewModelAsync(int productId)
    {
        var product = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.HinhAnhSanPhams)
            .FirstOrDefaultAsync(x => x.MaSanPham == productId);

        if (product == null)
            return null;

        var images = product.HinhAnhSanPhams
            .OrderByDescending(x => x.LaAnhChinh)
            .ThenBy(x => x.ThuTuHienThi)
            .ThenBy(x => x.MaHinhAnh)
            .Select(x => new ProductImageItemViewModel
            {
                MaHinhAnh = x.MaHinhAnh,
                DuongDanAnh = x.DuongDanAnh,
                LaAnhChinh = x.LaAnhChinh,
                ThuTuHienThi = x.ThuTuHienThi
            })
            .ToList();

        int nextOrder = images.Count > 0 ? images.Max(x => x.ThuTuHienThi) + 1 : 0;

        return new ProductImagesViewModel
        {
            MaSanPham = product.MaSanPham,
            TenSanPham = product.TenSanPham,
            MaSku = product.MaSku,
            ThuTuHienThi = nextOrder,
            LaAnhChinh = images.Count == 0,
            Images = images
        };
    }

    private async Task ValidateProductModelAsync(ProductViewModel model, int? currentProductId)
    {
        model.TenSanPham = model.TenSanPham.Trim();
        model.MaSku = model.MaSku.Trim();
        model.DuongDan = SlugHelper.GenerateSlug(
            string.IsNullOrWhiteSpace(model.DuongDan)
                ? model.TenSanPham
                : model.DuongDan);

        if (await _context.SanPhams.AnyAsync(x =>
            x.MaSku == model.MaSku && (!currentProductId.HasValue || x.MaSanPham != currentProductId.Value)))
        {
            ModelState.AddModelError(nameof(model.MaSku), "Mã SKU đã tồn tại.");
        }

        if (string.IsNullOrWhiteSpace(model.DuongDan))
        {
            ModelState.AddModelError(
                nameof(model.DuongDan),
                "Không thể tạo đường dẫn hợp lệ. Vui lòng nhập đường dẫn không dấu.");
        }
        else if (await _context.SanPhams.AnyAsync(x =>
            x.DuongDan == model.DuongDan && (!currentProductId.HasValue || x.MaSanPham != currentProductId.Value)))
        {
            ModelState.AddModelError(nameof(model.DuongDan), "Đường dẫn đã tồn tại.");
        }

        if (!await _context.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.MaDanhMuc))
        {
            ModelState.AddModelError(nameof(model.MaDanhMuc), "Danh mục không tồn tại.");
        }

        if (model.MaNhaCungCap.HasValue &&
            !await _context.NhaCungCaps.AnyAsync(x => x.MaNhaCungCap == model.MaNhaCungCap))
        {
            ModelState.AddModelError(nameof(model.MaNhaCungCap), "Nhà cung cấp không tồn tại.");
        }

        if (model.TrangThai is not (0 or 1 or 2))
        {
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái sản phẩm không hợp lệ.");
        }
    }

    private async Task<(bool HasAny, List<string> Reasons)> GetProductReferencesAsync(int productId)
    {
        var reasons = new List<string>();

        if (await _context.ChiTietDonHangs.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Chi tiết đơn hàng");
        if (await _context.ChiTietGioHangs.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Giỏ hàng");
        if (await _context.TonKhos.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Tồn kho");
        if (await _context.ChiTietPhieuNhaps.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Phiếu nhập kho");
        if (await _context.ChiTietPhieuXuats.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Phiếu xuất kho");
        if (await _context.DanhGia.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Đánh giá");
        if (await _context.LichSuTonKhos.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Lịch sử tồn kho");
        if (await _context.HinhAnhSanPhams.AnyAsync(x => x.MaSanPham == productId))
            reasons.Add("Hình ảnh sản phẩm");

        return (reasons.Count > 0, reasons);
    }

    private async Task LoadSelectLists(ProductViewModel model)
    {
        model.DanhSachDanhMuc = await _context.DanhMucs
            .AsNoTracking()
            .OrderBy(x => x.ThuTuHienThi)
            .Select(x => new SelectListItem
            {
                Value = x.MaDanhMuc.ToString(),
                Text = x.TenDanhMuc,
                Selected = x.MaDanhMuc == model.MaDanhMuc
            })
            .ToListAsync();

        model.DanhSachNhaCungCap = await _context.NhaCungCaps
            .AsNoTracking()
            .OrderBy(x => x.MaNhaCungCap)
            .Select(x => new SelectListItem
            {
                Value = x.MaNhaCungCap.ToString(),
                Text = x.TenNhaCungCap,
                Selected = x.MaNhaCungCap == model.MaNhaCungCap
            })
            .ToListAsync();

        model.DanhSachNhaCungCap.Insert(0, new SelectListItem
        {
            Value = "",
            Text = "-- Không chọn nhà cung cấp --"
        });
    }
}
