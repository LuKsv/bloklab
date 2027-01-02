// Biblioteki: zapis PDF.
using BlokLab.Engine.Pdf;

// Przestrzeń nazw rysunku układu mechanicznego.
namespace BlokLab.Editing.Mechanics;

/// <summary>
/// Paints the drawing of a mechanical system into a PDF page as vectors (MEC-012): the same shapes as on the canvas (walls
/// and the floor with hatching, springs as zigzags, dampers as a cylinder with a piston, masses and plates, the arrows of
/// the displacements and the input in the accent colour).
/// </summary>
// Rysunek układu mechanicznego w PDF (wektorowo).
public static class MechanicalPdfPainter
{
    // Kolor akcentu (wejście).
    private static readonly PdfColor Accent = new(37, 99, 235);

    // Kolor kreskowania.
    private static readonly PdfColor Muted = new(110, 110, 110);

    // Rozmiar podpisów w jednostkach rysunku.
    private const double CaptionSize = 12;

    /// <summary>The PDF block of the drawing.</summary>
    // Blok PDF rysunku.
    public static PdfBlock.Drawing Of(MechanicalLayout layout)
    {
        // Rysunek musi być podany.
        ArgumentNullException.ThrowIfNull(layout);
        // Blok z funkcją rysującą.
        return new PdfBlock.Drawing(layout.Width, layout.Height, (page, font, left, top, scale) => Paint(page, font, layout, left, top, scale));
    }

    // Rysuje cały układ.
    private static void Paint(PdfPage page, PdfFont font, MechanicalLayout layout, double left, double top, double scale)
    {
        // Współrzędna x strony.
        double X(double x) => left + (x * scale);
        // Współrzędna y strony.
        double Y(double y) => top + (y * scale);
        // Ściany z kreskowaniem.
        foreach (MechanicalWall wall in layout.Walls)
        {
            // Linia ściany.
            page.LineWidth(1.2).StrokeColor(PdfColor.Black).Line(X(wall.Start.X), Y(wall.Start.Y), X(wall.End.X), Y(wall.End.Y));
            // Kreskowanie cienkie.
            page.LineWidth(0.6).StrokeColor(Muted);
            // Długość ściany.
            int length = Math.Max(Math.Abs(wall.End.X - wall.Start.X), Math.Abs(wall.End.Y - wall.Start.Y));
            // Co 10 jednostek.
            for (int offset = 0; offset <= length; offset += 10)
            {
                // Ściana pionowa.
                if (wall.Start.X == wall.End.X)
                {
                    // Punkt na ścianie.
                    int y = Math.Min(wall.Start.Y, wall.End.Y) + offset;
                    // Kreska ukośna na zewnątrz.
                    page.Line(X(wall.Start.X), Y(y), X(wall.Start.X + (wall.HatchX * 8)), Y(y + 8));
                }
                // Podłoże poziome.
                else
                {
                    // Punkt na podłożu.
                    int x = Math.Min(wall.Start.X, wall.End.X) + offset;
                    // Kreska ukośna w dół.
                    page.Line(X(x), Y(wall.Start.Y), X(x - 8), Y(wall.Start.Y + (wall.HatchY * 8)));
                }
            }
        }

        // Pióro elementów.
        page.LineWidth(1.2).StrokeColor(PdfColor.Black).FillColor(PdfColor.Black);
        // Elementy z podpisami.
        foreach (MechanicalLink link in layout.Links)
        {
            // Łamana symbolu.
            foreach ((double along1, double across1, double along2, double across2) in link.IsDamper ? DamperLines : SpringLines)
            {
                // Odcinek.
                (double x1, double y1) = At(link, along1, across1);
                // Drugi koniec.
                (double x2, double y2) = At(link, along2, across2);
                // Rysujemy.
                page.Line(X(x1), Y(y1), X(x2), Y(y2));
            }

            // Środek elementu.
            (double mx, double my) = ((link.Start.X + link.End.X) / 2.0, (link.Start.Y + link.End.Y) / 2.0);
            // Podpis nad elementem albo obok.
            (double lx, double ly) = link.IsHorizontal ? (mx - 6, my - 18) : (mx + 12, my + 4);
            // Tekst.
            page.Text(font, CaptionSize * scale, X(lx), Y(ly), link.Label);
        }

        // Masy i płytki.
        foreach (MechanicalBox box in layout.Boxes)
        {
            // Prostokąt.
            page.Rectangle(X(box.TopLeft.X), Y(box.TopLeft.Y), box.Width * scale, box.Height * scale).Stroke();
            // Podpis masy w środku przy dole.
            if (box.IsMass)
            {
                // Tekst.
                page.Text(font, CaptionSize * scale, X(box.TopLeft.X + (box.Width / 2.0) - 5), Y(box.Bottom - 16), box.Label);
            }
        }

        // Strzałki.
        foreach (MechanicalArrow arrow in layout.Arrows)
        {
            // Kolor: akcent dla wejścia.
            PdfColor color = arrow.IsInput ? Accent : PdfColor.Black;
            // Pióro i pędzel.
            page.StrokeColor(color).FillColor(color);
            // Strzałka.
            Arrow(page, X(arrow.From.X), Y(arrow.From.Y), X(arrow.To.X), Y(arrow.To.Y), scale);
            // Podpis za strzałką.
            page.FillColor(PdfColor.Black).Text(font, CaptionSize * scale, X(arrow.To.X + 3), Y(arrow.To.Y + 4), arrow.Label);
        }

        // Kolor czarny na koniec.
        page.StrokeColor(PdfColor.Black).FillColor(PdfColor.Black);
    }

