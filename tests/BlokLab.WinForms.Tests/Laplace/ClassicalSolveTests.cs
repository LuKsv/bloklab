using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>„Rozwiąż metodą klasyczną” (LRR-011) shows the classical method as cards, with its badge and result.</summary>
public sealed class ClassicalSolveTests
{
    private static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(All(child)));

    [Fact]
    public void TheClassicalMethod_IsShownAsCards()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";

        Assert.True(form.SolveClassical());

        LaplaceStepCard[] cards = [.. All(form).OfType<LaplaceStepCard>()];
        Assert.Equal(form.LastClassical!.Steps.Length, cards.Length);
        Assert.Equal("Równanie charakterystyczne", cards[1].Step.Title);
        Assert.Equal(VerifiedBadge.Text(2), form.VerifiedBadgeText);
        Assert.NotNull(form.PinnedResult);
        Assert.Equal(Ui.LaplaceStatusClassical, form.StatusText);
    }

    [Fact]
    public void AWrongTask_IsNotSolved()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "v'' + = 0";

        Assert.False(form.SolveClassical());
        Assert.Null(form.LastClassical);
    }
}
