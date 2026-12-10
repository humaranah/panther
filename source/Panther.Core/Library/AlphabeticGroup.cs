using System.Text;

namespace Panther.Core.Library;

/// <summary>The alphabetic groups of a list ordered by <see cref="TextKey.Sort"/> keys.</summary>
public static class AlphabeticGroup
{
    /// <summary>The group of everything that does not begin with a letter: numbers, symbols, empty names.</summary>
    public const string Other = "#";

    /// <summary>The initial of a sort key, in uppercase, or <see cref="Other"/> if it does not begin with a letter.</summary>
    public static string KeyOf(string sortKey) =>
        sortKey.Length > 0 && Rune.TryGetRuneAt(sortKey, 0, out var first) && Rune.IsLetter(first)
            ? Rune.ToUpperInvariant(first).ToString()
            : Other;

    /// <summary><see cref="Other"/> goes first, and the letters follow in ordinal order.</summary>
    public static int Compare(string left, string right) => (left, right) switch
    {
        (Other, Other) => 0,
        (Other, _) => -1,
        (_, Other) => 1,
        _ => string.CompareOrdinal(left, right),
    };
}
