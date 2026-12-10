using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A split container with a thin, flat splitter in the border colour (docs/UX.md §9.4): no 3D edge, no dotted drag line.
/// The two panels take the given theme colours.
/// </summary>
public sealed class FlatSplitContainer : SplitContainer, IThemed
{
    private Func<ThemePalette, Color> _panel1Color;
    private Func<ThemePalette, Color> _panel2Color;
    private PanelShade _panel1Shade = PanelShade.Surface;
    private PanelShade _panel2Shade = PanelShade.Bg;

    /// <summary>A splitter for the form designer: the first panel in the surface colour, the second in the background colour.</summary>
    public FlatSplitContainer()
        : this(palette => palette.Surface, palette => palette.Bg)
    {
    }

    /// <summary>A splitter whose panels are coloured by <paramref name="panel1Color"/> and <paramref name="panel2Color"/>.</summary>
    public FlatSplitContainer(Func<ThemePalette, Color> panel1Color, Func<ThemePalette, Color> panel2Color)
    {
        _panel1Color = panel1Color ?? throw new ArgumentNullException(nameof(panel1Color));
        _panel2Color = panel2Color ?? throw new ArgumentNullException(nameof(panel2Color));
        BorderStyle = BorderStyle.None;
        SplitterWidth = 4;
        TabStop = false;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
    }

    /// <summary>Which theme colour the first panel takes (settable in the form designer).</summary>
    [System.ComponentModel.DefaultValue(PanelShade.Surface)]
    public PanelShade Panel1Shade
    {
        get => _panel1Shade;
        set
        {
            _panel1Shade = value;
            _panel1Color = ColorOf(value);
        }
    }

    /// <summary>Which theme colour the second panel takes (settable in the form designer).</summary>
    [System.ComponentModel.DefaultValue(PanelShade.Bg)]
    public PanelShade Panel2Shade
    {
        get => _panel2Shade;
        set
        {
            _panel2Shade = value;
            _panel2Color = ColorOf(value);
        }
    }

    private static Func<ThemePalette, Color> ColorOf(PanelShade shade) =>
        shade == PanelShade.Surface ? palette => palette.Surface : palette => palette.Bg;

    /// <summary>The colour of the splitter line.</summary>
    public Color LineColor { get; private set; } = Theme.Light.Border;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        LineColor = palette.Border;
        BackColor = palette.Bg;
        Panel1.BackColor = _panel1Color(palette);
        Panel2.BackColor = _panel2Color(palette);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // The splitter area: background with a one-pixel line in the middle.
        e.Graphics.Clear(BackColor);
        Rectangle splitter = SplitterRectangle;
        using var brush = new SolidBrush(LineColor);
        if (Orientation == Orientation.Vertical)
        {
            e.Graphics.FillRectangle(brush, splitter.Left + (splitter.Width / 2), splitter.Top, 1, splitter.Height);
        }
        else
        {
            e.Graphics.FillRectangle(brush, splitter.Left, splitter.Top + (splitter.Height / 2), splitter.Width, 1);
        }
    }
}
