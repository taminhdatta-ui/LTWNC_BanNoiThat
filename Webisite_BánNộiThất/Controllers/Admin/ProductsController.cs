using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Areas.Admin.ViewModels.Products;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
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

        var model = await BuildImagesViewModelAsync(id.Value, returnTo: "Images");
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

        string returnTo = NormalizeReturnTo(model.ReturnTo);
        bool hasFile = model.UploadFile != null;
        bool hasUrl = !string.IsNullOrWhiteSpace(model.DuongDanAnh);

        if (!hasFile && !hasUrl)
        {
            ModelState.AddModelError("ImageForm", "Vui lòng chọn file ảnh tải lên hoặc nhập đường dẫn URL.");
        }
        else if (hasFile && hasUrl)
        {
            ModelState.AddModelError("ImageForm", "Chỉ chọn tải file từ máy tính hoặc nhập URL, không nhập đồng thời cả hai.");
        }

        string? resolvedPath = null;
        bool uploadedToDisk = false;
        string webRootPath = GetWebRootPath();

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
            return await RenderInvalidAddImageViewAsync(product, model, returnTo);

        if (hasFile)
        {
            resolvedPath = await ImageUploadHelper.SaveProductImageAsync(
                model.UploadFile!,
                webRootPath,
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
                ImageUploadHelper.DeleteLocalProductImageIfExists(resolvedPath, webRootPath);

            ModelState.AddModelError("ImageForm", DbExceptionHelper.GetFriendlyMessage(ex));
            return await RenderInvalidAddImageViewAsync(product, model, returnTo);
        }

        TempData["Success"] = "Thêm hình ảnh sản phẩm thành công.";
        return RedirectAfterImageAction(model.MaSanPham, returnTo);
    }

    // POST: /Products/SaveModel3D
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(104_857_600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
    public async Task<IActionResult> SaveModel3D(
        int maSanPham,
        string? selectedFile,
        IFormFile? upload3DFile,
        string? returnTo = null)
    {
        var product = await _context.SanPhams
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaSanPham == maSanPham);

        if (product == null) return NotFound();

        string normalizedReturn = NormalizeReturnTo(returnTo);
        string webRootPath = GetWebRootPath();

        if (upload3DFile != null && upload3DFile.Length > 0)
        {
            if (!Product3DModelHelper.IsAllowedExtension(upload3DFile.FileName))
            {
                TempData["Error"] = "Chỉ hỗ trợ file mô hình 3D định dạng .glb hoặc .gltf.";
                return RedirectAfterModel3DAction(maSanPham, normalizedReturn);
            }

            if (upload3DFile.Length > 100 * 1024 * 1024)
            {
                TempData["Error"] = "File 3D vượt quá dung lượng tối đa 100 MB.";
                return RedirectAfterModel3DAction(maSanPham, normalizedReturn);
            }

            var savedUrl = await Product3DModelHelper.SaveUploadedFileAsync(upload3DFile, webRootPath);
            Product3DModelHelper.SetAssignedModel(maSanPham, savedUrl, webRootPath);
            TempData["Success"] = "Đã tải lên và gắn mô hình 3D vào thư mục 3DPicture.";
            return RedirectAfterModel3DAction(maSanPham, normalizedReturn);
        }

        if (!string.IsNullOrWhiteSpace(selectedFile))
        {
            var safeFileName = Path.GetFileName(selectedFile.Trim());
            var fullPath = Path.Combine(Product3DModelHelper.GetFolderPath(webRootPath), safeFileName);
            if (!Product3DModelHelper.IsAllowedExtension(safeFileName) || !System.IO.File.Exists(fullPath))
            {
                TempData["Error"] = "File 3D được chọn không tồn tại trong thư mục 3DPicture.";
                return RedirectAfterModel3DAction(maSanPham, normalizedReturn);
            }

            Product3DModelHelper.SetAssignedModel(maSanPham, $"/{Product3DModelHelper.FolderName}/{safeFileName}", webRootPath);
            TempData["Success"] = $"Đã gắn mô hình 3D ({safeFileName}) cho sản phẩm.";
            return RedirectAfterModel3DAction(maSanPham, normalizedReturn);
        }

        TempData["Error"] = "Vui lòng chọn file 3D từ thư mục 3DPicture hoặc tải lên file .glb/.gltf mới.";
        return RedirectAfterModel3DAction(maSanPham, normalizedReturn);
    }

    // POST: /Products/RemoveModel3D
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveModel3D(int id, string? returnTo = null)
    {
        var exists = await _context.SanPhams.AnyAsync(x => x.MaSanPham == id);
        if (!exists) return NotFound();

        Product3DModelHelper.RemoveAssignedModel(id, GetWebRootPath());
        TempData["Success"] = "Đã gỡ mô hình 3D khỏi sản phẩm.";
        return RedirectAfterModel3DAction(id, NormalizeReturnTo(returnTo));
    }

    // POST: /Products/SetMainImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMainImage(int id, int imageId, string? returnTo = null)
    {
        var targetImage = await _context.HinhAnhSanPhams
            .FirstOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaSanPham == id);

        if (targetImage == null)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh cần đặt làm ảnh chính.";
            return RedirectAfterImageAction(id, returnTo);
        }

        if (targetImage.LaAnhChinh)
        {
            TempData["Success"] = "Hình ảnh này đã là ảnh chính.";
            return RedirectAfterImageAction(id, returnTo);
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
            return RedirectAfterImageAction(id, returnTo);
        }

        TempData["Success"] = "Đã cập nhật ảnh chính cho sản phẩm.";
        return RedirectAfterImageAction(id, returnTo);
    }

    // POST: /Products/UpdateImageOrder
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateImageOrder(int id, int imageId, int thuTuHienThi, string? returnTo = null)
    {
        if (thuTuHienThi < 0)
        {
            TempData["Error"] = "Thứ tự hiển thị phải lớn hơn hoặc bằng 0.";
            return RedirectAfterImageAction(id, returnTo);
        }

        var image = await _context.HinhAnhSanPhams
            .FirstOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaSanPham == id);

        if (image == null)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh.";
            return RedirectAfterImageAction(id, returnTo);
        }

        image.ThuTuHienThi = thuTuHienThi;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectAfterImageAction(id, returnTo);
        }

        TempData["Success"] = "Đã cập nhật thứ tự hiển thị hình ảnh.";
        return RedirectAfterImageAction(id, returnTo);
    }

    // POST: /Products/MoveImageOrder
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveImageOrder(int id, int imageId, string direction, string? returnTo = null)
    {
        if (direction is not ("up" or "down"))
        {
            TempData["Error"] = "Hướng sắp xếp không hợp lệ.";
            return RedirectAfterImageAction(id, returnTo);
        }

        var images = await _context.HinhAnhSanPhams
            .Where(x => x.MaSanPham == id)
            .OrderBy(x => x.ThuTuHienThi)
            .ThenByDescending(x => x.LaAnhChinh)
            .ThenBy(x => x.MaHinhAnh)
            .ToListAsync();

        int currentIndex = images.FindIndex(x => x.MaHinhAnh == imageId);
        if (currentIndex < 0)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh cần sắp xếp.";
            return RedirectAfterImageAction(id, returnTo);
        }

        int targetIndex = direction == "up" ? currentIndex - 1 : currentIndex + 1;
        if (targetIndex < 0 || targetIndex >= images.Count)
            return RedirectAfterImageAction(id, returnTo);

        for (int i = 0; i < images.Count; i++)
            images[i].ThuTuHienThi = i;

        (images[currentIndex].ThuTuHienThi, images[targetIndex].ThuTuHienThi) =
            (images[targetIndex].ThuTuHienThi, images[currentIndex].ThuTuHienThi);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(ex);
            return RedirectAfterImageAction(id, returnTo);
        }

        TempData["Success"] = "Đã sắp xếp lại thứ tự hiển thị hình ảnh.";
        return RedirectAfterImageAction(id, returnTo);
    }

    // POST: /Products/DeleteImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int id, int imageId, string? returnTo = null)
    {
        var image = await _context.HinhAnhSanPhams
            .FirstOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaSanPham == id);

        if (image == null)
        {
            TempData["Error"] = "Không tìm thấy hình ảnh cần xóa.";
            return RedirectAfterImageAction(id, returnTo);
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
            return RedirectAfterImageAction(id, returnTo);
        }

        bool stillReferenced =
            await _context.HinhAnhSanPhams.AnyAsync(x => x.DuongDanAnh == deletedPath) ||
            await _context.DanhMucs.AnyAsync(x => x.DuongDanAnh == deletedPath);

        if (!stillReferenced)
            ImageUploadHelper.DeleteLocalProductImageIfExists(deletedPath, GetWebRootPath());

        TempData["Success"] = "Đã xóa hình ảnh sản phẩm.";
        return RedirectAfterImageAction(id, returnTo);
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

        var model = await BuildProductEditViewModelAsync(product);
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
            model.ImageManager = await BuildImagesViewModelAsync(id, returnTo: "Edit") ?? new ProductImagesViewModel();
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
            model.ImageManager = await BuildImagesViewModelAsync(id, returnTo: "Edit") ?? new ProductImagesViewModel();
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

    private async Task<ProductImagesViewModel?> BuildImagesViewModelAsync(int productId, string returnTo = "Edit")
    {
        var product = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.HinhAnhSanPhams)
            .FirstOrDefaultAsync(x => x.MaSanPham == productId);

        if (product == null)
            return null;

        var images = product.HinhAnhSanPhams
            .OrderBy(x => x.ThuTuHienThi)
            .ThenByDescending(x => x.LaAnhChinh)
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
        string webRootPath = GetWebRootPath();
        string? model3DUrl = Product3DModelHelper.GetAssignedModelUrl(product.MaSanPham, webRootPath);
        if (string.IsNullOrEmpty(model3DUrl) && !string.IsNullOrWhiteSpace(product.MaSku))
        {
            var sku = product.MaSku.Trim();
            foreach (var ext in new[] { ".glb", ".gltf" })
            {
                if (System.IO.File.Exists(Path.Combine(Product3DModelHelper.GetFolderPath(webRootPath), $"{sku}{ext}")))
                {
                    model3DUrl = $"/{Product3DModelHelper.FolderName}/{sku}{ext}";
                    break;
                }
                if (System.IO.File.Exists(Path.Combine(webRootPath, "models", "products", $"{sku}{ext}")))
                {
                    model3DUrl = $"/models/products/{sku}{ext}";
                    break;
                }
            }
        }

        return new ProductImagesViewModel
        {
            MaSanPham = product.MaSanPham,
            TenSanPham = product.TenSanPham,
            MaSku = product.MaSku,
            ThuTuHienThi = nextOrder,
            LaAnhChinh = images.Count == 0,
            ReturnTo = NormalizeReturnTo(returnTo),
            Model3DUrl = model3DUrl,
            Available3DFiles = Product3DModelHelper.GetAvailableFiles(webRootPath),
            Images = images
        };
    }

    private async Task<ProductViewModel> BuildProductEditViewModelAsync(
        SanPham product,
        ProductImagesViewModel? overrideImageManager = null)
    {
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
        model.ImageManager = overrideImageManager
            ?? await BuildImagesViewModelAsync(product.MaSanPham, returnTo: "Edit")
            ?? new ProductImagesViewModel { MaSanPham = product.MaSanPham, ReturnTo = "Edit" };

        return model;
    }

    private async Task<IActionResult> RenderInvalidAddImageViewAsync(
        SanPham product,
        ProductImagesViewModel submittedModel,
        string returnTo)
    {
        var invalidImageModel = await BuildImagesViewModelAsync(product.MaSanPham, returnTo);
        if (invalidImageModel == null) return NotFound();

        invalidImageModel.DuongDanAnh = submittedModel.DuongDanAnh;
        invalidImageModel.LaAnhChinh = submittedModel.LaAnhChinh;
        invalidImageModel.ThuTuHienThi = submittedModel.ThuTuHienThi;
        invalidImageModel.ReturnTo = returnTo;

        if (string.Equals(returnTo, "Images", StringComparison.OrdinalIgnoreCase))
            return View(nameof(Images), invalidImageModel);

        ViewBag.ScrollToImages = true;
        var editModel = await BuildProductEditViewModelAsync(product, invalidImageModel);
        return View(nameof(Edit), editModel);
    }

    private IActionResult RedirectAfterImageAction(int productId, string? returnTo)
    {
        if (string.Equals(returnTo, "Images", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction(nameof(Images), new { id = productId });

        return RedirectToAction(nameof(Edit), "Products", new { id = productId }, "product-images-section");
    }

    private IActionResult RedirectAfterModel3DAction(int productId, string? returnTo)
    {
        if (string.Equals(returnTo, "Images", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction(nameof(Images), "Products", new { id = productId }, "product-3d-section");

        return RedirectToAction(nameof(Edit), "Products", new { id = productId }, "product-3d-section");
    }

    private static string NormalizeReturnTo(string? returnTo) =>
        string.Equals(returnTo, "Images", StringComparison.OrdinalIgnoreCase) ? "Images" : "Edit";

    private string GetWebRootPath() =>
        _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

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
