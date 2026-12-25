using System.Collections.Immutable;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;

namespace BlokLab.Editing.Tests.Circuits;

public sealed class CircuitEditorTests
{
    private static CircuitTask Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    private static string Lines(Circuit circuit) =>
        string.Join("\n", circuit.Parts.Select(part => $"{part.Name} {part.Plus} {part.Minus}"));

    /// <summary>Draws task 2 the way a student does: source, resistor, capacitor, ground, four wires.</summary>
    private static CircuitEditor DrawTask2()
    {
        CircuitEditor editor = new();
        editor.Place(EditorPartKind.VoltageSource, new(100, 200));
        editor.Place(EditorPartKind.Resistor, new(200, 120));
        editor.Place(EditorPartKind.Capacitor, new(300, 200));
        editor.RotateSelection();
        editor.Place(EditorPartKind.Ground, new(200, 300));
        Assert.True(editor.Connect(new("e1", 0), new("R1", 0)));
        Assert.True(editor.Connect(new("R1", 1), new("C1", 0)));
        Assert.True(editor.Connect(new("e1", 1), new("G1", 0)));
        Assert.True(editor.Connect(new("C1", 1), new("G1", 0)));
        editor.SetOutput(CircuitOutput.VoltageOf("C1"));
        return editor;
    }

    [Theory]
    [InlineData(CircuitLayoutTests.Task2)]
    [InlineData(CircuitLayoutTests.Task3)]
    [InlineData(CircuitLayoutTests.Task4)]
    [InlineData(CircuitLayoutTests.Task5)]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2")]
    [InlineData("e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)")]
    [InlineData("e 1 0\nR1 1 2\nR2 1 2\nC 2 0\nwyjście: uC")]
    [InlineData("e 1 0\nR1 1 2\nR2 2 3\nR3 1 3\nR4 3 0\nC 2 0\nwyjście: i(R4)")]
    [InlineData("j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: uC1")]
    [InlineData("e 1 0\nR 1 2 2\nC 2 0 1/2\ne(t) = 1(t)\nuC(0) = 1\nwyjście: uC\npolicz: odpowiedź")]
    public void TextToSketchToText_KeepsTheTask(string script)
    {
        CircuitTask task = Parse(script);

        CircuitSketch sketch = CircuitSketch.Of(task);
        CircuitTask back = sketch.ToTask();

        Assert.Equal(Lines(task.Circuit), Lines(back.Circuit));
        Assert.Equal(task.Circuit.Output, back.Circuit.Output);
        Assert.Equal(CircuitScript.Print(task), CircuitScript.Print(back));
    }

    [Fact]
    public void DrawingTask2_GivesTheSameTextAsWritingIt()
    {
        CircuitEditor editor = DrawTask2();

        Assert.Equal(CircuitScript.Print(Parse("e1 1 0\nR1 1 2\nC1 2 0\nwyjście: uC1")), editor.Text);
        Assert.NotNull(CircuitScript.Parse(editor.Text, out _));
    }

    [Fact]
    public void TheDrawnWires_RunAtRightAngles_AndNotThroughParts()
    {
        CircuitEditor editor = DrawTask2();

        Assert.All(editor.Sketch.Wires, wire => Assert.True(wire.From.X == wire.To.X || wire.From.Y == wire.To.Y));
        Assert.All(editor.Sketch.Wires, wire => Assert.DoesNotContain(editor.Sketch.Elements, element => element.IsCrossedBy(wire.From, wire.To)));
    }

    [Fact]
    public void Place_SnapsToTheGrid_AndNamesTheParts()
    {
        CircuitEditor editor = new();

        Assert.Equal("R1", editor.Place(EditorPartKind.Resistor, new(103, 47)));
        Assert.Equal("R2", editor.Place(EditorPartKind.Resistor, new(200, 50)));
        Assert.Equal("L1", editor.Place(EditorPartKind.Inductor, new(300, 50)));
        Assert.Equal("j1", editor.Place(EditorPartKind.CurrentSource, new(400, 50)));

        Assert.Equal(new LayoutPoint(100, 50), editor.Sketch.Find("R1")!.Center);
        Assert.Equal(["j1"], editor.SelectedElements);
        Assert.IsType<CurrentSourcePart>(((SketchPart)editor.Sketch.Find("j1")!).Part);
    }

    [Fact]
    public void Rotate_TurnsAQuarter_AndTheWireFollows()
    {
        CircuitEditor editor = new();
        editor.Place(EditorPartKind.Resistor, new(100, 100));
        editor.Place(EditorPartKind.Capacitor, new(300, 100));
        editor.Connect(new("R1", 1), new("C1", 0));
        editor.Select(["C1"], []);

        editor.RotateSelection();

        SketchPart c = (SketchPart)editor.Sketch.Find("C1")!;
        Assert.Equal(1, c.Rotation);
        Assert.Equal(new LayoutPoint(300, 70), c.Plus);
        Assert.Equal(editor.Sketch.NodeAt(c.Plus), editor.Sketch.NodeAt(((SketchPart)editor.Sketch.Find("R1")!).Minus));
        Assert.All(editor.Sketch.Wires, wire => Assert.True(wire.From.X == wire.To.X || wire.From.Y == wire.To.Y));
    }

    [Fact]
    public void FourTurns_GiveTheSamePart()
    {
        CircuitEditor editor = new();
        editor.Place(EditorPartKind.Inductor, new(100, 100));
        LayoutPoint plus = ((SketchPart)editor.Sketch.Find("L1")!).Plus;

        for (int i = 0; i < 4; i++)
        {
            editor.RotateSelection();
        }

        Assert.Equal(plus, ((SketchPart)editor.Sketch.Find("L1")!).Plus);
    }

