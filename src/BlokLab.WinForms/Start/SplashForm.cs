using System.Drawing.Drawing2D;
using System.Reflection;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Start;

/// <summary>
/// The splash screen (D21): a borderless window in the middle of the screen with the mark, the name, the version, a gradient
/// background, a thin progress bar and a line with what the program is doing. It is built first, before anything else of the program.
/// Built in the Visual Studio form designer (<c>SplashForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
public partial class SplashForm : Form
{
    private readonly ThemePalette _palette;
    private readonly Animator _animator;
    private readonly AnimationClock _clock;
    private AnimationHandle? _move;

    /// <summary>A splash screen in the colours of the system theme (also what the designer creates).</summary>
    public SplashForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A splash screen in <paramref name="palette"/>.</summary>
    public SplashForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _palette = palette;
        _animator = Animator.Shared;
        _clock = new AnimationClock(_animator);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        InitializeComponent();
        Icon = AppIcon.Load();
        Color text = palette.IsDark ? palette.Text : palette.AccentText;
        foreach (Label label in new[] { nameLabel, versionLabel, statusLabel })
        {
            label.ForeColor = text;
        }

        progressBar.FillColor = text;
        progressBar.TrackColor = Color.FromArgb(70, text);
        versionLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SplashVersion, VersionText());
        statusLabel.Text = Ui.SplashStarting;
        AccessibleName = Ui.AppName;
    }

    /// <summary>What the status line says now.</summary>
    public string Status => statusLabel.Text;

    /// <summary>How far the bar has gone now, 0 to 1 (it moves smoothly towards <see cref="Target"/>).</summary>
    public double Progress => progressBar.Value;

    /// <summary>The value the bar goes to, 0 to 1.</summary>
    public double Target { get; private set; }

    /// <summary>The version shown under the name: major.minor.build of the program.</summary>
    public static string VersionText()
    {
        Version? version = typeof(SplashForm).Assembly.GetName().Version;
        return version is null ? "0.0.0" : $"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}";
    }

    /// <summary>
    /// Shows the splash screen and paints it at once (before the rest of the program is built).
    /// </summary>
    public static SplashForm Open(ThemePalette palette)
    {
        var splash = new SplashForm(palette);
        splash.Show();
        splash.Refresh();
        return splash;
    }

    /// <summary>Says what is being done and moves the bar to <paramref name="fraction"/> (0 to 1; smoothly, or at once without animations).</summary>
    public void Report(double fraction, string status)
    {
        ArgumentNullException.ThrowIfNull(status);
        statusLabel.Text = status;
        Target = Math.Clamp(fraction, 0, 1);
        double from = progressBar.Value;
        double to = Target;
        _move?.Cancel();
        _move = _animator.Start(220, Easing.EaseOut, t => progressBar.Value = from + ((to - from) * t));
        if (_animator.IsBusy)
        {
            _clock.Run();
        }

        Update();
    }

    /// <summary>Closes the splash screen.</summary>
    public void Finish()
    {
        if (IsDisposed)
        {
            return;
        }

        _move?.Cancel();
        progressBar.Value = Target;
        Close();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        ThemeLook look = ThemeLook.For(_palette);
        using var brush = new LinearGradientBrush(ClientRectangle, look.GradientFrom, look.GradientTo, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color glyph = _palette.IsDark ? _palette.Text : _palette.AccentText;
        int side = LogicalToDeviceUnits(96);
        BrandMark.Draw(e.Graphics, new RectangleF((ClientSize.Width - side) / 2F, LogicalToDeviceUnits(40), side, side), BrandStyle.Mono, glyph);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clock.Dispose();
        }

        base.Dispose(disposing);
    }
}
