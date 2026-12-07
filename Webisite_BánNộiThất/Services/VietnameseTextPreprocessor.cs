using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Tiền xử lý văn bản tiếng Việt cho pipeline TF-IDF của ML.NET.
/// Giữ nguyên dấu tiếng Việt để tránh nhầm lẫn ngữ nghĩa (ví dụ: "đèn" và "đen", "bàn" và "bán", "gỗ" và "gõ").
/// </summary>
internal static partial class VietnameseTextPreprocessor
{
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "của", "và", "với", "cho", "từ", "là", "có", "được", "các", "một", "những",
        "trong", "đến", "mang", "lại", "rất", "nơi", "cùng", "khi", "hay", "hoặc",
        "này", "kia", "thêm", "vào", "nên", "để", "như", "về", "tại", "theo",
        "hội", "tụ", "sự", "cảm", "giác", "khám", "phá", "tuyệt", "vời", "hơn",
        "nhất", "cũng", "đã", "đang", "sẽ", "không", "nhiều", "ít", "bằng", "trên",
        "dưới", "qua", "ra", "mà", "thì", "vừa", "tạo", "giúp", "kết", "hợp"
    };

    [GeneratedRegex(@"(\d+)\s*(cm|mm|kg|m)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UnitJoinRegex();

    [GeneratedRegex(@"[^\p{L}\p{Nd}\s]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonWordRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex MultiSpaceRegex();

    /// <summary>
    /// Chuẩn hóa Unicode FormC, chuyển chữ thường tiếng Việt, gộp đơn vị đo, loại ký tự đặc biệt và stop words.
    /// </summary>
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var text = input.Normalize(NormalizationForm.FormC).ToLower(ViCulture);
        text = UnitJoinRegex().Replace(text, "$1$2");
        text = NonWordRegex().Replace(text, " ");
        text = MultiSpaceRegex().Replace(text, " ").Trim();

        if (text.Length == 0)
            return string.Empty;

        var tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var filtered = new List<string>(tokens.Length);
        foreach (var tok in tokens)
        {
            if (StopWords.Contains(tok))
                continue;
            if (tok.Length == 1 && !char.IsDigit(tok[0]))
                continue;
            filtered.Add(tok);
        }

        return string.Join(' ', filtered);
    }

    /// <summary>
    /// Xây dựng ngữ liệu văn bản sản phẩm (lặp tên sản phẩm 2 lần để tăng trọng số tiêu đề khi tính TF-IDF).
    /// </summary>
    public static string BuildProductTextCorpus(string? name, string? categoryName, string? description)
    {
        var normName = Normalize(name);
        var normCat = Normalize(categoryName);
        var normDesc = Normalize(description);

        var parts = new List<string>(4);
        if (!string.IsNullOrEmpty(normName))
        {
            parts.Add(normName);
            parts.Add(normName);
        }
        if (!string.IsNullOrEmpty(normCat))
            parts.Add(normCat);
        if (!string.IsNullOrEmpty(normDesc))
            parts.Add(normDesc);

        return string.Join(' ', parts);
    }

    /// <summary>
    /// Xây dựng ngữ liệu thuộc tính (chất liệu + màu sắc).
    /// </summary>
    public static string BuildAttributeCorpus(string? material, string? color)
    {
        var normMat = Normalize(material);
        var normColor = Normalize(color);

        var parts = new List<string>(2);
        if (!string.IsNullOrEmpty(normMat))
            parts.Add(normMat);
        if (!string.IsNullOrEmpty(normColor))
            parts.Add(normColor);

        return string.Join(' ', parts);
    }
}
