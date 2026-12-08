using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.Components.Editor;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class ScriptViewTests : BunitContext
{
    private const string Loop = "tytuł: Pętla\nwejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    public ScriptViewTests() => Services.AddSingleton(Ui.EditorTexts).AddScoped<EditorState>();

    private EditorState Editor => Services.GetRequiredService<EditorState>();

    [Fact]
    public void DrawingChange_UpdatesTextLive()
    {
        IRenderedComponent<ScriptView> view = Render<ScriptView>();
        Assert.Equal("", view.Find("textarea").GetAttribute("value"));

        Editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(Loop)), "Otwórz");

        view.WaitForAssertion(() => Assert.Contains("P1 -> H1 -> -S1", view.Find("textarea").GetAttribute("value"), StringComparison.Ordinal));
    }

    [Fact]
    public void TypedText_AfterPause_ChangesDrawingAndCanBeUndone()
    {
        Editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(Loop)), "Otwórz");
        Diagram before = Editor.Diagram;
        IRenderedComponent<ScriptView> view = Render<ScriptView>(parameters => parameters.Add(p => p.DebounceMilliseconds, 10));
        string text = view.Find("textarea").GetAttribute("value")! + "\nP1 -> H2 -> -S1";

        view.Find("textarea").Input(text);

        view.WaitForAssertion(() => Assert.IsType<BlockElement>(Editor.Diagram.FindByName("H2")));
        Assert.Equal(Ui.EditorScriptHistoryDescription, Editor.UndoDescription);
        Assert.Equal(text, view.Find("textarea").GetAttribute("value"));
        Editor.Undo();
        Assert.Same(before, Editor.Diagram);
    }

    [Fact]
    public void TextWithError_ShowsLineAndKeepsDrawing()
    {
        Editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(Loop)), "Otwórz");
        Diagram before = Editor.Diagram;
        IRenderedComponent<ScriptView> view = Render<ScriptView>(parameters => parameters.Add(p => p.DebounceMilliseconds, 10));

        view.Find("textarea").Input("wejścia: U\nwyjścia: Y\nU -> -G1 -> Y\n");

        view.WaitForAssertion(() => Assert.Contains("Linia 3", view.Find(".script-view-errors").TextContent, StringComparison.Ordinal));
        Assert.Same(before, Editor.Diagram);
        Assert.Equal("true", view.Find("textarea").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void QuickTyping_IsAppliedOnceAfterThePause()
    {
        Editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(Loop)), "Otwórz");
        IRenderedComponent<ScriptView> view = Render<ScriptView>(parameters => parameters.Add(p => p.DebounceMilliseconds, 200));
        string text = view.Find("textarea").GetAttribute("value")!;

        view.Find("textarea").Input(text + "\nP1 -> H");
        view.Find("textarea").Input(text + "\nP1 -> H2 -> -S1");

        view.WaitForAssertion(() => Assert.IsType<BlockElement>(Editor.Diagram.FindByName("H2")), TimeSpan.FromSeconds(3));
        Assert.Null(Editor.Diagram.FindByName("H"));
        Assert.Empty(view.FindAll(".script-view-errors"));
    }

    [Fact]
    public void CloseButton_InvokesCallback()
    {
        bool closed = false;
        IRenderedComponent<ScriptView> view = Render<ScriptView>(parameters => parameters.Add(p => p.OnClose, () => closed = true));

        view.Find(".script-view-close").Click();

        Assert.True(closed);
    }
}
