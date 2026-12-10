using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Export;

/// <summary>Draws a diagram into a picture (PNG, the clipboard) with the same canvas the window uses, fitted with a margin.</summary>
public static class DiagramImage
{
    /// <summary>The picture of <paramref name="diagram"/> in <paramref name="palette"/>; the long side is about <paramref name="longSide"/> pixels.</summary>
    public static Bitmap Render(Diagram diagram, ThemePalette palette, int longSide = 1600)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(palette);
        var state = new EditorState(Ui.EditorTexts);
        state.Load(diagram, Ui.PrintDiagram);
        var bounds = BlokLab.Engine.Diagrams.Layout.DiagramBounds.GetBounds(diagram);
        double shape = (bounds.Height + 2d) / Math.Max(1, bounds.Width + 2);
        int width = Math.Max(64, longSide);
        int height = Math.Max(64, (int)Math.Round(width * Math.Clamp(shape, 0.2, 5)));
        if (height > longSide)
        {
            width = Math.Max(64, (int)Math.Round(longSide / shape));
            height = longSide;
        }

        using var canvas = new DiagramCanvas(state) { ReadOnly = true, Size = new Size(width, height) };
        canvas.ApplyTheme(palette);
        canvas.FitToView();
        var bitmap = new Bitmap(width, height);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(palette.Surface);
            canvas.Render(g);
        }

        return bitmap;
    }
}
