// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// The card of a section on the start screen (UX-016): the icon, the title, the description, a „wkrótce” badge for a section
/// that is only announced and the number of its shortcut. The card rises when the mouse is over it, shows a ring when it has the
/// focus, and is chosen by a click, Enter or Space. A section that is not available is dimmed but stays readable and chooses nothing.
/// </summary>
// Karta działu na ekranie startowym; dziedziczy po Control i realizuje IThemed.
public class SectionCard : Control, IThemed
{
    // Animacje.
    private readonly Animator _animator;
    // Zegar animacji.
    private readonly AnimationClock _clock;
    // Bieżąca animacja uniesienia.
    private AnimationHandle? _move;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Dział (interfejs ISection).
    private ISection? _section;
    // Numer (skrót klawiszowy).
    private int _number;
    // Czy mysz nad kartą.
    private bool _hover;
    // Uniesienie (0–1).
    private double _lift;
    // Wymuszony wysoki kontrast (do testów).
    private bool? _highContrast;
    // Made once: creating three fonts on every repaint was a large part of the time a card took to draw (UX-046).
    private readonly Font _smallFont = new(Theme.UiFontFamily, 8.5F, FontStyle.Bold);
    // Czcionka tytułu.
    private readonly Font _titleFont = new(Theme.UiFontFamily, 11F, FontStyle.Bold);
    // Czcionka opisu.
    private readonly Font _bodyFont = new(Theme.UiFontFamily, 9.5F);

    /// <summary>A card that animates while the program's animation policy allows it.</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public SectionCard()
        : this(() => AnimationPolicy.Enabled)
    {
    }

