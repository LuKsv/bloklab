// Biblioteki: kultura, tekst; potem przestrzenie nazw projektu.
using System.Globalization;
using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw eksportu.
namespace BlokLab.WinForms.Export;

/// <summary>
/// Writes a diagram as a stand-alone SVG file: blocks, summing junctions with their signs, branch dots, inputs, outputs and
/// wires with arrows, in grid units scaled by <see cref="UnitSize"/> pixels. Colours are written in the file, so it looks
/// the same in every viewer; the picture is light (white background) unless <paramref name="dark"/> is true.
/// </summary>
// Zapis schematu jako SVG (klasa statyczna).
public static class DiagramSvgWriter
{
    /// <summary>Pixels per grid unit.</summary>
    // Rozmiar kratki w pikselach.
    public const int UnitSize = 24;

    /// <summary>Free space around the diagram, in grid units.</summary>
    // Margines w kratkach.
    public const int Margin = 2;

    /// <summary>The SVG text of <paramref name="diagram"/>; an empty diagram gives a small empty picture.</summary>
    // Zapisuje schemat jako SVG.
    public static string Write(Diagram diagram, bool dark = false)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Kolory jasne albo ciemne.
        (string background, string ink, string muted, string accent) = dark
            ? ("#1b1e24", "#e6e8eb", "#9aa3ad", "#6cb2ff")
            : ("#ffffff", "#1c1f24", "#5b6470", "#1a5fb4");
        // Granice.
        GridRectangle bounds = diagram.Elements.IsEmpty ? new GridRectangle(0, 0, 4, 2) : DiagramBounds.GetBounds(diagram);
        // Lewa.
        int left = bounds.X - Margin;
        // Góra.
        int top = bounds.Y - Margin;
        // Szerokość.
        int width = bounds.Width + (2 * Margin);
        // Wysokość.
        int height = bounds.Height + (2 * Margin);

        // Tekst.
        var svg = new StringBuilder();
        // Nagłówek SVG.
        svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(width * UnitSize).Append("\" height=\"").Append(height * UnitSize)
            .Append("\" viewBox=\"").Append(Num(left)).Append(' ').Append(Num(top)).Append(' ').Append(width).Append(' ').Append(height)
            .Append("\" font-family=\"Segoe UI, Arial, sans-serif\">\n");
        // Tytuł.
        svg.Append("<title>").Append(Escape(diagram.Title.Length == 0 ? Ui.AppName : diagram.Title)).Append("</title>\n");
        // Grot strzałki.
        svg.Append("<defs><marker id=\"arrow\" viewBox=\"0 0 10 10\" refX=\"9\" refY=\"5\" markerWidth=\"0.45\" markerHeight=\"0.45\" orient=\"auto-start-reverse\"><path d=\"M0 0L10 5L0 10z\" fill=\"")
            .Append(muted).Append("\"/></marker></defs>\n");
        // Tło.
        svg.Append("<rect x=\"").Append(Num(left)).Append("\" y=\"").Append(Num(top)).Append("\" width=\"").Append(width).Append("\" height=\"").Append(height)
            .Append("\" fill=\"").Append(background).Append("\"/>\n");

        // Dla każdego przewodu…
        foreach ((string id, var route) in WireRouter.RouteAll(diagram).OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            // …co najmniej dwa punkty…
            if (route.Length >= 2)
            {
                // …łamana.
                svg.Append("<polyline class=\"wire\" data-id=\"").Append(Escape(id)).Append("\" fill=\"none\" stroke=\"").Append(muted)
                    .Append("\" stroke-width=\"0.08\" stroke-linejoin=\"round\" marker-end=\"url(#arrow)\" points=\"")
                    .Append(string.Join(' ', route.Select(point => $"{point.X},{point.Y}"))).Append("\"/>\n");
            }
        }

