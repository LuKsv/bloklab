using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// The head of a step card (UX-024): the number of the step in a circle and the name of the rule as a pill. Its <see cref="Control.Text"/>
/// is the whole title („Krok 3 · Szeregowe”), so screen readers and tests read the same words as before.
/// </summary>
public sealed class StepHeader : Control, IThemed
{
    private ThemePalette _palette = Theme.Light;

    /// <summary>A head for step <paramref name="number"/> whose rule is called <paramref name="ruleName"/>.</summary>
    public StepHeader(int number, string ruleName)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        ArgumentNullException.ThrowIfNull(ruleName);
        Number = number;
        RuleName = ruleName;
        Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SolutionStepCardTitle, number, ruleName);
        AccessibleName = Text;
        AccessibleRole = AccessibleRole.StaticText;
        TabStop = false;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    /// <summary>The number of the step, shown in the circle.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Number { get; }

    /// <summary>The name of the rule, shown in the pill.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string RuleName { get; }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        Invalidate();
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize) =>
        new(proposedSize.Width > 0 ? proposedSize.Width : Width, AccentButton.Scale(30, DeviceDpi));

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        int dpi = DeviceDpi;
        int circle = Math.Min(Height, AccentButton.Scale(28, dpi));
        Rectangle disc = new(0, (Height - circle) / 2, circle, circle);
        SmoothingMode before = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(_palette.Accent))
        {
            g.FillEllipse(brush, disc);
        }

        g.SmoothingMode = before;
        using var numberFont = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold);
        TextRenderer.DrawText(g, Number.ToString(System.Globalization.CultureInfo.InvariantCulture), numberFont, disc, _palette.AccentText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var nameFont = new Font(Theme.UiFontFamily, 9.5F, FontStyle.Bold);
        int gap = AccentButton.Scale(8, dpi);
        Size text = TextRenderer.MeasureText(g, RuleName, nameFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        int height = text.Height + AccentButton.Scale(8, dpi);
        int width = Math.Min(Width - disc.Right - gap, text.Width + AccentButton.Scale(20, dpi));
        Rectangle pill = new(disc.Right + gap, (Height - height) / 2, Math.Max(1, width), height);
        RoundedRectangle.Paint(g, pill, height / 2F, _palette.Bg, _palette.Border, 1);
        TextRenderer.DrawText(g, RuleName, nameFont, pill, _palette.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
