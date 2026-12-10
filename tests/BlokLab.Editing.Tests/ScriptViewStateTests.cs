using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing.Tests;

public class ScriptViewStateTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static (EditorState Editor, ScriptViewState Script) Start()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(BlokScriptParser.Parse(Loop), "Otwórz");
        return (editor, new ScriptViewState(editor, "Zmiana w widoku tekstowym"));
    }

    [Fact]
    public void Starts_WithTheBlokScriptOfTheDiagram()
    {
        (EditorState editor, ScriptViewState script) = Start();

        Assert.Equal(ScriptSync.ToText(editor.Diagram), script.Text);
        Assert.Empty(script.Errors);
        Assert.False(script.IsEditing);
    }

    [Fact]
    public void TypedText_ChangesTheDiagram_AsOneUndoableStep()
    {
        (EditorState editor, ScriptViewState script) = Start();
        Diagram before = editor.Diagram;

        script.SetText(Loop.Replace("G1", "G7", StringComparison.Ordinal));
        Assert.True(script.IsEditing);
        Assert.Same(before, editor.Diagram);
        Assert.True(script.Apply());

        Assert.NotNull(editor.Diagram.FindByName("G7"));
        Assert.Null(editor.Diagram.FindByName("G1"));
        editor.Undo();
        Assert.Same(before, editor.Diagram);
        Assert.NotNull(editor.Diagram.FindByName("G1"));
    }

    [Fact]
    public void TheUsersWording_IsKeptAfterApplying()
    {
        (_, ScriptViewState script) = Start();
        string typed = "wejścia: U\nwyjścia: Y\n\nU -> G7 -> Y\n";

        script.SetText(typed);
        script.Apply();

        Assert.Equal(typed, script.Text);
    }

    [Fact]
    public void TextWithErrors_LeavesTheDiagram_AndShowsThePlace()
    {
        (EditorState editor, ScriptViewState script) = Start();
        Diagram before = editor.Diagram;
        int notified = 0;
        script.Changed += (_, _) => notified++;

        script.SetText("wejścia: U\nwyjścia: Y\nU -> -> Y\n");
        Assert.False(script.Apply());

        Assert.Same(before, editor.Diagram);
        Assert.NotEmpty(script.Errors);
        Assert.All(script.Errors, error => Assert.False(string.IsNullOrWhiteSpace(error.Message)));
        Assert.Equal(1, notified);
        Assert.Equal("wejścia: U\nwyjścia: Y\nU -> -> Y\n", script.Text);
    }

    [Fact]
    public void TextForTheSameDiagram_ChangesNothing()
    {
        (EditorState editor, ScriptViewState script) = Start();
        Diagram before = editor.Diagram;

        script.SetText(script.Text);
        Assert.True(script.Apply());

        Assert.Same(before, editor.Diagram);
        Assert.False(editor.CanRedo);
    }

    [Fact]
    public void ChangeOfTheDrawing_RewritesTheText_ButNotWhileTyping()
    {
        (EditorState editor, ScriptViewState script) = Start();
        BlockElement h1 = editor.Diagram.Elements.OfType<BlockElement>().Single(block => block.Name == "H1");

        editor.Apply(d => d.RemoveElement(h1.Id), "Usuń");
        Assert.DoesNotContain("H1", script.Text, StringComparison.Ordinal);

        script.SetText("wejścia: U\n");
        BlockElement g1 = editor.Diagram.Elements.OfType<BlockElement>().Single(block => block.Name == "G1");
        editor.Apply(d => d.RemoveElement(g1.Id), "Usuń");

        Assert.Equal("wejścia: U\n", script.Text);
    }

    [Fact]
    public void Undo_BringsTheOldTextBack()
    {
        (EditorState editor, ScriptViewState script) = Start();
        string original = script.Text;
        script.SetText(Loop.Replace("G1", "G7", StringComparison.Ordinal));
        script.Apply();

        editor.Undo();

        Assert.Equal(original, script.Text);
        Assert.Empty(script.Errors);
    }
}
