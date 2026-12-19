using Microsoft.Win32;

namespace BlokLab.WinForms.Theming;

/// <summary>
/// The look shared with the website (docs/UX.md §9): colours of both themes, spacing, line widths and fonts,
/// and <see cref="Apply"/>, which colours a whole tree of controls.
/// </summary>
public static class Theme
{
    /// <summary>The light theme (the first value of each <c>light-dark()</c> in app.css).</summary>
    public static ThemePalette Light { get; } = new(
        IsDark: false,
        Bg: Hex("#f6f7f9"),
        Surface: Hex("#ffffff"),
        Text: Hex("#1c1f24"),
        TextMuted: Hex("#555d68"),
        Border: Hex("#d5d9df"),
        Accent: Hex("#1f5fae"),
        AccentText: Hex("#ffffff"),
        Link: Hex("#1a56a0"),
        Focus: Hex("#1a56a0"),
        ErrorBg: Hex("#fff4ce"),
        ErrorText: Hex("#3b2f00"),
        HlNew: Hex("#1a7f37"),
        HlReplaced: Hex("#c62828"),
        HlAffected: Hex("#a35200"),
        HlPath: Hex("#1f6feb"));

    /// <summary>The dark theme (the second value of each <c>light-dark()</c> in app.css).</summary>
    public static ThemePalette Dark { get; } = new(
        IsDark: true,
        Bg: Hex("#15181d"),
        Surface: Hex("#1d2127"),
        Text: Hex("#e6e8eb"),
        TextMuted: Hex("#a4acb7"),
        Border: Hex("#343a43"),
        Accent: Hex("#2f6fc4"),
        AccentText: Hex("#ffffff"),
        Link: Hex("#8ab8f5"),
        Focus: Hex("#8ab8f5"),
        ErrorBg: Hex("#4a3b00"),
        ErrorText: Hex("#fff4ce"),
        HlNew: Hex("#3fb950"),
        HlReplaced: Hex("#f85149"),
        HlAffected: Hex("#d29922"),
        HlPath: Hex("#58a6ff"));

    // Spacing, shapes and lines at 96 DPI (--bl-space-1 … --bl-space-5, --bl-radius, --bl-wire, --bl-wire-highlight).

    private static readonly int[] SpaceSteps = [4, 8, 12, 16, 24];

