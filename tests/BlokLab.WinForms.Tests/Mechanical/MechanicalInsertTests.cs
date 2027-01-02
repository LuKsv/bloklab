using BlokLab.Editing.Mechanics;
using BlokLab.Engine.Mechanical;
using BlokLab.WinForms.Mechanical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Mechanical;

/// <summary>Inserting parts from the window (MEC-013): the bar, the window of a part, the menu on the drawing; text and drawing change together.</summary>
public sealed class MechanicalInsertTests
{
    private static MechanicalTask Parsed(string text) => MechanicalScript.Parse(text, out _)!;

    [Fact]
    public void TheBar_HasTheFiveParts()
    {
        using MechanicalForm form = new(Theme.Light);

        Assert.Equal([Ui.MechanicalToolMass, Ui.MechanicalToolSpring, Ui.MechanicalToolDamper, Ui.MechanicalToolInput, Ui.MechanicalToolOutput], form.PartsBar.Items.Cast<ToolStripItem>().Select(item => item.Text));
    }

    [Fact]
    public void ASpringBetweenPoints_FromItsWindow_ChangesTheTextAndTheDrawing()
    {
        using MechanicalForm form = new(Theme.Light);
        using MechanicalPartForm window = form.PartWindow(MechanicalPartKind.Spring);
        Assert.Equal("k3", window.PartName);
        Assert.Contains("h1", window.FirstChoices);
        Assert.Contains("0", window.FirstChoices);

        window.First = "h1";
        window.Second = "0";
        window.ValueText = "5";
        Assert.True(window.TryRead(), window.Error);
        form.Apply(window);

        Assert.Contains("k3 h1 0 5", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains(form.Canvas.Drawing!.Links, link => link.Name == "k3");
        Assert.Equal(MechanicalLayout.Of(Parsed(form.ScriptText).System).Links.Length, form.Canvas.Drawing.Links.Length);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.MechanicalAddedFormat, "k3"), form.Status);
    }

    [Fact]
    public void TheWindowOfAPart_ShowsTheUnit_AndRejectsWrongFields_InPolish()
    {
        using MechanicalForm form = new(Theme.Light);
        using MechanicalPartForm damper = form.PartWindow(MechanicalPartKind.Damper);

        Assert.Equal(Ui.MechanicalUnitDamper, MechanicalPartForm.UnitOf(damper.PartName));
        Assert.Equal(Ui.MechanicalUnitMass, MechanicalPartForm.UnitOf("m1"));
        Assert.Equal(Ui.MechanicalUnitSpring, MechanicalPartForm.UnitOf("k1"));

        Assert.False(damper.TryRead());
        Assert.Equal(Ui.MechanicalPartNoPoint, damper.Error);

        damper.First = "h2";
        damper.Second = "h2";
        Assert.False(damper.TryRead());
        Assert.Equal(Ui.MechanicalPartSamePoints, damper.Error);

        damper.Second = "0";
        damper.ValueText = "3 +";
        Assert.False(damper.TryRead());
        Assert.Contains("3 +", damper.Error, StringComparison.Ordinal);

        damper.ValueText = "1/2";
        Assert.True(damper.TryRead());
        Assert.Empty(damper.Error);
    }

    [Fact]
    public void TheValue_IsChanged_FromTheMenuOfThePart()
    {
        using MechanicalForm form = new(Theme.Light) { Size = new Size(1200, 800) };
        form.Show();
        MechanicalLink spring = form.Canvas.Drawing!.Links.Single(link => link.Name == "k2");
        float scale = form.Canvas.DrawingScale;
        Point middle = new((int)((spring.Start.X + spring.End.X) / 2 * scale), (int)((spring.Start.Y + spring.End.Y) / 2 * scale));

        Assert.True(form.OpenPartMenu(middle, show: false));
        Assert.Equal("k2", form.MenuPart);

        using MechanicalPartForm window = form.PartWindow(MechanicalPartKind.Value, form.MenuPart);
        Assert.Equal("k", window.ValueText);
        window.ValueText = "4";
        Assert.True(window.TryRead());
        form.Apply(window);

        Assert.Contains("k2 h2 0 4", form.ScriptText, StringComparison.Ordinal);
        Assert.Contains(form.Canvas.Drawing!.Links, link => link.Name == "k2" && link.Label == "4");
        form.Close();
    }

    [Fact]
    public void Removing_ChangesTheTextAndTheDrawing()
    {
        using MechanicalForm form = new(Theme.Light);

        form.DeletePart("k2");

        Assert.DoesNotContain("k2", form.ScriptText, StringComparison.Ordinal);
        Assert.DoesNotContain(form.Canvas.Drawing!.Links, link => link.Name == "k2");
    }

    [Fact]
    public void TheInputAndTheOutput_ComeFromTheirWindows()
    {
        using MechanicalForm form = new(Theme.Light);
        form.ScriptText = "k1 h 0\nb1 h 0\nm1 h\n";

        using (MechanicalPartForm input = form.PartWindow(MechanicalPartKind.Input))
        {
            input.KindIndex = 2;
            input.First = "h";
            Assert.True(input.TryRead());
            Assert.Equal("F(h)", input.Notation);
            form.Apply(input);
        }

        using (MechanicalPartForm output = form.PartWindow(MechanicalPartKind.Output))
        {
            output.KindIndex = 3;
            Assert.Contains("k1", output.FirstChoices);
            output.First = "b1";
            Assert.True(output.TryRead());
            form.Apply(output);
        }

        MechanicalTask task = Parsed(form.ScriptText);
        Assert.Equal(MechanicalInputKind.Force, task.System.Input!.Kind);
        Assert.Equal(MechanicalOutputKind.Force, task.System.Output!.Kind);
        Assert.True(form.Solve());
    }

    [Fact]
    public void TheAngle_NeedsAnArm()
    {
        using MechanicalForm form = new(Theme.Light);
        using MechanicalPartForm output = form.PartWindow(MechanicalPartKind.Output);

        output.KindIndex = 2;
        output.First = "h2";
        Assert.False(output.TryRead());
        Assert.Equal(Ui.MechanicalPartNoArm, output.Error);

        output.ValueText = "l";
        Assert.True(output.TryRead());
        Assert.Equal("φ(h2, l)", output.Notation);
    }

    [Fact]
    public void AnIncompleteNotation_IsToldInTheStatusBar()
    {
        using MechanicalForm form = new(Theme.Light);
        form.ScriptText = string.Empty;

        _ = form.InsertPart(MechanicalNotation.Spring, "x", "0", null);

        Assert.StartsWith(Ui.MechanicalNotationProblemFormat[..10], form.Status, StringComparison.Ordinal);
    }
}