    // Odcinki sprężyny (ułamek długości wzdłuż, odchylenie w poprzek).
    private static IEnumerable<(double, double, double, double)> SpringLines
    {
        // Łamana.
        get
        {
            // Proste wejście.
            yield return (0, 0, 0.2, 0);
            // Poprzedni wierzchołek.
            (double along, double across) = (0.2, 0);
            // Zęby zygzaka.
            const int Teeth = 8;
            // Każdy ząb.
            for (int tooth = 1; tooth <= Teeth; tooth++)
            {
                // Wierzchołek na przemian w górę i w dół.
                (double nextAlong, double nextAcross) = (0.2 + (0.6 * (tooth - 0.5) / Teeth), tooth % 2 == 0 ? 8 : -8);
                // Odcinek.
                yield return (along, across, nextAlong, nextAcross);
                // Dalej.
                (along, across) = (nextAlong, nextAcross);
            }

            // Powrót na oś.
            yield return (along, across, 0.8, 0);
            // Proste wyjście.
            yield return (0.8, 0, 1, 0);
        }
    }

    // Odcinki tłumika.
    private static IEnumerable<(double, double, double, double)> DamperLines =>
    [
        // Pręt do tłoka.
        (0, 0, 0.5, 0),
        // Tłok.
        (0.5, -8, 0.5, 8),
        // Dno cylindra.
        (0.65, -11, 0.65, 11),
        // Górna ścianka.
        (0.35, -11, 0.65, -11),
        // Dolna ścianka.
        (0.35, 11, 0.65, 11),
        // Pręt od cylindra.
        (0.65, 0, 1, 0),
    ];

    // Punkt elementu: ułamek długości wzdłuż i odchylenie w poprzek.
    private static (double X, double Y) At(MechanicalLink link, double along, double across)
    {
        // Kierunek.
        (double dx, double dy) = (link.End.X - link.Start.X, link.End.Y - link.Start.Y);
        // Długość.
        double length = Math.Max(1e-9, Math.Sqrt((dx * dx) + (dy * dy)));
        // Wektor w poprzek.
        (double nx, double ny) = (-dy / length, dx / length);
        // Punkt.
        return (link.Start.X + (dx * along) + (nx * across), link.Start.Y + (dy * along) + (ny * across));
    }

    // Strzałka z trójkątnym grotem.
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
