using BlokLab.Web.Components.Canvas;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class DiagramCanvasTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;

    public DiagramCanvasTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddScoped<EditorState>();
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(400, 300));
        _module.SetupVoid("capturePointer", _ => true).SetVoidResult();
        _module.SetupVoid("releasePointer", _ => true).SetVoidResult();
    }

    [Fact]
    public void Render_CreatesSvgCanvasWithViewBoxAndGrid()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        IElement svg = canvas.Find("svg");

        Assert.Equal("0 0 400 300", svg.GetAttribute("viewBox"));
        Assert.Equal(Ui.EditorCanvasLabel, svg.GetAttribute("aria-label"));
        Assert.NotNull(canvas.Find("pattern#diagram-grid"));
        Assert.Contains(Ui.EditorCanvasEmpty, canvas.Find("text.canvas-empty").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void WheelZoom_AndMiddleButtonDrag_UpdateViewportTransform()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        IElement svg = canvas.Find("svg");
        string original = canvas.Find("g").GetAttribute("transform")!;

        svg.TriggerEvent("onwheel", new WheelEventArgs { DeltaY = -100, OffsetX = 120, OffsetY = 80 });
        string zoomed = canvas.Find("g").GetAttribute("transform")!;
        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 1, PointerId = 7, OffsetX = 20, OffsetY = 30 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 1, PointerId = 7, OffsetX = 35, OffsetY = 22 });
        string panned = canvas.Find("g").GetAttribute("transform")!;
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 1, PointerId = 7, OffsetX = 35, OffsetY = 22 });

        Assert.NotEqual(original, zoomed);
        Assert.NotEqual(zoomed, panned);
        _module.VerifyInvoke("capturePointer");
        _module.VerifyInvoke("releasePointer");
    }

    [Fact]
    public void SpaceAndLeftButtonDrag_PansCanvas()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        IElement svg = canvas.Find("svg");
        string original = canvas.Find("g").GetAttribute("transform")!;

        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Code = "Space" });
        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 8, OffsetX = 10, OffsetY = 12 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 8, OffsetX = 14, OffsetY = 19 });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 8, OffsetX = 14, OffsetY = 19 });
        svg.TriggerEvent("onkeyup", new KeyboardEventArgs { Code = "Space" });

        Assert.NotEqual(original, canvas.Find("g").GetAttribute("transform"));
    }
}