        // Dla każdego podpisu przewodu…
        foreach (Wire wire in diagram.Wires.Where(wire => !string.IsNullOrWhiteSpace(wire.Label)))
        {
            // The label sits in the middle of the first segment of the wire.
            ImmutableRoute route = new(WireRouter.Route(diagram, wire));
            // …jest środek…
            if (route.Middle is { } middle)
            {
                // …tekst.
                svg.Append("<text class=\"wire-label\" x=\"").Append(Num(middle.X)).Append("\" y=\"").Append(Num(middle.Y - 0.25)).Append("\" font-size=\"0.7\" text-anchor=\"middle\" fill=\"")
                    .Append(ink).Append("\">").Append(Escape(wire.Label!)).Append("</text>\n");
            }
        }

        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …geometria…
            var geometry = new ElementGeometry(element);
            // …ramka…
            GridRectangle box = geometry.Bounds;
            // …środek x…
            double cx = box.X + (box.Width / 2d);
            // …środek y…
            double cy = box.Y + (box.Height / 2d);
            // …według rodzaju…
            switch (element)
            {
                // …blok…
                case BlockElement block:
                    // …prostokąt…
                    svg.Append("<rect class=\"block\" data-id=\"").Append(Escape(block.Id)).Append("\" x=\"").Append(box.X).Append("\" y=\"").Append(box.Y)
                        .Append("\" width=\"").Append(box.Width).Append("\" height=\"").Append(box.Height).Append("\" rx=\"0.3\" fill=\"").Append(background)
                        .Append("\" stroke=\"").Append(ink).Append("\" stroke-width=\"0.1\"/>\n");
                    // …napis…
                    Text(svg, cx, cy, string.IsNullOrWhiteSpace(block.Value) ? block.Name : block.Value, ink, 0.8);
                    // …koniec…
                    break;
                // …sumator…
                case SumElement sum:
                    // …promień…
                    double radius = Math.Min(box.Width, box.Height) / 2d;
                    // …koło…
                    svg.Append("<circle class=\"sum\" data-id=\"").Append(Escape(sum.Id)).Append("\" cx=\"").Append(Num(cx)).Append("\" cy=\"").Append(Num(cy))
                        .Append("\" r=\"").Append(Num(radius)).Append("\" fill=\"").Append(background).Append("\" stroke=\"").Append(ink).Append("\" stroke-width=\"0.1\"/>\n");
                    // …Σ…
                    Text(svg, cx, cy, "Σ", ink, 0.9);
                    // …dla każdego wejścia…
                    foreach ((SumInput input, int index) in sum.Inputs.Select((input, index) => (input, index)))
                    {
                        // …port…
                        GridPoint port = geometry.PortPosition(PortRef.In(sum.Id, index));
                        // …przesunięcie znaku…
                        (double dx, double dy) = input.Side switch
                        {
                            // …lewo…
                            Side.Left => (0.6, -0.4),
                            // …prawo…
                            Side.Right => (-0.6, -0.4),
                            // …góra…
                            Side.Top => (0.5, 0.7),
                            // …dół…
                            _ => (0.5, -0.4),
                        };
                        // …znak…
                        Text(svg, port.X + dx, port.Y + dy, input.Sign == Sign.Plus ? "+" : "−", accent, 0.7);
                    }

                    // …koniec…
                    break;
                // …rozgałęzienie…
                case BranchElement:
                    // …kropka…
                    svg.Append("<circle class=\"branch\" cx=\"").Append(Num(cx)).Append("\" cy=\"").Append(Num(cy)).Append("\" r=\"0.18\" fill=\"").Append(muted).Append("\"/>\n");
                    // …koniec…
                    break;
                // …inne…
                default:
                    // …nazwa…
                    Text(svg, cx, cy, element.Name, accent, 0.9);
                    // …koniec.
                    break;
            }
        }

        // Koniec SVG.
        svg.Append("</svg>\n");
        // Tekst.
        return svg.ToString();
    }

    // Dopisuje napis.
    private static void Text(StringBuilder svg, double x, double y, string text, string color, double size) =>
        svg.Append("<text x=\"").Append(Num(x)).Append("\" y=\"").Append(Num(y)).Append("\" font-size=\"").Append(Num(size))
            .Append("\" text-anchor=\"middle\" dominant-baseline=\"central\" fill=\"").Append(color).Append("\">").Append(Escape(text)).Append("</text>\n");

    // Liczba bez zbędnych zer.
    private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    // Tekst bezpieczny dla XML.
    private static string Escape(string text) => System.Security.SecurityElement.Escape(text) ?? string.Empty;

    // The middle of the first segment of a route.
    private readonly record struct ImmutableRoute(System.Collections.Immutable.ImmutableArray<GridPoint> Points)
    {
        // Środek pierwszego odcinka.
        public (double X, double Y)? Middle => Points.Length >= 2
            ? ((Points[0].X + Points[1].X) / 2d, (Points[0].Y + Points[1].Y) / 2d)
            : null;
    }
}
