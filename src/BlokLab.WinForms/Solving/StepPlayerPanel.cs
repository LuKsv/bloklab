// Przestrzenie nazw: wzory, edycja, schemat, rozwiązania, animacje, płótno, kontrolki, wzory, motywy.
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The playback of the steps on the canvas (the twin of the website's <c>StepPlayer.razor</c>, docs/UX.md §4): a bar with
/// Poprzedni / Następny / Przed krokiem / Wróć do edycji, a large read-only picture of the diagram of the step, the legend
/// of the substitute blocks and a hint. It follows a <see cref="StepPlayback"/> and covers the editable canvas while that plays.
/// </summary>
// Panel odtwarzania kroków na dużym rysunku; dziedziczy po Panel i realizuje IThemed.
public sealed class StepPlayerPanel : Panel, IThemed
{
    // Odtwarzanie.
    private readonly StepPlayback _playback;
    // Funkcja kopiowania.
    private readonly Func<string, bool> _copy;
    // Odstęp zegara.
    private const int AutoTickMs = 100;
    // Stan rysunku.
    private readonly EditorState _picture = new(Ui.EditorTexts);
    // Pasek.
    private readonly FlowLayoutPanel _bar;
    // Przycisk „Poprzedni”.
    private readonly Button _previous;
    // Przycisk „Następny”.
    private readonly Button _next;
    // Przełącznik „Przed”.
    private readonly CheckBox _before;
    // Przycisk „Zamknij”.
    private readonly Button _close;
    // Położenie.
    private readonly Label _position;
    // Legenda.
    private readonly FlowLayoutPanel _legend;
    // Podpowiedź.
    private readonly Label _hint;
    // Automatyczne odtwarzanie.
    private readonly StepAutoPlay _auto;
    // Przycisk „Odtwórz”.
    private readonly Button _play;
    // Przycisk prędkości.
    private readonly Button _speed;
    // Zegar.
    private readonly System.Windows.Forms.Timer _autoTimer = new() { Interval = AutoTickMs };
    // Animacje.
    private readonly Animator _animator;
    // Zegar animacji.
    private readonly AnimationClock _clock;
    // Bieżące wygaszanie.
    private AnimationHandle? _fade;
    // Czy trwa aktualizacja.
    private bool _updating;

    /// <summary>A player of <paramref name="playback"/>; <paramref name="copy"/> puts formulas of the legend on the clipboard.</summary>
    // Konstruktor z domyślnymi animacjami.
    public StepPlayerPanel(StepPlayback playback, Func<string, bool> copy)
        : this(playback, copy, new Animator(() => AnimationPolicy.Enabled))
    {
    }

    /// <summary>A player whose marks fade in with <paramref name="animator"/> (tests drive it by hand).</summary>
    // Główny konstruktor.
    public StepPlayerPanel(StepPlayback playback, Func<string, bool> copy, Animator animator)
    {
        // Animacje (nie mogą być null).
        _animator = animator ?? throw new ArgumentNullException(nameof(animator));
        // Zegar.
        _clock = new AnimationClock(animator);
        // Automatyczne odtwarzanie.
        _auto = new StepAutoPlay(playback ?? throw new ArgumentNullException(nameof(playback)));
        // Odtwarzanie (nie może być null).
        _playback = playback ?? throw new ArgumentNullException(nameof(playback));
        // Kopiowanie (nie może być null).
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.StepPlayerLabel;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Ukryty.
        Visible = false;

        // Rysunek.
        Picture = new DiagramCanvas(_picture) { Dock = DockStyle.Fill, ReadOnly = true, AccessibleName = Ui.MiniDiagramLabel };
        // Podpowiedź.
        _hint = new Label { Dock = DockStyle.Bottom, AutoSize = false, Text = Ui.StepPlayerHint, AccessibleName = Ui.StepPlayerHint, Tag = "muted", TextAlign = ContentAlignment.MiddleLeft };
        // Legenda.
        _legend = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, AccessibleName = Ui.SolutionLegendLabel };
        // Poprzedni.
        _previous = new Button { Text = Ui.StepPlayerPreviousText, AccessibleName = Ui.StepPlayerPrevious, AutoSize = true };
        // Następny.
        _next = new Button { Text = Ui.StepPlayerNextText, AccessibleName = Ui.StepPlayerNext, AutoSize = true };
        // Przed.
        _before = new CheckBox { Text = Ui.StepPlayerBefore, AccessibleName = Ui.StepPlayerBefore, Appearance = Appearance.Button, AutoSize = true };
        // Zamknij.
        _close = new Button { Text = Ui.StepPlayerClose, AccessibleName = Ui.StepPlayerClose, AutoSize = true };
        // Odtwórz.
        _play = new Button { Text = Ui.StepPlayerPlay, AccessibleName = Ui.StepPlayerPlayName, AutoSize = true };
        // Prędkość.
        _speed = new Button { AccessibleName = Ui.StepPlayerSpeedName, AutoSize = true };
        // Położenie.
        _position = new Label { AutoSize = true, AccessibleName = Ui.StepPlayerLabel, AccessibleRole = AccessibleRole.StaticText, Margin = new Padding(8, 7, 8, 0) };
        // Pasek.
        _bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, AccessibleName = Ui.StepPlayerLabel };
        // Kontrolki paska.
        _bar.Controls.AddRange([_previous, _position, _next, _play, _speed, _before, _close]);

        // Dodajemy rysunek.
        Controls.Add(Picture);
        // Podpowiedź.
        Controls.Add(_hint);
        // Legendę.
        Controls.Add(_legend);
        // Pasek.
        Controls.Add(_bar);

        // Klik: poprzedni.
        _previous.Click += (_, _) => _playback.Previous();
        // Klik: następny.
        _next.Click += (_, _) => _playback.Next();
        // Klik: zamknij.
        _close.Click += (_, _) => _playback.Close();
        // Przełącznik…
        _before.CheckedChanged += (_, _) =>
        {
            // …nie podczas aktualizacji…
            if (!_updating)
            {
                // …przełączamy.
                _playback.ToggleBefore();
            }
        };
        // Klik: odtwórz/pauza.
        _play.Click += (_, _) => _auto.Toggle();
        // Klik: prędkość.
        _speed.Click += (_, _) => _auto.CycleSpeed();
        // Zmiana stanu: przyciski.
        _auto.Changed += (_, _) => UpdateAutoPlay();
        // Zegar: upływ czasu.
        _autoTimer.Tick += (_, _) => _auto.Advance(TimeSpan.FromMilliseconds(AutoTickMs));
        // Przyciski.
        UpdateAutoPlay();
        // Zmiana odtwarzania.
        _playback.Changed += OnPlaybackChanged;
        // Odświeżamy.
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>The large picture of the diagram of the step.</summary>
    // Rysunek.
    public DiagramCanvas Picture { get; }

    /// <summary>The "Poprzedni krok" button.</summary>
    // Przycisk „Poprzedni”.
    public Button PreviousButton => _previous;

    /// <summary>The "Następny krok" button.</summary>
    // Przycisk „Następny”.
    public Button NextButton => _next;

    /// <summary>The "Przed krokiem" switch.</summary>
    // Przełącznik „Przed”.
    public CheckBox BeforeButton => _before;

    /// <summary>The "Odtwarzaj" / "Pauza" button.</summary>
    // Przycisk „Odtwórz”.
    public Button PlayButton => _play;

    /// <summary>The button that changes the speed of playing.</summary>
    // Przycisk prędkości.
    public Button SpeedButton => _speed;

    /// <summary>The auto player: plays the steps one after another.</summary>
    // Automatyczne odtwarzanie.
    public StepAutoPlay AutoPlay => _auto;

    /// <summary>The "Wróć do edycji" button.</summary>
    // Przycisk „Zamknij”.
    public Button CloseButton => _close;

    /// <summary>The text "Krok N z M: tytuł".</summary>
    // Tekst położenia.
    public string PositionText => _position.Text;

    /// <summary>The formulas of the substitute blocks shown under the picture.</summary>
    // Wzory legendy.
    public IEnumerable<MathView> LegendLines => _legend.Controls.OfType<MathView>();

    /// <summary>How summing junctions are drawn in the picture.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        // Odczyt.
        get => Picture.SumStyle;
        // Zapis.
        set => Picture.SumStyle = value;
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Dla każdego dziecka…
        foreach (Control child in Controls)
        {
            // …motyw.
            Theme.Apply(child, palette);
        }

        // Kolor podpowiedzi.
        _hint.ForeColor = palette.TextMuted;
        // Tło paska.
        _bar.BackColor = palette.Surface;
        // Tło legendy.
        _legend.BackColor = palette.Surface;
    }

    // The marks of a new step fade in instead of jumping (not when the user turned animations off, or when going to the picture before the step).
    private void FadeInMarks()
    {
        // Przerywamy poprzednie.
        _fade?.Cancel();
        // Rysunek przed krokiem…
        if (_playback.ShowBefore)
        {
            // …pełne wyróżnienie…
            Picture.HighlightStrength = 1F;
            // …koniec.
            return;
        }

        // Animacja.
        _fade = _animator.Start(300, Easing.EaseOut, t => Picture.HighlightStrength = (float)t);
        // Trwa…
        if (_animator.IsBusy)
        {
            // …zegar.
            _clock.Run();
        }
    }

    // Aktualizuje przyciski odtwarzania.
    private void UpdateAutoPlay()
    {
        // Napis.
        _play.Text = _auto.IsPlaying ? Ui.StepPlayerPause : Ui.StepPlayerPlay;
        // Nazwa dla czytników ekranu.
        _play.AccessibleName = _auto.IsPlaying ? Ui.StepPlayerPauseName : Ui.StepPlayerPlayName;
        // Nazwa prędkości.
        string speed = _auto.Speed switch { StepAutoPlaySpeed.Slow => Ui.StepSpeedSlow, StepAutoPlaySpeed.Fast => Ui.StepSpeedFast, _ => Ui.StepSpeedNormal };
        // Napis prędkości.
        _speed.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.StepPlayerSpeedFormat, speed);
        // Zegar włączony przy odtwarzaniu.
        _autoTimer.Enabled = _auto.IsPlaying;
    }

    // Zmiana odtwarzania.
    private void OnPlaybackChanged(object? sender, EventArgs e) => Refresh(sender, e);

    // Odświeża panel.
    private void Refresh(object? sender, EventArgs e)
    {
        // Początek aktualizacji.
        _updating = true;
        // Próbujemy…
        try
        {
            // …widoczny…
            Visible = _playback.Active;
            // …poprzedni…
            _previous.Enabled = _playback.CanGoBack;
            // …następny…
            _next.Enabled = _playback.CanGoForward;
            // …przed…
            _before.Enabled = _playback.CanGoBack;
            // …zaznaczony…
            _before.Checked = _playback.ShowBefore && _playback.CanGoBack;
            // …czyścimy legendę…
            _legend.Controls.Clear();
            // …brak kroku…
            if (_playback.Step is not SolutionStep step || _playback.Diagram is not Diagram diagram)
            {
                // …bez wyróżnień…
                Picture.FixedHighlights = [];
                // …koniec.
                return;
            }

            // Położenie.
            _position.Text = string.Format(Ui.StepPlayerPositionTitle, _playback.Position + 1, _playback.Count, step.Title);
            // Nazwa dla czytników ekranu.
            _position.AccessibleName = _position.Text;
            // Wczytujemy schemat.
            _picture.Load(diagram, step.Title);
            // Wyróżnienia (bez nich przed krokiem).
            Picture.FixedHighlights = _playback.ShowBefore
                ? []
                : [new DiagramHighlight([.. step.Highlights.Added], [], HighlightStyle.New), new DiagramHighlight([.. step.Highlights.Changed], [], HighlightStyle.Affected)];
            // Dopasowujemy.
            Picture.FitToView();
            // Wygaszanie.
            FadeInMarks();
            // Dla każdej definicji…
            foreach (MathNode definition in step.Legend)
            {
                // …wzór.
                _legend.Controls.Add(new MathView(_copy) { Node = definition, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(definition) });
            }
        }
        // Zawsze…
        finally
        {
            // …koniec aktualizacji.
            _updating = false;
        }
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przestajemy słuchać…
            _playback.Changed -= OnPlaybackChanged;
            // …zegar…
            _autoTimer.Dispose();
            // …zegar animacji.
            _clock.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
