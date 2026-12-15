using BlokLab.Algebra.Display;
using BlokLab.WinForms.Animation;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// The playback of the steps on the canvas (the twin of the website's <c>StepPlayer.razor</c>, docs/UX.md §4): a bar with
/// Poprzedni / Następny / Przed krokiem / Wróć do edycji, a large read-only picture of the diagram of the step, the legend
/// of the substitute blocks and a hint. It follows a <see cref="StepPlayback"/> and covers the editable canvas while that plays.
/// </summary>
public sealed class StepPlayerPanel : Panel, IThemed
{
    private readonly StepPlayback _playback;
    private readonly Func<string, bool> _copy;
    private const int AutoTickMs = 100;
    private readonly EditorState _picture = new(Ui.EditorTexts);
    private readonly FlowLayoutPanel _bar;
    private readonly Button _previous;
    private readonly Button _next;
    private readonly CheckBox _before;
    private readonly Button _close;
    private readonly Label _position;
    private readonly FlowLayoutPanel _legend;
    private readonly Label _hint;
    private readonly StepAutoPlay _auto;
    private readonly Button _play;
    private readonly Button _speed;
    private readonly System.Windows.Forms.Timer _autoTimer = new() { Interval = AutoTickMs };
    private readonly Animator _animator;
    private readonly AnimationClock _clock;
    private AnimationHandle? _fade;
    private bool _updating;

    /// <summary>A player of <paramref name="playback"/>; <paramref name="copy"/> puts formulas of the legend on the clipboard.</summary>
    public StepPlayerPanel(StepPlayback playback, Func<string, bool> copy)
        : this(playback, copy, new Animator(() => AnimationPolicy.Enabled))
    {
    }

