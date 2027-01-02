using BlokLab.Editing.Circuits;
using BlokLab.Editing.Mechanics;
using BlokLab.Engine.Mechanical;

namespace BlokLab.Editing.Tests.Mechanics;

/// <summary>Changes of the notation made from the window (MEC-013): the text and the drawing change together.</summary>
public sealed class MechanicalNotationTests
{
    private const string Task18 = "# zadanie 18\nk1 h1 h2 k\nk2 h2 0 k\nm h2\nwejście: h1\nwyjście: h2\npolicz: równanie, transmitancja\n";

    private static MechanicalTask Parsed(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out System.Collections.Immutable.ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => error.Message)));
        return task!;
    }

    [Fact]
    public void PartsAndPoints_AreRead_WithTheWallFirst()
    {
        Assert.Equal(["k1", "k2", "m"], MechanicalNotation.PartNames(Task18));
        Assert.Equal(["0", "h1", "h2"], MechanicalNotation.Points(Task18));
    }

    [Fact]
    public void AddingASpring_BetweenPoints_GivesTheFirstFreeName_AndANewLinkInTheDrawing()
    {
        string text = MechanicalNotation.AddPart(Task18, MechanicalNotation.Spring, "h1", "0", "3", out string name);

        Assert.Equal("k3", name);
        Assert.Contains("k3 h1 0 3\r\n", text, StringComparison.Ordinal);
        Assert.StartsWith("# zadanie 18\r\nk1 h1 h2 k\r\nk2 h2 0 k\r\nm h2\r\nk3 h1 0 3\r\nwejście", text, StringComparison.Ordinal);
        MechanicalTask task = Parsed(text);
        Assert.Contains(task.System.Parts, part => part is SpringPart { Name: "k3", Left: "h1", Right: "0" });
        Assert.Contains(MechanicalLayout.Of(task.System).Links, link => link.Name == "k3");
    }

    [Fact]
    public void AddingADamper_AndAMass_WithoutAValue_UsesTheSymbolOfTheName()
    {
        string text = MechanicalNotation.AddPart(Task18, MechanicalNotation.Damper, "h2", "h3", null, out string damper);
        text = MechanicalNotation.AddPart(text, MechanicalNotation.Mass, "h3", null, "", out string mass);

        Assert.Equal(("b1", "m1"), (damper, mass));
        MechanicalTask task = Parsed(text);
        Assert.Contains(task.System.Parts, part => part is DamperPart { Name: "b1" });
        Assert.Contains(task.System.Parts, part => part is MassPart { Name: "m1", At: "h3" });
        Assert.Equal(2, MechanicalLayout.Of(task.System).Boxes.Count(box => box.IsMass));
    }

    [Fact]
    public void AddingToAnEmptyText_PutsThePartFirst()
    {
        string text = MechanicalNotation.AddPart(string.Empty, MechanicalNotation.Spring, "x", "0", null, out string name);

        Assert.Equal("k1 x 0\r\n", text);
        Assert.Equal("k1", name);
    }

    [Fact]
    public void ASpringWithoutTheSecondPoint_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => MechanicalNotation.AddPart(Task18, MechanicalNotation.Spring, "h1", null, null, out _));
    }

    [Fact]
    public void ChangingTheValue_KeepsThePoints_AndRemovesTheOldAssignment()
    {
        string text = MechanicalNotation.SetValue("k1 h1 h2\nk1 = 5\nk2 h2 0 k\nm h2\nwejście: h1\nwyjście: h2\n", "k1", "7");

        Assert.Equal("k1 h1 h2 7\r\nk2 h2 0 k\r\nm h2\r\nwejście: h1\r\nwyjście: h2\r\n", text);
        Assert.Contains(Parsed(text).System.Parts, part => part is SpringPart { Name: "k1" } spring && spring.Value == BlokLab.Algebra.RationalFunction.Constant(7));
    }

    [Fact]
    public void AnEmptyValue_GoesBackToTheSymbol()
    {
        Assert.Contains("m h2\r\n", MechanicalNotation.SetValue(Task18.Replace("m h2", "m h2 2", StringComparison.Ordinal), "m", ""), StringComparison.Ordinal);
    }

    [Fact]
    public void Removing_DeletesTheLine_AndTheDrawingLosesThePart()
    {
        string text = MechanicalNotation.Remove(Task18, "k2");

        Assert.DoesNotContain("k2", text, StringComparison.Ordinal);
        Assert.Contains("# zadanie 18", text, StringComparison.Ordinal);
        Assert.DoesNotContain(MechanicalLayout.Of(Parsed(text).System).Links, link => link.Name == "k2");
    }

    [Fact]
    public void AnUnknownPart_LeavesTheText()
    {
        Assert.Equal(Task18, MechanicalNotation.Remove(Task18, "b7"));
        Assert.Equal(Task18, MechanicalNotation.SetValue(Task18, "b7", "1"));
    }

    [Fact]
    public void TheInputAndTheOutput_AreReplaced_OrAdded()
    {
        string replaced = MechanicalNotation.SetOutput(MechanicalNotation.SetInput(Task18, "F(h2)"), "v(h2)");
        Assert.Contains("wejście: F(h2)\r\nwyjście: v(h2)\r\n", replaced, StringComparison.Ordinal);
        Assert.Equal(MechanicalInputKind.Force, Parsed(replaced).System.Input!.Kind);

        string added = MechanicalNotation.SetOutput(MechanicalNotation.SetInput("k1 x y\nb1 y 0\nx(t) = 1\n", "x"), "y");
        Assert.Equal("k1 x y\r\nb1 y 0\r\nwejście: x\r\nwyjście: y\r\nx(t) = 1\r\n", added);
        Assert.NotNull(Parsed(added).Forcing);
    }

    [Fact]
    public void ThePartUnderThePointer_IsFound()
    {
        MechanicalLayout layout = MechanicalLayout.Of(Parsed(Task18).System);

        foreach (MechanicalLink link in layout.Links)
        {
            LayoutPoint middle = new((link.Start.X + link.End.X) / 2, (link.Start.Y + link.End.Y) / 2);
            Assert.Equal(link.Name, layout.PartAt(middle));
        }

        MechanicalBox mass = layout.Boxes.Single(box => box.IsMass);
        Assert.Equal("m", layout.PartAt(new LayoutPoint(mass.TopLeft.X + (mass.Width / 2), mass.TopLeft.Y + 5)));
        Assert.Null(layout.PartAt(new LayoutPoint(-100, -100)));
    }
}
