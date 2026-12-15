using System.ComponentModel;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Settings;

/// <summary>
/// The „Ustawienia” window (the twin of the website's /ustawienia): theme, style of summing junctions, decimal separator,
/// fractions or decimals and the grid. Every change applies to the main window at once and is remembered when it closes.
/// </summary>
public sealed partial class SettingsForm : Form
{
    private readonly MainForm _main;
    private bool _syncing;

    /// <summary>A window that changes the settings of <paramref name="main"/>.</summary>
    public SettingsForm(MainForm main)
    {
        ArgumentNullException.ThrowIfNull(main);
        _main = main;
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
        Sync();
        Theme.Apply(this, main.Palette);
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
                ThemeMode mode => mode == _main.ThemeMode,
                SumStyle style => style == _main.SumStyle,
                char separator => separator == _main.DecimalSeparator,
                bool decimals => decimals == _main.Decimals,
                _ => false,
            };
        }

        gridCheckBox.Checked = _main.ShowGrid;
        animationsCheckBox.Checked = _main.Animations;
        alwaysSectionCheckBox.Checked = _main.AlwaysSection is not null;
        _syncing = false;
    }

    private void themeRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && sender is RadioButton { Checked: true, Tag: ThemeMode mode })
        {
            _main.ThemeMode = mode;
            Theme.Apply(this, _main.Palette);
        }
    }

    private void sumRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && sender is RadioButton { Checked: true, Tag: SumStyle style })
        {
            _main.SumStyle = style;
        }
    }

    private void separatorRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && sender is RadioButton { Checked: true, Tag: char separator })
        {
            _main.DecimalSeparator = separator;
        }
    }

    private void numbersRadio_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing && sender is RadioButton { Checked: true, Tag: bool decimals })
        {
            _main.Decimals = decimals;
        }
    }

    private void gridCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing)
        {
            _main.ShowGrid = gridCheckBox.Checked;
        }
    }

    private void animationsCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing)
        {
            _main.Animations = animationsCheckBox.Checked;
        }
    }

    private void alwaysSectionCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (!_syncing)
        {
            _main.AlwaysSection = alwaysSectionCheckBox.Checked ? Start.SectionRegistry.Default().Find(Start.StartSection.Blocks)!.Id : null;
        }
    }

    private void resetButton_Click(object? sender, EventArgs e)
    {
        _main.ResetSettings();
        Sync();
        Theme.Apply(this, _main.Palette);
    }
}
