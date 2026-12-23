using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests;

/// <summary>
/// A formula measured before a window is drawn does not take ClearType away from the text of the window (see
/// <see cref="TextSmoothingWarmUp"/>): a button drawn afterwards is smoothed the way the system smooths text.
/// </summary>
public sealed class TextSmoothingWarmUpTests
{
    // ClearType leaves coloured edges on the letters; grey smoothing and none leave only greys.
    private static int ColouredPixels(Bitmap picture)
    {
        int coloured = 0;
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                Color pixel = picture.GetPixel(x, y);
                if (Math.Abs(pixel.R - pixel.B) > 40)
                {
                    coloured++;
                }
            }
        }

        return coloured;
    }

    [Fact]
    public void AButtonDrawnAfterAFormulaIsMeasured_IsSmoothedLikeTheSystem()
    {
        using (var renderer = new MathNodeRenderer())
        {
            _ = renderer.Measure(MathNode.EquationOf(new MathNode.Text("Y"), new MathNode.Text("G")), 20F, block: true);
        }

        using var form = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), ClientSize = new Size(320, 60), ShowInTaskbar = false, BackColor = Color.White };
        form.Controls.Add(new Button { Text = "Zadanie Mój krok Podpowiedź", FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.Black, Bounds = new Rectangle(10, 10, 300, 40) });
        form.Show();
        Application.DoEvents();
        using var picture = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
        form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.ClientSize));

        bool clearType = SystemInformation.IsFontSmoothingEnabled && SystemInformation.FontSmoothingType == 2;
        Assert.Equal(clearType, ColouredPixels(picture) > 0);
    }
}
