// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A split container with a thin, flat splitter in the border colour (docs/UX.md §9.4): no 3D edge, no dotted drag line.
/// The two panels take the given theme colours.
/// </summary>
// Płaski podział okna z cienką linią; dziedziczy po SplitContainer i realizuje IThemed.
public sealed class FlatSplitContainer : SplitContainer, IThemed
{
    // Kolor lewego/górnego panelu.
    private Func<ThemePalette, Color> _panel1Color;
    // Kolor prawego/dolnego panelu.
    private Func<ThemePalette, Color> _panel2Color;
    // Tło lewego/górnego panelu.
    private PanelShade _panel1Shade = PanelShade.Surface;
    // Tło prawego/dolnego panelu.
    private PanelShade _panel2Shade = PanelShade.Bg;

    /// <summary>A splitter for the form designer: the first panel in the surface colour, the second in the background colour.</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public FlatSplitContainer()
        : this(palette => palette.Surface, palette => palette.Bg)
    {
    }

    /// <summary>A splitter whose panels are coloured by <paramref name="panel1Color"/> and <paramref name="panel2Color"/>.</summary>
    // Konstruktor z kolorami paneli.
    public FlatSplitContainer(Func<ThemePalette, Color> panel1Color, Func<ThemePalette, Color> panel2Color)
    {
        // Funkcja koloru nie może być null.
        _panel1Color = panel1Color ?? throw new ArgumentNullException(nameof(panel1Color));
        // Funkcja koloru nie może być null.
        _panel2Color = panel2Color ?? throw new ArgumentNullException(nameof(panel2Color));
        // Bez ramki.
        BorderStyle = BorderStyle.None;
        // Szerokość podziału.
        SplitterWidth = 4;
        // Bez fokusu.
        TabStop = false;
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
    }

    /// <summary>Which theme colour the first panel takes (settable in the form designer).</summary>
    // Atrybut: wartość domyślna.
    [System.ComponentModel.DefaultValue(PanelShade.Surface)]
    public PanelShade Panel1Shade
    {
        // Odczyt.
        get => _panel1Shade;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _panel1Shade = value;
            // …kolor.
            _panel1Color = ColorOf(value);
        }
    }

    /// <summary>Which theme colour the second panel takes (settable in the form designer).</summary>
    // Atrybut: wartość domyślna.
    [System.ComponentModel.DefaultValue(PanelShade.Bg)]
    public PanelShade Panel2Shade
    {
        // Odczyt.
        get => _panel2Shade;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _panel2Shade = value;
            // …kolor.
            _panel2Color = ColorOf(value);
        }
    }

    // Funkcja koloru dla rodzaju tła.
    private static Func<ThemePalette, Color> ColorOf(PanelShade shade) =>
        shade == PanelShade.Surface ? palette => palette.Surface : palette => palette.Bg;

    /// <summary>The colour of the splitter line.</summary>
    // Kolor linii podziału.
    public Color LineColor { get; private set; } = Theme.Light.Border;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kolor linii.
        LineColor = palette.Border;
        // Tło.
        BackColor = palette.Bg;
        // Lewy/górny panel.
        Panel1.BackColor = _panel1Color(palette);
        // Prawy/dolny panel.
        Panel2.BackColor = _panel2Color(palette);
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie podziału.
    protected override void OnPaint(PaintEventArgs e)
    {
        // The splitter area: background with a one-pixel line in the middle.
        e.Graphics.Clear(BackColor);
        // Prostokąt podziału.
        Rectangle splitter = SplitterRectangle;
        // Pędzel linii.
        using var brush = new SolidBrush(LineColor);
        // Podział pionowy…
        if (Orientation == Orientation.Vertical)
        {
            // …linia pionowa.
            e.Graphics.FillRectangle(brush, splitter.Left + (splitter.Width / 2), splitter.Top, 1, splitter.Height);
        }
        // Poziomy…
        else
        {
            // …linia pozioma.
            e.Graphics.FillRectangle(brush, splitter.Left, splitter.Top + (splitter.Height / 2), splitter.Width, 1);
        }
    }
}
