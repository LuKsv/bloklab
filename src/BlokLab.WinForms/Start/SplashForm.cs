// Biblioteki: grafika, odczyt wersji; potem przestrzenie nazw animacji i motywów.
using System.Drawing.Drawing2D;
using System.Reflection;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>
/// The splash screen (D21): a borderless window in the middle of the screen with the mark, the name, the version, a gradient
/// background, a thin progress bar and a line with what the program is doing. It is built first, before anything else of the program.
/// Built in the Visual Studio form designer (<c>SplashForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
// Ekran powitalny z paskiem postępu; klasa częściowa, dziedziczy po Form.
public partial class SplashForm : Form
{
    // Paleta.
    private readonly ThemePalette _palette;
    // Animacje.
    private readonly Animator _animator;
    // Czy animacje włączone.
    private readonly Func<bool> _animationsEnabled;
    // Zegar animacji.
    private readonly AnimationClock _clock;
    // Animacja paska.
    private AnimationHandle? _move;
    // Czas widoczności.
    private readonly System.Diagnostics.Stopwatch _visible = new();
    // Czy pominąć.
    private bool _skip;

    /// <summary>A splash screen in the colours of the system theme (also what the designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta; motyw systemu).
    public SplashForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A splash screen in <paramref name="palette"/>, animating while the policy of the program allows it.</summary>
    // Konstruktor z paletą.
    public SplashForm(ThemePalette palette)
        : this(palette, () => AnimationPolicy.Enabled)
    {
    }

    /// <summary>A splash screen in <paramref name="palette"/> that animates only while <paramref name="animationsEnabled"/> returns true.</summary>
    // Główny konstruktor.
    public SplashForm(ThemePalette palette, Func<bool> animationsEnabled)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Ustawienie animacji nie może być null.
        ArgumentNullException.ThrowIfNull(animationsEnabled);
        // Paleta.
        _palette = palette;
        // Ustawienie animacji.
        _animationsEnabled = animationsEnabled;
        // Animacje.
        _animator = new Animator(animationsEnabled);
        // Zegar.
        _clock = new AnimationClock(_animator);
        // Bez migotania, rysowanie własne.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Tło.
        BackColor = ThemeLook.For(palette).Backdrop;
        // Kolor nazwy.
        nameLabel.ForeColor = palette.Text;
        // Kolory wersji i stanu.
        versionLabel.ForeColor = statusLabel.ForeColor = palette.TextMuted;
        // Kolor paska.
        progressBar.FillColor = palette.Accent;
        // Kolor toru.
        progressBar.TrackColor = palette.Border;
        // Wersja.
        versionLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SplashVersion, VersionText());
        // Stan.
        statusLabel.Text = Ui.SplashStarting;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.AppName;
        // Okno dostaje klawisze.
        KeyPreview = true;
    }

    /// <summary>The shortest time the splash stays on the screen, so that it does not just flash (700 ms); a key or a click skips the rest.</summary>
    // Atrybut: projektant tego nie zapisuje (najkrótszy czas).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public TimeSpan MinimumTime { get; set; } = TimeSpan.FromMilliseconds(700);

    /// <summary>Whether the user skipped the rest of the minimum time.</summary>
    // Czy pominięto.
    public bool Skipped => _skip;

    /// <summary>Skips what is left of <see cref="MinimumTime"/> (a key press or a click does this).</summary>
    // Pomija czekanie.
    public void Skip() => _skip = true;

    // Zmiana widoczności.
    protected override void OnVisibleChanged(EventArgs e)
    {
        // Metoda bazowa.
        base.OnVisibleChanged(e);
        // Widoczny…
        if (Visible)
        {
            // …liczymy czas.
            _visible.Restart();
        }
    }

    // Klawisz pomija.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // Pomijamy.
        Skip();
    }

    // Klik pomija.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseDown(e);
        // Pomijamy.
        Skip();
    }

    /// <summary>What the status line says now.</summary>
    // Stan.
    public string Status => statusLabel.Text;

    /// <summary>How far the bar has gone now, 0 to 1 (it moves smoothly towards <see cref="Target"/>).</summary>
    // Postęp.
    public double Progress => progressBar.Value;

    /// <summary>The value the bar goes to, 0 to 1.</summary>
    // Docelowy postęp.
    public double Target { get; private set; }

    /// <summary>The version shown under the name: major.minor.build of the program.</summary>
    // Wersja jako tekst.
    public static string VersionText()
    {
        // Wersja programu.
        Version? version = typeof(SplashForm).Assembly.GetName().Version;
        // Tekst.
        return version is null ? "0.0.0" : $"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}";
    }

    /// <summary>
    /// Shows the splash screen and paints it at once (before the rest of the program is built).
    /// </summary>
    // Otwiera ekran.
    public static SplashForm Open(ThemePalette palette)
    {
        // Ekran.
        var splash = new SplashForm(palette);
        // Pokazujemy.
        splash.Show();
        // Rysujemy od razu.
        splash.Refresh();
        // Ekran.
        return splash;
    }

    /// <summary>Says what is being done and moves the bar to <paramref name="fraction"/> (0 to 1; smoothly, or at once without animations).</summary>
    // Zgłasza postęp.
    public void Report(double fraction, string status)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(status);
        // Tekst.
        statusLabel.Text = status;
        // Cel.
        Target = Math.Clamp(fraction, 0, 1);
        // Od.
        double from = progressBar.Value;
        // Do.
        double to = Target;
        // Przerywamy starą animację.
        _move?.Cancel();
        // Nowa animacja paska.
        _move = _animator.Start(220, Easing.EaseOut, t => progressBar.Value = from + ((to - from) * t));
        // Animacja trwa…
        if (_animator.IsBusy)
        {
            // …zegar.
            _clock.Run();
        }

        // Odświeżamy.
        Update();
    }

    /// <summary>
    /// Closes the splash screen: waits until it has been visible for <see cref="MinimumTime"/> (unless skipped), then fades out.
    /// Returns when the window is closed.
    /// </summary>
    // Kończy (najkrótszy czas, potem zanikanie).
    public void Finish()
    {
        // Zamknięty…
        if (IsDisposed)
        {
            // …koniec.
            return;
        }

        // Bez animacji paska.
        _move?.Cancel();
        // Pełny postęp.
        progressBar.Value = Target;
        // Póki za krótko…
        while (!_skip && _visible.IsRunning && _visible.Elapsed < MinimumTime && !IsDisposed)
        {
            // …komunikaty okien…
            Application.DoEvents();
            // …przerwa.
            Thread.Sleep(10);
        }

        // Czy zamknięty.
        bool closed = false;
        // Zanikanie, potem zamknięcie.
        WindowFade.Out(this, _animationsEnabled, () =>
        {
            if (!IsDisposed)
            {
                Close();
            }

            closed = true;
        });
        // Póki nie zamknięty…
        while (!closed)
        {
            // …komunikaty okien…
            Application.DoEvents();
            // …przerwa.
            Thread.Sleep(5);
        }
    }

    // Tło.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Wygląd.
        ThemeLook look = ThemeLook.For(_palette);
        // Pędzel.
        using var brush = new SolidBrush(look.Backdrop);
        // Wypełniamy.
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    // Rysowanie znaku.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Bok.
        int side = LogicalToDeviceUnits(96);
        // Znak na środku.
        BrandMark.Draw(e.Graphics, new RectangleF((ClientSize.Width - side) / 2F, LogicalToDeviceUnits(40), side, side), _palette.IsDark ? BrandStyle.Dark : BrandStyle.Light);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …zegar.
            _clock.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
