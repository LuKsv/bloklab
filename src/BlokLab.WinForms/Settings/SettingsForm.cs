// Biblioteki: atrybuty projektanta, kultura; potem przestrzenie nazw projektu.
using System.ComponentModel;
using System.Globalization;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>
/// The „Ustawienia” window (the twin of the website's /ustawienia): theme, style of summing junctions, decimal separator,
/// fractions or decimals and the grid. Every change applies to the window at once and is remembered when it closes. The
/// window of another section (<see cref="ISettingsHost"/>) gets only the common part: the theme and the start.
/// </summary>
// Okno ustawień (przez interfejs ISettingsHost); klasa częściowa, dziedziczy po Form.
public sealed partial class SettingsForm : Form
{
    // Okno z ustawieniami.
    private readonly ISettingsHost _host;
    // Okno schematów (albo brak).
    private readonly MainForm? _main;
    // Ukryte grupy.
    private readonly List<GroupBox> _hidden = [];
    // Czy trwa synchronizacja.
    private bool _syncing;

    /// <summary>A window that changes the settings of <paramref name="host"/>.</summary>
    // Konstruktor.
    public SettingsForm(ISettingsHost host)
    {
        // Okno nie może być null.
        ArgumentNullException.ThrowIfNull(host);
        // Okno.
        _host = host;
        // Okno schematów.
        _main = host as MainForm;
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Motyw systemowy.
        themeSystemRadio.Tag = ThemeMode.System;
        // Jasny.
        themeLightRadio.Tag = ThemeMode.Light;
        // Ciemny.
        themeDarkRadio.Tag = ThemeMode.Dark;
        // Znaki sumatora.
        sumSignsRadio.Tag = SumStyle.Signs;
        // Pola sumatora.
        sumFilledRadio.Tag = SumStyle.FilledField;
        // Przecinek.
        separatorCommaRadio.Tag = ',';
        // Kropka.
        separatorDotRadio.Tag = '.';
        // Ułamki.
        numbersFractionsRadio.Tag = false;
        // Dziesiętne.
        numbersDecimalsRadio.Tag = true;
        // Nazwa działu.
        string section = Start.SectionRegistry.Default().Find(host.Section)?.Title ?? Ui.SectionBlocks;
        // Napis „Zawsze ten dział”.
        alwaysSectionCheckBox.Text = alwaysSectionCheckBox.AccessibleName = string.Format(CultureInfo.CurrentCulture, Ui.SettingsAlwaysSectionFormat, section);
        // Nie okno schematów…
        if (_main is null)
        {
            // …ukrywamy grupy schematów…
            _hidden.AddRange([sumGroup, separatorGroup, numbersGroup, gridGroup, animationsGroup]);
            // …dla każdej…
            foreach (GroupBox group in _hidden)
            {
                // …ukryta.
                group.Visible = false;
            }

            // Only the theme and the start: one column under each other.
            startGroup.Location = new Point(themeGroup.Left, themeGroup.Bottom + LogicalToDeviceUnits(4));
            // Szerokość okna.
            ClientSize = new Size(themeGroup.Right + themeGroup.Left, ClientSize.Height);
            // Przycisk zamknięcia.
            closeButton.Left = ClientSize.Width - themeGroup.Left - closeButton.Width;
        }

        // Synchronizacja.
        Sync();
        // Kolory i rozmiar.
        Recolour();
    }

    /// <summary>The groups of settings that are shown, from the top.</summary>
    // Atrybut: projektant tego nie pokazuje (widoczne grupy).
    [Browsable(false)]
    internal IEnumerable<GroupBox> ShownGroups => Controls.OfType<GroupBox>().Except(_hidden).OrderBy(group => group.Top);

    /// <summary>The group „Start programu”.</summary>
    // Atrybut: projektant tego nie pokazuje (grupa startu).
    [Browsable(false)]
    internal GroupBox StartGroup => startGroup;

    /// <summary>The width of the text of a tick box (without its square).</summary>
    // Szerokość tekstu pola wyboru.
    internal static int TextWidth(CheckBox box) => box.Width - box.LogicalToDeviceUnits(20);

    // The colours of the host, then the end of the window fitted to the lower of the two columns (with the wrapped text of the start).
    private void Recolour()
    {
        // Motyw.
        Theme.Apply(this, _host.Palette);
        // Pole „Zawsze”.
        CheckBox box = alwaysSectionCheckBox;
        // Rozmiar tekstu.
        Size text = TextRenderer.MeasureText(box.Text, box.Font, new Size(TextWidth(box), int.MaxValue), TextFormatFlags.WordBreak);
        // Wysokość pola.
        box.Height = Math.Max(LogicalToDeviceUnits(22), text.Height + LogicalToDeviceUnits(6));
        // Wysokość grupy.
        startGroup.Height = alwaysSectionCheckBox.Bottom + LogicalToDeviceUnits(10);
        // Najniższa grupa.
        int bottom = ShownGroups.Max(group => group.Bottom);
        // Przyciski pod nią.
        resetButton.Top = closeButton.Top = bottom + LogicalToDeviceUnits(14);
        // Wysokość okna.
        ClientSize = new Size(ClientSize.Width, closeButton.Bottom + LogicalToDeviceUnits(16));
    }

