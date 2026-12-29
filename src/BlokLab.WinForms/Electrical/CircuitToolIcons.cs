// Biblioteki: grafika i narzędzia edytora obwodu.
using System.Drawing.Drawing2D;
using BlokLab.Editing.Circuits;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>The small pictures of the tools of the circuit bar, drawn in the colour of the theme.</summary>
// Ikony narzędzi paska obwodu rysowane w kolorze motywu.
public static class CircuitToolIcons
{
    /// <summary>The size of an icon in pixels.</summary>
    // Rozmiar ikony.
    public const int Size = 20;

    /// <summary>The icon of the tool in the colour (the caller disposes it).</summary>
    // Ikona narzędzia.
    public static Bitmap Of(CircuitTool tool, Color color)
    {
        // Obraz.
        Bitmap bitmap = new(Size, Size);
        // Płótno obrazu.
        using Graphics graphics = Graphics.FromImage(bitmap);
        // Gładkie linie.
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Pióro.
        using Pen pen = new(color, 1.6F);
        // Środek.
        const int Middle = Size / 2;
        // Rysunek narzędzia.
        switch (tool)
        {
            // Rezystor: prostokąt z wyprowadzeniami.
            case CircuitTool.Resistor:
                // Wyprowadzenia.
                graphics.DrawLine(pen, 0, Middle, 4, Middle);
                // Drugie.
                graphics.DrawLine(pen, 16, Middle, Size, Middle);
                // Prostokąt.
                graphics.DrawRectangle(pen, 4, Middle - 4, 12, 8);
                // Koniec.
                break;
            // Cewka: trzy łuki.
            case CircuitTool.Inductor:
                // Każdy łuk.
                for (int k = 0; k < 3; k++)
                {
                    // Łuk.
                    graphics.DrawArc(pen, 1 + (k * 6), Middle - 3, 6, 6, 180, 180);
                }

                // Koniec.
                break;
            // Kondensator: dwie okładki.
            case CircuitTool.Capacitor:
                // Wyprowadzenia.
                graphics.DrawLine(pen, 0, Middle, 8, Middle);
                // Drugie.
                graphics.DrawLine(pen, 12, Middle, Size, Middle);
                // Okładka.
                graphics.DrawLine(pen, 8, 3, 8, Size - 3);
                // Okładka.
                graphics.DrawLine(pen, 12, 3, 12, Size - 3);
                // Koniec.
                break;
            // Źródła: koło ze strzałką albo z kreską.
            case CircuitTool.VoltageSource or CircuitTool.CurrentSource:
                // Koło.
                graphics.DrawEllipse(pen, 3, 3, 14, 14);
                // Napięcie: strzałka w górę (jak na zajęciach); prąd: kreska w poprzek.
                if (tool == CircuitTool.CurrentSource)
                {
                    // Kreska.
                    graphics.DrawLine(pen, 3, Middle, 17, Middle);
                }
                // Źródło napięcia.
                else
                {
                    // Strzałka.
                    using Pen arrow = new(color, 1.6F) { CustomEndCap = new AdjustableArrowCap(3, 3) };
                    // Linia ze strzałką.
                    graphics.DrawLine(arrow, Middle, 15, Middle, 6);
                }

                // Koniec.
                break;
            // Masa: kreska i trzy poziome.
            case CircuitTool.Ground:
                // Pion.
                graphics.DrawLine(pen, Middle, 2, Middle, 9);
                // Trzy kreski malejące.
                for (int k = 0; k < 3; k++)
                {
                    // Kreska.
                    graphics.DrawLine(pen, Middle - 8 + (k * 3), 9 + (k * 4), Middle + 8 - (k * 3), 9 + (k * 4));
                }

                // Koniec.
                break;
            // Przewód: linia z załamaniem i kropkami.
            case CircuitTool.Wire:
                // Poziomo.
                graphics.DrawLine(pen, 3, 5, 15, 5);
                // Pionowo.
                graphics.DrawLine(pen, 15, 5, 15, 16);
                // Kropki końców.
                graphics.DrawEllipse(pen, 1, 3, 4, 4);
                // Druga kropka.
                graphics.DrawEllipse(pen, 13, 15, 4, 4);
                // Koniec.
                break;
            // Zaznaczanie: strzałka kursora.
            default:
                // Wypełnienie.
                using (SolidBrush ink = new(color))
                {
                    // Trójkąt kursora.
                    graphics.FillPolygon(ink, new Point[] { new(5, 2), new(5, 17), new(9, 13), new(12, 19), new(14, 18), new(11, 12), new(16, 12) });
                }

                // Koniec.
                break;
        }

        // Obraz.
        return bitmap;
    }
}
