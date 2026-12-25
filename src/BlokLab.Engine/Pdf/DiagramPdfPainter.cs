// Biblioteki: niezmienne tablice, wzory, parser wyrażeń, schemat i układ.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// Draws a block diagram on a PDF page as vector shapes: blocks with their formulas, summing junctions with signs, pickoff dots, input and output
/// arrows, and wires with arrowheads. Shapes and routes come from the same geometry as the editor, so the picture matches the screen.
/// </summary>
// Rysuje schemat blokowy na stronie PDF (przewody, bloki, sumatory, węzły, wejścia i wyjścia).
public sealed class DiagramPdfPainter(PdfFont font)
{
    // Wymiary rysunku w jednostkach siatki: skala, grubości linii, promienie i wzory w blokach.
    private const double MaxPointsPerUnit = 16;
    private const double WireWidth = 0.1;
    private const double OutlineWidth = 0.08;
    private const double SumRadius = 0.9;
    private const double BranchRadius = 0.32;
    private const double BlockFormulaInset = 0.35;
    private const double BlockFormulaSize = 0.85;

    // Kolor zaznaczonych elementów (czerwony).
    private static readonly PdfColor HighlightColor = new(200, 0, 0);

    /// <summary>The size in points the diagram needs at a given scale (points per grid unit), with one unit of margin around.</summary>
    // Rozmiar rysunku w punktach przy danej skali.
    public static (double Width, double Height) SizeAt(Diagram diagram, double pointsPerUnit)
    {
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Prostokąt obejmujący schemat.
        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        // Szerokość i wysokość z marginesem jednej kratki z każdej strony.
        return ((bounds.Width + 2) * pointsPerUnit, (bounds.Height + 2) * pointsPerUnit);
    }

    /// <summary>
    /// Draws the diagram in the box whose top-left corner is (<paramref name="x"/>, <paramref name="y"/>), as large as fits (at most
    /// 16 points per grid unit) and centred horizontally. Returns the height used, in points.
    /// </summary>
    // Rysuje schemat w podanym prostokącie strony; zwraca wysokość rysunku.
    public double Draw(PdfPage page, Diagram diagram, double x, double y, double maxWidth, double maxHeight, IReadOnlySet<string>? highlighted = null)
    {
        // Strona musi być podana.
        ArgumentNullException.ThrowIfNull(page);
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Pusty schemat nie zajmuje miejsca.
        if (diagram.Elements.IsEmpty)
        {
            // Wysokość zero.
            return 0;
        }

        // Prostokąt obejmujący schemat.
        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        // Szerokość w kratkach z marginesem.
        double unitsWide = bounds.Width + 2;
        // Wysokość w kratkach z marginesem.
        double unitsHigh = bounds.Height + 2;
        // Skala: największa, przy której rysunek się mieści (nie większa niż limit).
        double scale = Math.Min(MaxPointsPerUnit, Math.Min(maxWidth / unitsWide, maxHeight / unitsHigh));
        // Lewy brzeg, żeby rysunek był na środku.
        double left = x + ((maxWidth - (unitsWide * scale)) / 2);
        // Kratka X na punkty strony.
        double Px(double gx) => left + ((gx - bounds.X + 1) * scale);
        // Kratka Y na punkty strony.
        double Py(double gy) => y + ((gy - bounds.Y + 1) * scale);

        // Trasy wszystkich przewodów.
        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        // Zapamiętujemy stan grafiki.
        page.Save();
        // Najpierw przewody (pod elementami).
        foreach (Wire wire in diagram.Wires)
        {
            // Rysujemy przewód z trasą.
            if (routes.TryGetValue(wire.Id, out ImmutableArray<GridPoint> route) && route.Length >= 2)
            {
                // Przewód zaznaczony albo zwykły.
                DrawWire(page, route, Px, Py, scale, highlighted?.Contains(wire.Id) == true);
            }
        }

        // Potem elementy.
        foreach (Element element in diagram.Elements)
        {
            // Czy element jest zaznaczony.
            bool marked = highlighted?.Contains(element.Id) == true;
            // Rysunek zależy od rodzaju elementu.
            switch (element)
            {
                // Blok.
                case BlockElement block:
                    // Prostokąt ze wzorem.
                    DrawBlock(page, block, Px, Py, scale, marked);
                    // Koniec przypadku.
                    break;
                // Sumator.
                case SumElement sum:
                    // Koło ze znakami.
                    DrawSum(page, sum, Px, Py, scale, marked);
                    // Koniec przypadku.
                    break;
                // Węzeł zaczepowy.
                case BranchElement:
                    // Kropka.
                    page.FillColor(marked ? HighlightColor : PdfColor.Black).Circle(Px(element.Position.X), Py(element.Position.Y), BranchRadius * scale).Fill();
                    // Koniec przypadku.
                    break;
                // Wejście albo wyjście.
                case InputElement or OutputElement:
                    // Strzałka z nazwą.
                    DrawTerminal(page, element, Px, Py, scale, marked);
                    // Koniec przypadku.
                    break;
            }

            // Sumatory i węzły z numerem dostają podpis.
            if (element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is int number)
            {
                // Numer jako tekst.
                string text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                // Przesunięcie podpisu od elementu.
                (double dx, double dy) = element is SumElement ? (1d, -0.3) : (0.7, -0.55);
                // Podpis z numerem.
                Label(page, text, element.Position.X + dx, element.Position.Y + dy, Px, Py, scale);
            }
        }

        // Przywracamy stan grafiki.
        page.Restore();
        // Wysokość rysunku.
        return unitsHigh * scale;
    }