    /// <summary>The settings radio buttons and the tick box, in the order of the window.</summary>
    // Atrybut: projektant tego nie pokazuje (przełączniki).
    [Browsable(false)]
    internal IReadOnlyList<RadioButton> Choices =>
    [
        themeSystemRadio, themeLightRadio, themeDarkRadio, sumSignsRadio, sumFilledRadio,
        separatorCommaRadio, separatorDotRadio, numbersFractionsRadio, numbersDecimalsRadio,
    ];

    /// <summary>The „pokaż siatkę” tick box.</summary>
    // Atrybut: projektant tego nie pokazuje (siatka).
    [Browsable(false)]
    internal CheckBox GridBox => gridCheckBox;

    /// <summary>The „animuj przejścia” tick box.</summary>
    // Atrybut: projektant tego nie pokazuje (animacje).
    [Browsable(false)]
    internal CheckBox AnimationsBox => animationsCheckBox;

    /// <summary>The „Zawsze otwieraj dział” tick box.</summary>
    // Atrybut: projektant tego nie pokazuje (zawsze dział).
    [Browsable(false)]
    internal CheckBox AlwaysSectionBox => alwaysSectionCheckBox;

    /// <summary>The „Przywróć domyślne” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Domyślne”).
    [Browsable(false)]
    internal Button ResetButton => resetButton;

    // Shows what the main window has now.
    private void Sync()
    {
        // Początek.
        _syncing = true;
        // Dla każdego przełącznika…
        foreach (RadioButton radio in Choices)
        {
            // …zaznaczony według wartości…
            radio.Checked = radio.Tag switch
            {
                // …motyw…
                ThemeMode mode => mode == _host.ThemeMode,
                // …sumator…
                SumStyle style => style == _main?.SumStyle,
                // …separator…
                char separator => separator == _main?.DecimalSeparator,
                // …dziesiętne…
                bool decimals => decimals == _main?.Decimals,
                // …inne.
                _ => false,
            };
        }

        // Siatka.
        gridCheckBox.Checked = _main?.ShowGrid ?? false;
        // Animacje.
        animationsCheckBox.Checked = _main?.Animations ?? false;
        // Zawsze dział.
        alwaysSectionCheckBox.Checked = _host.AlwaysSection is not null;
        // Koniec.
        _syncing = false;
    }

    // Zmiana motywu.
    private void themeRadio_CheckedChanged(object? sender, EventArgs e)
    {
        // Wybrany przez użytkownika…
        if (!_syncing && sender is RadioButton { Checked: true, Tag: ThemeMode mode })
        {
            // …ustawiamy…
            _host.ThemeMode = mode;
            // …kolory.
            Recolour();
        }
    }

    // Zmiana sumatora.
    private void sumRadio_CheckedChanged(object? sender, EventArgs e)
    {
        // Wybrany…
        if (!_syncing && _main is not null && sender is RadioButton { Checked: true, Tag: SumStyle style })
        {
            // …ustawiamy.
            _main.SumStyle = style;
        }
    }

    // Zmiana separatora.
    private void separatorRadio_CheckedChanged(object? sender, EventArgs e)
    {
        // Wybrany…
        if (!_syncing && _main is not null && sender is RadioButton { Checked: true, Tag: char separator })
        {
            // …ustawiamy.
            _main.DecimalSeparator = separator;
        }
    }

    // Zmiana liczb.
    private void numbersRadio_CheckedChanged(object? sender, EventArgs e)
    {
        // Wybrany…
        if (!_syncing && _main is not null && sender is RadioButton { Checked: true, Tag: bool decimals })
        {
            // …ustawiamy.
            _main.Decimals = decimals;
        }
    }

    // Zmiana siatki.
    private void gridCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        // Przez użytkownika…
        if (!_syncing && _main is not null)
        {
            // …ustawiamy.
            _main.ShowGrid = gridCheckBox.Checked;
        }
    }

    // Zmiana animacji.
    private void animationsCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        // Przez użytkownika…
        if (!_syncing && _main is not null)
        {
            // …ustawiamy.
            _main.Animations = animationsCheckBox.Checked;
        }
    }

    // Zmiana „Zawsze ten dział”.
    private void alwaysSectionCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        // Przez użytkownika…
        if (!_syncing)
        {
            // …dział albo brak.
            _host.AlwaysSection = alwaysSectionCheckBox.Checked ? Start.SectionRegistry.Default().Find(_host.Section)!.Id : null;
        }
    }

    // Klik „Domyślne”.
    private void resetButton_Click(object? sender, EventArgs e)
    {
        // Przywracamy.
        _host.ResetSettings();
        // Synchronizacja.
        Sync();
        // Kolory.
        Recolour();
    }
}
