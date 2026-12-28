using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// Widok → Postać wyniku (LDZ-021): fractions or decimals, no note, „·1(t)” or „t ≥ 0”; only the display changes, and both
/// forms of a result are the same function (checked by their Laplace transforms).
/// </summary>
public sealed class ResultFormTests
{
    // Results whose coefficients have finite decimals, so the decimal form is exact.
    [Theory]
    [InlineData("x'' + 3x' + 2x = 1(t), x(0) = 0, x'(0) = 0")]
    [InlineData("x' + 2x = 1(t), x(0) = 0")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 1")]
    public void BothForms_AreTheSameFunction_ByTheirTransforms(string task)
    {
        using var form = new LaplaceForm(Theme.Light);
        form.EquationText = task;
        Assert.True(form.Solve(), form.Problem);
        MathNode exact = form.PinnedResult!;

        MathNode shown = new ResultDisplay(ResultNumbers.Decimals, ResultDomain.WithStep, '.').Apply(exact);

        Assert.NotEqual(TextFormatter.Format(exact), TextFormatter.Format(shown));
        Assert.True(Transform(exact) == Transform(shown), TextFormatter.Format(exact) + " | " + TextFormatter.Format(shown));
    }

    private static RationalFunction Transform(MathNode result)
    {
        string text = TextFormatter.Format(result);
        string right = text[(text.IndexOf('=', StringComparison.Ordinal) + 1)..].Trim();
        Assert.True(TimeExprParser.TryParse(right, out TimeExpr? function, out var error), $"{right}: {error?.Message}");
        Assert.True(PropertyTransform.TryTransform(function, out DelayedImage? image), right);
        Assert.Equal(BigRational.Zero, image.Delay);
        return image.Function;
    }

    [Fact]
    public void TheDefault_ChangesNothing()
    {
        MathNode node = new MathNode.Equation(new ValueList<MathNode>([new MathNode.Symbol("x"), new MathNode.Number(new BigRational(1, 2))]));

        Assert.Same(node, ResultDisplay.Default.Apply(node));
    }

    [Fact]
    public void TheMenu_ChangesOnlyTheShownResult()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.EquationText = "x' + 2x = 1(t), x(0) = 0";
        Assert.True(form.Solve());
        var solution = form.LastSolution;
        Assert.Equal("x(t) = 1/2 - 1/2*e^(-2*t)", TextFormatter.Format(form.PinnedResult!));
        ToolStripMenuItem[] items = [.. form.ResultFormMenu.DropDownItems.OfType<ToolStripMenuItem>()];

        items.Single(item => item.Text == Ui.LaplaceResultDecimals).PerformClick();
        Assert.Equal("x(t) = 0,5 - 0,5*e^(-2*t)", TextFormatter.Format(form.PinnedResult!));

        items.Single(item => item.Text == Ui.LaplaceResultPositiveTime).PerformClick();
        Assert.EndsWith("t ≥ 0", TextFormatter.Format(form.PinnedResult!), StringComparison.Ordinal);
        Assert.True(items.Single(item => item.Text == Ui.LaplaceResultDecimals).Checked);
        Assert.True(items.Single(item => item.Text == Ui.LaplaceResultPositiveTime).Checked);
        Assert.False(items.Single(item => item.Text == Ui.LaplaceResultPlain).Checked);

        Assert.Same(solution, form.LastSolution);
        Assert.Equal("x(t) = 1/2 - 1/2*e^(-2*t)", TextFormatter.Format(form.LastSolution!.Solution.Result));
        Assert.True(items.Single(item => item.Text == Ui.LaplaceResultComplexForm).Checked);
        Assert.False(items.Single(item => item.Text == Ui.LaplaceResultComplexForm).Enabled);
    }

    [Fact]
    public void TheStep_MultipliesTheWholeRightSide()
    {
        using var form = new LaplaceForm(Theme.Light) { ResultForm = new ResultDisplay(Domain: ResultDomain.WithStep) };
        form.EquationText = "x' + 2x = 1(t), x(0) = 0";
        Assert.True(form.Solve());

        Assert.Equal("x(t) = (1/2 - 1/2*e^(-2*t))*1(t)", TextFormatter.Format(form.PinnedResult!));
    }
}
