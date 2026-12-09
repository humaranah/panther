using Panther.Core.Library;

namespace Panther.Core.Tests.Library;

public class TextKeyTests
{
    [Theory]
    [InlineData("Canción", "CANCIÓN")]
    [InlineData("  The Night   Cats ", "the night cats")]
    [InlineData("Canción", "Canción")]
    public void Identity_IgnoresCaseSpacingAndUnicodeForm(string left, string right) =>
        Assert.Equal(TextKey.Identity(left), TextKey.Identity(right));

    [Fact]
    public void Identity_KeepsAccents() => Assert.NotEqual(TextKey.Identity("Si"), TextKey.Identity("Sí"));

    [Fact]
    public void Sort_IgnoresAccents()
    {
        string[] titles = ["Zeta", "Árbol", "barco"];

        Assert.Equal(["Árbol", "barco", "Zeta"], titles.OrderBy(TextKey.Sort, StringComparer.Ordinal));
    }
}
