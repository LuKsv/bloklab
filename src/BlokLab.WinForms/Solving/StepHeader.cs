// Biblioteki: atrybuty projektanta, grafika; potem kontrolki i motywy.
using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The head of a step card (UX-024): the number of the step in a circle and the name of the rule as a pill. Its <see cref="Control.Text"/>
/// is the whole title („Krok 3 · Szeregowe”), so screen readers and tests read the same words as before.
/// </summary>
// Nagłówek kroku: numer w kółku i nazwa reguły; dziedziczy po Control i realizuje IThemed.
public sealed class StepHeader : Control, IThemed
{
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;

    /// <summary>A head for step <paramref name="number"/> whose rule is called <paramref name="ruleName"/>.</summary>
    // Konstruktor.
    public StepHeader(int number, string ruleName)
    {
        // Numer dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(ruleName);
        // Numer.
        Number = number;
        // Nazwa reguły.
        RuleName = ruleName;
        // Tekst.
        Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SolutionStepCardTitle, number, ruleName);
        // Nazwa dla czytników ekranu.
        AccessibleName = Text;
        // Rola: tekst.
        AccessibleRole = AccessibleRole.StaticText;
        // Bez fokusu.
        TabStop = false;
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        // Przezroczyste tło.
        BackColor = Color.Transparent;
    }

    /// <summary>The number of the step, shown in the circle.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (numer).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Number { get; }

    /// <summary>The name of the rule, shown in the pill.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (nazwa reguły).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string RuleName { get; }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Odświeżamy.
        Invalidate();
    }

    /// <inheritdoc/>
    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize) =>
        new(proposedSize.Width > 0 ? proposedSize.Width : Width, AccentButton.Scale(30, DeviceDpi));

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Grafika.
        Graphics g = e.Graphics;
        // DPI.
        int dpi = DeviceDpi;
        // Średnica kółka.
        int circle = Math.Min(Height, AccentButton.Scale(28, dpi));
        // Kółko.
        Rectangle disc = new(0, (Height - circle) / 2, circle, circle);
        // Zapamiętujemy wygładzanie.
        SmoothingMode before = g.SmoothingMode;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Pędzel…
        using (var brush = new SolidBrush(_palette.Accent))
        {
            // …kółko.
            g.FillEllipse(brush, disc);
        }

        // Przywracamy wygładzanie.
        g.SmoothingMode = before;
        // Czcionka numeru.
        using var numberFont = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold);
        // Numer w kółku.
        TextRenderer.DrawText(g, Number.ToString(System.Globalization.CultureInfo.InvariantCulture), numberFont, disc, _palette.AccentText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Czcionka nazwy.
        using var nameFont = new Font(Theme.UiFontFamily, 9.5F, FontStyle.Bold);
        // Odstęp.
        int gap = AccentButton.Scale(8, dpi);
        // Rozmiar tekstu.
        Size text = TextRenderer.MeasureText(g, RuleName, nameFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        // Wysokość pigułki.
        int height = text.Height + AccentButton.Scale(8, dpi);
        // Szerokość.
        int width = Math.Min(Width - disc.Right - gap, text.Width + AccentButton.Scale(20, dpi));
        // Pigułka.
        Rectangle pill = new(disc.Right + gap, (Height - height) / 2, Math.Max(1, width), height);
        // Tło pigułki.
        RoundedRectangle.Paint(g, pill, height / 2F, _palette.Bg, _palette.Border, 1);
        // Nazwa.
        TextRenderer.DrawText(g, RuleName, nameFont, pill, _palette.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
