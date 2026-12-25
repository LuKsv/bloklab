// Biblioteki: model obwodu i zapis PDF.
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Pdf;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>
/// Paints a circuit drawing into a PDF page as vectors (ELE-020): the same symbols as on the canvas (a resistor as a
/// rectangle, an inductor as arcs, a capacitor as two plates, sources as circles with arrows, the ground), the captions, the
/// dots of the nodes and the output arrow; the parts a step speaks about in the accent colour.
/// </summary>
// Rysunek obwodu w PDF (wektorowo).
public static class CircuitPdfPainter
{
    // Kolor akcentu (podświetlenie i wyjście).
    private static readonly PdfColor Accent = new(37, 99, 235);

    // Rozmiar podpisów w jednostkach rysunku.
    private const double CaptionSize = 12;

    /// <summary>The PDF block of the drawing of a step (plain or operator circuit, marked parts), or null for another picture.</summary>
    // Blok PDF rysunku kroku albo null.
    public static PdfBlock? PictureOf(object snapshot) => snapshot is CircuitSnapshot circuit && !circuit.Circuit.Parts.IsEmpty
        // Rysunek obwodu kroku.
        ? Of(CircuitLayout.Of(circuit.Circuit, circuit.Operator), new HashSet<string>(circuit.MarkedParts, StringComparer.Ordinal))
        // Inny rysunek.
        : null;

    /// <summary>The PDF block of the drawing with the marked parts.</summary>
    // Blok PDF rysunku.
    public static PdfBlock.Drawing Of(CircuitLayout layout, IReadOnlySet<string> marked)
    {
        // Rysunek musi być podany.
        ArgumentNullException.ThrowIfNull(layout);
        // Zbiór musi być podany.
        ArgumentNullException.ThrowIfNull(marked);
        // Blok z funkcją rysującą.
        return new PdfBlock.Drawing(layout.Width, layout.DrawingHeight, (page, font, left, top, scale) => Paint(page, font, layout, marked, left, top, scale));
    }

    // Rysuje cały obwód.
    private static void Paint(PdfPage page, PdfFont font, CircuitLayout layout, IReadOnlySet<string> marked, double left, double top, double scale)
    {
        // Współrzędna x strony.
        double X(double x) => left + (x * scale);
        // Współrzędna y strony.
        double Y(double y) => top + (y * scale);
        // Grubość linii.
        page.LineWidth(1.2).StrokeColor(PdfColor.Black).FillColor(PdfColor.Black);
        // Przewody.
        foreach (CircuitWire wire in layout.Wires)
        {
            // Odcinek.
            page.Line(X(wire.From.X), Y(wire.From.Y), X(wire.To.X), Y(wire.To.Y));
        }

        // Kropki węzłów.
        foreach (LayoutPoint point in layout.Junctions)
        {
            // Kropka.
            page.Circle(X(point.X), Y(point.Y), 3 * scale).Fill();
        }

        // Masy.
        foreach (LayoutPoint ground in layout.Grounds)
        {
            // Pion.
            page.Line(X(ground.X), Y(ground.Y), X(ground.X), Y(ground.Y + 12));
            // Trzy kreski malejące.
            for (int k = 0; k < 3; k++)
            {
                // Połowa długości.
                int half = 12 - (k * 4);
                // Kreska.
                page.Line(X(ground.X - half), Y(ground.Y + 12 + (k * 5)), X(ground.X + half), Y(ground.Y + 12 + (k * 5)));
            }
        }

        // Elementy z podpisami.
        foreach (PlacedPart part in layout.Parts)
        {
            // Kolor: akcent dla podświetlonych.
            PdfColor color = marked.Contains(part.Part.Name) ? Accent : PdfColor.Black;
            // Pióro i pędzel.
            page.StrokeColor(color).FillColor(color);
            // Symbol.
            Symbol(page, part, X, Y, scale);
            // Podpis (linia bazowa pod górą napisu).
            page.Text(font, CaptionSize * scale, X(part.LabelAt.X), Y(part.LabelAt.Y + CaptionSize), part.Label);
        }

        // Strzałka wyjścia.
        if (layout.Output is { } output)
        {
            // Kolor akcentu.
            page.StrokeColor(Accent).FillColor(Accent);
            // Strzałka, gdy ma długość.
            if (output.From != output.To)
            {
                // Strzałka.
                Arrow(page, X(output.From.X), Y(output.From.Y), X(output.To.X), Y(output.To.Y), scale);
            }

            // Podpis.
            page.Text(font, CaptionSize * scale, X(output.LabelAt.X), Y(output.LabelAt.Y + CaptionSize), output.Label);
        }

        // Kolor czarny na koniec.
        page.StrokeColor(PdfColor.Black).FillColor(PdfColor.Black);
    }

