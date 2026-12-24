// Biblioteka rejestru Windows.
using Microsoft.Win32;

// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>
/// The look shared with the website (docs/UX.md §9): colours of both themes, spacing, line widths and fonts,
/// and <see cref="Apply"/>, which colours a whole tree of controls.
/// </summary>
// Motywy: palety, odstępy, czcionki, stosowanie do kontrolek (klasa statyczna).
public static class Theme
{
    /// <summary>The light theme (the first value of each <c>light-dark()</c> in app.css).</summary>
    // Paleta jasna.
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
    // Paleta ciemna.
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

    // Kroki odstępów.
    private static readonly int[] SpaceSteps = [4, 8, 12, 16, 24];

    /// <summary>
    /// Spacing step <paramref name="step"/> (1 to 5, as <c>--bl-space-1</c> … <c>--bl-space-5</c>) in pixels at 96 DPI:
    /// 4, 8, 12, 16, 24.
    /// </summary>
    // Odstęp dla kroku.
    public static int Space(int step)
    {
        // Nie mniej niż 1.
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        // Nie więcej niż liczba kroków.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, SpaceSteps.Length);
        // Odstęp.
        return SpaceSteps[step - 1];
    }

    /// <summary>Corner radius in pixels at 96 DPI.</summary>
    // Promień rogu.
    public const int Radius = 6;

    /// <summary>Wire width in pixels at 96 DPI.</summary>
    // Grubość przewodu.
    public const float Wire = 1.5F;

    /// <summary>Width of a highlighted wire in pixels at 96 DPI.</summary>
    // Grubość wyróżnionego przewodu.
    public const float WireHighlight = 3F;

    /// <summary>Font of the interface (the website uses <c>system-ui</c>, which is Segoe UI on Windows).</summary>
    // Czcionka interfejsu.
    public const string UiFontFamily = "Segoe UI";

    /// <summary>Font of formulas (the website uses <c>math</c>, which is Cambria Math on Windows).</summary>
    // Czcionka wzorów.
    public const string MathFontFamily = "Cambria Math";

    /// <summary>Fixed-width font of code and data fields (Consolas, or Courier New when it is missing).</summary>
    // Czcionka kodu (Consolas, gdy jest).
    public static string CodeFontFamily { get; } =
        FontFamily.Families.Any(family => family.Name == "Consolas") ? "Consolas" : "Courier New";

    /// <summary>The palette for a mode; <paramref name="systemPrefersDark"/> decides <see cref="ThemeMode.System"/>. In Windows high-contrast mode it is <see cref="HighContrastPalette"/>.</summary>
    // Paleta dla trybu (kontrast z systemu).
    public static ThemePalette Resolve(ThemeMode mode, bool systemPrefersDark) =>
        Resolve(mode, systemPrefersDark, SystemInformation.HighContrast);

    /// <summary>The palette for a mode with high contrast given explicitly (tests).</summary>
    // Paleta dla trybu: wysoki kontrast albo według trybu.
    public static ThemePalette Resolve(ThemeMode mode, bool systemPrefersDark, bool highContrast) => highContrast
        ? HighContrastPalette()
        : mode switch
        {
            // Jasny.
            ThemeMode.Light => Light,
            // Ciemny.
            ThemeMode.Dark => Dark,
            // Systemowy.
            _ => systemPrefersDark ? Dark : Light,
        };

    /// <summary>The colours of Windows high-contrast mode (UX-045): window colours, a text-coloured frame, grey for what is not available; the user's own colours, not ours.</summary>
    // Paleta wysokiego kontrastu (kolory systemu).
    public static ThemePalette HighContrastPalette() => Light with
    {
        // Jasna.
        IsDark = false,
        // Tło.
        Bg = SystemColors.Window,
        // Powierzchnia.
        Surface = SystemColors.Window,
        // Tekst.
        Text = SystemColors.WindowText,
        // Tekst przygaszony.
        TextMuted = SystemColors.GrayText,
        // Ramka.
        Border = SystemColors.WindowText,
        // Akcent.
        Accent = SystemColors.Highlight,
        // Tekst na akcencie.
        AccentText = SystemColors.HighlightText,
        // Odnośnik.
        Link = SystemColors.HotTrack,
        // Fokus.
        Focus = SystemColors.Highlight,
        // Tło błędu.
        ErrorBg = SystemColors.Window,
        // Tekst błędu.
        ErrorText = SystemColors.WindowText,
        // Wysoki kontrast.
        HighContrast = true,
    };

