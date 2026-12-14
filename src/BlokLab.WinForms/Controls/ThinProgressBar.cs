using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>A thin rounded progress bar (the splash screen): a faint track and a fill from the left, <see cref="Value"/> from 0 to 1.</summary>
public class ThinProgressBar : Control
{
    private double _value;

    /// <summary>A bar at 0 with a white fill.</summary>
    public ThinProgressBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 4;
        TabStop = false;
    }

    /// <summary>How much is done, 0 to 1 (values outside are clamped).</summary>
    [DefaultValue(0.0)]
    public double Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(value, 0, 1);
            Invalidate();
        }
    }

    /// <summary>The colour of the fill.</summary>
    [DefaultValue(typeof(Color), "White")]
    public Color FillColor { get; set; } = Color.White;

    /// <summary>The colour of the track behind the fill (translucent by default).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TrackColor { get; set; } = Color.FromArgb(70, 255, 255, 255);

    /// <summary>The width in pixels of the filled part at the current <see cref="Value"/>.</summary>
    [Browsable(false)]
    public int FillWidth => (int)Math.Round(Width * _value);

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (Parent is not null)
        {
            // The bar is transparent: the gradient behind it is the parent's.
            using var back = new SolidBrush(Parent.BackColor);
            g.FillRectangle(back, ClientRectangle);
        }

        float radius = Height / 2F;
        RoundedRectangle.Paint(g, ClientRectangle, radius, TrackColor, Color.Transparent, 0);
        if (FillWidth > 0)
        {
            RoundedRectangle.Paint(g, new Rectangle(0, 0, Math.Max(FillWidth, Height), Height), radius, FillColor, Color.Transparent, 0);
        }
    }
}
