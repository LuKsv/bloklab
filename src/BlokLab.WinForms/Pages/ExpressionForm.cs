using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Pages;

/// <summary>The „Wyrażenie” view in its own window (menu Widok → Wyrażenie), the twin of the website's /wyrazenie.</summary>
public sealed class ExpressionForm : Form
{
    /// <summary>A window with the „Wyrażenie” view in <paramref name="palette"/>.</summary>
    public ExpressionForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        SuspendLayout();
        Text = Ui.ExpressionPageTitle;
        Icon = AppIcon.Load();
        Font = new Font(Theme.UiFontFamily, 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(480, 360);
        ClientSize = new Size(760, 600);
        Page = new ExpressionPage { Dock = DockStyle.Fill };
        Controls.Add(Page);
        ActiveControl = Page.Input;
        ResumeLayout(performLayout: true);
        Palette = palette;
        Theme.Apply(this, palette);
    }

    /// <summary>The view inside.</summary>
    public ExpressionPage Page { get; }

    /// <summary>The colours of the window (those of the main window when it was opened).</summary>
    public ThemePalette Palette { get; }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
