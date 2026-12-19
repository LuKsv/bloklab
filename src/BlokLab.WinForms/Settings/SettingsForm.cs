using System.ComponentModel;
using System.Globalization;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Settings;

/// <summary>
/// The „Ustawienia” window (the twin of the website's /ustawienia): theme, style of summing junctions, decimal separator,
/// fractions or decimals and the grid. Every change applies to the window at once and is remembered when it closes. The
/// window of another section (<see cref="ISettingsHost"/>) gets only the common part: the theme and the start.
/// </summary>
public sealed partial class SettingsForm : Form
{
    private readonly ISettingsHost _host;
    private readonly MainForm? _main;
    private readonly List<GroupBox> _hidden = [];
    private bool _syncing;

    /// <summary>A window that changes the settings of <paramref name="host"/>.</summary>
    public SettingsForm(ISettingsHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host;
        _main = host as MainForm;
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        themeSystemRadio.Tag = ThemeMode.System;
        themeLightRadio.Tag = ThemeMode.Light;
        themeDarkRadio.Tag = ThemeMode.Dark;
        sumSignsRadio.Tag = SumStyle.Signs;
        sumFilledRadio.Tag = SumStyle.FilledField;
        separatorCommaRadio.Tag = ',';
        separatorDotRadio.Tag = '.';
        numbersFractionsRadio.Tag = false;
        numbersDecimalsRadio.Tag = true;
        string section = Start.SectionRegistry.Default().Find(host.Section)?.Title ?? Ui.SectionBlocks;
        alwaysSectionCheckBox.Text = alwaysSectionCheckBox.AccessibleName = string.Format(CultureInfo.CurrentCulture, Ui.SettingsAlwaysSectionFormat, section);
        if (_main is null)
        {
            _hidden.AddRange([sumGroup, separatorGroup, numbersGroup, gridGroup, animationsGroup]);
            foreach (GroupBox group in _hidden)
            {
                group.Visible = false;
            }

            // Only the theme and the start: one column under each other.
            startGroup.Location = new Point(themeGroup.Left, themeGroup.Bottom + LogicalToDeviceUnits(4));
            ClientSize = new Size(themeGroup.Right + themeGroup.Left, ClientSize.Height);
            closeButton.Left = ClientSize.Width - themeGroup.Left - closeButton.Width;
        }

        Sync();
        Recolour();
    }

    /// <summary>The groups of settings that are shown, from the top.</summary>
    [Browsable(false)]
    internal IEnumerable<GroupBox> ShownGroups => Controls.OfType<GroupBox>().Except(_hidden).OrderBy(group => group.Top);

    /// <summary>The group „Start programu”.</summary>
    [Browsable(false)]
    internal GroupBox StartGroup => startGroup;

    /// <summary>The width of the text of a tick box (without its square).</summary>
    internal static int TextWidth(CheckBox box) => box.Width - box.LogicalToDeviceUnits(20);

    // The colours of the host, then the end of the window fitted to the lower of the two columns (with the wrapped text of the start).
    private void Recolour()
    {
        Theme.Apply(this, _host.Palette);
        CheckBox box = alwaysSectionCheckBox;
        Size text = TextRenderer.MeasureText(box.Text, box.Font, new Size(TextWidth(box), int.MaxValue), TextFormatFlags.WordBreak);
        box.Height = Math.Max(LogicalToDeviceUnits(22), text.Height + LogicalToDeviceUnits(6));
        startGroup.Height = alwaysSectionCheckBox.Bottom + LogicalToDeviceUnits(10);
        int bottom = ShownGroups.Max(group => group.Bottom);
        resetButton.Top = closeButton.Top = bottom + LogicalToDeviceUnits(14);
        ClientSize = new Size(ClientSize.Width, closeButton.Bottom + LogicalToDeviceUnits(16));
    }

    /// <summary>The settings radio buttons and the tick box, in the order of the window.</summary>
    [Browsable(false)]
    internal IReadOnlyList<RadioButton> Choices =>
    [
        themeSystemRadio, themeLightRadio, themeDarkRadio, sumSignsRadio, sumFilledRadio,
        separatorCommaRadio, separatorDotRadio, numbersFractionsRadio, numbersDecimalsRadio,
    ];

    /// <summary>The „pokaż siatkę” tick box.</summary>
    [Browsable(false)]
    internal CheckBox GridBox => gridCheckBox;

    /// <summary>The „animuj przejścia” tick box.</summary>
    [Browsable(false)]
    internal CheckBox AnimationsBox => animationsCheckBox;

    /// <summary>The „Zawsze otwieraj dział” tick box.</summary>
    [Browsable(false)]
    internal CheckBox AlwaysSectionBox => alwaysSectionCheckBox;

    /// <summary>The „Przywróć domyślne” button.</summary>
    [Browsable(false)]
    internal Button ResetButton => resetButton;

    // Shows what the main window has now.
    private void Sync()
    {
        _syncing = true;
        foreach (RadioButton radio in Choices)
        {
            radio.Checked = radio.Tag switch
            {
                ThemeMode mode => mode == _host.ThemeMode,
                SumStyle style => style == _main?.SumStyle,
                char separator => separator == _main?.DecimalSeparator,
                bool decimals => decimals == _main?.Decimals,
                _ => false,
            };
        }

        gridCheckBox.Checked = _main?.ShowGrid ?? false;
        animationsCheckBox.Checked = _main?.Animations ?? false;
        alwaysSectionCheckBox.Checked = _host.AlwaysSection is not null;
        _syncing = false;
    }

    private void themeRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && sender is RadioButton { Checked: true, Tag: ThemeMode mode })
        {
            _host.ThemeMode = mode;
            Recolour();
        }
    }

    private void sumRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && _main is not null && sender is RadioButton { Checked: true, Tag: SumStyle style })
        {
            _main.SumStyle = style;
        }
    }

    private void separatorRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && _main is not null && sender is RadioButton { Checked: true, Tag: char separator })
        {
            _main.DecimalSeparator = separator;
        }
    }

    private void numbersRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && _main is not null && sender is RadioButton { Checked: true, Tag: bool decimals })
        {
            _main.Decimals = decimals;
        }
    }

    private void gridCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && _main is not null)
        {
            _main.ShowGrid = gridCheckBox.Checked;
        }
    }

    private void animationsCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && _main is not null)
        {
            _main.Animations = animationsCheckBox.Checked;
        }
    }

    private void alwaysSectionCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing)
        {
            _host.AlwaysSection = alwaysSectionCheckBox.Checked ? Start.SectionRegistry.Default().Find(_host.Section)!.Id : null;
        }
    }

    private void resetButton_Click(object? sender, EventArgs e)
    {
        _host.ResetSettings();
        Sync();
        Recolour();
    }
}
