// Biblioteka z atrybutami dla projektanta; potem motywy.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>A thin rounded progress bar (the splash screen): a faint track and a fill from the left, <see cref="Value"/> from 0 to 1.</summary>
// Cienki pasek postępu; dziedziczy po Control.
public class ThinProgressBar : Control
{
    // Wartość (0–1).
    private double _value;

    /// <summary>A bar at 0 with a white fill.</summary>
    // Konstruktor.
    public ThinProgressBar()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        // Przezroczyste tło.
        BackColor = Color.Transparent;
        // Wysokość.
        Height = 4;
        // Bez fokusu.
        TabStop = false;
    }

    /// <summary>How much is done, 0 to 1 (values outside are clamped).</summary>
    // Atrybut: wartość domyślna 0.
    [DefaultValue(0.0)]
    public double Value
    {
        // Odczyt.
        get => _value;
        // Zapis…
        set
        {
            // …w granicach 0–1…
            _value = Math.Clamp(value, 0, 1);
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The colour of the fill.</summary>
    // Atrybut: wartość domyślna biała.
    [DefaultValue(typeof(Color), "White")]
    public Color FillColor { get; set; } = Color.White;

    /// <summary>The colour of the track behind the fill (translucent by default).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TrackColor { get; set; } = Color.FromArgb(70, 255, 255, 255);

    /// <summary>The width in pixels of the filled part at the current <see cref="Value"/>.</summary>
    // Atrybut: projektant tego nie pokazuje.
    [Browsable(false)]
    public int FillWidth => (int)Math.Round(Width * _value);

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Grafika.
        Graphics g = e.Graphics;
        // Jest rodzic…
        if (Parent is not null)
        {
            // The bar is transparent: the gradient behind it is the parent's.
            using var back = new SolidBrush(Parent.BackColor);
            // …tło rodzica.
            g.FillRectangle(back, ClientRectangle);
        }

        // Promień.
        float radius = Height / 2F;
        // Tor.
        RoundedRectangle.Paint(g, ClientRectangle, radius, TrackColor, Color.Transparent, 0);
        // Jest postęp…
        if (FillWidth > 0)
        {
            // …wypełnienie.
            RoundedRectangle.Paint(g, new Rectangle(0, 0, Math.Max(FillWidth, Height), Height), radius, FillColor, Color.Transparent, 0);
        }
    }
}