    /// <summary>A card that animates only while <paramref name="animationsEnabled"/> returns true.</summary>
    // Konstruktor z ustawieniem animacji.
    public SectionCard(Func<bool> animationsEnabled)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(animationsEnabled);
        // Animacje.
        _animator = new Animator(animationsEnabled);
        // Zegar.
        _clock = new AnimationClock(_animator);
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick | ControlStyles.SupportsTransparentBackColor, true);
        // Przezroczyste tło.
        BackColor = Color.Transparent;
        // Fokus klawiszem Tab.
        TabStop = true;
        // Rozmiar.
        Size = new Size(260, 230);
        // Rola: przycisk.
        AccessibleRole = AccessibleRole.PushButton;
    }

    /// <summary>Raised when the user chooses an available card.</summary>
    // Zdarzenie: wybrano dział.
    public event EventHandler? SectionChosen;

    /// <summary>The section the card shows.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje tej właściwości.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ISection? Section
    {
        // Odczyt.
        get => _section;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _section = value;
            // …nazwa dla czytników ekranu…
            AccessibleName = value?.Title;
            // …opis…
            UpdateAccessibleDescription();
            // …kursor: dłoń przy dostępnym…
            Cursor = value is { IsAvailable: true } ? Cursors.Hand : Cursors.Default;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The number of the keyboard shortcut shown in the corner (0: none).</summary>
    // Atrybut: wartość domyślna 0.
    [DefaultValue(0)]
    public int Number
    {
        // Odczyt.
        get => _number;
        // Zapis…
        set
        {
            // …nieujemny…
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            // …zapamiętujemy…
            _number = value;
            // …opis…
            UpdateAccessibleDescription();
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Draw with the Windows high-contrast colours (a plain frame and system colours); follows the system setting unless set.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (wysoki kontrast).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HighContrast { get => _highContrast ?? SystemInformation.HighContrast; set { _highContrast = value; Invalidate(); } }

    /// <summary>Whether the section can be opened.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (czy dostępny).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsAvailable => _section is { IsAvailable: true };

    /// <summary>Whether the „wkrótce” badge is shown.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (plakietka „wkrótce”).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool BadgeVisible => _section is { IsAvailable: false };

    /// <summary>Whether the mouse is over the card now.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (najechana).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsHot => _hover;

    /// <summary>How high the card is lifted now, 0 (at rest) to 1 (under the mouse); it moves smoothly.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (uniesienie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Lift => _lift;

    /// <summary>Chooses the section as a click does; false (and no event) when the card has no available section.</summary>
    // Wybiera dział, gdy dostępny.
    public bool TryChoose()
    {
        // Niedostępny…
        if (!IsAvailable)
        {
            // …fałsz.
            return false;
        }

        // Zdarzenie.
        SectionChosen?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Odświeżamy.
        Invalidate();
    }

    // Klawisze obsługiwane przez kartę.
    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space or Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    // Klawisz.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // Enter albo spacja…
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            // …obsłużono…
            e.Handled = true;
            // …wybieramy.
            TryChoose();
        }
    }

    // Klik.
    protected override void OnClick(EventArgs e)
    {
        // Metoda bazowa.
        base.OnClick(e);
        // Fokus.
        Focus();
        // Wybieramy.
        TryChoose();
    }

    // Mysz weszła.
    protected override void OnMouseEnter(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseEnter(e);
        // Najechana.
        _hover = true;
        // Unosimy (gdy dostępny).
        MoveTo(IsAvailable ? 1 : 0);
    }

    // Mysz wyszła.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Nie najechana.
        _hover = false;
        // Opuszczamy.
        MoveTo(0);
    }

    // Fokus.
    protected override void OnGotFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnGotFocus(e);
        // Odświeżamy.
        Invalidate();
    }

    // Utrata fokusu.
    protected override void OnLostFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnLostFocus(e);
        // Odświeżamy.
        Invalidate();
    }

    // The colours of Windows high-contrast mode: window colours, a text-coloured frame, grey for what is not available.
    private static ThemePalette HighContrastPalette() => Theme.HighContrastPalette();

    // Ustawia opis dla czytników ekranu.
    private void UpdateAccessibleDescription()
    {
        // Brak działu…
        if (_section is null)
        {
            // …brak opisu…
            AccessibleDescription = null;
            // …koniec.
            return;
        }

        // Opis (z „wkrótce”, gdy niedostępny).
        string text = _section.IsAvailable ? _section.Description : $"{_section.Description} ({Ui.SectionSoon})";
        // Z numerem skrótu, gdy jest.
        AccessibleDescription = _number > 0 ? string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SectionShortcutFormat, text, _number) : text;
    }

    // Animuje uniesienie.
    private void MoveTo(double target)
    {
        // Przerywamy poprzednią.
        _move?.Cancel();
        // Początek.
        double from = _lift;
        // Nowa animacja.
        _move = _animator.Start(140, Easing.EaseOut, t =>
        {
            _lift = from + ((target - from) * t);
            Invalidate();
        });
        // Trwa animacja…
        if (_animator.IsBusy)
        {
            // …zegar.
            _clock.Run();
        }
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Grafika.
        Graphics g = e.Graphics;
        // Tło nieprzezroczyste…
        if (BackColor.A == 255)
        {
            // …czyścimy kolorem rodzica.
            g.Clear(Parent?.BackColor ?? _palette.Bg);
        }

        // Wysoki kontrast.
        bool contrast = HighContrast || _palette.HighContrast;
        // Paleta.
        ThemePalette p = contrast ? HighContrastPalette() : _palette;
        // Wygląd.
        ThemeLook look = ThemeLook.For(p);
        // Dostępny.
        bool available = IsAvailable;
        // DPI.
        int dpi = DeviceDpi;
        // Miejsce na cień.
        int room = CardPanel.RoomAt(dpi, 2);
        // Uniesienie w pikselach.
        int rise = (int)Math.Round(AccentButton.Scale(3, dpi) * _lift);
        // Kształt.
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -room, -room);
        // Uniesiony.
        shape.Offset(0, -rise);
        // Promień.
        float radius = AccentButton.Scale(ThemeLook.RadiusLarge, dpi);
        // Parametry cienia.
        (int offset, int blur) = ThemeLook.Elevation(_lift > 0.5 ? 2 : 1);
        // Bez kontrastu…
        if (!contrast)
        {
            // …cień.
            ShadowPainter.Paint(g, shape, radius, look.Shadow, AccentButton.Scale(offset, dpi) + rise, Math.Min(room, AccentButton.Scale(blur, dpi)));
        }

        // Obwódka fokusu.
        bool ring = Focused && ShowFocusCues;
        // Wypełnienie.
        Color fill = _hover && available ? look.CardHover : p.Surface;
        // Karta.
        RoundedRectangle.Paint(g, shape, radius, fill, ring ? p.Focus : p.Border, AccentButton.Scale(ring || contrast ? 2 : 1, dpi));

        // Margines.
        int pad = AccentButton.Scale(16, dpi);
        // Kolor ikony.
        Color ink = available ? p.Accent : p.TextMuted;
        // Rozmiar ikony.
        int icon = AccentButton.Scale(40, dpi);
        // Jest dział…
        if (_section is not null)
        {
            // …ikona.
            SectionIcons.Draw(g, new RectangleF(shape.X + pad, shape.Y + pad, icon, icon), _section.Kind, ink);
        }

        // Obszar obok ikony.
        Rectangle top = new(shape.X + pad + icon + pad, shape.Y + pad, shape.Width - icon - (3 * pad), icon);
        // Jest numer…
        if (_number > 0)
        {
            // …mała czcionka…
            Font small = _smallFont;
            // …numer w rogu.
            TextRenderer.DrawText(g, _number.ToString(System.Globalization.CultureInfo.InvariantCulture), small, new Rectangle(shape.Right - pad - icon, shape.Y + pad, icon, icon / 2), p.TextMuted, TextFormatFlags.Right | TextFormatFlags.Top);
        }

        // Czcionka tytułu.
        Font titleFont = _titleFont;
        // Czcionka opisu.
        Font bodyFont = _bodyFont;
        // Brak działu…
        if (_section is null)
        {
            // …koniec.
            return;
        }

        // Tytuł.
        TextRenderer.DrawText(g, _section.Title, titleFont, new Rectangle(shape.X + pad, shape.Y + pad + icon + (pad / 2), shape.Width - (2 * pad), AccentButton.Scale(24, dpi)), available ? p.Text : p.TextMuted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        // Góra opisu.
        int bodyTop = shape.Y + pad + icon + (pad / 2) + AccentButton.Scale(26, dpi);
        // Opis.
        TextRenderer.DrawText(g, _section.Description, bodyFont, new Rectangle(shape.X + pad, bodyTop, shape.Width - (2 * pad), shape.Bottom - bodyTop - pad - (BadgeVisible ? AccentButton.Scale(24, dpi) : 0)), p.TextMuted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        // Plakietka „wkrótce”…
        if (BadgeVisible)
        {
            // …czcionka…
            Font badgeFont = _smallFont;
            // …rozmiar tekstu…
            Size text = TextRenderer.MeasureText(g, Ui.SectionSoon, badgeFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            // …szerokość…
            int width = text.Width + AccentButton.Scale(16, dpi);
            // …wysokość…
            int height = text.Height + AccentButton.Scale(6, dpi);
            // …pigułka…
            Rectangle pill = new(shape.X + pad, shape.Bottom - pad - height, width, height);
            // …tło…
            RoundedRectangle.Paint(g, pill, height / 2F, p.Bg, p.Border, 1);
            // …tekst.
            TextRenderer.DrawText(g, Ui.SectionSoon, badgeFont, pill, p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …zegar…
            _clock.Dispose();
            // …czcionki…
            _smallFont.Dispose();
            // …tytułu…
            _titleFont.Dispose();
            // …opisu.
            _bodyFont.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