    /// <summary>Whether Windows is set to dark apps (Settings → Personalisation → Colours); light when unknown.</summary>
    // Czy system woli ciemny motyw.
    public static bool SystemPrefersDark()
    {
        // Klucz rejestru.
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        // Ciemny, gdy wartość 0.
        return key?.GetValue("AppsUseLightTheme") is int useLight && useLight == 0;
    }

    /// <summary>
    /// Colours <paramref name="root"/> and all its descendants: window background, flat buttons (the form's
    /// <see cref="Form.AcceptButton"/> in the accent colour), flat text boxes, links, menus and tool bars
    /// drawn with <see cref="ThemeRenderer"/>, and every <see cref="IThemed"/> control. Applying another palette later
    /// replaces every colour.
    /// </summary>
    // Stosuje motyw do kontrolki i jej dzieci.
    public static void Apply(Control root, ThemePalette palette)
    {
        // Kontrolka nie może być null.
        ArgumentNullException.ThrowIfNull(root);
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Wstrzymujemy układ.
        root.SuspendLayout();
        // Styl kontrolki.
        Style(root, palette);
        // Dla każdego dziecka…
        foreach (Control child in root.Controls)
        {
            // …rekurencyjnie.
            Apply(child, palette);
        }

        // Wznawiamy układ.
        root.ResumeLayout();
        // Odświeżamy.
        root.Invalidate(invalidateChildren: true);
    }

    // Styl kontrolki (według typu).
    private static void Style(Control control, ThemePalette p)
    {
        // Według typu…
        switch (control)
        {
            // …okno…
            case Form form:
                // …tło…
                form.BackColor = p.Bg;
                // …tekst…
                form.ForeColor = p.Text;
                // …pasek tytułu…
                TitleBar.SetDark(form, p.IsDark);
                // …koniec.
                break;
            // Pasek narzędzi…
            case ToolStrip strip:
                // …styl…
                StyleStrip(strip, p);
                // …koniec.
                break;
            // Przycisk akcentu…
            case Controls.AccentButton:
                // It paints itself from the palette (IThemed below); a transparent one lets the gradient behind it show.
                break;
            // Przycisk…
            case Button button:
                // …główny…
                bool primary = button.FindForm()?.AcceptButton == button;
                // …płaski…
                button.FlatStyle = FlatStyle.Flat;
                // …bez stylu systemu…
                button.UseVisualStyleBackColor = false;
                // …tło…
                button.BackColor = primary ? p.Accent : p.Surface;
                // …tekst…
                button.ForeColor = primary ? p.AccentText : p.Text;
                // …ramka…
                button.FlatAppearance.BorderSize = 1;
                // …kolor ramki…
                button.FlatAppearance.BorderColor = primary ? p.Accent : p.Border;
                // …najechanie…
                button.FlatAppearance.MouseOverBackColor = primary ? p.Accent : p.Bg;
                // …wciśnięcie…
                button.FlatAppearance.MouseDownBackColor = primary ? p.Accent : p.Bg;
                // …paleta przycisku…
                ButtonPalettes.AddOrUpdate(button, p);
                // …bez podwójnego…
                button.Paint -= PaintDisabledButton;
                // …rysowanie wyłączonego…
                button.Paint += PaintDisabledButton;
                // …koniec.
                break;
            // Własne zakładki…
            case Controls.ThemedTabControl:
                // …same się rysują.
                break;
            // Zakładki…
            case TabControl tabs:
                // The system draws the tab headers white; they are painted from the palette instead.
                TabPalettes.AddOrUpdate(tabs, p);
                // …rysowanie własne…
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                // …bez podwójnego…
                tabs.DrawItem -= DrawTabHeader;
                // …nagłówki…
                tabs.DrawItem += DrawTabHeader;
                // …tło…
                tabs.BackColor = p.Bg;
                // …odświeżamy…
                tabs.Invalidate();
                // …koniec.
                break;
            // Strona zakładki…
            case TabPage page:
                // With the visual style a tab page stays white in the dark theme and its labels disappear.
                page.UseVisualStyleBackColor = false;
                // …tło…
                page.BackColor = p.Surface;
                // …tekst…
                page.ForeColor = p.Text;
                // …koniec.
                break;
            // Pole tekstowe…
            case TextBoxBase text:
                // A text box without a border lives inside a frame that draws one (FieldBox).
                if (text.BorderStyle != BorderStyle.None)
                {
                    // …ramka pojedyncza…
                    text.BorderStyle = BorderStyle.FixedSingle;
                }

                // …tło…
                text.BackColor = p.Surface;
                // …tekst…
                text.ForeColor = p.Text;
                // …koniec.
                break;
            // Lista rozwijana…
            case ComboBox combo:
                // A list box and a combo box keep the system white unless they are given the surface colours.
                combo.FlatStyle = FlatStyle.Flat;
                // …tło…
                combo.BackColor = p.Surface;
                // …tekst…
                combo.ForeColor = p.Text;
                // …koniec.
                break;
            // Lista…
            case ListBox list:
                // …tło…
                list.BackColor = p.Surface;
                // …tekst…
                list.ForeColor = p.Text;
                // …koniec.
                break;
            // Pole liczby…
            case NumericUpDown numeric:
                // …tło…
                numeric.BackColor = p.Surface;
                // …tekst…
                numeric.ForeColor = p.Text;
                // …koniec.
                break;
            // Odnośnik…
            case LinkLabel link:
                // …kolor…
                link.LinkColor = p.Link;
                // …aktywny…
                link.ActiveLinkColor = p.Link;
                // …odwiedzony…
                link.VisitedLinkColor = p.Link;
                // …tekst…
                link.ForeColor = p.Text;
                // …koniec.
                break;
            // Inne…
            default:
                // Panels, labels and the rest take the colours of their parent (ambient properties).
                break;
        }

        // Controls that paint themselves choose their own colours from the palette.
        if (control is IThemed themed)
        {
            // Stosujemy motyw kontrolki.
            themed.ApplyTheme(p);
        }
    }