    // Rysuje przewód jako łamaną ze strzałką na końcu.
    private void DrawWire(PdfPage page, ImmutableArray<GridPoint> route, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        // Kolor: czerwony albo szary.
        PdfColor color = marked ? HighlightColor : PdfColor.Grey(70);
        // Grubość linii (co najmniej 0,6 pt).
        double width = Math.Max(0.6, WireWidth * scale);
        // Ustawienia linii.
        page.Save().StrokeColor(color).FillColor(color).LineWidth(width);
        // Początek trasy.
        page.MoveTo(px(route[0].X), py(route[0].Y));
        // Kolejne punkty trasy.
        for (int i = 1; i < route.Length; i++)
        {
            // Odcinek do punktu.
            page.LineTo(px(route[i].X), py(route[i].Y));
        }

        // Rysujemy łamaną.
        page.Stroke();
        // Ostatni odcinek: początek X.
        double fromX = px(route[^2].X);
        // Początek Y.
        double fromY = py(route[^2].Y);
        // Koniec X.
        double toX = px(route[^1].X);
        // Koniec Y.
        double toY = py(route[^1].Y);
        // Kierunek X.
        double dx = toX - fromX;
        // Kierunek Y.
        double dy = toY - fromY;
        // Długość ostatniego odcinka.
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        // Strzałka tylko na niezerowym odcinku.
        if (length > 0.001)
        {
            // Wektor jednostkowy X.
            double ux = dx / length;
            // Wektor jednostkowy Y.
            double uy = dy / length;
            // Wielkość strzałki.
            double size = 4 * width;
            // Czubek strzałki.
            (double tipX, double tipY) = (toX + (ux * 0.5 * width), toY + (uy * 0.5 * width));
            // Środek podstawy strzałki.
            (double backX, double backY) = (tipX - (ux * size), tipY - (uy * size));
            // Trójkąt strzałki wypełniony.
            page.MoveTo(tipX, tipY).LineTo(backX - (uy * size / 2), backY + (ux * size / 2)).LineTo(backX + (uy * size / 2), backY - (ux * size / 2)).Close().Fill();
        }

        // Przywracamy stan grafiki.
        page.Restore();
    }

    // Rysuje blok: prostokąt, nazwa nad nim i wzór w środku.
    private void DrawBlock(PdfPage page, BlockElement block, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        // Prostokąt bloku w kratkach.
        GridRectangle bounds = new ElementGeometry(block).Bounds;
        // Lewy brzeg w punktach.
        double left = px(bounds.X);
        // Górny brzeg w punktach.
        double top = py(bounds.Y);
        // Szerokość w punktach.
        double width = bounds.Width * scale;
        // Wysokość w punktach.
        double height = bounds.Height * scale;
        // Ustawienia: kolor ramki, białe tło, grubość.
        page.Save().StrokeColor(marked ? HighlightColor : PdfColor.Black).FillColor(PdfColor.White).LineWidth(Math.Max(0.6, OutlineWidth * scale));
        // Prostokąt wypełniony i obrysowany.
        page.Rectangle(left, top, width, height).FillAndStroke();
        // Przywracamy stan grafiki.
        page.Restore();

        // Blok z wartością ma nazwę nad sobą.
        if (block.Value is not null)
        {
            // Podpis z nazwą.
            Label(page, block.Name, bounds.X + (bounds.Width / 2d), bounds.Y - 0.45, px, py, scale);
        }

        // Margines wzoru.
        double inset = BlockFormulaInset * scale;
        // Szerokość miejsca na wzór.
        double areaWidth = width - (2 * inset);
        // Wysokość miejsca na wzór.
        double areaHeight = height - (2 * inset);
        // Za mały blok na wzór.
        if (areaWidth <= 2 || areaHeight <= 2)
        {
            // Bez wzoru.
            return;
        }

        // The formula shrinks until it fits the block (down to a readable minimum).
        MathNode formula = FormulaOf(block);
        // Składanie wzoru.
        var layout = new MathPdfLayout(font);
        // Rozmiar czcionki wzoru.
        double size = Math.Max(5, BlockFormulaSize * scale);
        // Układ wzoru.
        MathBox box = layout.Layout(formula, size);
        // Zmniejszamy, dopóki się nie mieści.
        while ((box.Width > areaWidth || box.Height > areaHeight) && size > 4)
        {
            // Mniejsza czcionka.
            size *= 0.92;
            // Nowy układ.
            box = layout.Layout(formula, size);
        }

        // Wzór na środku bloku.
        box.Draw(page, left + ((width - box.Width) / 2), top + ((height - box.Height) / 2) + box.Ascent);
    }

