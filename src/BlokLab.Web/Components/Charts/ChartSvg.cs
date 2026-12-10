using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace BlokLab.Web.Components.Charts;

/// <summary>Helpers shared by the SVG charts.</summary>
internal static class ChartSvg
{
    /// <summary>A number as an SVG coordinate (invariant culture, at most two decimals).</summary>
    public static string Num(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>An SVG &lt;text&gt; element (Razor reads a literal &lt;text&gt; inside code blocks as its own directive).</summary>
    public static RenderFragment Text(string cssClass, string x, string y, string anchor, string content, string? transform = null) => builder =>
    {
        builder.OpenElement(0, "text");
        builder.AddAttribute(1, "class", cssClass);
        builder.AddAttribute(2, "x", x);
        builder.AddAttribute(3, "y", y);
        builder.AddAttribute(4, "text-anchor", anchor);
        if (transform is not null)
        {
            builder.AddAttribute(5, "transform", transform);
        }

        builder.AddContent(6, content);
        builder.CloseElement();
    };
}
