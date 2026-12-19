using System.Text.Json;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Quản lý thư mục 3DPicture và ánh xạ file mô hình 3D (.glb/.gltf) cho từng sản phẩm.
/// </summary>
public static class Product3DModelHelper
{
    public const string FolderName = "3DPicture";
    private const string MapFileName = "product-models.json";
    private static readonly object SyncLock = new();
    private static readonly string[] AllowedExtensions = [".glb", ".gltf"];

    public static string GetFolderPath(string webRootPath)
        => Path.Combine(webRootPath, FolderName);

    public static bool IsAllowedExtension(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return AllowedExtensions.Contains(ext);
    }

    public static List<string> GetAvailableFiles(string? webRootPath)
    {
        if (string.IsNullOrWhiteSpace(webRootPath)) return new();
        var dir = GetFolderPath(webRootPath);
        if (!Directory.Exists(dir)) return new();

        return Directory.EnumerateFiles(dir)
            .Where(f => AllowedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Select(Path.GetFileName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n!)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool HasModel3D(int productId, string? sku, string? webRootPath)
    {
        if (string.IsNullOrWhiteSpace(webRootPath))
            return false;

        if (!string.IsNullOrEmpty(GetAssignedModelUrl(productId, webRootPath)))
            return true;

        if (string.IsNullOrWhiteSpace(sku))
            return false;

        var trimmedSku = sku.Trim();
        foreach (var ext in AllowedExtensions)
        {
            if (File.Exists(Path.Combine(GetFolderPath(webRootPath), $"{trimmedSku}{ext}")) ||
                File.Exists(Path.Combine(webRootPath, "models", "products", $"{trimmedSku}{ext}")))
            {
                return true;
            }
        }

        return false;
    }

    public static string? GetAssignedModelUrl(int productId, string? webRootPath)
    {
        if (productId <= 0 || string.IsNullOrWhiteSpace(webRootPath))
            return null;

        var map = ReadMap(webRootPath);
        if (!map.TryGetValue(productId, out var url) || string.IsNullOrWhiteSpace(url))
            return null;

        var rel = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(webRootPath, rel);
        return File.Exists(fullPath) ? url : null;
    }

    public static void SetAssignedModel(int productId, string relativeUrl, string webRootPath)
    {
        if (productId <= 0 || string.IsNullOrWhiteSpace(relativeUrl) || string.IsNullOrWhiteSpace(webRootPath))
            return;

        lock (SyncLock)
        {
            var map = ReadMapInternal(webRootPath);
            map[productId] = relativeUrl.StartsWith('/') ? relativeUrl : "/" + relativeUrl.TrimStart('~', '/');
            WriteMapInternal(webRootPath, map);
        }
    }

    public static void RemoveAssignedModel(int productId, string webRootPath)
    {
        if (productId <= 0 || string.IsNullOrWhiteSpace(webRootPath))
            return;

        lock (SyncLock)
        {
            var map = ReadMapInternal(webRootPath);
            if (map.Remove(productId))
                WriteMapInternal(webRootPath, map);
        }
    }

    public static async Task<string> SaveUploadedFileAsync(IFormFile file, string webRootPath)
    {
        var dir = GetFolderPath(webRootPath);
        Directory.CreateDirectory(dir);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var rawBase = Path.GetFileNameWithoutExtension(file.FileName);
        var safeBase = string.Concat(rawBase.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_')).Trim('_');
        if (string.IsNullOrWhiteSpace(safeBase))
            safeBase = "model3d";

        var fileName = $"{safeBase}{ext}";
        var fullPath = Path.Combine(dir, fileName);
        if (File.Exists(fullPath))
        {
            fileName = $"{safeBase}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
            fullPath = Path.Combine(dir, fileName);
        }

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/{FolderName}/{fileName}";
    }

    private static Dictionary<int, string> ReadMap(string webRootPath)
    {
        lock (SyncLock)
        {
            return ReadMapInternal(webRootPath);
        }
    }

    private static Dictionary<int, string> ReadMapInternal(string webRootPath)
    {
        var mapPath = Path.Combine(GetFolderPath(webRootPath), MapFileName);
        if (!File.Exists(mapPath))
            return new Dictionary<int, string>();

        try
        {
            var json = File.ReadAllText(mapPath);
            var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (raw == null) return new Dictionary<int, string>();

            var result = new Dictionary<int, string>();
            foreach (var kv in raw)
            {
                if (int.TryParse(kv.Key, out var id) && !string.IsNullOrWhiteSpace(kv.Value))
                    result[id] = kv.Value;
            }
            return result;
        }
        catch
        {
            return new Dictionary<int, string>();
        }
    }

    private static void WriteMapInternal(string webRootPath, Dictionary<int, string> map)
    {
        var dir = GetFolderPath(webRootPath);
        Directory.CreateDirectory(dir);
        var mapPath = Path.Combine(dir, MapFileName);

        var serializable = map.ToDictionary(k => k.Key.ToString(), v => v.Value);
        var json = JsonSerializer.Serialize(serializable, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(mapPath, json);
    }
}
