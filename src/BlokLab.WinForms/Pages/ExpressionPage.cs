// Przestrzenie nazw edycji, kontrolek i motywów.
using BlokLab.Editing;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Wyrażenie” view, the twin of the website's <c>/wyrazenie</c> page: type a transfer function and see, live,
/// the formula as typed and its simplified form, or a message with the wrong place marked in the field.
/// </summary>
// Strona wzoru: pole, przykłady, podgląd, wynik uproszczony; dziedziczy po Panel i realizuje IThemed.
public sealed class ExpressionPage : Panel, IThemed
{
    // The column is as wide as on the website (48rem of 16 px) and centred.
    private const int ColumnWidth = 768;

    // Nagłówek.
    private readonly Label _heading = new() { Text = Ui.ExpressionHeading, AutoSize = false };
    // Wstęp.
    private readonly Label _lead = new() { Text = Ui.ExpressionLead, AutoSize = false };
    // Etykieta pola.
    private readonly Label _inputLabel = new() { Text = Ui.ExpressionInputLabel, AutoSize = false };
    // Pole.
    private readonly FieldBox _field = new();
    // Przykłady.
    private readonly FlowLayoutPanel _examples = new() { WrapContents = true, AutoSize = false };
    // Podpowiedź.
    private readonly MutedLabel _hint = new() { Text = Ui.ExpressionHint, AutoSize = false };
    // Ramka błędu.
    private readonly ErrorView _error = new();
    // Karta „Jak wpisano”.
    private readonly ResultCard _typed;
    // Karta „Po uproszczeniu”.
    private readonly ResultCard _simplified;
    // Czy trwa układanie.
    private bool _arranging;

    /// <summary>The page with an empty field and the Windows clipboard (also what the form designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public ExpressionPage()
        : this(null)
    {
    }

    /// <summary>The view with a custom way of copying text (for tests); null uses the Windows clipboard.</summary>
    // Konstruktor z funkcją kopiowania.
    public ExpressionPage(Func<string, bool>? copy)
    {
        // Wstrzymujemy układ.
        SuspendLayout();
        // Przewijanie.
        AutoScroll = true;
        // Czcionka nagłówka.
        _heading.Font = new Font(Theme.UiFontFamily, 18F, FontStyle.Bold);
        // Rola nagłówka.
        _heading.AccessibleRole = AccessibleRole.Text;
        // Czcionka etykiety.
        _inputLabel.Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold);
        // Czcionka pola.
        _field.Input.Font = new Font(Theme.UiFontFamily, 12F);
        // Nazwa pola dla czytników ekranu.
        _field.Input.AccessibleName = Ui.ExpressionInputLabel;
        // Opis pola.
        _field.Input.AccessibleDescription = Ui.ExpressionHint;
        // Zmiana tekstu odświeża podgląd.
        _field.Input.TextChanged += (_, _) => Refresh(_field.Input.Text);

        // Etykieta przykładów.
        var examplesLabel = new MutedLabel { Text = Ui.ExpressionExamplesLabel, AutoSize = true, Margin = new Padding(0, Theme.Space(1) + 1, Theme.Space(1), 0) };
        // Dodajemy.
        _examples.Controls.Add(examplesLabel);
        // Dla każdego przykładu…
        foreach (string example in Ui.ExpressionExamples)
        {
            // …pigułka…
            var chip = new ChipButton(example) { Margin = new Padding(0, 0, Theme.Space(2), Theme.Space(2)) };
            // …rozmiar…
            chip.Size = chip.GetPreferredSize(Size.Empty);
            // …klik wpisuje przykład…
            chip.Click += (_, _) => ShowText(example);
            // …dodajemy.
            _examples.Controls.Add(chip);
        }

