// Przestrzenie nazw edycji, schematu i motywów.
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Theming;
using Orientation = BlokLab.Engine.Diagrams.Orientation;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// The properties of the one selected element, under the canvas (the website's <c>.element-properties</c> and
/// <c>.sum-properties</c>): name, value of a block, direction, inputs of a summing junction (count, sign, side) and
/// „Odwróć”. Every change goes through <see cref="EditorState"/>, so it can be undone; a wrong value shows the Polish
/// message and leaves the diagram as it was. Hidden when no single element is selected.
/// </summary>
// Pasek właściwości zaznaczonego elementu; dziedziczy po FlowLayoutPanel i realizuje IThemed.
public sealed class PropertiesBar : FlowLayoutPanel, IThemed
{
    // Stan edytora.
    private readonly EditorState _editor;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Pokazany element.
    private Element? _shown;
    // Zmiana liczby wejść sumatora czekająca na potwierdzenie.
    private (string SumId, int Count)? _pendingSumResize;
    // Komunikat o błędzie.
    private string? _error;
    // Czy trwa obsługa zdarzenia kontrolki paska.
    private bool _inHandler;
    // Czy trzeba przebudować pasek.
    private bool _rebuildPending;

    // Pozycja listy: wartość i napis.
    private sealed record Choice<T>(T Value, string Text)
    {
        // Napis na liście.
        public override string ToString() => Text;
    }

    // Kierunki bloku.
    private static readonly Choice<Orientation>[] Orientations =
    [
        new(Orientation.Right, Ui.EditorOrientationRight),
        new(Orientation.Left, Ui.EditorOrientationLeft),
        new(Orientation.Up, Ui.EditorOrientationUp),
        new(Orientation.Down, Ui.EditorOrientationDown),
    ];

    // Strony wejść sumatora.
    private static readonly Choice<Side>[] Sides =
    [
        new(Side.Left, Ui.EditorSumSideLeft),
        new(Side.Right, Ui.EditorSumSideRight),
        new(Side.Top, Ui.EditorSumSideTop),
        new(Side.Bottom, Ui.EditorSumSideBottom),
    ];