    /// <summary>A player whose marks fade in with <paramref name="animator"/> (tests drive it by hand).</summary>
    public StepPlayerPanel(StepPlayback playback, Func<string, bool> copy, Animator animator)
    {
        _animator = animator ?? throw new ArgumentNullException(nameof(animator));
        _clock = new AnimationClock(animator);
        _auto = new StepAutoPlay(playback ?? throw new ArgumentNullException(nameof(playback)));
        _playback = playback ?? throw new ArgumentNullException(nameof(playback));
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        AccessibleName = Ui.StepPlayerLabel;
        AccessibleRole = AccessibleRole.Pane;
        Visible = false;

        Picture = new DiagramCanvas(_picture) { Dock = DockStyle.Fill, ReadOnly = true, AccessibleName = Ui.MiniDiagramLabel };
        _hint = new Label { Dock = DockStyle.Bottom, AutoSize = false, Text = Ui.StepPlayerHint, AccessibleName = Ui.StepPlayerHint, Tag = "muted", TextAlign = ContentAlignment.MiddleLeft };
        _legend = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, AccessibleName = Ui.SolutionLegendLabel };
        _previous = new Button { Text = Ui.StepPlayerPreviousText, AccessibleName = Ui.StepPlayerPrevious, AutoSize = true };
        _next = new Button { Text = Ui.StepPlayerNextText, AccessibleName = Ui.StepPlayerNext, AutoSize = true };
        _before = new CheckBox { Text = Ui.StepPlayerBefore, AccessibleName = Ui.StepPlayerBefore, Appearance = Appearance.Button, AutoSize = true };
        _close = new Button { Text = Ui.StepPlayerClose, AccessibleName = Ui.StepPlayerClose, AutoSize = true };
        _play = new Button { Text = Ui.StepPlayerPlay, AccessibleName = Ui.StepPlayerPlayName, AutoSize = true };
        _speed = new Button { AccessibleName = Ui.StepPlayerSpeedName, AutoSize = true };
        _position = new Label { AutoSize = true, AccessibleName = Ui.StepPlayerLabel, AccessibleRole = AccessibleRole.StaticText, Margin = new Padding(8, 7, 8, 0) };
        _bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, AccessibleName = Ui.StepPlayerLabel };
        _bar.Controls.AddRange([_previous, _position, _next, _play, _speed, _before, _close]);

        Controls.Add(Picture);
        Controls.Add(_hint);
        Controls.Add(_legend);
        Controls.Add(_bar);

        _previous.Click += (_, _) => _playback.Previous();
        _next.Click += (_, _) => _playback.Next();
        _close.Click += (_, _) => _playback.Close();
        _before.CheckedChanged += (_, _) =>
        {
            if (!_updating)
            {
                _playback.ToggleBefore();
            }
        };
        _play.Click += (_, _) => _auto.Toggle();
        _speed.Click += (_, _) => _auto.CycleSpeed();
        _auto.Changed += (_, _) => UpdateAutoPlay();
        _autoTimer.Tick += (_, _) => _auto.Advance(TimeSpan.FromMilliseconds(AutoTickMs));
        UpdateAutoPlay();
        _playback.Changed += OnPlaybackChanged;
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>The large picture of the diagram of the step.</summary>
    public DiagramCanvas Picture { get; }

    /// <summary>The "Poprzedni krok" button.</summary>
    public Button PreviousButton => _previous;

    /// <summary>The "Następny krok" button.</summary>
    public Button NextButton => _next;

    /// <summary>The "Przed krokiem" switch.</summary>
    public CheckBox BeforeButton => _before;

    /// <summary>The "Odtwarzaj" / "Pauza" button.</summary>
    public Button PlayButton => _play;

    /// <summary>The button that changes the speed of playing.</summary>
    public Button SpeedButton => _speed;

    /// <summary>The auto player: plays the steps one after another.</summary>
    public StepAutoPlay AutoPlay => _auto;

    /// <summary>The "Wróć do edycji" button.</summary>
    public Button CloseButton => _close;

    /// <summary>The text "Krok N z M: tytuł".</summary>
    public string PositionText => _position.Text;

    /// <summary>The formulas of the substitute blocks shown under the picture.</summary>
    public IEnumerable<MathView> LegendLines => _legend.Controls.OfType<MathView>();

    /// <summary>How summing junctions are drawn in the picture.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        get => Picture.SumStyle;
        set => Picture.SumStyle = value;
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        foreach (Control child in Controls)
        {
            Theme.Apply(child, palette);
        }

        _hint.ForeColor = palette.TextMuted;
        _bar.BackColor = palette.Surface;
        _legend.BackColor = palette.Surface;
    }

    // The marks of a new step fade in instead of jumping (not when the user turned animations off, or when going to the picture before the step).
    private void FadeInMarks()
    {
        _fade?.Cancel();
        if (_playback.ShowBefore)
        {
            Picture.HighlightStrength = 1F;
            return;
        }

        _fade = _animator.Start(300, Easing.EaseOut, t => Picture.HighlightStrength = (float)t);
        if (_animator.IsBusy)
        {
            _clock.Run();
        }
    }

    private void UpdateAutoPlay()
    {
        _play.Text = _auto.IsPlaying ? Ui.StepPlayerPause : Ui.StepPlayerPlay;
        _play.AccessibleName = _auto.IsPlaying ? Ui.StepPlayerPauseName : Ui.StepPlayerPlayName;
        string speed = _auto.Speed switch { StepAutoPlaySpeed.Slow => Ui.StepSpeedSlow, StepAutoPlaySpeed.Fast => Ui.StepSpeedFast, _ => Ui.StepSpeedNormal };
        _speed.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.StepPlayerSpeedFormat, speed);
        _autoTimer.Enabled = _auto.IsPlaying;
    }

    private void OnPlaybackChanged(object? sender, EventArgs e) => Refresh(sender, e);

    private void Refresh(object? sender, EventArgs e)
    {
        _updating = true;
        try
        {
            Visible = _playback.Active;
            _previous.Enabled = _playback.CanGoBack;
            _next.Enabled = _playback.CanGoForward;
            _before.Enabled = _playback.CanGoBack;
            _before.Checked = _playback.ShowBefore && _playback.CanGoBack;
            _legend.Controls.Clear();
            if (_playback.Step is not SolutionStep step || _playback.Diagram is not Diagram diagram)
            {
                Picture.FixedHighlights = [];
                return;
            }

            _position.Text = string.Format(Ui.StepPlayerPositionTitle, _playback.Position + 1, _playback.Count, step.Title);
            _position.AccessibleName = _position.Text;
            _picture.Load(diagram, step.Title);
            Picture.FixedHighlights = _playback.ShowBefore
                ? []
                : [new DiagramHighlight([.. step.Highlights.Added], [], HighlightStyle.New), new DiagramHighlight([.. step.Highlights.Changed], [], HighlightStyle.Affected)];
            Picture.FitToView();
            FadeInMarks();
            foreach (MathNode definition in step.Legend)
            {
                _legend.Controls.Add(new MathView(_copy) { Node = definition, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(definition) });
            }
        }
        finally
        {
            _updating = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _playback.Changed -= OnPlaybackChanged;
            _autoTimer.Dispose();
            _clock.Dispose();
        }

        base.Dispose(disposing);
    }
}
