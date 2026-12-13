using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>The „Obwody” window without showing it: the buttons, the names and the solving of a divider.</summary>
public sealed class CircuitsFormTests
{
    [Fact]
    public void TheButtons_AppendElementsWithTheNextFreeNames()
    {
        using var window = new CircuitsForm(Theme.Light);

        Assert.Equal("R1", window.AddElement(CircuitArm.Series, 'R', parallel: false));
        Assert.Equal("L1", window.AddElement(CircuitArm.Series, 'L', parallel: false));
        Assert.Equal("R2", window.AddElement(CircuitArm.Shunt, 'R', parallel: false));
        Assert.Equal("C1", window.AddElement(CircuitArm.Shunt, 'C', parallel: true));

        Assert.Equal("R1 + L1", window.SeriesArm);
        Assert.Equal("R2 || C1", window.ShuntArm);
        Assert.Contains("C1 = 1", window.Values, StringComparison.Ordinal);
        Assert.Equal(6, window.SeriesArmButtons.Count);
        Assert.Equal(6, window.ShuntArmButtons.Count);
    }

    [Fact]
    public void ClickingAButton_AddsTheElement()
    {
        using var window = new CircuitsForm(Theme.Light);

        Click(window.SeriesArmButtons[0]);
        Click(window.ShuntArmButtons[2]);

        Assert.Equal("R1", window.SeriesArm);
        Assert.Equal("C1", window.ShuntArm);
    }

    // PerformClick needs a visible window; the handler is what matters.
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    [Fact]
    public void ARcDivider_GivesTheHandResult()
    {
        using var window = new CircuitsForm(Theme.Light)
        {
            SeriesArm = "R1",
            ShuntArm = "C1",
            Values = "R1 = 2\nC1 = 1/2",
        };

        Assert.True(window.Solve());
        Assert.Contains(window.Texts, text => text.Contains("1/(s + 1)", StringComparison.Ordinal));
    }

    [Fact]
    public void AMistake_GivesAPolishMessage()
    {
        using var window = new CircuitsForm(Theme.Light) { SeriesArm = "R1 +", ShuntArm = "C1" };

        Assert.False(window.Solve());
        Assert.Contains("brakuje nazwy", string.Join(" ", window.LastResult!.Errors), StringComparison.Ordinal);
        Assert.Contains(window.Texts, text => text.Contains("brakuje nazwy", StringComparison.Ordinal));
    }

    [Fact]
    public void ABuiltLadder_MatchesTheHandResult()
    {
        using var window = new CircuitsForm(Theme.Light);
        window.AddElement(CircuitArm.Series, 'R', parallel: false);
        window.AddElement(CircuitArm.Series, 'L', parallel: false);
        window.AddElement(CircuitArm.Shunt, 'C', parallel: false);
        window.Values = "R1 = 2\nL1 = 1\nC1 = 1";

        Assert.True(window.Solve());
        Assert.Contains(window.Texts, text => text.Contains("1/(s^2 + 2*s + 1)", StringComparison.Ordinal));
    }
}
