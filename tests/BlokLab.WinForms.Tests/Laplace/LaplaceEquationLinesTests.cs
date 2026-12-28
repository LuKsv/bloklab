using BlokLab.Algebra.Display;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// Several lines in the equation field (LDZ-036): Shift+Enter starts a new line, Enter still solves, the field grows, the
/// preview shows the equations one under another, and a system in lines gives the result of the one after semicolons.
/// </summary>
public sealed class LaplaceEquationLinesTests
{
    private const string WithSemicolons = "x' = -x + y; y' = x - y + 1; x(0) = 1; y(0) = 0";

    private const string InLines = "x' = -x + y\ny' = x - y + 1\nx(0) = 1, y(0) = 0";

    [Fact]
    public void ASystemInTwoLines_GivesTheResultOfTheOneAfterSemicolons()
    {
        using var semicolons = new LaplaceForm(Theme.Light) { EquationText = WithSemicolons };
        using var lines = new LaplaceForm(Theme.Light) { EquationText = InLines };

        Assert.True(semicolons.Solve(), semicolons.Problem);
        Assert.True(lines.Solve(), lines.Problem);

        Assert.Equal(3, lines.EquationBox.Document.LineCount);
        Assert.Equal(TextFormatter.Format(semicolons.LastSystem!.Result), TextFormatter.Format(lines.LastSystem!.Result));
    }

    [Fact]
    public void ShiftEnter_StartsALine_AndEnterSolves()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.Show();
        form.EquationBox.Focus();
        form.EquationBox.Document.TypeText("x' = -x + y");
        int oneLine = form.EquationBox.Height;

        form.EquationBox.PressKey(Keys.Shift | Keys.Enter);
        form.EquationBox.Document.TypeText("y' = x - y + 1");

        Assert.Null(form.LastSystem);
        Assert.Equal(2, form.EquationBox.Document.LineCount);
        Assert.True(form.EquationBox.Height > oneLine, $"{form.EquationBox.Height} > {oneLine}");
        Assert.Equal(2, form.SystemPreview.Count);
        Assert.Equal("x′ + x − y = 0", UnicodeFormatter.Format(form.SystemPreview[0]));

        form.EquationBox.PressKey(Keys.Enter);

        Assert.NotNull(form.LastSystem);
        Assert.Equal(2, form.EquationBox.Document.LineCount);
    }

    [Fact]
    public void AConditionInTheNextLine_GoesToItsField()
    {
        using var form = new LaplaceForm(Theme.Light) { EquationText = "x' + x = 1\nx(0) = 2" };

        Assert.True(form.Solve(), form.Problem);

        Assert.Equal("x' + x = 1", form.EquationText);
        Assert.Empty(form.SystemPreview);
        Assert.Contains("x(t)", TextFormatter.Format(form.LastSolution!.Solution.Result), StringComparison.Ordinal);
    }
}