        // Karta „Jak wpisano”.
        _typed = new ResultCard(Ui.ExpressionAsTyped);
        // Karta „Po uproszczeniu” (z kopiowaniem).
        _simplified = new ResultCard(Ui.ExpressionSimplified, copy ?? WindowsClipboard.SetText);
        // Dodajemy kontrolki.
        Controls.AddRange([_heading, _lead, _inputLabel, _field, _examples, _hint, _error, _typed, _simplified]);
        // Pusty podgląd.
        Refresh("");
        // Wznawiamy układ.
        ResumeLayout(performLayout: false);
    }

    /// <summary>What the page shows now.</summary>
    // Podgląd wzoru.
    public ExpressionPreview Preview { get; private set; } = ExpressionPreview.Of("", Ui.ExpressionDivideByZero);

    /// <summary>The field where the formula is typed.</summary>
    // Pole tekstowe.
    public TextBox Input => _field.Input;

    /// <summary>The field around <see cref="Input"/> (red border and mark on errors).</summary>
    // Pole z ramką.
    public FieldBox Field => _field;

    /// <summary>The example buttons, in the order of <see cref="Ui.ExpressionExamples"/>.</summary>
    // Przyciski przykładów.
    public IReadOnlyList<ChipButton> ExampleButtons => [.. _examples.Controls.OfType<ChipButton>()];

    /// <summary>The message shown when the formula is wrong.</summary>
    // Ramka błędu.
    public ErrorView ErrorView => _error;

    /// <summary>The card with the formula as typed.</summary>
    // Karta „Jak wpisano”.
    public ResultCard TypedCard => _typed;

    /// <summary>The card with the simplified form (with the copy buttons).</summary>
    // Karta „Po uproszczeniu”.
    public ResultCard SimplifiedCard => _simplified;

    /// <summary>Whether the hint for an empty field is shown.</summary>
    // Czy widać podpowiedź.
    public bool ShowsHint => Preview.IsEmpty;

    /// <summary>Whether the error message is shown.</summary>
    // Czy widać błąd.
    public bool ShowsError => Preview.Error is not null;

    /// <summary>Puts <paramref name="text"/> into the field (as a click on an example does).</summary>
    // Wpisuje tekst do pola.
    public void ShowText(string text)
    {
        // Tekst.
        _field.Input.Text = text;
        // Kursor na końcu.
        _field.Input.SelectionStart = text.Length;
        // Fokus.
        _field.Input.Focus();
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Tło.
        BackColor = palette.Bg;
        // Tło przykładów.
        _examples.BackColor = palette.Bg;
        // Kolor błędu.
        _error.ForeColor = palette.ErrorText;
    }

    // Odświeża podgląd.
    private void Refresh(string text)
    {
        // Podgląd.
        Preview = ExpressionPreview.Of(text, Ui.ExpressionDivideByZero);
        // Pole błędne.
        _field.Invalid = Preview.Error is not null;
        // Miejsce błędu.
        _field.MarkPosition = Preview.ErrorPosition;
        // Podpowiedź.
        _hint.Visible = ShowsHint;
        // Błąd.
        _error.Visible = ShowsError;
        // Jest błąd…
        if (Preview.Error is not null)
        {
            // …pokazujemy.
            _error.Show(Preview.Error, text, Preview.ErrorPosition);
        }

        // Wzór jak wpisano.
        _typed.Node = Preview.Typed;
        // Widoczny, gdy jest.
        _typed.Visible = Preview.Typed is not null;
        // Wzór uproszczony.
        _simplified.Node = Preview.Simplified;
        // Widoczny, gdy jest.
        _simplified.Visible = Preview.Simplified is not null;
        // Układ.
        PerformLayout();
    }

    // Układ (nadpisanie metody bazowej).
    protected override void OnLayout(LayoutEventArgs levent)
    {
        // Metoda bazowa.
        base.OnLayout(levent);
        // Już trwa…
        if (_arranging)
        {
            // …koniec.
            return;
        }

        // Początek.
        _arranging = true;
        // Próbujemy…
        try
        {
            // …ułożyć.
            Arrange();
        }
        // Zawsze…
        finally
        {
            // …koniec.
            _arranging = false;
        }
    }

    // A column of the website's spacing tokens: heading, lead, label, field, examples, then hint, error or results.
    private void Arrange()
    {
        // Margines.
        int margin = LogicalToDeviceUnits(Theme.Space(4));
        // Dostępna szerokość.
        int available = Math.Max(1, ClientSize.Width - (2 * margin));
        // Szerokość kolumny.
        int width = Math.Min(LogicalToDeviceUnits(ColumnWidth), available);
        // Lewa krawędź (na środku).
        int left = margin + ((available - width) / 2) + AutoScrollPosition.X;
        // Góra.
        int y = LogicalToDeviceUnits(Theme.Space(5)) + AutoScrollPosition.Y;

        // Nagłówek.
        y = PlaceText(_heading, left, y, width) + LogicalToDeviceUnits(Theme.Space(2));
        // Wstęp.
        y = PlaceText(_lead, left, y, width) + LogicalToDeviceUnits(Theme.Space(5));
        // Etykieta.
        y = PlaceText(_inputLabel, left, y, width) + LogicalToDeviceUnits(Theme.Space(2));
        // Pole.
        _field.SetBounds(left, y, width, _field.PreferredHeight);
        // Pod polem.
        y += _field.Height + LogicalToDeviceUnits(Theme.Space(3));
        // Rozmiar przykładów.
        Size examples = _examples.GetPreferredSize(new Size(width, 0));
        // Przykłady.
        _examples.SetBounds(left, y, width, examples.Height);
        // Pod przykładami.
        y += examples.Height + LogicalToDeviceUnits(Theme.Space(2));

        // From the preview, not from Visible: Visible is false until the window is shown.
        if (ShowsHint)
        {
            // Podpowiedź.
            y = PlaceText(_hint, left, y, width) + LogicalToDeviceUnits(Theme.Space(4));
        }

        // Błąd…
        if (ShowsError)
        {
            // …odstęp…
            y += LogicalToDeviceUnits(Theme.Space(2));
            // …wysokość…
            int height = _error.MeasureHeight(width);
            // …ramka…
            _error.SetBounds(left, y, width, height);
            // …pod nią.
            y += height + LogicalToDeviceUnits(Theme.Space(4));
        }

        // Dla każdej karty z wzorem…
        foreach (ResultCard card in new[] { _typed, _simplified }.Where(c => c.Node is not null))
        {
            // …odstęp…
            y += LogicalToDeviceUnits(Theme.Space(2));
            // …wysokość…
            int height = card.Arrange(width);
            // …położenie…
            card.SetBounds(left, y, width, height);
            // …pod nią.
            y += height + LogicalToDeviceUnits(Theme.Space(3));
        }

        // Wysokość do przewijania.
        AutoScrollMinSize = new Size(0, y - AutoScrollPosition.Y + LogicalToDeviceUnits(Theme.Space(5)));
    }

    // Ustawia etykietę; zwraca dół.
    private static int PlaceText(Label label, int left, int y, int width)
    {
        // Wysokość tekstu.
        int height = TextRenderer.MeasureText(label.Text, label.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        // Położenie.
        label.SetBounds(left, y, width, height);
        // Dół.
        return y + height;
    }
}
