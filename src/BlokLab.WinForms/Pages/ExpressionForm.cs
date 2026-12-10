using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Pages;

/// <summary>The „Wyrażenie” view in its own window (menu Widok → Wyrażenie), the twin of the website's /wyrazenie.</summary>
public sealed partial class ExpressionForm : Form
{
    /// <summary>A window with the „Wyrażenie” view in <paramref name="palette"/>.</summary>
    public ExpressionForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        ActiveControl = Page.Input;
        Palette = palette;
        Theme.Apply(this, palette);
    }

    /// <summary>The view inside.</summary>
    public ExpressionPage Page => expressionPage;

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
