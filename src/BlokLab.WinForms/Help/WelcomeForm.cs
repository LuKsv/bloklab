using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Help;

/// <summary>
/// The welcome slides: three short, skippable screens (draw or read a photo, solve step by step, save a PDF). They appear at the
/// first start and again from Pomoc → „Powitanie”. Built in the form designer (<c>WelcomeForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
public sealed partial class WelcomeForm : Form
{
    private readonly ThemePalette _palette;
    private int _index;

    /// <summary>The slides in the colours of the system theme (also what the designer creates).</summary>
    public WelcomeForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>The slides in <paramref name="palette"/>.</summary>
    public WelcomeForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _palette = palette;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        InitializeComponent();
        Icon = AppIcon.Load();
        AcceptButton = nextButton;
        Theme.Apply(this, palette);
        titleLabel.ForeColor = palette.Text;
        stepLabel.ForeColor = palette.TextMuted;
        ShowSlide();
    }

    /// <summary>The number of the slide shown, from 0.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Index => _index;

    /// <summary>Whether the last slide is shown (the main button then closes the window).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLast => _index == WelcomeSlide.All.Count - 1;

    /// <summary>The title of the slide shown.</summary>
    public string SlideTitle => titleLabel.Text;

    /// <summary>The main button: „Dalej”, on the last slide „Zaczynamy”.</summary>
    public Button NextButton => nextButton;

    /// <summary>The „Wstecz” button (hidden on the first slide).</summary>
    public Button BackButton => backButton;

    /// <summary>The „Pomiń” button.</summary>
    public Button SkipButton => skipButton;

    /// <summary>Goes to the next slide; on the last one closes the window with OK.</summary>
    public void Next()
    {
        if (IsLast)
        {
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        _index++;
        ShowSlide();
    }

    /// <summary>Goes back one slide (nothing on the first).</summary>
    public void Back()
    {
        if (_index > 0)
        {
            _index--;
            ShowSlide();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        ThemeLook look = ThemeLook.For(_palette);
        Rectangle band = new(0, 0, ClientSize.Width, LogicalToDeviceUnits(196));
        using var brush = new LinearGradientBrush(band, look.GradientFrom, look.GradientTo, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, band);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color ink = _palette.IsDark ? _palette.Text : _palette.AccentText;
        int pad = LogicalToDeviceUnits(36);
        int height = LogicalToDeviceUnits(196) - (2 * pad);
        WelcomeArtist.Draw(e.Graphics, new RectangleF(pad, pad, ClientSize.Width - (2 * pad), height), WelcomeSlide.All[_index].Art, ink);
    }

    private void ShowSlide()
    {
        WelcomeSlide slide = WelcomeSlide.All[_index];
        titleLabel.Text = slide.Title;
        textLabel.Text = slide.Text;
        stepLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.WelcomeStepFormat, _index + 1, WelcomeSlide.All.Count);
        nextButton.Text = IsLast ? Ui.WelcomeStart : Ui.WelcomeNext;
        backButton.Visible = _index > 0;
        skipButton.Visible = !IsLast;
        Invalidate();
    }

    private void nextButton_Click(object? sender, EventArgs e) => Next();

    private void backButton_Click(object? sender, EventArgs e) => Back();
}