    // Symbol jednego elementu.
    private static void Symbol(PdfPage page, PlacedPart part, Func<double, double> x, Func<double, double> y, double scale)
    {
        // Ciało elementu.
        (int left, int top, int width, int height) = part.Body;
        // Poziomo.
        bool horizontal = part.Orientation == PartOrientation.Horizontal;
        // Według klasy elementu.
        switch (part.Part)
        {
            // Rezystor: prostokąt.
            case ResistorPart:
                // Prostokąt wewnątrz ciała.
                (int bx, int by, int bw, int bh) = horizontal ? (left + 10, top + 4, width - 20, height - 8) : (left + 4, top + 10, width - 8, height - 20);
                // Obrys.
                page.Rectangle(x(bx), y(by), bw * scale, bh * scale).Stroke();
                // Wyprowadzenia.
                Leads(page, part, 10, x, y);
                // Koniec.
                break;
            // Cewka: cztery łuki.
            case InductorPart:
                // Średnica łuku.
                int arc = (horizontal ? width : height) / 4;
                // Każdy łuk.
                for (int k = 0; k < 4; k++)
                {
                    // Łuk poziomy wygięty w górę albo pionowy w lewo.
                    if (horizontal)
                    {
                        // Początek łuku.
                        double x0 = left + (k * arc);
                        // Łuk z krzywej Béziera.
                        page.MoveTo(x(x0), y(part.Center.Y)).CurveTo(x(x0), y(part.Center.Y - (arc * 2 / 3.0)), x(x0 + arc), y(part.Center.Y - (arc * 2 / 3.0)), x(x0 + arc), y(part.Center.Y)).Stroke();
                    }
                    // Pionowo.
                    else
                    {
                        // Początek łuku.
                        double y0 = top + (k * arc);
                        // Łuk z krzywej Béziera.
                        page.MoveTo(x(part.Center.X), y(y0)).CurveTo(x(part.Center.X + (arc * 2 / 3.0)), y(y0), x(part.Center.X + (arc * 2 / 3.0)), y(y0 + arc), x(part.Center.X), y(y0 + arc)).Stroke();
                    }
                }

                // Koniec.
                break;
            // Kondensator: dwie okładki.
            case CapacitorPart:
                // Odstęp okładek.
                const int Plates = 8;
                // Długość okładki.
                int plate = (horizontal ? height : width) + 8;
                // Poziomo: okładki pionowe.
                if (horizontal)
                {
                    // Lewa.
                    page.Line(x(part.Center.X - (Plates / 2)), y(part.Center.Y - (plate / 2)), x(part.Center.X - (Plates / 2)), y(part.Center.Y + (plate / 2)));
                    // Prawa.
                    page.Line(x(part.Center.X + (Plates / 2)), y(part.Center.Y - (plate / 2)), x(part.Center.X + (Plates / 2)), y(part.Center.Y + (plate / 2)));
                }
                // Pionowo: okładki poziome.
                else
                {
                    // Górna.
                    page.Line(x(part.Center.X - (plate / 2)), y(part.Center.Y - (Plates / 2)), x(part.Center.X + (plate / 2)), y(part.Center.Y - (Plates / 2)));
                    // Dolna.
                    page.Line(x(part.Center.X - (plate / 2)), y(part.Center.Y + (Plates / 2)), x(part.Center.X + (plate / 2)), y(part.Center.Y + (Plates / 2)));
                }

                // Wyprowadzenia.
                Leads(page, part, (CircuitLayout.PartLength / 2) - (Plates / 2), x, y);
                // Koniec.
                break;
            // Źródła: koło ze strzałką.
            default:
                // Średnica koła.
                int size = CircuitLayout.PartThickness + 12;
                // Koło.
                page.Circle(x(part.Center.X), y(part.Center.Y), size / 2.0 * scale).Stroke();
                // Wyprowadzenia.
                Leads(page, part, (CircuitLayout.PartLength - size) / 2, x, y);
                // Kierunek strzałki: do „+”.
                int sign = part.PlusFirst ? -1 : 1;
                // Źródło prądu: strzałka w kole.
                if (part.Part is CurrentSourcePart)
                {
                    // Strzałka w osi.
                    (double fx, double fy, double tx, double ty) = horizontal
                        ? (part.Center.X - (sign * 10), part.Center.Y, part.Center.X + (sign * 10), part.Center.Y)
                        : (part.Center.X, part.Center.Y - (sign * 10), part.Center.X, part.Center.Y + (sign * 10));
                    // Strzałka.
                    Arrow(page, x(fx), y(fy), x(tx), y(ty), scale);
                }
                // Źródło napięcia: kreska w kole i strzałka obok.
                else if (horizontal)
                {
                    // Kreska.
                    page.Line(x(part.Center.X - (size / 2)), y(part.Center.Y), x(part.Center.X + (size / 2)), y(part.Center.Y));
                    // Strzałka pod kołem.
                    Arrow(page, x(part.Center.X - (sign * 16)), y(part.Center.Y + (size / 2) + 8), x(part.Center.X + (sign * 16)), y(part.Center.Y + (size / 2) + 8), scale);
                }
                // Pionowo.
                else
                {
                    // Kreska.
                    page.Line(x(part.Center.X), y(part.Center.Y - (size / 2)), x(part.Center.X), y(part.Center.Y + (size / 2)));
                    // Strzałka z lewej.
                    Arrow(page, x(part.Center.X - (size / 2) - 8), y(part.Center.Y - (sign * 16)), x(part.Center.X - (size / 2) - 8), y(part.Center.Y + (sign * 16)), scale);
                }

                // Koniec.
                break;
        }
    }