    [Fact]
    public void Move_DragsThePart_AndKeepsItConnected()
    {
        CircuitEditor editor = DrawTask2();
        string before = editor.Text;
        editor.Select(["R1"], []);

        editor.MoveSelection(0, -43);

        Assert.Equal(new LayoutPoint(200, 80), editor.Sketch.Find("R1")!.Center);
        Assert.Equal(before, editor.Text);
        Assert.All(editor.Sketch.Wires, wire => Assert.True(wire.From.X == wire.To.X || wire.From.Y == wire.To.Y));
    }

    [Fact]
    public void Delete_RemovesThePart_AndUndoBringsItBack()
    {
        CircuitEditor editor = DrawTask2();
        string before = editor.Text;
        editor.Select(["R1"], []);

        editor.DeleteSelection();

        Assert.Null(editor.Sketch.Find("R1"));
        Assert.Empty(editor.SelectedElements);
        Assert.DoesNotContain("R1", editor.Text, StringComparison.Ordinal);

        editor.Undo();
        Assert.Equal(before, editor.Text);
        editor.Redo();
        Assert.Null(editor.Sketch.Find("R1"));
    }

    [Fact]
    public void UndoAndRedo_WalkThroughTheHistory()
    {
        CircuitEditor editor = new();
        int changes = 0;
        editor.Changed += (_, _) => changes++;
        Assert.False(editor.CanUndo);

        editor.Place(EditorPartKind.Resistor, new(100, 100));
        editor.Place(EditorPartKind.Capacitor, new(200, 100));
        editor.Undo();
        editor.Undo();

        Assert.Empty(editor.Sketch.Elements);
        Assert.False(editor.CanUndo);
        Assert.True(editor.CanRedo);
        editor.Redo();
        Assert.Single(editor.Sketch.Elements);
        editor.Place(EditorPartKind.Inductor, new(300, 100));
        Assert.False(editor.CanRedo);
        Assert.Equal(6, changes);
    }

    [Fact]
    public void SelectIn_TakesWhatIsInsideTheRectangle()
    {
        CircuitEditor editor = DrawTask2();

        editor.SelectIn(new(150, 0), new(350, 250));

        Assert.Equal(["C1", "R1"], editor.SelectedElements);
        Assert.NotEmpty(editor.SelectedWires);
        Assert.All(editor.SelectedWires, id => Assert.Contains(editor.Sketch.Wires, wire => wire.Id == id && wire.From.X >= 150 && wire.To.X <= 350));
    }

    [Fact]
    public void LoadText_GivesANewSketch_AndAWrongTextGivesMistakes()
    {
        CircuitEditor editor = DrawTask2();
        int changes = 0;
        editor.Changed += (_, _) => changes++;

        Assert.Empty(editor.LoadText(CircuitLayoutTests.Task5));
        Assert.Equal(4, editor.Sketch.Parts.Count());
        Assert.Equal(1, changes);

        Assert.NotEmpty(editor.LoadText("Q 1 0"));
        Assert.Equal(4, editor.Sketch.Parts.Count());
        Assert.Equal(1, changes);

        editor.Undo();
        Assert.Equal("e1", editor.Sketch.Parts.First().Name);
    }

    [Fact]
    public void TheTextOfTheDrawing_DrawsTheSameCircuit()
    {
        CircuitEditor drawn = DrawTask2();
        CircuitEditor written = new();

        written.LoadText(drawn.Text);

        Assert.Equal(drawn.Text, written.Text);
        Assert.Empty(CircuitLayout.Of(written.Sketch.ToCircuit()).Problems());
    }

    [Fact]
    public void HitTests_FindTerminalsPartsAndWires()
    {
        CircuitEditor editor = DrawTask2();
        SketchPart r = (SketchPart)editor.Sketch.Find("R1")!;

        Assert.Equal(new SketchTerminal("R1", 0), editor.TerminalAt(new(r.Plus.X + 3, r.Plus.Y - 2)));
        Assert.Equal("R1", editor.ElementAt(r.Center));
        Assert.Null(editor.ElementAt(new(1000, 1000)));
        SketchWire wire = editor.Sketch.Wires[0];
        Assert.Equal(wire.Id, editor.WireAt(new((wire.From.X + wire.To.X) / 2, ((wire.From.Y + wire.To.Y) / 2) + 3)));
    }

    [Fact]
    public void WithoutAGround_TheMinusOfTheSourceIsTheNode0()
    {
        CircuitEditor editor = new();
        editor.Place(EditorPartKind.VoltageSource, new(100, 200));
        editor.Place(EditorPartKind.Resistor, new(200, 100));
        editor.Connect(new("e1", 0), new("R1", 0));
        editor.Connect(new("R1", 1), new("e1", 1));

        Assert.Equal("e1 1 0\nR1 1 0", Lines(editor.Sketch.ToCircuit()));
    }

    [Fact]
    public void ConnectTo_EndsOnAWire_AndJoinsItsNode()
    {
        CircuitEditor editor = DrawTask2();
        editor.Place(EditorPartKind.Resistor, new(400, 100));
        editor.RotateSelection();
        SketchPart r1 = (SketchPart)editor.Sketch.Find("R1")!;
        SketchWire top = editor.Sketch.Wires.First(wire => wire.Contains(r1.Minus));

        Assert.True(editor.ConnectTo(new("R2", 0), top.To));

        Assert.Equal(editor.Sketch.NodeAt(r1.Minus), editor.Sketch.Nodes()[new("R2", 0)]);
    }
}
