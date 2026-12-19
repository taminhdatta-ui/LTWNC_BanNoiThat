using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Chuẩn hóa và kiểm tra đường dẫn hình ảnh sản phẩm, đảm bảo luôn có ảnh thay thế hợp lệ.
/// </summary>
public static class ProductImageHelper
{
    public const string FallbackImageUrl = "/images/products/placeholder.svg";

    public static string ResolveUrl(string? rawPath, string? webRootPath = null)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return FallbackImageUrl;

        var path = rawPath.Trim();
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        if (!path.StartsWith('/'))
            path = "/" + path.TrimStart('~', '/');

        if (!string.IsNullOrEmpty(webRootPath))
        {
            var rel = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(webRootPath, rel);
            if (!File.Exists(fullPath))
                return FallbackImageUrl;
        }

        return path;
    }

    public static string GetMainImage(SanPham? product, string? webRootPath = null)
    {
        if (product == null)
            return FallbackImageUrl;

        var ordered = product.HinhAnhs
            .OrderByDescending(h => h.LaAnhChinh)
            .ThenBy(h => h.ThuTuHienThi)
            .ToList();

        foreach (var img in ordered)
        {
            var resolved = ResolveUrl(img.DuongDanAnh, webRootPath);
            if (!string.Equals(resolved, FallbackImageUrl, StringComparison.OrdinalIgnoreCase))
                return resolved;
        }

        if (!string.IsNullOrWhiteSpace(product.MaSKU))
        {
            var skuPath = $"/images/products/{product.MaSKU}.jpg";
            var resolvedSku = ResolveUrl(skuPath, webRootPath);
            if (!string.Equals(resolvedSku, FallbackImageUrl, StringComparison.OrdinalIgnoreCase))
                return resolvedSku;
        }

        return FallbackImageUrl;
    }

    public static List<string> GetGalleryImages(SanPham? product, string? webRootPath = null)
    {
        var result = new List<string>();
        if (product == null)
        {
            result.Add(FallbackImageUrl);
            return result;
        }

        var ordered = product.HinhAnhs
            .OrderByDescending(h => h.LaAnhChinh)
            .ThenBy(h => h.ThuTuHienThi)
            .ToList();

        foreach (var img in ordered)
        {
            var resolved = ResolveUrl(img.DuongDanAnh, webRootPath);
            if (!string.Equals(resolved, FallbackImageUrl, StringComparison.OrdinalIgnoreCase) &&
                !result.Contains(resolved, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(resolved);
            }
        }

        if (result.Count == 0)
            result.Add(GetMainImage(product, webRootPath));

        return result;
    }

    /// <summary>
    /// Tìm đường dẫn mô hình 3D (.glb / .gltf) được gắn cho sản phẩm hoặc theo MaSKU nếu tồn tại trên đĩa.
    /// </summary>
    public static string? GetModel3DUrl(SanPham? product, string? webRootPath)
    {
        if (product == null || string.IsNullOrEmpty(webRootPath))
            return null;

        var assigned = Product3DModelHelper.GetAssignedModelUrl(product.MaSanPham, webRootPath);
        if (!string.IsNullOrEmpty(assigned))
            return assigned;

        if (string.IsNullOrWhiteSpace(product.MaSKU))
            return null;

        var sku = product.MaSKU.Trim();
        foreach (var ext in new[] { ".glb", ".gltf" })
        {
            var rel3D = Path.Combine(Product3DModelHelper.FolderName, $"{sku}{ext}");
            if (File.Exists(Path.Combine(webRootPath, rel3D)))
                return $"/{Product3DModelHelper.FolderName}/{sku}{ext}";

            var rel = Path.Combine("models", "products", $"{sku}{ext}");
            if (File.Exists(Path.Combine(webRootPath, rel)))
                return $"/models/products/{sku}{ext}";
        }
        return null;
    }
}
