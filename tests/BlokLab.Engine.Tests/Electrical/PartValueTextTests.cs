using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;

namespace BlokLab.Engine.Tests.Electrical;

public sealed class PartValueTextTests
{
    private static readonly ResistorPart R = new("R", 1, 2);
    private static readonly InductorPart L = new("L", 1, 2);
    private static readonly CapacitorPart C = new("C", 1, 2);

    [Theory]
    [InlineData("10", "10")]
    [InlineData("10 Ω", "10")]
    [InlineData("10Ω", "10")]
    [InlineData("10 ohm", "10")]
    [InlineData("4,7 kΩ", "4700")]
    [InlineData("4.7k", "4700")]
    [InlineData("2 MΩ", "2000000")]
    [InlineData("1/2", "1/2")]
    [InlineData("0.5 Ω", "1/2")]
    [InlineData("R", "R")]
    [InlineData("2*R", "2*R")]
    public void AResistorValue_IsReadExactly(string text, string expected)
    {
        Assert.True(PartValueText.TryParse(text, R, out RationalFunction? value, out string? error), error);
        Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected), value));
    }

    [Theory]
    [InlineData("10 mH", "1/100")]
    [InlineData("10m", "1/100")]
    [InlineData("2 H", "2")]
    public void AnInductorValue_UsesHenry(string text, string expected)
    {
        Assert.True(PartValueText.TryParse(text, L, out RationalFunction? value, out string? error), error);
        Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected), value));
    }

    [Theory]
    [InlineData("100 µF", "1/10000")]
    [InlineData("100 uF", "1/10000")]
    [InlineData("47 nF", "47/1000000000")]
    [InlineData("1 pF", "1/1000000000000")]
    public void ACapacitorValue_UsesFarad(string text, string expected)
    {
        Assert.True(PartValueText.TryParse(text, C, out RationalFunction? value, out string? error), error);
        Assert.True(RationalFunction.IsEquivalent(BlockValues.Parse(expected), value));
    }

    [Theory]
    [InlineData("", "Wpisz wartość")]
    [InlineData("10 F", "Jednostką elementu R jest Ω")]
    [InlineData("0", "nie może być równa zero")]
    [InlineData("0 kΩ", "nie może być równa zero")]
    [InlineData("-5", "musi być dodatnia")]
    [InlineData("2 +* 3", "Nie rozumiem wartości")]
    public void AWrongValue_GivesAPolishMessage(string text, string message)
    {
        Assert.False(PartValueText.TryParse(text, R, out RationalFunction? value, out string? error));
        Assert.Null(value);
        Assert.Contains(message, error, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUnits_OfTheParts()
    {
        Assert.Equal("Ω", PartValueText.UnitOf(R));
        Assert.Equal("H", PartValueText.UnitOf(L));
        Assert.Equal("F", PartValueText.UnitOf(C));
        Assert.Equal(string.Empty, PartValueText.UnitOf(new VoltageSourcePart("e", 1, 0)));
    }
}
