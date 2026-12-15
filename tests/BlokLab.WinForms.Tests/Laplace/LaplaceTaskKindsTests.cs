using BlokLab.Engine.Laplace;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The kinds of tasks in the tool panel of the Laplace window (LDZ-003).</summary>
public class LaplaceTaskKindsTests
{
    [Fact]
    public void ThePanel_HasSixSignedKinds_InTheOrderOfTheSection()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.Equal(Enum.GetValues<LaplaceTaskKind>(), form.KindButtons.Select(button => button.Kind));
        Assert.Equal(
            [Ui.LaplaceKindInverse, Ui.LaplaceKindForward, Ui.LaplaceKindEquation, Ui.LaplaceKindSystem, Ui.LaplaceKindConvolution, Ui.LaplaceKindLimits],
            form.KindButtons.Select(button => button.Text));
        Assert.All(form.KindButtons, button =>
        {
            Assert.Same(form.ToolPanel, button.Parent);
            Assert.False(string.IsNullOrWhiteSpace(button.Sign));
        });
    }

    [Fact]
    public void ChoosingAKind_PutsItsTemplate_AndSelectsTheFirstPlaceToFillIn()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        Assert.True(form.ChooseKind(LaplaceTaskKind.Inverse));

        Assert.Equal(Ui.LaplaceTemplateInverse, form.TaskText);
        Assert.Equal(Ui.LaplaceTemplateInverse.IndexOf('…', StringComparison.Ordinal), form.TaskBox.SelectionStart);
        Assert.Equal(Ui.LaplaceTemplatePlaceholder, form.TaskBox.SelectedText);
    }

    [Fact]
    public void ClickingAButton_InsertsTheTemplate()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        form.KindButtons[^1].PerformClick();

        Assert.Equal(Ui.LaplaceTemplateLimits, form.TaskText);
        Assert.Equal(0, form.TaskBox.SelectionStart - "F(s) = ".Length);
    }

    [Fact]
    public void KindsWithoutAnEngine_AreGreyedOut_AndDoNothing()
    {
        using LaplaceForm form = new(Theme.Light);
        form.TaskText = "F(s) = 1/s";

        foreach (LaplaceKindButton button in form.KindButtons.Where(b => !LaplaceForm.AvailableKinds.Contains(b.Kind)))
        {
            Assert.False(button.Enabled);
            Assert.Equal(Ui.LaplaceKindSoonHint, button.AccessibleDescription);
            Assert.False(form.ChooseKind(button.Kind));
        }

        Assert.Equal("F(s) = 1/s", form.TaskText);
        Assert.Contains(form.KindButtons, button => button.Enabled);
    }

    [Fact]
    public void AltDigit_ChoosesTheKind_OfThatPlace()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        Assert.True(form.PressKey(Keys.Alt | Keys.D6));
        Assert.Equal(Ui.LaplaceTemplateLimits, form.TaskText);

        Assert.True(form.PressKey(Keys.Alt | Keys.D1));
        Assert.Equal(Ui.LaplaceTemplateInverse, form.TaskText);

        Assert.True(form.PressKey(Keys.Alt | Keys.D2));
        Assert.Equal(Ui.LaplaceTemplateInverse, form.TaskText);
    }

    [Fact]
    public void EveryTemplate_HasAPlaceToFillIn()
    {
        Assert.All(Enum.GetValues<LaplaceTaskKind>(), kind => Assert.Contains(Ui.LaplaceTemplatePlaceholder, LaplaceForm.TemplateOf(kind), StringComparison.Ordinal));
    }
}