    // Wyprowadzenia elementu o danej długości.
    private static void Leads(PdfPage page, PlacedPart part, int length, Func<double, double> x, Func<double, double> y)
    {
        // Poziomo.
        if (part.Orientation == PartOrientation.Horizontal)
        {
            // Lewe.
            page.Line(x(part.First.X), y(part.First.Y), x(part.First.X + length), y(part.First.Y));
            // Prawe.
            page.Line(x(part.Second.X - length), y(part.Second.Y), x(part.Second.X), y(part.Second.Y));
        }
        // Pionowo.
        else
        {
            // Górne.
            page.Line(x(part.First.X), y(part.First.Y), x(part.First.X), y(part.First.Y + length));
            // Dolne.
            page.Line(x(part.Second.X), y(part.Second.Y - length), x(part.Second.X), y(part.Second.Y));
        }
    }

    // Strzałka z grotem w punkcie końcowym.
    private static void Arrow(PdfPage page, double fromX, double fromY, double toX, double toY, double scale)
    {
        // Linia.
        page.Line(fromX, fromY, toX, toY);
        // Długość.
        double length = Math.Max(1e-9, Math.Sqrt(((toX - fromX) * (toX - fromX)) + ((toY - fromY) * (toY - fromY))));
        // Kierunek jednostkowy.
        (double ux, double uy) = ((toX - fromX) / length, (toY - fromY) / length);
        // Rozmiar grota.
        double head = 6 * scale;
        // Grot: trójkąt.
        page.MoveTo(toX, toY).LineTo(toX - (ux * head) - (uy * head / 2), toY - (uy * head) + (ux * head / 2)).LineTo(toX - (ux * head) + (uy * head / 2), toY - (uy * head) - (ux * head / 2)).Close().Fill();
    }
}
