// Biblioteka z atrybutami dla projektanta; potem motywy.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A card of the new look (D21): a rounded surface with a border and a soft shadow. With <see cref="Interactive"/> it
/// reacts to the mouse (hover colour, higher shadow) and to the keyboard focus (a ring). Its children live inside the shape:
/// <see cref="DisplayRectangle"/> leaves room for the shadow and the padding.
/// </summary>
// Panel-karta z cieniem i zaokrągleniem; dziedziczy po Panel i realizuje IThemed.
public class CardPanel : Panel, IThemed
{
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Czy mysz nad kartą.
    private bool _hover;
    // Wysokość cienia (1–3).
    private int _elevation = 1;
    // Czy kartę można kliknąć.
    private bool _interactive;

    /// <summary>A card at elevation 1.</summary>
    // Konstruktor.
    public CardPanel()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.ContainerControl | ControlStyles.SupportsTransparentBackColor, true);
        // Wypełnienie.
        Padding = new Padding(Theme.Space(4));
    }

    /// <summary>The height of the shadow, 1 (at rest) to 3 (a window over the screen).</summary>
    // Atrybut: wartość domyślna 1.
    [DefaultValue(1)]
    public int Elevation
    {
        // Odczyt.
        get => _elevation;
        // Zapis…
        set
        {
            // …nie mniej niż 1…
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            // …nie więcej niż 3…
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 3);
            // …zapamiętujemy…
            _elevation = value;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Whether the card reacts to the mouse and can take the focus (a section card, a clickable tile).</summary>
    // Atrybut: wartość domyślna fałsz.
    [DefaultValue(false)]
    public bool Interactive
    {
        // Odczyt.
        get => _interactive;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _interactive = value;
            // …można zaznaczyć…
            SetStyle(ControlStyles.Selectable, value);
            // …fokus klawiszem Tab…
            TabStop = value;
            // …kursor…
            Cursor = value ? Cursors.Hand : Cursors.Default;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Whether the mouse is over the card now.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (czy wyróżniona).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsHot => _interactive && _hover;

    /// <summary>The elevation the card is drawn with now: one level higher under the mouse (at most 3).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (rysowany cień).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int DrawnElevation => IsHot ? Math.Min(3, _elevation + 1) : _elevation;

    /// <inheritdoc/>
    // Obszar na treść (bez cienia i wypełnienia).
    public override Rectangle DisplayRectangle
    {
        // Odczyt…
        get
        {
            // …miejsce na cień…
            int room = RoomAt(DeviceDpi, _elevation);
            // …wnętrze…
            Rectangle inside = Rectangle.Inflate(ClientRectangle, -room, -room);
            // …bez wypełnienia.
            return new Rectangle(inside.X + Padding.Left, inside.Y + Padding.Top, Math.Max(0, inside.Width - Padding.Horizontal), Math.Max(0, inside.Height - Padding.Vertical));
        }
    }

    /// <summary>Space kept around the shape for the shadow at <paramref name="dpi"/> and <paramref name="elevation"/> (the card stays put when it rises).</summary>
    // Miejsce na cień przy danym DPI.
    public static int RoomAt(int dpi, int elevation)
    {
        // Parametry cienia.
        (int offset, int blur) = ThemeLook.Elevation(Math.Min(3, elevation + 1));
        // Przesunięcie i rozmycie.
        return AccentButton.Scale(offset + blur, dpi);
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

    // Mysz weszła.
    protected override void OnMouseEnter(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseEnter(e);
        // Najechana.
        _hover = true;
        // Odświeżamy.
        Invalidate();
    }

    // Mysz wyszła.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Nie najechana.
        _hover = false;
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

    // Rysowanie karty.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Grafika.
        Graphics g = e.Graphics;
        // Tło nieprzezroczyste…
        if (BackColor.A == 255)
        {
            // …czyścimy kolorem rodzica.
            g.Clear(Parent?.BackColor ?? _palette.Bg);
        }

        // Wygląd motywu.
        ThemeLook look = ThemeLook.For(_palette);
        // Promień.
        float radius = AccentButton.Scale(ThemeLook.RadiusLarge, DeviceDpi);
        // Miejsce na cień.
        int room = RoomAt(DeviceDpi, _elevation);
        // Kształt.
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -room, -room);
        // Parametry cienia.
        (int offset, int blur) = ThemeLook.Elevation(DrawnElevation);
        // Bez wysokiego kontrastu…
        if (!_palette.HighContrast)
        {
            // …cień.
            ShadowPainter.Paint(g, shape, radius, look.Shadow, AccentButton.Scale(offset, DeviceDpi), Math.Min(room, AccentButton.Scale(blur, DeviceDpi)));
        }

        // Wypełnienie (jaśniejsze przy najechaniu).
        Color fill = IsHot && !_palette.HighContrast ? look.CardHover : _palette.Surface;
        // Obwódka fokusu.
        bool ring = _interactive && Focused && ShowFocusCues;
        // Karta z ramką.
        RoundedRectangle.Paint(g, shape, radius, fill, ring ? _palette.Focus : _palette.Border, AccentButton.Scale(ring || _palette.HighContrast ? 2 : 1, DeviceDpi));
    }
}
