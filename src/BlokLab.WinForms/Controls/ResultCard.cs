// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A card with a heading and one block formula, as on the website (<c>.expression-result</c>); optionally with the
/// buttons “Kopiuj jako tekst” and “Kopiuj jako LaTeX” (the website's <c>MathView Copyable</c>).
/// </summary>
// Karta wyniku: tytuł, wzór i przyciski kopiowania; dziedziczy po Control i realizuje IThemed.
public sealed class ResultCard : Control, IThemed
{
    // Tytuł.
    private readonly MutedLabel _title = new() { AutoSize = false };
    // Wzór.
    private readonly MathView _math = new() { Block = true, FitWidth = true };
    // Pasek kopiowania.
    private readonly FlowLayoutPanel? _copyBar;
    // Stan kopiowania.
    private readonly Label? _status;
    // Funkcja kopiowania.
    private readonly Func<string, bool>? _copy;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;

    /// <summary>A card titled <paramref name="title"/>; with <paramref name="copy"/> it also has the copy buttons.</summary>
    // Konstruktor.
    public ResultCard(string title, Func<string, bool>? copy = null)
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Tytuł.
        _title.Text = title;
        // Pogrubiona czcionka.
        _title.Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold);
        // Rola wzoru: grafika.
        _math.AccessibleRole = AccessibleRole.Graphic;
        // Dodajemy tytuł.
        Controls.Add(_title);
        // Dodajemy wzór.
        Controls.Add(_math);
        // Nazwa dla czytników ekranu.
        AccessibleName = title;
        // Rola: grupa.
        AccessibleRole = AccessibleRole.Grouping;
        // Funkcja kopiowania.
        _copy = copy;
        // Można kopiować…
        if (copy is not null)
        {
            // …przycisk „Kopiuj jako tekst”…
            CopyTextButton = new Button { Text = Ui.CopyAsText, AutoSize = true, AccessibleName = Ui.CopyAsText };
            // …przycisk „Kopiuj jako LaTeX”…
            CopyLatexButton = new Button { Text = Ui.CopyAsLatex, AutoSize = true, AccessibleName = Ui.CopyAsLatex };
            // …klik: tekst…
            CopyTextButton.Click += (_, _) => Copy(TextFormatter.Format);
            // …klik: LaTeX…
            CopyLatexButton.Click += (_, _) => Copy(LatexFormatter.Format);
            // …etykieta stanu…
            _status = new Label { AutoSize = true, Margin = new Padding(Theme.Space(2), Theme.Space(1) + 2, 0, 0), AccessibleRole = AccessibleRole.StaticText };
            // …pasek…
            _copyBar = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = Padding.Empty };
            // …kontrolki na pasku…
            _copyBar.Controls.AddRange([CopyTextButton, CopyLatexButton, _status]);
            // …dodajemy pasek.
            Controls.Add(_copyBar);
        }
    }

    /// <summary>The heading.</summary>
    // Tytuł.
    public string Title => _title.Text;

    /// <summary>The formula shown, or null.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MathNode? Node
    {
        // Odczyt.
        get => _math.Node;
        // Zapis…
        set
        {
            // …wzór…
            _math.Node = value;
            // …jest etykieta stanu…
            if (_status is not null)
            {
                // …czyścimy ją.
                _status.Text = "";
            }
        }
    }

    /// <summary>The formula view.</summary>
    // Kontrolka wzoru.
    public MathView MathView => _math;

    /// <summary>“Kopiuj jako tekst”, or null when the card cannot copy.</summary>
    // Przycisk „Kopiuj jako tekst”.
    public Button? CopyTextButton { get; }

    /// <summary>“Kopiuj jako LaTeX”, or null when the card cannot copy.</summary>
    // Przycisk „Kopiuj jako LaTeX”.
    public Button? CopyLatexButton { get; }

    /// <summary>What the last copy did (“Skopiowano.” or why not), empty before.</summary>
    // Stan kopiowania.
    public string CopyStatus => _status?.Text ?? "";

    // Margines.
    private int Pad => LogicalToDeviceUnits(Theme.Space(4));

    /// <summary>Places the contents for <paramref name="width"/> pixels and returns the height of the card.</summary>
    // Układa kartę; zwraca wysokość.
    public int Arrange(int width)
    {
        // Szerokość wnętrza.
        int inner = Math.Max(1, width - (2 * Pad));
        // Góra.
        int y = Pad;
        // Wysokość tytułu.
        int titleHeight = TextRenderer.MeasureText(_title.Text, _title.Font, new Size(inner, int.MaxValue), TextFormatFlags.WordBreak).Height;
        // Tytuł.
        _title.SetBounds(Pad, y, inner, titleHeight);
        // Pod tytułem.
        y += titleHeight + LogicalToDeviceUnits(Theme.Space(2));
        // Wysokość wzoru.
        int mathHeight = _math.GetPreferredSize(Size.Empty).Height + LogicalToDeviceUnits(Theme.Space(3));
        // Wzór.
        _math.SetBounds(Pad, y, inner, mathHeight);
        // Pod wzorem.
        y += mathHeight;
        // Jest pasek…
        if (_copyBar is not null)
        {
            // …odstęp…
            y += LogicalToDeviceUnits(Theme.Space(2));
            // …rozmiar paska…
            Size bar = _copyBar.GetPreferredSize(new Size(inner, 0));
            // …na środku…
            int left = Pad + Math.Max(0, (inner - bar.Width) / 2);
            // …położenie…
            _copyBar.SetBounds(left, y, Math.Min(bar.Width, inner), bar.Height);
            // …pod paskiem.
            y += bar.Height;
        }

        // Wysokość z marginesem.
        return y + Pad;
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Tło.
        BackColor = palette.Bg;
        // Tło tytułu.
        _title.BackColor = palette.Surface;
        // Tło wzoru.
        _math.BackColor = palette.Surface;
        // Kolor wzoru.
        _math.ForeColor = palette.Text;
        // Jest pasek…
        if (_copyBar is not null && _status is not null)
        {
            // …tło paska…
            _copyBar.BackColor = palette.Surface;
            // …tło stanu…
            _status.BackColor = palette.Surface;
            // …kolor stanu.
            _status.ForeColor = palette.TextMuted;
        }

        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Tło.
        e.Graphics.Clear(BackColor);
        // Zaokrąglona karta.
        RoundedRectangle.Paint(e.Graphics, ClientRectangle, LogicalToDeviceUnits(Theme.Radius), _palette.Surface, _palette.Border, LogicalToDeviceUnits(1));
    }

    // Kopiuje wzór w podanym formacie.
    private void Copy(Func<MathNode, string> format)
    {
        // Brak wzoru albo kopiowania…
        if (_math.Node is not { } node || _copy is null || _status is null)
        {
            // …nic.
            return;
        }

        // Kopiujemy i pokazujemy wynik.
        _status.Text = _copy(format(node)) ? Ui.Copied : Ui.CopyFailedWindows;
    }
}
