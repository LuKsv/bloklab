using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using Orientation = BlokLab.Engine.Diagrams.Orientation;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>Editing blocks and summing junctions (WIN-008): the edit box, the signs on the canvas and the properties bar.</summary>
public class EditingTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static (EditorState Editor, DiagramCanvas Canvas) Create(string script = Loop)
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(900, 600) };
        editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(script)), "test");
        canvas.FitToView();
        return (editor, canvas);
    }

    private static T Named<T>(EditorState editor, string name)
        where T : Element => (T)editor.Diagram.Elements.Single(e => e.Name == name);

    private static Point Center(DiagramCanvas canvas, Element element)
    {
        GridRectangle b = new ElementGeometry(element).Bounds;
        return Point.Round(canvas.GridToScreen(b.X + (b.Width / 2d), b.Y + (b.Height / 2d)));
    }

    private static Point SignPoint(DiagramCanvas canvas, SumElement sum, int input)
    {
        PointF sign = DiagramCanvas.SumSignPosition(sum.Inputs[input].Side);
        return Point.Round(canvas.GridToScreen(sum.Position.X + sign.X, sum.Position.Y + sign.Y));
    }

    [Fact]
    public void DoubleClick_OnBlock_OpensEditBoxWithNameAndValue()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        BlockElement g1 = Named<BlockElement>(editor, "G1");

        Assert.True(canvas.DoubleClickAt(Center(canvas, g1)));

        BlockEditBox box = Assert.IsType<BlockEditBox>(canvas.BlockEdit);
        Assert.Equal(g1.Id, box.BlockId);
        Assert.Equal("G1", box.Field.Input.Text);
        Assert.Contains(box, canvas.Controls.Cast<Control>());
        Assert.NotNull(box.Preview.Node);
    }

    [Fact]
    public void DoubleClick_OnEmptySpaceOrSum_OpensNothing()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();

        Assert.False(canvas.DoubleClickAt(new Point(2, 2)));
        Assert.False(canvas.DoubleClickAt(Center(canvas, Named<SumElement>(editor, "S1"))));
        Assert.Null(canvas.BlockEdit);
    }

    [Fact]
    public void EditBox_ValidText_CommitsChangesTheDrawingAndCloses()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        BlockElement g1 = Named<BlockElement>(editor, "G1");
        canvas.BeginBlockEdit(g1.Id);
        BlockEditBox box = canvas.BlockEdit!;

        box.Field.Input.Text = "G1 = 10/(s+1)";
        Assert.True(box.Commit());

        Assert.Null(canvas.BlockEdit);
        BlockElement changed = Named<BlockElement>(editor, "G1");
        Assert.Equal("10/(s+1)", changed.Value);
        Assert.IsType<BlokLab.Algebra.Display.MathNode.Fraction>(canvas.BlockFormula(changed));
        Assert.True(editor.Undo());
        Assert.Null(Named<BlockElement>(editor, "G1").Value);
    }

    [Fact]
    public void EditBox_WrongText_ShowsPolishMessageAndKeepsDiagram()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        BlockElement g1 = Named<BlockElement>(editor, "G1");
        Diagram before = editor.Diagram;
        canvas.BeginBlockEdit(g1.Id);
        BlockEditBox box = canvas.BlockEdit!;

        box.Field.Input.Text = "G1 = 1/(";

        Assert.True(box.Message.Visible);
        Assert.False(string.IsNullOrWhiteSpace(box.Message.Text));
        Assert.DoesNotContain("exception", box.Message.Text, StringComparison.OrdinalIgnoreCase);
        Assert.True(box.Field.Invalid);
        Assert.False(box.Commit());
        Assert.Same(before, editor.Diagram);
        Assert.NotNull(canvas.BlockEdit);
    }

    [Fact]
    public void EditBox_NameOfAnotherBlock_IsRejected()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        canvas.BeginBlockEdit(Named<BlockElement>(editor, "G1").Id);
        BlockEditBox box = canvas.BlockEdit!;

        box.Field.Input.Text = "H1 = 2";

        Assert.False(box.Commit());
        Assert.True(box.Message.Visible);
        Assert.Equal("G1", Named<BlockElement>(editor, "G1").Name);
    }

    [Fact]
    public void EditBox_Cancel_ClosesWithoutChange()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        Diagram before = editor.Diagram;
        canvas.BeginBlockEdit(Named<BlockElement>(editor, "G1").Id);
        canvas.BlockEdit!.Field.Input.Text = "G1 = 5";

        canvas.BlockEdit!.Cancel();

        Assert.Null(canvas.BlockEdit);
        Assert.Same(before, editor.Diagram);
    }

    [Fact]
    public void EditBox_ClosesWhenItsBlockIsDeleted()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        BlockElement g1 = Named<BlockElement>(editor, "G1");
        canvas.BeginBlockEdit(g1.Id);

        editor.SetSelection([g1.Id]);
        editor.DeleteSelection();

        Assert.Null(canvas.BlockEdit);
    }

    [Fact]
    public void ClickOnSumSign_TogglesItAsOneUndoableEdit()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        SumElement sum = Named<SumElement>(editor, "S1");
        int feedback = sum.Inputs.ToList().FindIndex(input => input.Sign == Sign.Minus);
        Point sign = SignPoint(canvas, sum, feedback);

        Assert.Equal(new CanvasHit.SumSign(sum.Id, feedback), canvas.HitTest(sign));
        Assert.Equal(Cursors.Hand, canvas.CursorFor(canvas.HitTest(sign)));
        canvas.PointerDown(sign, shift: false);
        canvas.PointerUp(sign);

        Assert.Equal(Sign.Plus, Named<SumElement>(editor, "S1").Inputs[feedback].Sign);
        Assert.True(editor.Undo());
        Assert.Equal(Sign.Minus, Named<SumElement>(editor, "S1").Inputs[feedback].Sign);
    }

    [Fact]
    public void PropertiesBar_HiddenWithoutSelection_ShowsSelectedBlock()
    {
        (EditorState editor, _) = Create();
        using var bar = new PropertiesBar(editor);
        Assert.False(bar.Visible);

        editor.SetSelection([Named<BlockElement>(editor, "G1").Id]);

        Assert.True(bar.Visible);
        Assert.Equal("G1", bar.NameBox!.Text);
        Assert.Equal("", bar.ValueBox!.Text);
        Assert.NotNull(bar.OrientationBox);
        Assert.NotNull(bar.FlipButton);
        Assert.Null(bar.InputCountBox);
    }

    [Fact]
    public void PropertiesBar_ValueAndName_ChangeTheBlock_WrongValueShowsMessage()
    {
        (EditorState editor, _) = Create();
        using var bar = new PropertiesBar(editor);
        string id = Named<BlockElement>(editor, "G1").Id;
        editor.SetSelection([id]);

        bar.ValueBox!.Text = "1/(s+2)";
        bar.CommitValue();
        Assert.Equal("1/(s+2)", Named<BlockElement>(editor, "G1").Value);

        bar.NameBox!.Text = "K";
        bar.CommitName();
        Assert.Equal("K", editor.Diagram.Elements.Single(e => e.Id == id).Name);

        Diagram before = editor.Diagram;
        bar.ValueBox!.Text = "1/(";
        bar.CommitValue();
        Assert.Same(before, editor.Diagram);
        Assert.False(string.IsNullOrWhiteSpace(bar.Error));
    }

    [Fact]
    public void PropertiesBar_OrientationAndFlip_TurnTheBlock()
    {
        (EditorState editor, _) = Create();
        using var bar = new PropertiesBar(editor);
        string id = Named<BlockElement>(editor, "H1").Id;
        editor.SetSelection([id]);
        Orientation start = Named<BlockElement>(editor, "H1").Orientation;

        bar.FlipButton!.PerformClick();
        Assert.NotEqual(start, Named<BlockElement>(editor, "H1").Orientation);

        bar.OrientationBox!.SelectedIndex = 3; // W dół
        Assert.Equal(Orientation.Down, Named<BlockElement>(editor, "H1").Orientation);
    }

    [Fact]
    public void PropertiesBar_Sum_SignsSidesAndInputCount()
    {
        (EditorState editor, _) = Create();
        using var bar = new PropertiesBar(editor);
        SumElement sum = Named<SumElement>(editor, "S1");
        editor.SetSelection([sum.Id]);

        Assert.Equal(sum.Inputs.Length, bar.SignButtons.Count);
        Assert.Equal(sum.Inputs.Length, bar.SideBoxes.Count);
        Assert.Null(bar.ValueBox);

        Sign first = sum.Inputs[0].Sign;
        bar.SignButtons[0].PerformClick();
        Assert.NotEqual(first, Named<SumElement>(editor, "S1").Inputs[0].Sign);

        bar.SideBoxes[0].SelectedIndex = 2; // Góra
        Assert.Equal(Side.Top, Named<SumElement>(editor, "S1").Inputs[0].Side);

        bar.InputCountBox!.SelectedItem = bar.InputCountBox.Items.Cast<object>().Single(item => item.ToString() == "3");
        Assert.Equal(3, Named<SumElement>(editor, "S1").Inputs.Length);
        Assert.Equal(3, bar.SignButtons.Count);
    }

    [Fact]
    public void PropertiesBar_RemovingConnectedInput_AsksFirst()
    {
        (EditorState editor, _) = Create();
        using var bar = new PropertiesBar(editor);
        string sumId = Named<SumElement>(editor, "S1").Id;
        editor.SetSelection([sumId]);
        bar.InputCountBox!.SelectedItem = bar.InputCountBox.Items.Cast<object>().Single(item => item.ToString() == "3");
        editor.Apply(
            d => d.AddElement(new InputElement("u2", "U2", new GridPoint(-20, 20))).Connect(PortRef.Out("u2"), PortRef.In(sumId, 2)),
            "test");
        editor.SetSelection([sumId]);

        bar.InputCountBox!.SelectedItem = bar.InputCountBox.Items.Cast<object>().Single(item => item.ToString() == "2");

        Assert.Equal(3, Named<SumElement>(editor, "S1").Inputs.Length);
        Assert.Contains(Ui.EditorSumRemoveInputConfirm, bar.ConfirmButton!.Parent!.Controls.Cast<Control>().Select(c => c.Text));
        bar.ConfirmButton!.PerformClick();
        Assert.Equal(2, Named<SumElement>(editor, "S1").Inputs.Length);
        Assert.Null(bar.ConfirmButton);
    }
}