    /// <summary>
    /// Spacing step <paramref name="step"/> (1 to 5, as <c>--bl-space-1</c> … <c>--bl-space-5</c>) in pixels at 96 DPI:
    /// 4, 8, 12, 16, 24.
    /// </summary>
    public static int Space(int step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, SpaceSteps.Length);
        return SpaceSteps[step - 1];
    }

    /// <summary>Corner radius in pixels at 96 DPI.</summary>
    public const int Radius = 6;

    /// <summary>Wire width in pixels at 96 DPI.</summary>
    public const float Wire = 1.5F;

    /// <summary>Width of a highlighted wire in pixels at 96 DPI.</summary>
    public const float WireHighlight = 3F;

    /// <summary>Font of the interface (the website uses <c>system-ui</c>, which is Segoe UI on Windows).</summary>
    public const string UiFontFamily = "Segoe UI";

    /// <summary>Font of formulas (the website uses <c>math</c>, which is Cambria Math on Windows).</summary>
    public const string MathFontFamily = "Cambria Math";

    /// <summary>Fixed-width font of code and data fields (Consolas, or Courier New when it is missing).</summary>
    public static string CodeFontFamily { get; } =
        FontFamily.Families.Any(family => family.Name == "Consolas") ? "Consolas" : "Courier New";

    /// <summary>The palette for a mode; <paramref name="systemPrefersDark"/> decides <see cref="ThemeMode.System"/>. In Windows high-contrast mode it is <see cref="HighContrastPalette"/>.</summary>
    public static ThemePalette Resolve(ThemeMode mode, bool systemPrefersDark) =>
        Resolve(mode, systemPrefersDark, SystemInformation.HighContrast);

    /// <summary>The palette for a mode with high contrast given explicitly (tests).</summary>
    public static ThemePalette Resolve(ThemeMode mode, bool systemPrefersDark, bool highContrast) => highContrast
        ? HighContrastPalette()
        : mode switch
        {
            ThemeMode.Light => Light,
            ThemeMode.Dark => Dark,
            _ => systemPrefersDark ? Dark : Light,
        };

    /// <summary>The colours of Windows high-contrast mode (UX-045): window colours, a text-coloured frame, grey for what is not available; the user's own colours, not ours.</summary>
    public static ThemePalette HighContrastPalette() => Light with
    {
        IsDark = false,
        Bg = SystemColors.Window,
        Surface = SystemColors.Window,
        Text = SystemColors.WindowText,
        TextMuted = SystemColors.GrayText,
        Border = SystemColors.WindowText,
        Accent = SystemColors.Highlight,
        AccentText = SystemColors.HighlightText,
        Link = SystemColors.HotTrack,
        Focus = SystemColors.Highlight,
        ErrorBg = SystemColors.Window,
        ErrorText = SystemColors.WindowText,
        HighContrast = true,
    };

    /// <summary>Whether Windows is set to dark apps (Settings → Personalisation → Colours); light when unknown.</summary>
    public static bool SystemPrefersDark()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int useLight && useLight == 0;
    }

    /// <summary>
    /// Colours <paramref name="root"/> and all its descendants: window background, flat buttons (the form's
    /// <see cref="Form.AcceptButton"/> in the accent colour), flat text boxes, links, menus and tool bars
    /// drawn with <see cref="ThemeRenderer"/>, and every <see cref="IThemed"/> control. Applying another palette later
    /// replaces every colour.
    /// </summary>
    public static void Apply(Control root, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(palette);
        root.SuspendLayout();
        Style(root, palette);
        foreach (Control child in root.Controls)
        {
            Apply(child, palette);
        }

        root.ResumeLayout();
        root.Invalidate(invalidateChildren: true);
    }

    private static void Style(Control control, ThemePalette p)
    {
        switch (control)
        {
            case Form form:
                form.BackColor = p.Bg;
                form.ForeColor = p.Text;
                TitleBar.SetDark(form, p.IsDark);
                break;
            case ToolStrip strip:
                StyleStrip(strip, p);
                break;
            case Controls.AccentButton:
                // It paints itself from the palette (IThemed below); a transparent one lets the gradient behind it show.
                break;
            case Button button:
                bool primary = button.FindForm()?.AcceptButton == button;
                button.FlatStyle = FlatStyle.Flat;
                button.UseVisualStyleBackColor = false;
                button.BackColor = primary ? p.Accent : p.Surface;
                button.ForeColor = primary ? p.AccentText : p.Text;
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor = primary ? p.Accent : p.Border;
                button.FlatAppearance.MouseOverBackColor = primary ? p.Accent : p.Bg;
                button.FlatAppearance.MouseDownBackColor = primary ? p.Accent : p.Bg;
                ButtonPalettes.AddOrUpdate(button, p);
                button.Paint -= PaintDisabledButton;
                button.Paint += PaintDisabledButton;
                break;
            case Controls.ThemedTabControl:
                break;
            case TabControl tabs:
                // The system draws the tab headers white; they are painted from the palette instead.
                TabPalettes.AddOrUpdate(tabs, p);
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabs.DrawItem -= DrawTabHeader;
                tabs.DrawItem += DrawTabHeader;
                tabs.BackColor = p.Bg;
                tabs.Invalidate();
                break;
            case TabPage page:
                // With the visual style a tab page stays white in the dark theme and its labels disappear.
                page.UseVisualStyleBackColor = false;
                page.BackColor = p.Surface;
                page.ForeColor = p.Text;
                break;
            case TextBoxBase text:
                // A text box without a border lives inside a frame that draws one (FieldBox).
                if (text.BorderStyle != BorderStyle.None)
                {
                    text.BorderStyle = BorderStyle.FixedSingle;
                }

                text.BackColor = p.Surface;
                text.ForeColor = p.Text;
                break;
            case ComboBox combo:
                // A list box and a combo box keep the system white unless they are given the surface colours.
                combo.FlatStyle = FlatStyle.Flat;
                combo.BackColor = p.Surface;
                combo.ForeColor = p.Text;
                break;
            case ListBox list:
                list.BackColor = p.Surface;
                list.ForeColor = p.Text;
                break;
            case NumericUpDown numeric:
                numeric.BackColor = p.Surface;
                numeric.ForeColor = p.Text;
                break;
            case LinkLabel link:
                link.LinkColor = p.Link;
                link.ActiveLinkColor = p.Link;
                link.VisitedLinkColor = p.Link;
                link.ForeColor = p.Text;
                break;
            default:
                // Panels, labels and the rest take the colours of their parent (ambient properties).
                break;
        }

        // Controls that paint themselves choose their own colours from the palette.
        if (control is IThemed themed)
        {
            themed.ApplyTheme(p);
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabControl, ThemePalette> TabPalettes = [];

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, ThemePalette> ButtonPalettes = [];

    /// <summary>The colours a disabled flat button is drawn with (UX-054): the system draws its text dark grey, unreadable on the dark theme.</summary>
    public static (Color Back, Color Border, Color Text) DisabledButtonColors(ThemePalette p) => (p.Surface, p.Border, p.TextMuted);

    // The system paints a disabled flat button with its own greys; paint it again from the palette, the muted text on the surface.
    private static void PaintDisabledButton(object? sender, PaintEventArgs e)
    {
        if (sender is not Button { Enabled: false } button || !ButtonPalettes.TryGetValue(button, out ThemePalette? p))
        {
            return;
        }

        (Color back, Color border, Color text) = DisabledButtonColors(p);
        using (var brush = new SolidBrush(back))
        {
            e.Graphics.FillRectangle(brush, button.ClientRectangle);
        }

        using (var pen = new Pen(border))
        {
            e.Graphics.DrawRectangle(pen, 0, 0, button.Width - 1, button.Height - 1);
        }

        TextRenderer.DrawText(e.Graphics, button.Text, button.Font, button.ClientRectangle, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private static void DrawTabHeader(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabs || !TabPalettes.TryGetValue(tabs, out ThemePalette? p) || e.Index < 0)
        {
            return;
        }

        bool selected = e.Index == tabs.SelectedIndex;
        using (var brush = new SolidBrush(selected ? p.Surface : p.Bg))
        {
            e.Graphics.FillRectangle(brush, e.Bounds);
        }

        TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds, selected ? p.Text : p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        if (selected)
        {
            using var pen = new Pen(p.Accent, 2);
            e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Top + 1, e.Bounds.Right - 1, e.Bounds.Top + 1);
        }
    }

    private static void StyleStrip(ToolStrip strip, ThemePalette p)
    {
        strip.Renderer = new ThemeRenderer(p);
        strip.BackColor = p.Surface;
        strip.ForeColor = p.Text;
        foreach (ToolStripItem item in strip.Items)
        {
            item.ForeColor = p.Text;
            if (item is ToolStripDropDownItem { HasDropDown: true } dropDownItem)
            {
                StyleStrip(dropDownItem.DropDown, p);
            }
        }
    }

    private static Color Hex(string hex) => ColorTranslator.FromHtml(hex);
}
