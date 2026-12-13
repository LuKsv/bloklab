using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// Draws a block diagram on a PDF page as vector shapes: blocks with their formulas, summing junctions with signs, pickoff dots, input and output
/// arrows, and wires with arrowheads. Shapes and routes come from the same geometry as the editor, so the picture matches the screen.
/// </summary>
public sealed class DiagramPdfPainter(PdfFont font)
{
    private const double MaxPointsPerUnit = 16;
    private const double WireWidth = 0.1;
    private const double OutlineWidth = 0.08;
    private const double SumRadius = 0.9;
    private const double BranchRadius = 0.32;
    private const double BlockFormulaInset = 0.35;
    private const double BlockFormulaSize = 0.85;

    private static readonly PdfColor HighlightColor = new(200, 0, 0);

    /// <summary>The size in points the diagram needs at a given scale (points per grid unit), with one unit of margin around.</summary>
    public static (double Width, double Height) SizeAt(Diagram diagram, double pointsPerUnit)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        return ((bounds.Width + 2) * pointsPerUnit, (bounds.Height + 2) * pointsPerUnit);
    }

    /// <summary>
    /// Draws the diagram in the box whose top-left corner is (<paramref name="x"/>, <paramref name="y"/>), as large as fits (at most
    /// 16 points per grid unit) and centred horizontally. Returns the height used, in points.
    /// </summary>
    public double Draw(PdfPage page, Diagram diagram, double x, double y, double maxWidth, double maxHeight, IReadOnlySet<string>? highlighted = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(diagram);
        if (diagram.Elements.IsEmpty)
        {
            return 0;
        }

        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        double unitsWide = bounds.Width + 2;
        double unitsHigh = bounds.Height + 2;
        double scale = Math.Min(MaxPointsPerUnit, Math.Min(maxWidth / unitsWide, maxHeight / unitsHigh));
        double left = x + ((maxWidth - (unitsWide * scale)) / 2);
        double Px(double gx) => left + ((gx - bounds.X + 1) * scale);
        double Py(double gy) => y + ((gy - bounds.Y + 1) * scale);

        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        page.Save();
        foreach (Wire wire in diagram.Wires)
        {
            if (routes.TryGetValue(wire.Id, out ImmutableArray<GridPoint> route) && route.Length >= 2)
            {
                DrawWire(page, route, Px, Py, scale, highlighted?.Contains(wire.Id) == true);
            }
        }

        foreach (Element element in diagram.Elements)
        {
            bool marked = highlighted?.Contains(element.Id) == true;
            switch (element)
            {
                case BlockElement block:
                    DrawBlock(page, block, Px, Py, scale, marked);
                    break;
                case SumElement sum:
                    DrawSum(page, sum, Px, Py, scale, marked);
                    break;
                case BranchElement:
                    page.FillColor(marked ? HighlightColor : PdfColor.Black).Circle(Px(element.Position.X), Py(element.Position.Y), BranchRadius * scale).Fill();
                    break;
                case InputElement or OutputElement:
                    DrawTerminal(page, element, Px, Py, scale, marked);
                    break;
            }

            if (element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is int number)
            {
                string text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                (double dx, double dy) = element is SumElement ? (1d, -0.3) : (0.7, -0.55);
                Label(page, text, element.Position.X + dx, element.Position.Y + dy, Px, Py, scale);
            }
        }

        page.Restore();
        return unitsHigh * scale;
    }

    private void DrawWire(PdfPage page, ImmutableArray<GridPoint> route, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        PdfColor color = marked ? HighlightColor : PdfColor.Grey(70);
        double width = Math.Max(0.6, WireWidth * scale);
        page.Save().StrokeColor(color).FillColor(color).LineWidth(width);
        page.MoveTo(px(route[0].X), py(route[0].Y));
        for (int i = 1; i < route.Length; i++)
        {
            page.LineTo(px(route[i].X), py(route[i].Y));
        }

        page.Stroke();
        double fromX = px(route[^2].X);
        double fromY = py(route[^2].Y);
        double toX = px(route[^1].X);
        double toY = py(route[^1].Y);
        double dx = toX - fromX;
        double dy = toY - fromY;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length > 0.001)
        {
            double ux = dx / length;
            double uy = dy / length;
            double size = 4 * width;
            (double tipX, double tipY) = (toX + (ux * 0.5 * width), toY + (uy * 0.5 * width));
            (double backX, double backY) = (tipX - (ux * size), tipY - (uy * size));
            page.MoveTo(tipX, tipY).LineTo(backX - (uy * size / 2), backY + (ux * size / 2)).LineTo(backX + (uy * size / 2), backY - (ux * size / 2)).Close().Fill();
        }

        page.Restore();
    }

    private void DrawBlock(PdfPage page, BlockElement block, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        GridRectangle bounds = new ElementGeometry(block).Bounds;
        double left = px(bounds.X);
        double top = py(bounds.Y);
        double width = bounds.Width * scale;
        double height = bounds.Height * scale;
        page.Save().StrokeColor(marked ? HighlightColor : PdfColor.Black).FillColor(PdfColor.White).LineWidth(Math.Max(0.6, OutlineWidth * scale));
        page.Rectangle(left, top, width, height).FillAndStroke();
        page.Restore();

        if (block.Value is not null)
        {
            Label(page, block.Name, bounds.X + (bounds.Width / 2d), bounds.Y - 0.45, px, py, scale);
        }

        double inset = BlockFormulaInset * scale;
        double areaWidth = width - (2 * inset);
        double areaHeight = height - (2 * inset);
        if (areaWidth <= 2 || areaHeight <= 2)
        {
            return;
        }

        // The formula shrinks until it fits the block (down to a readable minimum).
        MathNode formula = FormulaOf(block);
        var layout = new MathPdfLayout(font);
        double size = Math.Max(5, BlockFormulaSize * scale);
        MathBox box = layout.Layout(formula, size);
        while ((box.Width > areaWidth || box.Height > areaHeight) && size > 4)
        {
            size *= 0.92;
            box = layout.Layout(formula, size);
        }

        box.Draw(page, left + ((width - box.Width) / 2), top + ((height - box.Height) / 2) + box.Ascent);
    }

    private void DrawSum(PdfPage page, SumElement sum, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        double x = sum.Position.X;
        double y = sum.Position.Y;
        double radius = SumRadius * scale;
        page.Save().StrokeColor(marked ? HighlightColor : PdfColor.Black).FillColor(PdfColor.White).LineWidth(Math.Max(0.6, OutlineWidth * scale));
        page.Circle(px(x + 1), py(y + 1), radius).FillAndStroke();
        page.Restore();
        Label(page, "Σ", x + 1, y + 1.3, px, py, scale * 1.2);
        foreach (SumInput input in sum.Inputs)
        {
            (double sx, double sy) = input.Side switch
            {
                Side.Top => (1d, -0.15),
                Side.Bottom => (1d, 2.15),
                Side.Right => (2.15, 1.3),
                _ => (-0.15, 1.3),
            };
            Label(page, input.Sign == Sign.Plus ? "+" : "−", x + sx, y + sy, px, py, scale);
        }
    }

    private void DrawTerminal(PdfPage page, Element element, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        double x = element.Position.X;
        double y = element.Position.Y;
        (double X, double Y)[] shape = [(0, 0.25), (2, 0.25), (3, 1), (2, 1.75), (0, 1.75)];
        page.Save().StrokeColor(marked ? HighlightColor : PdfColor.Black).FillColor(PdfColor.White).LineWidth(Math.Max(0.6, OutlineWidth * scale));
        page.MoveTo(px(x + shape[0].X), py(y + shape[0].Y));
        foreach ((double sx, double sy) in shape.Skip(1))
        {
            page.LineTo(px(x + sx), py(y + sy));
        }

        page.Close().FillAndStroke().Restore();
        Label(page, element.Name, x + 1.4, y + 1.35, px, py, scale);
    }

    // A text centred on a grid point, its baseline at the given grid height; the size is in points.
    private void Label(PdfPage page, string text, double gx, double gy, Func<double, double> px, Func<double, double> py, double size)
    {
        if (size < 3)
        {
            return;
        }

        double width = font.Measure(text, size);
        page.Save().FillColor(PdfColor.Black).Text(font, size, px(gx) - (width / 2), py(gy), text).Restore();
    }

    // The formula of a block: its value, or its name when it has none or the value cannot be read.
    private static MathNode FormulaOf(BlockElement block)
    {
        ParseResult parsed = ExprParser.Parse(block.Value ?? block.Name);
        if (!parsed.IsSuccess)
        {
            parsed = ExprParser.Parse(block.Name);
        }

        return parsed.IsSuccess ? DisplayBuilder.FromExpr(parsed.Value!) : new MathNode.Text(block.Name);
    }
}
