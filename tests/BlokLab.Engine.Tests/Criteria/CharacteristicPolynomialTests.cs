using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Criteria;

namespace BlokLab.Engine.Tests.Criteria;

public class CharacteristicPolynomialTests
{
    private static CharacteristicPolynomial Ok(string text)
    {
        CharacteristicInput input = CharacteristicPolynomial.Parse(text);
        Assert.True(input.IsValid, input.Error);
        return input.Polynomial!;
    }

    [Fact]
    public void ANumericPolynomial_GivesItsCoefficientsFromTheHighestPower()
    {
        CharacteristicPolynomial p = Ok("s^3 + 2s^2 + 3s + 4");

        Assert.Equal(3, p.Degree);
        Assert.True(p.IsNumeric);
        Assert.Equal([1, 2, 3, 4], p.Coefficients.Select(c => (int)c.Terms[0].Coefficient.Numerator));
    }

    [Fact]
    public void AParameter_IsKeptSymbolic()
    {
        CharacteristicPolynomial p = Ok("s^3 + 2s^2 + K*s + 1");

        Assert.False(p.IsNumeric);
        Assert.Equal(["K"], p.Parameters.Select(symbol => symbol.Name));
        Assert.Equal(Polynomial.Of(new Symbol("K")), p.Coefficients[2]);
    }

    [Fact]
    public void NumericDivisions_AreMultipliedThrough()
    {
        CharacteristicPolynomial p = Ok("s^2/2 + 3s/2 + 1");

        Assert.Equal(2, p.Degree);
        Assert.Equal(new BigRational(1, 2), p.Coefficients[0].Terms[0].Coefficient);
    }

    [Fact]
    public void TheDenominatorOfATransfer_IsTaken_AndTheNumeratorIgnored()
    {
        RationalFunction transfer = BlokLab.Engine.Diagrams.BlockValues.Parse("(s + 7)/(s^2 + 3s + 2)");

        CharacteristicInput input = CharacteristicPolynomial.FromTransfer(transfer);

        Assert.Equal(2, input.Polynomial!.Degree);
        Assert.Equal(transfer.Denominator, input.Polynomial.Polynomial);
    }

    [Theory]
    [InlineData("", "Wpisz wielomian")]
    [InlineData("   ", "Wpisz wielomian")]
    [InlineData("5", "nie zawiera zmiennej s")]
    [InlineData("K + 1", "nie zawiera zmiennej s")]
    [InlineData("0", "zerowy")]
    [InlineData("s - s", "zerowy")]
    [InlineData("1/0", "dzielenie przez zero")]
    [InlineData("s^21 + 1", "za wysoki stopień")]
    public void WrongInput_GivesAPolishMessage(string text, string expectedPart)
    {
        CharacteristicInput input = CharacteristicPolynomial.Parse(text);

        Assert.False(input.IsValid);
        Assert.Contains(expectedPart, input.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ATextWithSyntaxErrors_GivesTheParserMessages_NotAnException()
    {
        CharacteristicInput input = CharacteristicPolynomial.Parse("s^2 + * 3");

        Assert.False(input.IsValid);
        Assert.False(string.IsNullOrWhiteSpace(input.Error));
        Assert.DoesNotContain("exception", input.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AVariableInTheDenominator_IsATransferNotAPolynomial()
    {
        // 1/s has the denominator s: its „characteristic polynomial” is s.
        Assert.Equal(1, Ok("1/s").Degree);
    }
}