    // Rysuje sumator: koło, Σ i znaki wejść.
    private void DrawSum(PdfPage page, SumElement sum, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        // Pozycja X.
        double x = sum.Position.X;
        // Pozycja Y.
        double y = sum.Position.Y;
        // Promień w punktach.
        double radius = SumRadius * scale;
        // Ustawienia: kolor ramki, białe tło, grubość.
        page.Save().StrokeColor(marked ? HighlightColor : PdfColor.Black).FillColor(PdfColor.White).LineWidth(Math.Max(0.6, OutlineWidth * scale));
        // Koło.
        page.Circle(px(x + 1), py(y + 1), radius).FillAndStroke();
        // Przywracamy stan grafiki.
        page.Restore();
        // Znak Σ w środku.
        Label(page, "Σ", x + 1, y + 1.3, px, py, scale * 1.2);
        // Dla każdego wejścia.
        foreach (SumInput input in sum.Inputs)
        {
            // Miejsce znaku zależne od strony wejścia.
            (double sx, double sy) = input.Side switch
            {
                // Góra.
                Side.Top => (1d, -0.15),
                // Dół.
                Side.Bottom => (1d, 2.15),
                // Prawa.
                Side.Right => (2.15, 1.3),
                // Lewa.
                _ => (-0.15, 1.3),
            };
            // Znak + albo −.
            Label(page, input.Sign == Sign.Plus ? "+" : "−", x + sx, y + sy, px, py, scale);
        }
    }

    // Rysuje wejście albo wyjście: pięciokąt-strzałkę z nazwą.
    private void DrawTerminal(PdfPage page, Element element, Func<double, double> px, Func<double, double> py, double scale, bool marked)
    {
        // Pozycja X.
        double x = element.Position.X;
        // Pozycja Y.
        double y = element.Position.Y;
        // Wierzchołki kształtu w kratkach.
        (double X, double Y)[] shape = [(0, 0.25), (2, 0.25), (3, 1), (2, 1.75), (0, 1.75)];
        // Ustawienia: kolor ramki, białe tło, grubość.
        page.Save().StrokeColor(marked ? HighlightColor : PdfColor.Black).FillColor(PdfColor.White).LineWidth(Math.Max(0.6, OutlineWidth * scale));
        // Pierwszy wierzchołek.
        page.MoveTo(px(x + shape[0].X), py(y + shape[0].Y));
        // Pozostałe wierzchołki.
        foreach ((double sx, double sy) in shape.Skip(1))
        {
            // Odcinek do wierzchołka.
            page.LineTo(px(x + sx), py(y + sy));
        }

        // Domykamy, wypełniamy i obrysowujemy.
        page.Close().FillAndStroke().Restore();
        // Nazwa w środku.
        Label(page, element.Name, x + 1.4, y + 1.35, px, py, scale);
    }

    // A text centred on a grid point, its baseline at the given grid height; the size is in points.
    private void Label(PdfPage page, string text, double gx, double gy, Func<double, double> px, Func<double, double> py, double size)
    {
        // Za mały tekst pomijamy.
        if (size < 3)
        {
            // Bez tekstu.
            return;
        }

        // Szerokość tekstu.
        double width = font.Measure(text, size);
        // Tekst czarny, wyśrodkowany.
        page.Save().FillColor(PdfColor.Black).Text(font, size, px(gx) - (width / 2), py(gy), text).Restore();
    }

    // The formula of a block: its value, or its name when it has none or the value cannot be read.
    private static MathNode FormulaOf(BlockElement block)
    {
        // Parsujemy wartość albo nazwę.
        ParseResult parsed = ExprParser.Parse(block.Value ?? block.Name);
        // Wartość nie do odczytania.
        if (!parsed.IsSuccess)
        {
            // Bierzemy nazwę.
            parsed = ExprParser.Parse(block.Name);
        }

        // Wzór albo zwykły tekst.
        return parsed.IsSuccess ? DisplayBuilder.FromExpr(parsed.Value!) : new MathNode.Text(block.Name);
    }
}
