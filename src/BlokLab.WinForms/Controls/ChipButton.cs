// Przestrzeń nazw wzorów; potem motywy.
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>A pill-shaped button with a formula written in the math font (the website's <c>.chip</c>), e.g. an example to try.</summary>
// Przycisk-pigułka (np. wstawia znak do wzoru); dziedziczy po Button i realizuje IThemed.
public sealed class ChipButton : Button, IThemed
{
    // Czcionka wzorów.
    private readonly GdiMathFont _mathFont = new();
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Czy mysz nad przyciskiem.
    private bool _hover;

    /// <summary>A chip showing <paramref name="text"/>.</summary>
    // Konstruktor z napisem.
    public ChipButton(string text)
    {
        // Napis.
        Text = text;
        // Nazwa dla czytników ekranu.
        AccessibleName = text;
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Kursor: dłoń.
        Cursor = Cursors.Hand;
    }

    // Rozmiar tekstu w pikselach.
    private float TextPixels => 10.5F * DeviceDpi / 72F;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Odświeżamy.
        Invalidate();
    }

    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Szerokość tekstu.
        float width = _mathFont.Width(Text, TextPixels);
        // Tekst z marginesami.
        return new Size((int)MathF.Ceiling(width) + (2 * LogicalToDeviceUnits(Theme.Space(2) + 2)), (int)MathF.Ceiling(TextPixels * 1.6F));
    }

    // Mysz weszła.
    protected override void OnMouseEnter(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseEnter(e);
        // Najechany.
        _hover = true;
        // Odświeżamy.
        Invalidate();
    }

    // Mysz wyszła.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Nie najechany.
        _hover = false;
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs pevent)
    {
        // Grafika.
        Graphics g = pevent.Graphics;
        // Tło rodzica.
        g.Clear(Parent?.BackColor ?? _palette.Bg);
        // Fokus z klawiatury.
        bool focusRing = Focused && ShowFocusCues;
        // Grubość obwódki.
        int ring = focusRing ? LogicalToDeviceUnits(2) : 0;
        // Kształt pigułki.
        Rectangle pill = Rectangle.Inflate(ClientRectangle, -ring, -ring);
        // Pigułka z ramką.
        RoundedRectangle.Paint(g, pill, pill.Height / 2F, _palette.Surface, _hover || focusRing ? _palette.Accent : _palette.Border, LogicalToDeviceUnits(1));
        // Fokus…
        if (focusRing)
        {
            // …obwódka.
            RoundedRectangle.Paint(g, ClientRectangle, Height / 2F, Color.Transparent, _palette.Focus, ring);
        }

        // Rozmiar tekstu.
        float size = TextPixels;
        // Szerokość.
        float width = _mathFont.Width(Text, size);
        // Linia bazowa.
        float baseline = (Height / 2F) + (0.3F * size);
        // Pędzel.
        using var brush = new SolidBrush(_palette.Text);
        // Tekst na środku.
        _mathFont.Draw(g, Text, size, (Width - width) / 2F, baseline, brush);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …czcionka.
            _mathFont.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
