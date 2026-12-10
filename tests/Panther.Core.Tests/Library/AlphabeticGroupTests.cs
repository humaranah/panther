using Panther.Core.Library;

namespace Panther.Core.Tests.Library;

public class AlphabeticGroupTests
{
    [Theory]
    [InlineData("ACID LINE", "A")]
    [InlineData("arbol", "A")]
    [InlineData("ÑANDU", "Ñ")]
    [InlineData("zeta", "Z")]
    [InlineData("01 CHARACTER SELECT", "#")]
    [InlineData("[INTRO]", "#")]
    [InlineData("¡HOLA!", "#")]
    [InlineData(" ", "#")]
    [InlineData("", "#")]
    [InlineData("あいうえお", "あ")]
    [InlineData("😀 SMILE", "#")]
    [InlineData("𐐀 DESERET", "𐐀")]
    public void KeyOf_IsTheUppercaseInitialOrHashForAnythingElse(string sortKey, string expected) =>
        Assert.Equal(expected, AlphabeticGroup.KeyOf(sortKey));

    [Fact]
    public void Compare_PutsHashFirstThenOrdinalOrder()
    {
        string[] keys = ["Z", "#", "B", "あ", "A"];

        Assert.Equal(["#", "A", "B", "Z", "あ"], keys.Order(Comparer<string>.Create(AlphabeticGroup.Compare)));
    }
}
