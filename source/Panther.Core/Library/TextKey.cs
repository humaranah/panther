using System.Globalization;
using System.Text;

namespace Panther.Core.Library;

/// <summary>Normalized forms of names and titles.</summary>
public static class TextKey
{
    /// <summary>Equal for texts that name the same thing: ignores case, spacing and Unicode form.</summary>
    public static string Identity(string text) => string
        .Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Normalize(NormalizationForm.FormC)
        .ToUpperInvariant();

    /// <summary>Ordinal ordering of these keys ignores case and accents.</summary>
    public static string Sort(string text) => string
        .Concat(Identity(text)
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        .Normalize(NormalizationForm.FormC);
}