    /// <summary>A bar showing the selection of <paramref name="editor"/>.</summary>
    // Konstruktor.
    public PropertiesBar(EditorState editor)
    {
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.EditorPropertiesLabel;
        // Rola: grupa.
        AccessibleRole = AccessibleRole.Grouping;
        // Rozmiar dopasowany do treści.
        AutoSize = true;
        // Rośnie i maleje.
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        // Zawijanie kontrolek.
        WrapContents = true;
        // Wypełnienie.
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2)));
        // Nasłuchujemy zmian schematu.
        _editor.Changed += OnEditorChanged;
        // Budujemy pasek.
        Rebuild();
    }

    /// <summary>The element whose properties are shown, or null.</summary>
    // Pokazany element.
    public Element? Element => _shown;

    /// <summary>The name field.</summary>
    // Pole nazwy.
    public TextBox? NameBox { get; private set; }

    /// <summary>The value field of a block.</summary>
    // Pole wartości.
    public TextBox? ValueBox { get; private set; }

    /// <summary>The direction of a block or a summing junction.</summary>
    // Lista kierunku.
    public ComboBox? OrientationBox { get; private set; }

    /// <summary>The number of inputs of a summing junction.</summary>
    // Lista liczby wejść.
    public ComboBox? InputCountBox { get; private set; }

    /// <summary>The sign buttons of the inputs of a summing junction, in input order.</summary>
    // Przyciski znaków.
    public IReadOnlyList<Button> SignButtons { get; private set; } = [];

    /// <summary>The side lists of the inputs of a summing junction, in input order.</summary>
    // Listy stron wejść.
    public IReadOnlyList<ComboBox> SideBoxes { get; private set; } = [];

    /// <summary>„Odwróć”.</summary>
    // Przycisk „Odwróć”.
    public Button? FlipButton { get; private set; }

    /// <summary>„Potwierdź” when removing inputs would disconnect wires, or null.</summary>
    // Przycisk potwierdzenia.
    public Button? ConfirmButton { get; private set; }

    /// <summary>„Anuluj” next to <see cref="ConfirmButton"/>, or null.</summary>
    // Przycisk anulowania.
    public Button? CancelButton { get; private set; }

    /// <summary>The message about a wrong value, or null.</summary>
    // Komunikat o błędzie.
    public string? Error => _error;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Dla każdej kontrolki…
        foreach (Control control in Controls)
        {
            // …kolory.
            Style(control);
        }

        // Odświeżamy.
        Invalidate();
    }

    /// <summary>Commits the name field (as Enter or leaving the field does).</summary>
    // Zatwierdza nazwę.
    public void CommitName()
    {
        // Nazwa się zmieniła…
        if (_shown is { } element && NameBox is { } box && box.Text != element.Name)
        {
            // …zmieniamy ją w edytorze.
            Run(() => Report(_editor.RenameElement(element.Id, box.Text, out string? error), error));
        }
    }

    /// <summary>Commits the value field of a block.</summary>
    // Zatwierdza wartość.
    public void CommitValue()
    {
        // Wartość się zmieniła…
        if (_shown is BlockElement block && ValueBox is { } box && box.Text != (block.Value ?? ""))
        {
            // …zmieniamy ją w edytorze.
            Run(() => Report(_editor.SetBlockValue(block.Id, box.Text, out string? error), error));
        }
    }

    // Zapisuje wynik zmiany.
    private void Report(bool applied, string? error)
    {
        // Błąd tylko przy porażce.
        _error = applied ? null : error;
        // Trzeba przebudować.
        _rebuildPending = true;
    }

    // Zaznaczony element (gdy jeden).
    private Element? Selected => _editor.Selection.Count == 1
        ? _editor.Diagram.Elements.FirstOrDefault(element => _editor.Selection.Contains(element.Id))
        : null;

    // Reakcja na zmianę schematu.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Inny element niż pokazany…
        if (!ReferenceEquals(Selected, _shown))
        {
            // …inne id…
            if (Selected?.Id != _shown?.Id)
            {
                // …bez błędu…
                _error = null;
                // …bez zmiany liczby wejść…
                _pendingSumResize = null;
            }

            // …przebudowujemy.
            RebuildSoon();
        }
    }

    // Przebudowuje teraz albo po obsłudze zdarzenia.
    private void RebuildSoon()
    {
        // Trwa obsługa…
        if (_inHandler)
        {
            // …później…
            _rebuildPending = true;
        }
        // …inaczej…
        else
        {
            // …teraz.
            Rebuild();
        }
    }

    // Runs a change from one of the bar's own controls; the controls are rebuilt only after the handler has returned.
    private void Run(Action action)
    {
        // Początek obsługi.
        _inHandler = true;
        // Próbujemy…
        try
        {
            // …zmiana…
            action();
        }
        // …zawsze…
        finally
        {
            // …koniec obsługi.
            _inHandler = false;
        }

        // Trzeba przebudować…
        if (_rebuildPending)
        {
            // …okno istnieje…
            if (IsHandleCreated)
            {
                // …po zdarzeniu…
                BeginInvoke(Rebuild);
            }
            // …inaczej…
            else
            {
                // …od razu.
                Rebuild();
            }
        }
    }

    // Buduje pasek od nowa.
    private void Rebuild()
    {
        // Bez oczekiwania.
        _rebuildPending = false;
        // Zaznaczony element.
        Element? element = Selected;
        // Czy pasek miał fokus.
        bool focused = ContainsFocus;
        // Wstrzymujemy układ.
        SuspendLayout();
        // Stare kontrolki.
        List<Control> old = [.. Controls.Cast<Control>()];
        // Czyścimy.
        Controls.Clear();
        // Dla każdej starej…
        foreach (Control control in old)
        {
            // …zwalniamy.
            control.Dispose();
        }

        // Pokazany element.
        _shown = element;
        // Bez pól.
        NameBox = ValueBox = null;
        // Bez list.
        OrientationBox = InputCountBox = null;
        // Bez przycisków.
        FlipButton = ConfirmButton = CancelButton = null;
        // Bez znaków.
        SignButtons = [];
        // Bez stron.
        SideBoxes = [];
        // Widoczny przy zaznaczeniu.
        Visible = element is not null;
        // Jest element…
        if (element is not null)
        {
            // …budujemy kontrolki.
            Build(element);
        }

        // Dla każdej kontrolki…
        foreach (Control control in Controls)
        {
            // …kolory.
            Style(control);
        }

        // Wznawiamy układ.
        ResumeLayout(performLayout: true);
        // Miał fokus…
        if (focused && element is not null)
        {
            // …zostaje.
            Focus();
        }
    }

    // Buduje kontrolki dla elementu.
    private void Build(Element element)
    {
        // Nagłówek z nazwą.
        Add(new Label { Text = string.Format(Ui.StatusLine, Ui.EditorPropertiesLabel, element.Name), Font = new Font(Font, FontStyle.Bold) });

        // Pole nazwy.
        NameBox = TextField(element.Name, Ui.EditorElementNameLabel, CommitName);

        // Blok…
        if (element is BlockElement block)
        {
            // …pole wartości.
            ValueBox = TextField(block.Value ?? "", Ui.EditorBlockValueLabel, CommitValue);
        }

        // Blok albo sumator…
        if (element is BlockElement or SumElement)
        {
            // …kierunek…
            Orientation orientation = element is BlockElement b ? b.Orientation : ((SumElement)element).Orientation;
            // …lista kierunku.
            OrientationBox = List(Orientations, Array.FindIndex(Orientations, c => c.Value == orientation), Ui.EditorElementOrientationLabel,
                choice => Run(() => Report(_editor.SetElementOrientation(element.Id, choice.Value, out string? error), error)));
        }

        // Sumator…
        if (element is SumElement sum)
        {
            // …możliwe liczby wejść…
            Choice<int>[] counts = [.. (sum.Inputs.Length == 1 ? new[] { 1, 2, 3, 4 } : [2, 3, 4]).Select(n => new Choice<int>(n, n.ToString(System.Globalization.CultureInfo.InvariantCulture)))];
            // …lista liczby wejść.
            InputCountBox = List(counts, Array.FindIndex(counts, c => c.Value == sum.Inputs.Length), Ui.EditorSumInputCountLabel,
                choice => Run(() => SetInputCount(sum.Id, choice.Value)));

            // Przyciski znaków.
            var signs = new List<Button>();
            // Listy stron.
            var sides = new List<ComboBox>();
            // Dla każdego wejścia…
            for (int i = 0; i < sum.Inputs.Length; i++)
            {
                // …indeks…
                int index = i;
                // …wejście…
                SumInput input = sum.Inputs[i];
                // …znak…
                string sign = input.Sign == Sign.Plus ? "+" : "−";
                // …przycisk znaku…
                var button = new Button
                {
                    // …napis…
                    Text = sign,
                    // …nazwa dla czytników ekranu…
                    AccessibleName = string.Format(Ui.EditorSumToggleSign, index + 1, sign),
                    // …rozmiar…
                    Size = new Size(LogicalToDeviceUnits(28), LogicalToDeviceUnits(24)),
                };
                // …klik zmienia znak…
                button.Click += (_, _) => Run(() =>
                {
                    _editor.ToggleSumInputSign(sum.Id, index);
                    _rebuildPending = true;
                });
                // …dodajemy…
                signs.Add(button);
                // …etykieta strony…
                string sideLabel = string.Format(Ui.EditorSumInputSideLabel, index + 1);
                // …lista strony.
                sides.Add(List(Sides, Array.FindIndex(Sides, c => c.Value == input.Side), sideLabel,
                    choice => Run(() =>
                    {
                        _editor.SetSumInputSide(sum.Id, index, choice.Value);
                        _rebuildPending = true;
                    }), lead: button));
            }

            // Przyciski znaków.
            SignButtons = signs;
            // Listy stron.
            SideBoxes = sides;
        }

        // Blok albo sumator…
        if (element is BlockElement or SumElement)
        {
            // …przycisk „Odwróć”…
            FlipButton = new Button { Text = Ui.EditorContextFlip, AutoSize = true };
            // …klik odwraca…
            FlipButton.Click += (_, _) => Run(() =>
            {
                _editor.FlipSelectedElements();
                _rebuildPending = true;
            });
            // …dodajemy.
            Add(FlipButton);
        }

        // Czeka zmiana liczby wejść…
        if (_pendingSumResize is (string sumId, int count) && sumId == element.Id)
        {
            // …przycisk potwierdzenia…
            ConfirmButton = new Button { Text = Ui.EditorConfirm, AutoSize = true };
            // …klik zatwierdza (z odłączeniem przewodów)…
            ConfirmButton.Click += (_, _) => Run(() =>
            {
                _pendingSumResize = null;
                _editor.SetSumInputCount(sumId, count, confirmDisconnect: true, out _);
                _rebuildPending = true;
            });
            // …przycisk anulowania…
            CancelButton = new Button { Text = Ui.EditorCancel, AutoSize = true };
            // …klik anuluje…
            CancelButton.Click += (_, _) => Run(() =>
            {
                _pendingSumResize = null;
                _rebuildPending = true;
            });
            // …dodajemy z pytaniem.
            Add(Group(new Label { Text = Ui.EditorSumRemoveInputConfirm }, ConfirmButton, CancelButton));
        }

        // Jest błąd…
        if (_error is string message)
        {
            // …etykieta komunikatu.
            Add(new Label { Text = message, AccessibleRole = AccessibleRole.Alert, Tag = nameof(Error) });
        }
    }

    // Ustawia liczbę wejść sumatora.
    private void SetInputCount(string sumId, int count)
    {
        // Próba bez odłączania.
        _editor.SetSumInputCount(sumId, count, confirmDisconnect: false, out bool requiresConfirmation);
        // Wymaga potwierdzenia: zapamiętujemy.
        _pendingSumResize = requiresConfirmation ? (sumId, count) : null;
        // Przebudowa.
        _rebuildPending = true;
    }

    // Dodaje kontrolkę.
    private void Add(Control control)
    {
        // Etykieta…
        if (control is Label label)
        {
            // …rozmiar według tekstu…
            label.AutoSize = true;
            // …marginesy.
            label.Margin = new Padding(LogicalToDeviceUnits(4), LogicalToDeviceUnits(6), LogicalToDeviceUnits(2), 0);
        }

        // Dodajemy.
        Controls.Add(control);
    }

    // Controls that stay on one line together (a label and its field).
    private FlowLayoutPanel Group(params Control[] controls)
    {
        // Grupa w jednej linii.
        var group = new FlowLayoutPanel
        {
            // Rozmiar według treści.
            AutoSize = true,
            // Rośnie i maleje.
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            // Bez zawijania.
            WrapContents = false,
            // Margines.
            Margin = new Padding(0, 0, LogicalToDeviceUnits(Theme.Space(3)), 0),
        };
        // Dla każdej kontrolki…
        foreach (Control control in controls)
        {
            // …etykieta…
            if (control is Label label)
            {
                // …rozmiar według tekstu…
                label.AutoSize = true;
                // …marginesy…
                label.Margin = new Padding(LogicalToDeviceUnits(4), LogicalToDeviceUnits(6), LogicalToDeviceUnits(2), 0);
            }

            // …dodajemy.
            group.Controls.Add(control);
        }

        // Grupa.
        return group;
    }

    // Pole tekstowe z etykietą.
    private TextBox TextField(string text, string label, Action commit)
    {
        // Pole.
        var box = new TextBox { Text = text, AccessibleName = label, Width = LogicalToDeviceUnits(120) };
        // Dodajemy z etykietą.
        Add(Group(new Label { Text = label }, box));
        // Enter…
        box.KeyDown += (_, e) =>
        {
            // …gdy to Enter…
            if (e.KeyCode == Keys.Enter)
            {
                // …zatwierdza…
                commit();
                // …obsłużono.
                e.Handled = e.SuppressKeyPress = true;
            }
        };
        // Wyjście z pola…
        box.Leave += (_, _) =>
        {
            // …gdy pole istnieje i nie trwa obsługa…
            if (!box.IsDisposed && !_inHandler)
            {
                // …zatwierdza.
                commit();
            }
        };
        // Pole.
        return box;
    }

    // A list drawn by the bar itself, so that it takes the colours of the theme (also the dark one).
    private ComboBox List<T>(Choice<T>[] choices, int selected, string label, Action<Choice<T>> changed, Control? lead = null)
    {
        // Lista rozwijana.
        var box = new ComboBox
        {
            // Tylko wybór.
            DropDownStyle = ComboBoxStyle.DropDownList,
            // Nazwa dla czytników ekranu.
            AccessibleName = label,
            // Płaska.
            FlatStyle = FlatStyle.Flat,
            // Rysowana przez nas.
            DrawMode = DrawMode.OwnerDrawFixed,
        };
        // Rysowanie pozycji…
        box.DrawItem += (_, e) =>
        {
            // …wyróżniona…
            bool highlighted = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            // …pędzel tła…
            using (var background = new SolidBrush(highlighted ? _palette.Accent : _palette.Surface))
            {
                // …tło…
                e.Graphics.FillRectangle(background, e.Bounds);
            }

            // …jest pozycja…
            if (e.Index >= 0)
            {
                // …tekst.
                TextRenderer.DrawText(e.Graphics, box.Items[e.Index]?.ToString(), box.Font, e.Bounds,
                    highlighted ? _palette.AccentText : _palette.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
        };
        // Pozycje.
        box.Items.AddRange(choices);
        // Wybrana.
        box.SelectedIndex = selected;
        // Szerokość.
        box.Width = LogicalToDeviceUnits(96);
        // Zmiana wyboru…
        box.SelectedIndexChanged += (_, _) =>
        {
            // …wybrano pozycję…
            if (box.SelectedItem is Choice<T> choice)
            {
                // …reakcja.
                changed(choice);
            }
        };
        // Dodajemy z etykietą (i z kontrolką przed nią).
        Add(lead is null ? Group(new Label { Text = label }, box) : Group(lead, new Label { Text = label }, box));
        // Lista.
        return box;
    }

    // Kolory kontrolki według rodzaju.
    private void Style(Control control)
    {
        // Według rodzaju…
        switch (control)
        {
            // …grupa…
            case FlowLayoutPanel group:
                // …dla każdego dziecka…
                foreach (Control child in group.Controls)
                {
                    // …kolory…
                    Style(child);
                }

                // …koniec.
                break;
            // Lista…
            case ComboBox combo:
                // …tło…
                combo.BackColor = _palette.Surface;
                // …tekst…
                combo.ForeColor = _palette.Text;
                // …koniec.
                break;
            // Komunikat o błędzie…
            case Label { Tag: nameof(Error) } error:
                // …tekst…
                error.ForeColor = _palette.ErrorText;
                // …tło…
                error.BackColor = _palette.ErrorBg;
                // …koniec.
                break;
            // Etykieta…
            case Label label:
                // …tekst…
                label.ForeColor = _palette.Text;
                // …koniec.
                break;
            // Pole tekstowe…
            case TextBox text:
                // …ramka…
                text.BorderStyle = BorderStyle.FixedSingle;
                // …tło…
                text.BackColor = _palette.Surface;
                // …tekst…
                text.ForeColor = _palette.Text;
                // …koniec.
                break;
            // Przycisk…
            case Button button:
                // …płaski…
                button.FlatStyle = FlatStyle.Flat;
                // …własne tło…
                button.UseVisualStyleBackColor = false;
                // …tło…
                button.BackColor = _palette.Surface;
                // …tekst…
                button.ForeColor = _palette.Text;
                // …ramka…
                button.FlatAppearance.BorderColor = _palette.Border;
                // …koniec.
                break;
        }
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przestajemy słuchać edytora.
            _editor.Changed -= OnEditorChanged;
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
