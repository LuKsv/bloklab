using System.Drawing.Text;
using BlokLab.WinForms.Theming;

[assembly: AssemblyFixture(typeof(BlokLab.WinForms.Tests.TextSmoothingWarmUp))]

namespace BlokLab.WinForms.Tests;

/// <summary>
/// Measures plain text with GDI+ once, before any test. GDI+ keeps the smoothing of the first text it measures for the whole
/// process: when that first text is a formula (measured with <see cref="TextRenderingHint.AntiAliasGridFit"/>) and no window has
/// been drawn yet, the buttons and labels of every later window are drawn without ClearType, on the screen and in pictures. The
/// program draws its splash window before it measures any formula, so its text keeps ClearType; without this fixture the pictures
/// of the windows would depend on whether a test of formulas happened to run first.
/// </summary>
public sealed class TextSmoothingWarmUp
{
    /// <summary>Measures a word in the interface font with the default smoothing of the system.</summary>
    public TextSmoothingWarmUp()
    {
        using var font = new Font(Theme.UiFontFamily, 9F);
        using var bitmap = new Bitmap(1, 1);
        using Graphics g = Graphics.FromImage(bitmap);
        _ = g.MeasureString(Ui.AppName, font);
    }
}