    // Palety zakładek.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabControl, ThemePalette> TabPalettes = [];

    // Palety przycisków.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, ThemePalette> ButtonPalettes = [];

    /// <summary>The colours a disabled flat button is drawn with (UX-054): the system draws its text dark grey, unreadable on the dark theme.</summary>
    // Kolory wyłączonego przycisku.
    public static (Color Back, Color Border, Color Text) DisabledButtonColors(ThemePalette p) => (p.Surface, p.Border, p.TextMuted);

    // The system paints a disabled flat button with its own greys; paint it again from the palette, the muted text on the surface.
    private static void PaintDisabledButton(object? sender, PaintEventArgs e)
    {
        // Nie wyłączony albo bez palety…
        if (sender is not Button { Enabled: false } button || !ButtonPalettes.TryGetValue(button, out ThemePalette? p))
        {
            // …koniec.
            return;
        }

        // Kolory.
        (Color back, Color border, Color text) = DisabledButtonColors(p);
        // Pędzel…
        using (var brush = new SolidBrush(back))
        {
            // …tło.
            e.Graphics.FillRectangle(brush, button.ClientRectangle);
        }

        // Pióro…
        using (var pen = new Pen(border))
        {
            // …ramka.
            e.Graphics.DrawRectangle(pen, 0, 0, button.Width - 1, button.Height - 1);
        }

        // Tekst.
        TextRenderer.DrawText(e.Graphics, button.Text, button.Font, button.ClientRectangle, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    // Rysuje nagłówek zakładki.
    private static void DrawTabHeader(object? sender, DrawItemEventArgs e)
    {
        // Brak palety albo zły indeks…
        if (sender is not TabControl tabs || !TabPalettes.TryGetValue(tabs, out ThemePalette? p) || e.Index < 0)
        {
            // …koniec.
            return;
        }

        // Czy wybrana.
        bool selected = e.Index == tabs.SelectedIndex;
        // Pędzel…
        using (var brush = new SolidBrush(selected ? p.Surface : p.Bg))
        {
            // …tło.
            e.Graphics.FillRectangle(brush, e.Bounds);
        }

        // Tekst.
        TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds, selected ? p.Text : p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        // Wybrana…
        if (selected)
        {
            // …pióro akcentu…
            using var pen = new Pen(p.Accent, 2);
            // …kreska u góry.
            e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Top + 1, e.Bounds.Right - 1, e.Bounds.Top + 1);
        }
    }

    // Styl paska narzędzi.
    private static void StyleStrip(ToolStrip strip, ThemePalette p)
    {
        // Rysowanie z motywem.
        strip.Renderer = new ThemeRenderer(p);
        // Tło.
        strip.BackColor = p.Surface;
        // Tekst.
        strip.ForeColor = p.Text;
        // Dla każdej pozycji…
        foreach (ToolStripItem item in strip.Items)
        {
            // …tekst…
            item.ForeColor = p.Text;
            // …z podmenu…
            if (item is ToolStripDropDownItem { HasDropDown: true } dropDownItem)
            {
                // …rekurencyjnie.
                StyleStrip(dropDownItem.DropDown, p);
            }
        }
    }

    // Kolor z zapisu szesnastkowego.
    private static Color Hex(string hex) => ColorTranslator.FromHtml(hex);
}
