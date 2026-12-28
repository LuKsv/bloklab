// Biblioteki: atrybuty projektanta, grafika; potem przestrzeń nazw motywów.
using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw pomocy.
namespace BlokLab.WinForms.Help;

/// <summary>
/// The welcome slides: three short, skippable screens (draw or read a photo, solve step by step, save a PDF). They appear at the
/// first start and again from Pomoc → „Powitanie”. Built in the form designer (<c>WelcomeForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
// Okno powitania (kilka slajdów); klasa częściowa, dziedziczy po Form.
public sealed partial class WelcomeForm : Form
{
    // Paleta.
    private readonly ThemePalette _palette;
    // Numer slajdu.
    private int _index;
    // Pokazywane slajdy.
    private readonly IReadOnlyList<WelcomeSlide> _slides;

    /// <summary>The slides in the colours of the system theme (also what the designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public WelcomeForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>The slides of the program in <paramref name="palette"/>.</summary>
    // Konstruktor ze slajdami programu.
    public WelcomeForm(ThemePalette palette)
        : this(palette, WelcomeSlide.All)
    {
    }

    /// <summary>The <paramref name="slides"/> (e.g. those of a section, LDZ-026) in <paramref name="palette"/>.</summary>
    // Główny konstruktor: dowolne slajdy.
    public WelcomeForm(ThemePalette palette, IReadOnlyList<WelcomeSlide> slides)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Slajdy (co najmniej jeden).
        _slides = slides is { Count: > 0 } ? slides : throw new ArgumentException("At least one slide is needed.", nameof(slides));
        // Paleta.
        _palette = palette;
        // Bez migotania.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Enter: dalej.
        AcceptButton = nextButton;
        // Motyw.
        Theme.Apply(this, palette);
        // Kolor tytułu.
        titleLabel.ForeColor = palette.Text;
        // Kolor numeru.
        stepLabel.ForeColor = palette.TextMuted;
        // Pierwszy slajd.
        ShowSlide();
    }

    /// <summary>The number of the slide shown, from 0.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (numer slajdu).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Index => _index;

    /// <summary>Whether the last slide is shown (the main button then closes the window).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (czy ostatni).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLast => _index == _slides.Count - 1;

    /// <summary>The title of the slide shown.</summary>
    // Tytuł slajdu.
    public string SlideTitle => titleLabel.Text;

    /// <summary>The main button: „Dalej”, on the last slide „Zaczynamy”.</summary>
    // Przycisk „Dalej”.
    public Button NextButton => nextButton;

    /// <summary>The „Wstecz” button (hidden on the first slide).</summary>
    // Przycisk „Wstecz”.
    public Button BackButton => backButton;

    /// <summary>The „Pomiń” button.</summary>
    // Przycisk „Pomiń”.
    public Button SkipButton => skipButton;

    /// <summary>Goes to the next slide; on the last one closes the window with OK.</summary>
    // Następny slajd.
    public void Next()
    {
        // Ostatni…
        if (IsLast)
        {
            // …wynik…
            DialogResult = DialogResult.OK;
            // …zamykamy…
            Close();
            // …koniec.
            return;
        }

        // Następny.
        _index++;
        // Pokazujemy.
        ShowSlide();
    }

    /// <summary>Goes back one slide (nothing on the first).</summary>
    // Poprzedni slajd.
    public void Back()
    {
        // Nie pierwszy…
        if (_index > 0)
        {
            // …poprzedni…
            _index--;
            // …pokazujemy.
            ShowSlide();
        }
    }

    // Tło.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaintBackground(e);
        // Wygląd.
        ThemeLook look = ThemeLook.For(_palette);
        // Pas u góry.
        Rectangle band = new(0, 0, ClientSize.Width, LogicalToDeviceUnits(196));
        // Pędzel.
        using var brush = new SolidBrush(look.CardHover);
        // Wypełniamy.
        e.Graphics.FillRectangle(brush, band);
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Kolor.
        Color ink = _palette.Link;
        // Margines.
        int pad = LogicalToDeviceUnits(36);
        // Wysokość.
        int height = LogicalToDeviceUnits(196) - (2 * pad);
        // Rysunek slajdu.
        WelcomeArtist.Draw(e.Graphics, new RectangleF(pad, pad, ClientSize.Width - (2 * pad), height), _slides[_index].Art, ink);
    }

    // Pokazuje slajd.
    private void ShowSlide()
    {
        // Slajd.
        WelcomeSlide slide = _slides[_index];
        // Tytuł.
        titleLabel.Text = slide.Title;
        // Tekst.
        textLabel.Text = slide.Text;
        // Numer.
        stepLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.WelcomeStepFormat, _index + 1, _slides.Count);
        // Napis „Dalej” albo „Zaczynamy”.
        nextButton.Text = IsLast ? Ui.WelcomeStart : Ui.WelcomeNext;
        // „Wstecz” od drugiego.
        backButton.Visible = _index > 0;
        // „Pomiń” poza ostatnim.
        skipButton.Visible = !IsLast;
        // Odświeżamy.
        Invalidate();
    }

    // Klik „Dalej”.
    private void nextButton_Click(object? sender, EventArgs e) => Next();

    // Klik „Wstecz”.
    private void backButton_Click(object? sender, EventArgs e) => Back();
}
