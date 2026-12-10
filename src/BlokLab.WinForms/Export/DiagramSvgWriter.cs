using System.Globalization;
using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.WinForms.Export;

/// <summary>
/// Writes a diagram as a stand-alone SVG file: blocks, summing junctions with their signs, branch dots, inputs, outputs and
/// wires with arrows, in grid units scaled by <see cref="UnitSize"/> pixels. Colours are written in the file, so it looks
/// the same in every viewer; the picture is light (white background) unless <paramref name="dark"/> is true.
/// </summary>
public static class DiagramSvgWriter
{
    /// <summary>Pixels per grid unit.</summary>
    public const int UnitSize = 24;

    /// <summary>Free space around the diagram, in grid units.</summary>
    public const int Margin = 2;

    /// <summary>The SVG text of <paramref name="diagram"/>; an empty diagram gives a small empty picture.</summary>
    public static string Write(Diagram diagram, bool dark = false)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        (string background, string ink, string muted, string accent) = dark
            ? ("#1b1e24", "#e6e8eb", "#9aa3ad", "#6cb2ff")
            : ("#ffffff", "#1c1f24", "#5b6470", "#1a5fb4");
        GridRectangle bounds = diagram.Elements.IsEmpty ? new GridRectangle(0, 0, 4, 2) : DiagramBounds.GetBounds(diagram);
        int left = bounds.X - Margin;
        int top = bounds.Y - Margin;
        int width = bounds.Width + (2 * Margin);
        int height = bounds.Height + (2 * Margin);

        var svg = new StringBuilder();
        svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(width * UnitSize).Append("\" height=\"").Append(height * UnitSize)
            .Append("\" viewBox=\"").Append(Num(left)).Append(' ').Append(Num(top)).Append(' ').Append(width).Append(' ').Append(height)
            .Append("\" font-family=\"Segoe UI, Arial, sans-serif\">\n");
        svg.Append("<title>").Append(Escape(diagram.Title.Length == 0 ? Ui.AppName : diagram.Title)).Append("</title>\n");
        svg.Append("<defs><marker id=\"arrow\" viewBox=\"0 0 10 10\" refX=\"9\" refY=\"5\" markerWidth=\"0.45\" markerHeight=\"0.45\" orient=\"auto-start-reverse\"><path d=\"M0 0L10 5L0 10z\" fill=\"")
            .Append(muted).Append("\"/></marker></defs>\n");
        svg.Append("<rect x=\"").Append(Num(left)).Append("\" y=\"").Append(Num(top)).Append("\" width=\"").Append(width).Append("\" height=\"").Append(height)
            .Append("\" fill=\"").Append(background).Append("\"/>\n");

        foreach ((string id, var route) in WireRouter.RouteAll(diagram).OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (route.Length >= 2)
            {
                svg.Append("<polyline class=\"wire\" data-id=\"").Append(Escape(id)).Append("\" fill=\"none\" stroke=\"").Append(muted)
                    .Append("\" stroke-width=\"0.08\" stroke-linejoin=\"round\" marker-end=\"url(#arrow)\" points=\"")
                    .Append(string.Join(' ', route.Select(point => $"{point.X},{point.Y}"))).Append("\"/>\n");
            }
        }

        foreach (Wire wire in diagram.Wires.Where(wire => !string.IsNullOrWhiteSpace(wire.Label)))
        {
            // The label sits in the middle of the first segment of the wire.
            ImmutableRoute route = new(WireRouter.Route(diagram, wire));
            if (route.Middle is { } middle)
            {
                svg.Append("<text class=\"wire-label\" x=\"").Append(Num(middle.X)).Append("\" y=\"").Append(Num(middle.Y - 0.25)).Append("\" font-size=\"0.7\" text-anchor=\"middle\" fill=\"")
                    .Append(ink).Append("\">").Append(Escape(wire.Label!)).Append("</text>\n");
            }
        }

        foreach (Element element in diagram.Elements)
        {
            var geometry = new ElementGeometry(element);
            GridRectangle box = geometry.Bounds;
            double cx = box.X + (box.Width / 2d);
            double cy = box.Y + (box.Height / 2d);
            switch (element)
            {
                case BlockElement block:
                    svg.Append("<rect class=\"block\" data-id=\"").Append(Escape(block.Id)).Append("\" x=\"").Append(box.X).Append("\" y=\"").Append(box.Y)
                        .Append("\" width=\"").Append(box.Width).Append("\" height=\"").Append(box.Height).Append("\" rx=\"0.3\" fill=\"").Append(background)
                        .Append("\" stroke=\"").Append(ink).Append("\" stroke-width=\"0.1\"/>\n");
                    Text(svg, cx, cy, string.IsNullOrWhiteSpace(block.Value) ? block.Name : block.Value, ink, 0.8);
                    break;
                case SumElement sum:
                    double radius = Math.Min(box.Width, box.Height) / 2d;
                    svg.Append("<circle class=\"sum\" data-id=\"").Append(Escape(sum.Id)).Append("\" cx=\"").Append(Num(cx)).Append("\" cy=\"").Append(Num(cy))
                        .Append("\" r=\"").Append(Num(radius)).Append("\" fill=\"").Append(background).Append("\" stroke=\"").Append(ink).Append("\" stroke-width=\"0.1\"/>\n");
                    Text(svg, cx, cy, "Σ", ink, 0.9);
                    foreach ((SumInput input, int index) in sum.Inputs.Select((input, index) => (input, index)))
                    {
                        GridPoint port = geometry.PortPosition(PortRef.In(sum.Id, index));
                        (double dx, double dy) = input.Side switch
                        {
                            Side.Left => (0.6, -0.4),
                            Side.Right => (-0.6, -0.4),
                            Side.Top => (0.5, 0.7),
                            _ => (0.5, -0.4),
                        };
                        Text(svg, port.X + dx, port.Y + dy, input.Sign == Sign.Plus ? "+" : "−", accent, 0.7);
                    }

                    break;
                case BranchElement:
                    svg.Append("<circle class=\"branch\" cx=\"").Append(Num(cx)).Append("\" cy=\"").Append(Num(cy)).Append("\" r=\"0.18\" fill=\"").Append(muted).Append("\"/>\n");
                    break;
                default:
                    Text(svg, cx, cy, element.Name, accent, 0.9);
                    break;
            }
        }

        svg.Append("</svg>\n");
        return svg.ToString();
    }

    private static void Text(StringBuilder svg, double x, double y, string text, string color, double size) =>
        svg.Append("<text x=\"").Append(Num(x)).Append("\" y=\"").Append(Num(y)).Append("\" font-size=\"").Append(Num(size))
            .Append("\" text-anchor=\"middle\" dominant-baseline=\"central\" fill=\"").Append(color).Append("\">").Append(Escape(text)).Append("</text>\n");

    private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Escape(string text) => System.Security.SecurityElement.Escape(text) ?? string.Empty;

    // The middle of the first segment of a route.
    private readonly record struct ImmutableRoute(System.Collections.Immutable.ImmutableArray<GridPoint> Points)
    {
        public (double X, double Y)? Middle => Points.Length >= 2
            ? ((Points[0].X + Points[1].X) / 2d, (Points[0].Y + Points[1].Y) / 2d)
            : null;
    }
}
