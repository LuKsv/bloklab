using BlokLab.WinForms.Accounts;

namespace BlokLab.WinForms.Tests.Accounts;

public class PasswordStrengthTests
{
    [Theory]
    [InlineData("", PasswordStrengthLevel.Empty)]
    [InlineData("abc", PasswordStrengthLevel.Weak)]
    [InlineData("aaaaaaaaaa", PasswordStrengthLevel.Weak)]
    [InlineData("123456", PasswordStrengthLevel.Weak)]
    [InlineData("abcdefgh", PasswordStrengthLevel.Weak)]
    [InlineData("tajnehaslo", PasswordStrengthLevel.Weak)]
    [InlineData("Tajne12", PasswordStrengthLevel.Fair)]
    [InlineData("Tajne-haslo1", PasswordStrengthLevel.Strong)]
    [InlineData("Tajne1ab", PasswordStrengthLevel.Good)]
    public void Evaluate_JudgesLengthAndKindsOfCharacters(string password, PasswordStrengthLevel expected) =>
        Assert.Equal(expected, PasswordStrength.Evaluate(password));

    [Fact]
    public void Fraction_GrowsWithTheLevel_AndEveryLevelHasAWord()
    {
        double previous = -1;
        foreach (PasswordStrengthLevel level in Enum.GetValues<PasswordStrengthLevel>())
        {
            double fraction = PasswordStrength.Fraction(level);
            Assert.True(fraction > previous);
            previous = fraction;
            Assert.Equal(level == PasswordStrengthLevel.Empty, PasswordStrength.Label(level).Length == 0);
        }

        Assert.Equal(1, previous);
    }
}
