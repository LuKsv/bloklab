using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class ExamplesPageTests : BunitContext
{
    public ExamplesPageTests()
    {
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddSingleton<ExampleLibrary>();
    }

    [Fact]
    public void Render_ListsEveryExampleWithOpenButton()
    {
        IRenderedComponent<ExamplesPage> page = Render<ExamplesPage>();

        int count = Services.GetRequiredService<ExampleLibrary>().Examples.Length;
        Assert.Equal(count, page.FindAll(".examples-item").Count);
        Assert.Contains(page.FindAll(".examples-title"), title => title.TextContent == "Trzy zazębione pętle (Ogata)");
    }

    [Fact]
    public void Open_WithoutChanges_LoadsArrangedExampleAndGoesToEditor()
    {
        IRenderedComponent<ExamplesPage> page = Render<ExamplesPage>();
        EditorState editor = Services.GetRequiredService<EditorState>();

        OpenButton(page, "07").Click();

        Assert.Equal("Trzy zazębione pętle (Ogata)", editor.Diagram.Title);
        Assert.False(editor.IsModified);
        Diagram arranged = Services.GetRequiredService<ExampleLibrary>().Load("07-ogata-zazebione.blok");
        Assert.Equal(arranged.Elements, editor.Diagram.Elements, (a, b) => a.Id == b.Id && a.Position == b.Position);
        Assert.Equal(arranged.Wires, editor.Diagram.Wires);
        Assert.EndsWith("/schematy", Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Open_WithUnsavedChanges_AsksFirstAndCancelKeepsDiagram()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new InputElement("u", "U", default)), "Dodaj wejście");
        Diagram mine = editor.Diagram;
        IRenderedComponent<ExamplesPage> page = Render<ExamplesPage>();

        OpenButton(page, "03").Click();

        Assert.Contains("niezapisane zmiany", page.Find(".examples-confirm").TextContent, StringComparison.Ordinal);
        page.Find(".examples-confirm-cancel").Click();
        Assert.Empty(page.FindAll(".examples-confirm"));
        Assert.Same(mine, editor.Diagram);
    }

    [Fact]
    public void Open_WithUnsavedChanges_ConfirmLoadsAndCanBeUndone()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new InputElement("u", "U", default)), "Dodaj wejście");
        Diagram mine = editor.Diagram;
        IRenderedComponent<ExamplesPage> page = Render<ExamplesPage>();

        OpenButton(page, "03").Click();
        page.Find(".examples-confirm-open").Click();

        Assert.Equal("Pętle zagnieżdżone", editor.Diagram.Title);
        Assert.True(editor.Undo());
        Assert.Same(mine, editor.Diagram);
    }

    private static AngleSharp.Dom.IElement OpenButton(IRenderedComponent<ExamplesPage> page, string number) =>
        page.FindAll(".examples-item").Single(item => item.QuerySelector(".examples-number")!.TextContent == number).QuerySelector(".examples-open")!;
}
