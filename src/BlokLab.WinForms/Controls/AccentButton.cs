// Biblioteka z atrybutami dla projektanta; potem motywy.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// The main button of the new look (D21): rounded, in the accent colour, with a shadow that grows on hover, a darker
/// pressed state, a muted disabled state and a focus ring. It paints itself; every size follows the screen DPI.
/// </summary>
// Przycisk wyróżniony (kolor akcentu, zaokrąglony); dziedziczy po Button i realizuje IThemed.
public class AccentButton : Button, IThemed
{
    // Wysokość przy 96 DPI.
    private const int HeightAt96 = 36;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Czy mysz nad przyciskiem.
    private bool _hover;
    // Czy wciśnięty.
    private bool _pressed;

    /// <summary>A button in the accent colour.</summary>
    // Konstruktor.
    public AccentButton()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        // Kursor: dłoń.
        Cursor = Cursors.Hand;
        // Rozmiar domyślny.
        Size = new Size(120, HeightAt96);
        // Pogrubiona czcionka.
        Font = new Font(Theme.UiFontFamily, 9.5F, FontStyle.Bold);
    }

    /// <summary>The state the button is drawn in now.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje tej właściwości (stan przycisku).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public AccentState State => !Enabled ? AccentState.Disabled : _pressed ? AccentState.Pressed : _hover ? AccentState.Hover : AccentState.Normal;

    /// <summary>The scaled value of <paramref name="pixels"/> (given at 96 DPI) at <paramref name="dpi"/>.</summary>
    // Piksele przy 96 DPI → piksele przy danym DPI.
    public static int Scale(int pixels, int dpi) => (int)Math.Round(pixels * dpi / 96.0);

    /// <summary>The height of the button at <paramref name="dpi"/>.</summary>
    // Wysokość przy danym DPI.
    public static int HeightAt(int dpi) => Scale(HeightAt96, dpi);

    /// <summary>Fill colour of the button in <paramref name="state"/>.</summary>
    // Kolor wypełnienia w danym stanie.
    public static Color FillOf(ThemePalette palette, AccentState state)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Według stanu…
        return state switch
        {
            // …najechany: trochę ciemniej…
            AccentState.Hover => Blend(palette.Accent, Color.Black, 0.08),
            // …wciśnięty: jeszcze ciemniej…
            AccentState.Pressed => Blend(palette.Accent, Color.Black, 0.18),
            // …wyłączony: kolor ramki…
            AccentState.Disabled => palette.Border,
            // …zwykły: akcent.
            _ => palette.Accent,
        };
    }

    /// <summary>Text colour of the button in <paramref name="state"/>.</summary>
    // Kolor tekstu w danym stanie.
    public static Color TextOf(ThemePalette palette, AccentState state)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Wyłączony: przygaszony, inaczej tekst na akcencie.
        return state == AccentState.Disabled ? palette.TextMuted : palette.AccentText;
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Odświeżamy.
        Invalidate();
    }

    /// <inheritdoc/>
    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Rozmiar tekstu.
        Size text = TextRenderer.MeasureText(Text, Font);
        // Tekst z marginesami, stała wysokość.
        return new Size(text.Width + (2 * Scale(Theme.Space(5), DeviceDpi)), HeightAt(DeviceDpi));
    }

    // A transparent button shows what is behind it (the gradient of the start screen): the parent paints its background under us.
    private void PaintBehind(Graphics g)
    {
        // Brak rodzica…
        if (Parent is null)
        {
            // …nic.
            return;
        }

        // Zapamiętujemy stan grafiki.
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        // Przesuwamy do układu rodzica.
        g.TranslateTransform(-Left, -Top);
        // Zdarzenie rysowania rodzica.
        using var parentEvent = new PaintEventArgs(g, Parent.ClientRectangle);
        // Rodzic rysuje tło.
        InvokePaintBackground(Parent, parentEvent);
        // Przywracamy stan.
        g.Restore(state);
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
        // Nie wciśnięty.
        _pressed = false;
        // Odświeżamy.
        Invalidate();
    }

    // Wciśnięcie myszy.
    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        // Metoda bazowa.
        base.OnMouseDown(mevent);
        // Lewy przycisk…
        if (mevent.Button == MouseButtons.Left)
        {
            // …wciśnięty…
            _pressed = true;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Zwolnienie myszy.
    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        // Metoda bazowa.
        base.OnMouseUp(mevent);
        // Nie wciśnięty.
        _pressed = false;
        // Odświeżamy.
        Invalidate();
    }

    // Zmiana dostępności.
    protected override void OnEnabledChanged(EventArgs e)
    {
        // Metoda bazowa.
        base.OnEnabledChanged(e);
        // Odświeżamy.
        Invalidate();
    }

    // Fokus.
    protected override void OnGotFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnGotFocus(e);
        // Odświeżamy.
        Invalidate();
    }

    // Utrata fokusu.
    protected override void OnLostFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnLostFocus(e);
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie przycisku.
    protected override void OnPaint(PaintEventArgs pevent)
    {
        // Grafika.
        Graphics g = pevent.Graphics;
        // Tło nieprzezroczyste…
        if (BackColor.A == 255)
        {
            // …czyścimy kolorem rodzica.
            g.Clear(Parent?.BackColor ?? _palette.Bg);
        }
        // Przezroczyste…
        else
        {
            // …rysujemy to, co pod spodem.
            PaintBehind(g);
        }

        // Stan.
        AccentState state = State;
        // Wygląd motywu.
        ThemeLook look = ThemeLook.For(_palette);
        // Promień zaokrąglenia.
        float radius = Scale(ThemeLook.RadiusLarge, DeviceDpi);
        // Miejsce na cień.
        int room = ShadowRoom;
        // Kształt przycisku.
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -room, -room);
        // Najechany…
        if (state == AccentState.Hover)
        {
            // …parametry cienia…
            (int offset, int blur) = ThemeLook.Elevation(1);
            // …cień.
            ShadowPainter.Paint(g, shape, radius, look.Shadow, Scale(offset, DeviceDpi), Math.Min(room, Scale(blur, DeviceDpi)));
        }

        // Wypełnienie.
        RoundedRectangle.Paint(g, shape, radius, FillOf(_palette, state), Color.Transparent, 0);
        // Fokus z klawiatury…
        if (Focused && ShowFocusCues)
        {
            // …obwódka…
            Rectangle ring = Rectangle.Inflate(shape, Scale(2, DeviceDpi), Scale(2, DeviceDpi));
            // …rysujemy ją.
            RoundedRectangle.Paint(g, ring, radius + Scale(2, DeviceDpi), Color.Transparent, _palette.Focus, Scale(2, DeviceDpi));
        }

        // Tekst na środku.
        TextRenderer.DrawText(g, Text, Font, shape, TextOf(_palette, state), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    // Miejsce na cień.
    private int ShadowRoom => Scale(4, DeviceDpi);

    // Mieszanie dwóch kolorów.
    private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
        (int)Math.Round(from.R + ((to.R - from.R) * amount)),
        (int)Math.Round(from.G + ((to.G - from.G) * amount)),
        (int)Math.Round(from.B + ((to.B - from.B) * amount)));
}
