using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>A wrong equation in the Laplace window shows what is wrong and how to correct it (LWE-010).</summary>
public sealed class LaplaceProblemHintTests
{
    [Theory]
    [InlineData("x' + x = e-t", "Czy chodziło o e^(−t)?")]
    [InlineData("x*x' + x = 0", "Metoda Laplace’a działa dla równań liniowych o stałych współczynnikach")]
    [InlineData("x' + x = tg(t)", "Nie znam funkcji „tg”")]
    public void AWrongEquation_ShowsTheSuggestion(string equation, string fragment)
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = equation;

        Assert.False(form.Solve());

        Assert.Contains(fragment, form.Problem, StringComparison.Ordinal);
    }
}
