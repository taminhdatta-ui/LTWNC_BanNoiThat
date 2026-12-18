using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Website_BánNộiThất.Areas.Admin.Helpers;

public static class SlugHelper
{
    public static string GenerateSlug(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (char c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        var result = builder.ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace('đ', 'd')
            .Replace('Đ', 'd');

        return Regex.Replace(result, @"[^a-z0-9]+", "-").Trim('-');
    }
}
