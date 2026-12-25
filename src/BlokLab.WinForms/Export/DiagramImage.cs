// Przestrzenie nazw projektu.
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw eksportu.
namespace BlokLab.WinForms.Export;

/// <summary>Draws a diagram into a picture (PNG, the clipboard) with the same canvas the window uses, fitted with a margin.</summary>
// Obraz schematu (klasa statyczna).
public static class DiagramImage
{
    /// <summary>The picture of <paramref name="diagram"/> in <paramref name="palette"/>; the long side is about <paramref name="longSide"/> pixels.</summary>
    // Rysuje schemat do obrazu.
    public static Bitmap Render(Diagram diagram, ThemePalette palette, int longSide = 1600)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Stan edytora.
        var state = new EditorState(Ui.EditorTexts);
        // Wczytujemy schemat.
        state.Load(diagram, Ui.PrintDiagram);
        // Granice.
        var bounds = BlokLab.Engine.Diagrams.Layout.DiagramBounds.GetBounds(diagram);
        // Proporcja.
        double shape = (bounds.Height + 2d) / Math.Max(1, bounds.Width + 2);
        // Szerokość.
        int width = Math.Max(64, longSide);
        // Wysokość.
        int height = Math.Max(64, (int)Math.Round(width * Math.Clamp(shape, 0.2, 5)));
        // Za wysoki…
        if (height > longSide)
        {
            // …węższy…
            width = Math.Max(64, (int)Math.Round(longSide / shape));
            // …wysokość.
            height = longSide;
        }

        // Płótno tylko do odczytu.
        using var canvas = new DiagramCanvas(state) { ReadOnly = true, Size = new Size(width, height) };
        // Motyw.
        canvas.ApplyTheme(palette);
        // Dopasowanie.
        canvas.FitToView();
        // Obraz.
        var bitmap = new Bitmap(width, height);
        // Rysujemy…
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            // …tło…
            g.Clear(palette.Surface);
            // …schemat.
            canvas.Render(g);
        }

        // Obraz.
        return bitmap;
    }
}
