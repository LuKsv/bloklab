using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.Web.Components.Solution;
using BlokLab.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components.Solution;

public sealed class RichTextViewTests : BunitContext
{
    public RichTextViewTests()
    {
        Services.AddScoped<BrowserApi>();
    }

    [Fact]
    public void Render_DisplaysProseInlineAndBlockMathReferencesAndStrongText()
    {
        RichText text = new RichTextBuilder()
            .AddText("Wynik: ")
            .AddReference("element-1", "G1")
            .AddText(" = ")
            .AddMath(new MathNode.Text("G1"))
            .AddText("\nPo podstawieniu: ")
            .AddStrong("dokładnie")
            .AddMath(new MathNode.Text("2/(s+1)"), MathDisplayMode.Block)
            .Build();

        IRenderedComponent<RichTextView> view = Render<RichTextView>(parameters => parameters.Add(component => component.Text, text));

        Assert.Equal("Wynik: ", view.Find(".rich-text-prose").TextContent);
        Assert.Equal("G1", view.Find(".rich-text-reference").TextContent);
        Assert.Equal("dokładnie", view.Find("strong").TextContent);
        Assert.Equal(2, view.FindAll("math").Count);
        Assert.Null(view.FindAll("math")[0].GetAttribute("display"));
        Assert.Equal("block", view.FindAll("math")[1].GetAttribute("display"));
    }

    [Fact]
    public void ReferenceHover_ReportsElementIdsAndClearsWhenPointerLeaves()
    {
        List<ImmutableArray<string>> changes = [];
        EventCallback<ImmutableArray<string>> callback = EventCallback.Factory.Create<ImmutableArray<string>>(
            this,
            elementIds => changes.Add(elementIds));
        RichText text = new RichTextBuilder().AddReference(["element-1", "element-2"], "G_z1 i H1").Build();
        IRenderedComponent<RichTextView> view = Render<RichTextView>(parameters => parameters
            .Add(component => component.Text, text)
            .Add(component => component.OnRefHover, callback));

        view.Find(".rich-text-reference").TriggerEvent("onmouseenter", new MouseEventArgs());
        view.Find(".rich-text-reference").TriggerEvent("onmouseleave", new MouseEventArgs());

        Assert.Equal(2, changes.Count);
        Assert.Equal(["element-1", "element-2"], changes[0]);
        Assert.Empty(changes[1]);
    }
}
