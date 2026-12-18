using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>Another theme while the window is open recolours all of it: the equation, the toolbox, the conditions, the solution, the menus.</summary>
public class LaplaceThemeChangeTests
{
    private static readonly Color[] LightColours = [Theme.Light.Bg, Theme.Light.Surface, Theme.Light.Text, Theme.Light.TextMuted, Theme.Light.Border];

    private static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => All(child).Prepend(child));

    private static LaplaceForm Solved()
    {
        var form = new LaplaceForm(Theme.Light);
        _ = form.Handle;
        Assert.True(form.ShowExample("x'' + x = 1(t)"), form.Problem);
        return form;
    }

    [Fact]
    public void ADarkPalette_WhileOpen_LeavesNoLightColourOnAnyControl()
    {
        using LaplaceForm form = Solved();

        form.ApplyPalette(Theme.Dark);

        Control[] stale = [.. All(form).Where(c => LightColours.Contains(c.BackColor) || LightColours.Contains(c.ForeColor))];
        Assert.True(stale.Length == 0, string.Join(", ", stale.Select(c => c.Name + ":" + c.GetType().Name)));
        Assert.Equal(Theme.Dark.Bg, form.BackColor);
    }

    [Fact]
    public void TheEquationField_AndTheConditionFields_PaintInTheNewPalette()
    {
        using LaplaceForm form = Solved();
        Assert.NotEmpty(form.ConditionBoxes);

        form.ApplyPalette(Theme.Dark);

        EquationEditor[] editors = [.. All(form).OfType<EquationEditor>()];
        Assert.True(editors.Length >= 3);
        Assert.All(editors, editor => Assert.Same(Theme.Dark, editor.Palette));
        Assert.All(form.ConditionBoxes, box => Assert.Same(Theme.Dark, box.Palette));
    }

    [Fact]
    public void ConditionFields_MadeAfterTheChange_AreInTheNewPalette()
    {
        using LaplaceForm form = Solved();
        form.ApplyPalette(Theme.Dark);

        form.EquationText = "x''' + x = 0";

        Assert.Equal(3, form.ConditionBoxes.Count);
        Assert.All(form.ConditionBoxes, box => Assert.Same(Theme.Dark, box.Palette));
    }

    [Fact]
    public void TheMenuOfGreekLetters_TakesTheNewPalette()
    {
        using LaplaceForm form = Solved();

        form.ApplyPalette(Theme.Dark);

        Assert.Equal(Theme.Dark.Surface, form.GreekMenu.BackColor);
        Assert.All(form.GreekMenu.Items.Cast<ToolStripItem>(), item => Assert.Equal(Theme.Dark.Text, item.ForeColor));
    }

    [Fact]
    public void FollowingTheSystem_TheWindowChangesWhenWindowsDoes()
    {
        bool dark = false;
        using LaplaceForm form = Solved();
        form.SystemPrefersDark = () => dark;
        form.ThemeChoice = ThemeMode.System;
        Assert.Equal(Theme.Light.Bg, form.Palette.Bg);

        dark = true;
        form.FollowSystemTheme();

        Assert.Equal(Theme.Dark.Bg, form.Palette.Bg);
        Assert.Equal(Theme.Dark.Bg, form.BackColor);
        Assert.Same(form.Palette, form.ConditionBoxes[0].Palette);
    }

    [Fact]
    public void AChosenTheme_DoesNotFollowTheSystem()
    {
        bool dark = false;
        using LaplaceForm form = Solved();
        form.SystemPrefersDark = () => dark;
        form.ThemeChoice = ThemeMode.Light;

        dark = true;
        form.FollowSystemTheme();

        Assert.Equal(Theme.Light.Bg, form.Palette.Bg);
    }
}
