namespace Website_BánNộiThất.Areas.Admin.Helpers;

public static class ImageUploadHelper
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    public static bool ValidateUploadFile(IFormFile file, out string? errorMessage)
    {
        errorMessage = null;

        if (file.Length <= 0)
        {
            errorMessage = "File ảnh rỗng, vui lòng chọn file khác.";
            return false;
        }

        if (file.Length > MaxFileSizeBytes)
        {
            errorMessage = "Dung lượng ảnh vượt quá giới hạn 5 MB.";
            return false;
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            errorMessage = "Chỉ cho phép tải lên ảnh định dạng .jpg, .jpeg, .png hoặc .webp.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(file.ContentType) || !AllowedMimeTypes.Contains(file.ContentType))
        {
            errorMessage = "Loại MIME của file không hợp lệ.";
            return false;
        }

        if (!HasValidImageSignature(file, ext))
        {
            errorMessage = "Nội dung file không khớp với định dạng ảnh hợp lệ.";
            return false;
        }

        return true;
    }

    public static bool ValidateImageUrlOrPath(string? input, out string normalizedPath, out string? errorMessage)
    {
        normalizedPath = (input ?? string.Empty).Trim();
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(normalizedPath))
        {
            errorMessage = "Vui lòng chọn file tải lên hoặc nhập đường dẫn ảnh.";
            return false;
        }

        if (normalizedPath.Length > 500)
        {
            errorMessage = "Đường dẫn ảnh tối đa 500 ký tự.";
            return false;
        }

        if (normalizedPath.Contains("..") ||
            normalizedPath.Contains('\\') ||
            normalizedPath.StartsWith("//") ||
            normalizedPath.Any(char.IsWhiteSpace))
        {
            errorMessage = "Đường dẫn ảnh không hợp lệ (không chứa khoảng trắng, '..' hoặc '\\').";
            return false;
        }

        if (normalizedPath.Any(c => c < 32 || c > 126))
        {
            errorMessage = "Đường dẫn ảnh chỉ được chứa ký tự ASCII hợp lệ.";
            return false;
        }

        if (normalizedPath.StartsWith('/'))
            return true;

        if (Uri.TryCreate(normalizedPath, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return true;
        }

        errorMessage = "Đường dẫn ảnh phải bắt đầu bằng '/', 'http://' hoặc 'https://'.";
        return false;
    }

    public static async Task<string> SaveProductImageAsync(
        IFormFile file,
        string webRootPath,
        string? skuPrefix)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var safePrefix = SlugHelper.GenerateSlug(skuPrefix);
        if (string.IsNullOrWhiteSpace(safePrefix))
            safePrefix = "sp";

        var folderPath = Path.Combine(webRootPath, "images", "products");
        Directory.CreateDirectory(folderPath);

        var fileName = $"{safePrefix}-{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folderPath, fileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }

    public static void DeleteLocalProductImageIfExists(string? relativePath, string webRootPath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) ||
            !relativePath.StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var productsFolder = Path.GetFullPath(Path.Combine(webRootPath, "images", "products"));
        var relativeTrimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(webRootPath, relativeTrimmed));

        if (!fullPath.StartsWith(productsFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static bool HasValidImageSignature(IFormFile file, string ext)
    {
        Span<byte> header = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        int bytesRead = stream.Read(header);

        return ext.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => bytesRead >= 12 &&
                       header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                       header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }
}
