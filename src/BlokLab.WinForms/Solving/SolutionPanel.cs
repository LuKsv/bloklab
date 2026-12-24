// Biblioteka kolekcji niezmiennych; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The solution panel, the twin of the website's <c>.editor-solution</c> (EditorPage.razor, SolutionView.razor,
/// MasonView.razor): what blocks solving, the tabs Wynik / Krok po kroku / Mason / Równania with the results of
/// <see cref="SolutionState"/>, and the paths, loops and references of the steps highlighted on the canvas while the
/// mouse is over them.
/// </summary>
// Panel rozwiązania z zakładkami (Wynik, Kroki, Mason, Równania, Liczbowo); dziedziczy po Panel i realizuje IThemed.
public sealed class SolutionPanel : Panel, IThemed
{
    // Znaczniki stylu etykiet i przycisków (pole Tag).
    private const string Muted = "muted";
    private const string Strong = "strong";
    private const string Problem = "problem";
    private const string Selected = "selected";

    // The tabs touch each other as one segmented bar, in a slightly smaller type, so all five fit in one row; in a narrower
    // panel the type steps down by half a point (FitTabs). The fonts live as long as the program, like the rest of the UI fonts.
    private static readonly Font[] TabFonts = [new(Theme.UiFontFamily, 8.5F), new(Theme.UiFontFamily, 8F), new(Theme.UiFontFamily, 7.5F), new(Theme.UiFontFamily, 7F)];

    // Czcionka zakładek.
    private static Font TabFont => TabFonts[0];

    // Zakładki i ich napisy.
    private static readonly (SolutionTab Tab, string Label)[] Tabs =
    [
        (SolutionTab.Result, Ui.SolutionTabResult),
        (SolutionTab.Steps, Ui.SolutionTabSteps),
        (SolutionTab.Mason, Ui.SolutionTabMason),
        (SolutionTab.Equations, Ui.SolutionTabEquations),
        (SolutionTab.Numeric, Ui.SolutionTabNumeric),
    ];

    // Stan edytora.
    private readonly EditorState _editor;
    // Funkcja kopiowania.
    private readonly Func<string, bool> _copy;
    // Odtwarzanie kroków.
    private readonly StepPlayback? _playback;
    // Tryb nauki.
    private readonly LearningMode? _learning;
    // Odpowiedź studenta.
    private string _answer = "";
    // Wynik sprawdzenia odpowiedzi.
    private AnswerCheck? _answerCheck;
    // Para, dla której sprawdzono.
    private string? _answerPair;
    // Panel przewijany.
    private readonly Panel _scroll;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Treść.
    private StackPanel _content;
    // Sprawdzony schemat.
    private Diagram? _checkedDiagram;
    // Powód blokady.
    private string? _blockedReason;
    // Błędy schematu.
    private ImmutableArray<Issue> _errors = [];
    // Pokazany stan.
    private (bool Outdated, string? Blocked) _shown;
    // Styl sumatora.
    private SumStyle _sumStyle = SumStyle.Signs;

    /// <summary>A panel showing <paramref name="solutions"/> of <paramref name="editor"/>; <paramref name="copy"/> puts formulas on the clipboard.</summary>
    // Konstruktor.
    public SolutionPanel(EditorState editor, SolutionState solutions, Func<string, bool> copy, StepPlayback? playback = null, LearningMode? learning = null)
    {
        // Odtwarzanie.
        _playback = playback;
        // Tryb nauki.
        _learning = learning;
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Stan rozwiązań nie może być null.
        Solutions = solutions ?? throw new ArgumentNullException(nameof(solutions));
        // Kopiowanie nie może być null.
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.EditorSolutionLabel;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Panel przewijany.
        _scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, AccessibleName = Ui.EditorSolutionLabel };
        // Treść.
        _content = new StackPanel { AccessibleName = Ui.EditorSolutionLabel };
        // Treść w panelu.
        _scroll.Controls.Add(_content);
        // Dodajemy panel.
        Controls.Add(_scroll);
        // Zmiana rozmiaru: układ.
        _scroll.Resize += (_, _) => ArrangeContent();
        // Zmiana rozwiązań: przebudowa.
        Solutions.Changed += (_, _) => Rebuild();
        // Jest tryb nauki…
        if (_learning is not null)
        {
            // …jego zmiana też.
            _learning.Changed += (_, _) => Rebuild();
        }
        // Nasłuchujemy zmian schematu.
        _editor.Changed += OnEditorChanged;
        // Budujemy.
        Rebuild();
    }

    /// <summary>How summing junctions are drawn in the thumbnails of the steps (as on the canvas).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        // Odczyt.
        get => _sumStyle;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _sumStyle = value;
            // …dla każdej karty kroku…
            foreach (StepCard card in _content.Controls.OfType<StepCard>())
            {
                // …styl.
                card.SumStyle = value;
            }
        }
    }

    /// <summary>The results shown.</summary>
    // Stan rozwiązań.
    public SolutionState Solutions { get; }

    /// <summary>The column with the current content (headings, formulas, tabs).</summary>
    // Treść.
    public StackPanel Content => _content;

    /// <summary>The tab buttons, in the order Wynik, Krok po kroku, Mason, Równania (empty without results).</summary>
    // Przyciski zakładek.
    public IReadOnlyList<Button> TabButtons { get; private set; } = [];

    /// <summary>Every text shown, in order (for tests and screen readers).</summary>
    // Teksty treści (do testów).
    public IEnumerable<string> Texts => Descendants(_content).Select(control => control switch
    {
        MathView { Node: { } node } => TextFormatter.Format(node),
        ResultCard { Node: { } node } card => $"{card.Title}: {TextFormatter.Format(node)}",
        RichTextView { Content: { } text } => string.Concat(text.Segments.Select(SegmentText)),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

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
        // Tło panelu.
        _scroll.BackColor = palette.Surface;
        // Kolory treści.
        Style(_content);
    }

    // Reakcja na zmianę schematu.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Highlights also change the editor; rebuild only when what the panel says about the diagram changes.
        if (ReferenceEquals(_checkedDiagram, _editor.Diagram))
        {
            // Ten sam schemat: nic.
            return;
        }

        // Stan.
        (bool Outdated, string? Blocked) now = State();
        // Bez zmiany…
        if (_shown == now)
        {
            // …nic.
            return;
        }

        // On the Liczbowo tab the numbers follow the diagram by themselves; rebuilding here would take the slider out of the user's hand.
        if (Solutions.Tab == SolutionTab.Numeric && _shown.Blocked == now.Blocked)
        {
            // Zapamiętujemy…
            _shown = now;
            // …koniec.
            return;
        }

        // Przebudowa.
        Rebuild();
    }

    // Stan panelu: nieaktualny i powód blokady.
    private (bool Outdated, string? Blocked) State()
    {
        // Inny schemat…
        if (!ReferenceEquals(_checkedDiagram, _editor.Diagram))
        {
            // …zapamiętujemy…
            _checkedDiagram = _editor.Diagram;
            // …powód blokady…
            _blockedReason = Solutions.BlockedReason(_editor.Diagram);
            // …błędy (pusty schemat bez błędów).
            _errors = _editor.Diagram.Elements.IsEmpty
                ? []
                : [.. DiagramValidator.Validate(_editor.Diagram).Where(issue => issue.Severity == IssueSeverity.Error)];
        }

        // Stan.
        return (Solutions.IsOutdated, _blockedReason);
    }

    // Buduje treść od nowa.
    private void Rebuild()
    {
        // Stan.
        _shown = State();
        // Nowa treść.
        var content = new StackPanel { AccessibleName = Ui.EditorSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(4))) };
        // Bez zakładek.
        TabButtons = [];
        // Nagłówek.
        Add(content, new WrapLabel(Ui.EditorSolutionLabel) { Tag = Strong, Font = new Font(Theme.UiFontFamily, 11F, FontStyle.Bold) });
        // Nieaktualne…
        if (Solutions.IsOutdated)
        {
            // …uwaga.
            Add(content, new WrapLabel(Ui.EditorSolutionOutdated) { Tag = Muted, AccessibleRole = AccessibleRole.StaticText });
        }

        // Są błędy…
        if (!_editor.Diagram.Elements.IsEmpty && !_errors.IsEmpty)
        {
            // …nagłówek…
            Add(content, new WrapLabel(Ui.SolutionIssuesTitle));
            // …dla każdego…
            foreach (Issue issue in _errors)
            {
                // …odnośnik…
                var link = new LinkLabel { Text = issue.Message, AutoSize = false, AccessibleName = string.Format(Ui.EditorIssueSelect, issue.Message) };
                // …klik zaznacza elementy…
                link.LinkClicked += (_, _) => _editor.SetSelection(issue.ElementIds);
                // …dodajemy.
                Add(content, link);
            }
        }

        // Błąd rozwiązania…
        if (Solutions.Error is string error)
        {
            // …komunikat.
            Add(content, new WrapLabel(error) { Tag = Problem, AccessibleRole = AccessibleRole.Alert, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))) });
        }
        // Brak transmitancji…
        else if (Solutions.Transfers.IsEmpty)
        {
            // …komunikat.
            Add(content, new WrapLabel(Ui.EditorSolutionEmpty) { Tag = Muted });
        }
        // Inaczej…
        else
        {
            // …wynik na górze…
            AddResultBanner(content);
            // …zakładki…
            AddTabs(content);
            // …według zakładki…
            switch (Solutions.Tab)
            {
                // …Wynik…
                case SolutionTab.Result:
                    // …wynik…
                    AddResult(content);
                    // …koniec.
                    break;
                // Kroki…
                case SolutionTab.Steps:
                    // …dla każdej pary…
                    foreach (TransferSolutions transfer in Solutions.Transfers)
                    {
                        // …kroki…
                        AddSteps(content, transfer);
                    }

                    // …koniec.
                    break;
                // Liczbowo…
                case SolutionTab.Numeric:
                    // …przyciski par…
                    AddPairButtons(content);
                    // …wybrana para…
                    if (Solutions.SelectedPair is TransferSolutions numeric)
                    {
                        // …część liczbowa…
                        var section = new NumericSection(_editor, numeric.InputName, numeric.OutputName, _copy) { Decimals = Decimals, Separator = DecimalSeparator };
                        // …dodajemy…
                        Add(content, section);
                    }

                    // …koniec.
                    break;
                // Mason…
                case SolutionTab.Mason:
                    // …dla każdej pary…
                    foreach (TransferSolutions transfer in Solutions.Transfers)
                    {
                        // …jest analiza…
                        if (transfer.Analysis is MasonResult analysis)
                        {
                            // …Mason…
                            AddMason(content, analysis, transfer.Equation, transfer.EquationWithValues);
                        }
                        // …inaczej…
                        else
                        {
                            // …rozwiązanie.
                            AddSolution(content, transfer.Mason);
                        }
                    }

                    // Koniec.
                    break;
                // Równania…
                default:
                    // …dla każdej pary…
                    foreach (TransferSolutions transfer in Solutions.Transfers)
                    {
                        // …nagłówek…
                        Add(content, new WrapLabel(string.Format(Ui.SolutionEquationsPair, Pair(transfer.OutputName, transfer.InputName))) { Tag = Strong });
                        // …podstawianie…
                        if (transfer.Substitution is Solution substitution)
                        {
                            // …rozwiązanie…
                            AddSolution(content, substitution);
                        }

                        // …Cramer…
                        Add(content, new WrapLabel(Ui.SolutionCramerSummary) { Tag = Strong });
                        // …rozwiązanie.
                        AddSolution(content, transfer.Equations);
                    }

                    // Koniec.
                    break;
            }
        }

        // Stara treść.
        StackPanel old = _content;
        // Nowa.
        _content = content;
        // Wstrzymujemy układ.
        _scroll.SuspendLayout();
        // Dodajemy nową.
        _scroll.Controls.Add(content);
        // Usuwamy starą.
        _scroll.Controls.Remove(old);
        // Zwalniamy.
        old.Dispose();
        // Kolory.
        Style(content);
        // Układ.
        ArrangeContent();
        // Wznawiamy.
        _scroll.ResumeLayout();
    }

    // Zmiana widoczności.
    protected override void OnVisibleChanged(EventArgs e)
    {
        // Metoda bazowa.
        base.OnVisibleChanged(e);
        // Before the window is shown every child counts as hidden and the column is laid out empty (the heading cut to a
        // strip); once it can be seen it is laid out again.
        if (Visible)
        {
            // Układamy.
            ArrangeContent();
        }
    }

    // Układa kolumnę treści na pełną szerokość.
    private void ArrangeContent()
    {
        // The full width, also when a vertical scroll bar already takes part of the client area (else the column narrows twice).
        int width = Math.Max(1, _scroll.ClientSize.Width + (_scroll.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));
        // Układamy kolumnę.
        _content.Arrange(width);
        // Wyższa niż panel…
        if (_content.Height > _scroll.ClientSize.Height)
        {
            // A vertical scroll bar appears: give the column the remaining width.
            _content.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        // Położenie z przewinięciem.
        _content.Location = new Point(_scroll.AutoScrollPosition.X, _scroll.AutoScrollPosition.Y);
    }

    // Dodaje zakładki.
    private void AddTabs(StackPanel content)
    {
        // One row of compact tabs, as a segmented bar (NAP-056); in a narrow panel or with a large text scale the tabs go on to a
        // second row (a scroll bar inside the row would cover the tabs).
        var bar = new FlowLayoutPanel { WrapContents = true, AutoScroll = false, AccessibleName = Ui.SolutionTabsLabel, AccessibleRole = AccessibleRole.PageTabList };
        // Przyciski.
        var buttons = new List<Button>();
        // Dla każdej zakładki…
        foreach ((SolutionTab tab, string label) in Tabs)
        {
            // …przycisk…
            var button = new Button
            {
                // …napis…
                Text = label,
                // …rozmiar ręczny…
                AutoSize = false,

                // GetPreferredSize then gives the width the text needs, not at least the present width (GrowOnly).
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                // …najmniejsza wysokość…
                MinimumSize = new Size(0, LogicalToDeviceUnits(28)),
                // …bez wypełnienia…
                Padding = new Padding(0),
                // …bez marginesu…
                Margin = new Padding(0),
                // …czcionka…
                Font = TabFont,
                // …nazwa dla czytników ekranu…
                AccessibleName = label,
                // …rola: zakładka…
                AccessibleRole = AccessibleRole.PageTab,
                // …wybrana…
                Tag = tab == Solutions.Tab ? Selected : null,
            };
            // …klik pokazuje zakładkę…
            button.Click += (_, _) => Solutions.Show(tab);
            // …dodajemy…
            bar.Controls.Add(button);
            // …zapamiętujemy.
            buttons.Add(button);
        }

        // Przyciski.
        TabButtons = buttons;
        // Dopasowanie.
        FitTabs(bar);
        // Zmiana rozmiaru: dopasowanie.
        bar.Resize += (_, _) => FitTabs(bar);
        // Dodajemy pasek.
        Add(content, bar);
    }

    // Each tab shows its whole text: a flat button needs the text plus its frame and inner margin (8 px at 100 %), and a narrower
    // one cuts the text („Wyni” instead of „Wynik”). When the five do not fit in one row (a scroll bar takes part of the panel),
    // the type of the tabs gets half a point smaller, down to 7 pt, before a tab goes on to the second row.
    private void FitTabs(FlowLayoutPanel bar)
    {
        // Przyciski.
        var buttons = bar.Controls.OfType<Button>().ToList();
        // Brak…
        if (buttons.Count == 0)
        {
            // …koniec.
            return;
        }

        // Wstrzymujemy układ.
        bar.SuspendLayout();
        // Szerokości.
        int[] widths = [];
        // Dla każdej czcionki…
        foreach (Font font in TabFonts)
        {
            // …dla każdego przycisku…
            foreach (Button button in buttons)
            {
                // …czcionka…
                button.Font = font;
            }

            // The inner margin is not the same in every size of type, so each tab is measured in the type it would get.
            widths = [.. buttons.Select(button => button.GetPreferredSize(Size.Empty).Width)];
            // …mieszczą się…
            if (widths.Sum() <= bar.ClientSize.Width)
            {
                // …koniec.
                break;
            }
        }

        // Wysokość.
        int height = LogicalToDeviceUnits(28);
        // Dla każdego przycisku…
        for (int i = 0; i < buttons.Count; i++)
        {
            // …rozmiar.
            buttons[i].Size = new Size(widths[i], height);
        }

        // Wznawiamy układ.
        bar.ResumeLayout();
    }

    // The result on top (UX-026): the transfer function big, copy / PDF / print and the badge of the checks; the Wynik tab shows it itself.
    private void AddResultBanner(StackPanel content)
    {
        // Bez wyniku.
        ResultBanner = null;
        // Bez przycisków.
        PdfButton = PrintButton = null;
        // Para.
        TransferSolutions? pair = Solutions.SelectedPair ?? (Solutions.Transfers.IsEmpty ? null : Solutions.Transfers[0]);
        // Zakładka Wynik albo brak wzoru…
        if (Solutions.Tab == SolutionTab.Result || pair?.Equation is not MathNode equation)
        {
            // …koniec.
            return;
        }

        // Wynik.
        var banner = new StackPanel { AccessibleName = Ui.SolutionResultTitle, AccessibleRole = AccessibleRole.Grouping };
        // Karta wyniku.
        banner.Controls.Add(new ResultCard(Ui.SolutionResultSymbolic, _copy) { Node = equation, AccessibleName = string.Format(Ui.SolutionTransferName, Ui.EditorSolutionTransfer, Pair(pair.OutputName, pair.InputName)) });
        // Przyciski.
        var actions = new FlowLayoutPanel { WrapContents = true, AccessibleName = Ui.SolutionResultActions };
        // PDF.
        PdfButton = new Button { Text = Ui.SolutionResultPdf, AccessibleName = Ui.SolutionResultPdf, AutoSize = true };
        // Klik: zdarzenie.
        PdfButton.Click += (_, _) => SavePdfRequested?.Invoke(this, EventArgs.Empty);
        // Drukuj.
        PrintButton = new Button { Text = Ui.SolutionResultPrint, AccessibleName = Ui.SolutionResultPrint, AutoSize = true };
        // Klik: zdarzenie.
        PrintButton.Click += (_, _) => PrintRequested?.Invoke(this, EventArgs.Empty);
        // Dodajemy przyciski.
        actions.Controls.AddRange([PdfButton, PrintButton]);
        // Do wyniku.
        banner.Controls.Add(actions);
        // Linia o sprawdzeniu.
        banner.Controls.Add(new WrapLabel(pair.VerifiedMethods.Length >= 3 ? Ui.SolutionResultVerifiedThree : Ui.SolutionResultVerified) { Tag = Muted, AccessibleName = Ui.SolutionResultVerified });
        // Zapamiętujemy.
        ResultBanner = banner;
        // Dodajemy.
        Add(content, banner);
    }

    /// <summary>The result shown above the tabs (every tab but Wynik), or null.</summary>
    // Wynik na górze.
    public StackPanel? ResultBanner { get; private set; }

    /// <summary>The „Zapisz PDF” button of the result banner, or null.</summary>
    // Przycisk PDF.
    public Button? PdfButton { get; private set; }

    /// <summary>The „Drukuj” button of the result banner, or null.</summary>
    // Przycisk drukuj.
    public Button? PrintButton { get; private set; }

    /// <summary>The „Zapisz PDF” button of the banner was pressed.</summary>
    // Zdarzenie: zapisz PDF.
    public event EventHandler? SavePdfRequested;

    /// <summary>The „Drukuj” button of the banner was pressed.</summary>
    // Zdarzenie: drukuj.
    public event EventHandler? PrintRequested;

    // Zakładka Wynik.
    private void AddResult(StackPanel content)
    {
        // Przyciski par.
        AddPairButtons(content);
        // Wynik pary.
        AddResultOfPair(content);
    }

    // The buttons that choose the pair of output and input when there are several.
    private void AddPairButtons(StackPanel content)
    {
        // Kilka par…
        if (Solutions.Transfers.Length > 1)
        {
            // …panel…
            var pairs = new FlowLayoutPanel { WrapContents = true, AccessibleName = Ui.SolutionPairLabel };
            // …dla każdej…
            for (int i = 0; i < Solutions.Transfers.Length; i++)
            {
                // …indeks…
                int index = i;
                // …para…
                TransferSolutions transfer = Solutions.Transfers[i];
                // …nazwa…
                string name = Pair(transfer.OutputName, transfer.InputName);
                // …przycisk…
                var button = new Button { Text = name, AccessibleName = name, AutoSize = true, Tag = index == Solutions.PairIndex ? Selected : null };
                // …klik wybiera…
                button.Click += (_, _) => Solutions.SelectPair(index);
                // …dodajemy.
                pairs.Controls.Add(button);
            }

            // Dodajemy panel.
            Add(content, pairs);
        }
    }

    // Wynik wybranej pary.
    private void AddResultOfPair(StackPanel content)
    {
        // Brak…
        if (Solutions.SelectedPair is not TransferSolutions pair)
        {
            // …koniec.
            return;
        }

        // Jest wzór…
        if (pair.Equation is MathNode equation)
        {
            // …karta.
            Add(content, new ResultCard(Ui.SolutionResultSymbolic, _copy) { Node = equation, AccessibleName = string.Format(Ui.SolutionTransferName, Ui.EditorSolutionTransfer, Pair(pair.OutputName, pair.InputName)) });
        }
        // Osobliwy…
        else
        {
            // …komunikat.
            Add(content, new WrapLabel(Ui.SolutionSingular) { Tag = Problem, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))) });
        }

        // Z wartościami…
        if (pair.EquationWithValues is MathNode withValues)
        {
            // …karta.
            Add(content, new ResultCard(Ui.SolutionResultWithValues, _copy) { Node = withValues });
        }

        // Dla każdego ostrzeżenia…
        foreach (string warning in pair.Mason.Warnings)
        {
            // …tekst.
            Add(content, new WrapLabel(warning));
        }

        // Przycisk stabilności.
        AddStabilityButton(content, pair);
        // Sprawdzanie odpowiedzi.
        AddAnswerCheck(content, pair);
        // Linia o sprawdzeniu.
        Add(content, new WrapLabel(pair.VerifiedMethods.Length >= 3 ? Ui.SolutionResultVerifiedThree : Ui.SolutionResultVerified) { Tag = Muted, AccessibleName = Ui.SolutionResultVerified });
    }

    // "Zbadaj stabilność": the denominator of the result goes to the stability task (only when there is one to study).
    private void AddStabilityButton(StackPanel content, TransferSolutions pair)
    {
        // Bez przycisku.
        StabilityButton = null;
        // Brak wielomianu…
        if (pair.StabilityInput is not string input)
        {
            // …koniec.
            return;
        }

        // Przycisk.
        var button = new Button { Text = Ui.StudyStability, AccessibleName = Ui.StudyStability, AccessibleDescription = Ui.StudyStabilityHint, AutoSize = true };
        // Klik: zdarzenie z wielomianem.
        button.Click += (_, _) => StabilityRequested?.Invoke(this, new StabilityRequestedEventArgs(input));
        // Zapamiętujemy.
        StabilityButton = button;
        // Dodajemy.
        Add(content, button);
    }

    /// <summary>The button "Zbadaj stabilność" of the Wynik tab, or null when the result has no denominator in s.</summary>
    // Przycisk stabilności.
    public Button? StabilityButton { get; private set; }

    /// <summary>Raised when the student asks to study the stability of the result; carries the characteristic polynomial as text.</summary>
    // Zdarzenie: zbadaj stabilność.
    public event EventHandler<StabilityRequestedEventArgs>? StabilityRequested;

    // "Moja odpowiedź": the student types the transfer function and the program says whether it is equivalent to the result.
    private void AddAnswerCheck(StackPanel content, TransferSolutions pair)
    {
        // Klucz pary.
        string key = $"{pair.OutputName}/{pair.InputName}";
        // Sekcja.
        var section = new StackPanel { Gap = 4, AccessibleName = Ui.AnswerLabel };
        // Nagłówek.
        section.Controls.Add(new WrapLabel($"{Ui.AnswerLabel} ({key} =)") { Tag = Strong });
        // Pole.
        var field = new TextBox { Text = _answer, AccessibleName = Ui.AnswerLabel };
        // Zapamiętujemy tekst.
        field.TextChanged += (_, _) => _answer = field.Text;
        // Dodajemy pole.
        section.Controls.Add(field);
        // Przycisk.
        var check = new Button { Text = Ui.AnswerCheck, AccessibleName = Ui.AnswerCheck, AutoSize = true };
        // Klik sprawdza.
        check.Click += (_, _) => CheckAnswer(pair);
        // Dodajemy przycisk.
        section.Controls.Add(check);
        // Zapamiętujemy pole.
        AnswerField = field;
        // Zapamiętujemy przycisk.
        AnswerButton = check;
        // Jest wynik dla tej pary…
        if (_answerCheck is AnswerCheck result && _answerPair == key)
        {
            // …komunikat…
            section.Controls.Add(new WrapLabel(result.Message) { Tag = result.IsCorrect ? Selected + "ok" : Problem, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))), AccessibleRole = AccessibleRole.StaticText });
            // …podpowiedź…
            if (result.Hint is string hint)
            {
                // …tekst.
                section.Controls.Add(new WrapLabel(hint) { Tag = Muted });
            }
        }

        // Dodajemy sekcję.
        Add(content, section);
    }

    /// <summary>The field "Moja odpowiedź" of the Wynik tab, or null.</summary>
    // Pole odpowiedzi.
    public TextBox? AnswerField { get; private set; }

    /// <summary>The button "Sprawdź odpowiedź" of the Wynik tab, or null.</summary>
    // Przycisk sprawdzania.
    public Button? AnswerButton { get; private set; }

    /// <summary>The verdict on the typed answer for <paramref name="pair"/>; shown under the field.</summary>
    // Sprawdza odpowiedź.
    internal void CheckAnswer(TransferSolutions pair)
    {
        // Para.
        _answerPair = $"{pair.OutputName}/{pair.InputName}";
        // Sprawdzamy na rozwiązanym schemacie.
        _answerCheck = Solutions.SolvedDiagram is Diagram solved ? AnswerChecker.Check(solved, pair.InputName, pair.OutputName, _answer) : null;
        // Przebudowa.
        Rebuild();
    }

    // StepCards.razor: a card for every step of the transformation of the diagram, then the result and the warnings.
    private void AddSteps(StackPanel content, TransferSolutions transfer)
    {
        // Kilka par…
        if (Solutions.Transfers.Length > 1)
        {
            // …nagłówek pary.
            Add(content, new WrapLabel(string.Format(Ui.SolutionStepsPair, Pair(transfer.OutputName, transfer.InputName))) { Tag = Strong, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
        }

        // Brak redukcji…
        if (transfer.Reduction is not Solution reduction)
        {
            // …komunikat…
            Add(content, new WrapLabel(transfer.ReductionFailed ? Ui.SolutionStepsCheckFailed : Ui.SolutionStepsSingular) { Tag = Muted });
            // …koniec.
            return;
        }

        // Przełącznik trybu nauki.
        AddLearningToggle(content);
        // Liczba widocznych kroków.
        int visible = _learning?.VisibleCount(reduction) ?? reduction.Steps.Length;
        // Dla każdego widocznego kroku…
        foreach (SolutionStep step in reduction.Steps.Take(visible))
        {
            // …karta…
            var card = new StepCard(step, _copy, _sumStyle);
            // …pokaż duży: odtwarzanie od tego kroku…
            card.ShowLargeRequested += (_, _) => _playback?.Start(reduction, reduction.Steps.IndexOf(step));
            // …najechanie wyróżnia elementy…
            card.ReferenceHover += (_, e) => _editor.HighlightReference(e.ElementIds);
            // …dodajemy.
            Add(content, card);
        }

        // Tryb nauki i nie wszystko pokazane…
        if (_learning is not null && !_learning.IsComplete(reduction))
        {
            // Learning mode: the next step is shown on request and the result stays hidden until the last one.
            var next = new Button { Text = Ui.SolutionRevealNext, AccessibleName = Ui.SolutionRevealNext, AutoSize = true };
            // …klik pokazuje następny…
            next.Click += (_, _) => _learning.RevealNext(reduction);
            // …zapamiętujemy…
            RevealButton = next;
            // …dodajemy.
            Add(content, next);
        }
        // Inaczej…
        else
        {
            // …bez przycisku…
            RevealButton = null;
            // …nagłówek…
            Add(content, new WrapLabel(Ui.SolutionResultTitle) { Tag = Strong });
            // …wynik.
            Add(content, Formula(reduction.Result, block: true));
        }

        // Dla każdego ostrzeżenia…
        foreach (string warning in reduction.Warnings)
        {
            // …tekst.
            Add(content, new WrapLabel(warning));
        }
    }

    // The tick box of learning mode above the step cards (StepCards.razor).
    private void AddLearningToggle(StackPanel content)
    {
        // Brak trybu nauki…
        if (_learning is null)
        {
            // …koniec.
            return;
        }

        // Przełącznik.
        var toggle = new CheckBox { Text = Ui.SolutionLearningMode, AccessibleName = Ui.SolutionLearningMode, Checked = _learning.Enabled, AutoSize = true };
        // Zmiana…
        toggle.CheckedChanged += (_, _) =>
        {
            // …inna niż stan…
            if (toggle.Checked != _learning.Enabled)
            {
                // …przełączamy.
                _learning.Toggle();
            }
        };
        // Zapamiętujemy.
        LearningToggle = toggle;
        // Dodajemy.
        Add(content, toggle);
    }

    // Ułamki dziesiętne.
    private bool _decimals;
    // Separator dziesiętny.
    private char _decimalSeparator = ',';

    /// <summary>Whether the Liczbowo tab starts with decimals instead of fractions (Ustawienia).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Decimals
    {
        // Odczyt.
        get => _decimals;
        // Zapis…
        set
        {
            // …zmiana…
            if (_decimals != value)
            {
                // …zapamiętujemy…
                _decimals = value;
                // …przebudowa.
                Rebuild();
            }
        }
    }

    /// <summary>The decimal separator of the Liczbowo tab (Ustawienia).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public char DecimalSeparator
    {
        // Odczyt.
        get => _decimalSeparator;
        // Zapis…
        set
        {
            // …zmiana…
            if (_decimalSeparator != value)
            {
                // …zapamiętujemy…
                _decimalSeparator = value;
                // …przebudowa.
                Rebuild();
            }
        }
    }

    /// <summary>The tick box „Tryb nauki” of the Krok po kroku tab, or null.</summary>
    // Przełącznik trybu nauki.
    public CheckBox? LearningToggle { get; private set; }

    /// <summary>The button „Pokaż następny krok” of the Krok po kroku tab while learning mode hides steps, or null.</summary>
    // Przycisk „Pokaż następny”.
    public Button? RevealButton { get; private set; }

    // MasonView.razor: paths, loops, non-touching sets, Δ, Δₖ and the result; paths and loops light up on the canvas.
    private void AddMason(StackPanel content, MasonResult result, MathNode? equation, MathNode? withValues)
    {
        // Węzły grafu według id.
        Dictionary<string, SignalFlowNode> nodes = result.Graph?.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal) ?? new(StringComparer.Ordinal);
        // Id elementów dla węzłów.
        ImmutableArray<string> IdsOf(ImmutableArray<string> nodeIds) => [.. nodeIds.Select(id => nodes.GetValueOrDefault(id)?.Element?.Id).OfType<string>()];
        // Trasa jako tekst.
        string Route(ImmutableArray<string> nodeIds, bool closed)
        {
            // Nazwy.
            string[] names = [.. nodeIds.Select(id => nodes.GetValueOrDefault(id)?.Name ?? id)];
            // Ze strzałkami (pętla wraca na początek).
            return string.Join(" → ", closed && names.Length > 0 ? [.. names, names[0]] : names);
        }

        // Nagłówek pary.
        Add(content, new WrapLabel(Pair(result.OutputName, result.InputName)) { Tag = Strong, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
        // Podpowiedź.
        Add(content, new WrapLabel(Ui.MasonHoverHint) { Tag = Muted });
        // Wzór ogólny.
        Add(content, new WrapLabel(Ui.MasonGeneralFormula));

        // Nagłówek ścieżek.
        Add(content, new WrapLabel(Ui.MasonPathsTitle) { Tag = Strong });
        // Dla każdej ścieżki…
        for (int i = 0; i < result.Paths.Length; i++)
        {
            // …ścieżka…
            ForwardPath path = result.Paths[i];
            // …pozycja.
            AddHoverItem(content, Route(path.NodeIds, closed: false), GainEquation(Ui.MasonPathPrefix, i, path.Gain, path.Sign), [IdsOf(path.NodeIds)]);
        }

        // Nagłówek pętli.
        Add(content, new WrapLabel(Ui.MasonLoopsTitle) { Tag = Strong });
        // Brak pętli…
        if (result.Loops.IsEmpty)
        {
            // …komunikat.
            Add(content, new WrapLabel(Ui.MasonNoLoops));
        }
        // Inaczej…
        else
        {
            // …dla każdej pętli…
            for (int i = 0; i < result.Loops.Length; i++)
            {
                // …pętla…
                SignalFlowLoop loop = result.Loops[i];
                // …pozycja.
                AddHoverItem(content, Route(loop.NodeIds, closed: true), GainEquation(Ui.MasonLoopPrefix, i, loop.Gain, loop.Sign), [IdsOf(loop.NodeIds)]);
            }

            // Nagłówek pętli niestykających się.
            Add(content, new WrapLabel(Ui.MasonNonTouchingTitle) { Tag = Strong });
            // Brak…
            if (result.NonTouching.IsEmpty)
            {
                // …komunikat.
                Add(content, new WrapLabel(Ui.MasonNoNonTouching));
            }
            // Inaczej…
            else
            {
                // …dla każdego zbioru…
                foreach (ImmutableArray<SignalFlowLoop> set in result.NonTouching)
                {
                    // …napis…
                    string label = string.Join(" · ", set.Select(loop => Label(Ui.MasonLoopPrefix, result.Loops.IndexOf(loop))));
                    // …pozycja.
                    AddHoverItem(content, label, SetProduct(set), [.. set.Select(loop => IdsOf(loop.NodeIds))]);
                }
            }
        }

        // Nagłówek Δ.
        Add(content, new WrapLabel(Ui.MasonDeltaTitle) { Tag = Strong });
        // Δ.
        Add(content, Formula(MathNode.EquationOf(new MathNode.Text(Ui.MasonDeltaSymbol), DisplayBuilder.FromPolynomial(result.Delta.Polynomial)), block: true));
        // Nagłówek Δₖ.
        Add(content, new WrapLabel(Ui.MasonDeltaKTitle) { Tag = Strong });
        // Dla każdej ścieżki…
        for (int i = 0; i < result.DeltaK.Length; i++)
        {
            // …Δₖ.
            Add(content, Formula(MathNode.EquationOf(new MathNode.Text(Label(Ui.MasonDeltaSymbol, i)), DisplayBuilder.FromPolynomial(result.DeltaK[i].Polynomial)), block: true));
        }

        // Nagłówek wyniku.
        Add(content, new WrapLabel(Ui.MasonResultTitle) { Tag = Strong });
        // Jest wynik…
        if (equation is not null)
        {
            // …karta…
            Add(content, new ResultCard(Ui.MasonResultTitle, _copy) { Node = equation });
            // …z wartościami…
            if (withValues is not null)
            {
                // …karta.
                Add(content, new ResultCard(Ui.SolutionResultWithValues, _copy) { Node = withValues });
            }
        }
        // Inaczej…
        else
        {
            // …komunikat.
            Add(content, new WrapLabel(Ui.MasonSingular) { Tag = Problem });
        }
    }

    // A path, a loop or a set of loops: its route and gain; while the mouse is over it, it lights up on the canvas.
    private void AddHoverItem(StackPanel content, string route, MathNode gain, ImmutableArray<ImmutableArray<string>> references)
    {
        // Pozycja.
        var item = new StackPanel { Gap = 2, AccessibleRole = AccessibleRole.ListItem, AccessibleName = route, Margin = new Padding(LogicalToDeviceUnits(Theme.Space(3)), 0, 0, 0) };
        // Trasa.
        var label = new WrapLabel(route) { Tag = Muted };
        // Wzmocnienie.
        MathView formula = Formula(gain, block: false);
        // Dodajemy trasę.
        item.Controls.Add(label);
        // Dodajemy wzór.
        item.Controls.Add(formula);
        // Dla każdej kontrolki…
        foreach (Control control in new Control[] { item, label, formula })
        {
            // …najechanie wyróżnia…
            control.MouseEnter += (_, _) => _editor.HighlightReferences(references.Select(ids => (IReadOnlyList<string>)ids));
            // …wyjście czyści.
            control.MouseLeave += (_, _) => _editor.HighlightReference([]);
        }

        // Dodajemy.
        Add(content, item);
    }

    // SolutionView.razor: title, method, the agreeing methods, numbered steps, the result and warnings.
    private void AddSolution(StackPanel content, Solution solution) =>
        SolutionContent.Add(content, solution, _copy, (_, e) => _editor.HighlightReference(e.ElementIds), fitWidth: true);

    // Kontrolka wzoru.
    private MathView Formula(MathNode node, bool block) =>
        new(_copy) { Node = node, Block = block, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(node) };

    // Dodaje kontrolkę.
    private static void Add(StackPanel content, Control control) => content.Controls.Add(control);

    // Nazwa z numerem.
    private static string Label(string prefix, int index) => $"{prefix}{index + 1}";

    // Nazwa pary.
    private static string Pair(string output, string input) => string.Format(Ui.SolutionPairName, output, input);

    // Wzór wzmocnienia.
    private static MathNode GainEquation(string prefix, int index, Monomial gain, Sign sign) =>
        MathNode.EquationOf(new MathNode.Text(Label(prefix, index)), DisplayBuilder.FromPolynomial(Signed(gain, sign)));

    // A set of k non-touching loops enters Δ with the sign (−1)^k times the loop signs, as in MasonExplainer.
    private static MathNode SetProduct(ImmutableArray<SignalFlowLoop> set)
    {
        // Iloczyn wzmocnień.
        Monomial gain = set.Aggregate(Monomial.One, (product, loop) => product * loop.Gain);
        // Znak.
        Sign sign = set.Aggregate(set.Length % 2 == 0 ? Sign.Plus : Sign.Minus, (product, loop) => product == loop.Sign ? Sign.Plus : Sign.Minus);
        // Wzór.
        return DisplayBuilder.FromPolynomial(Signed(gain, sign));
    }

    // Wielomian ze znakiem.
    private static Polynomial Signed(Monomial gain, Sign sign) =>
        Polynomial.FromTerms([(gain, sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);

    // Tekst kawałka.
    private static string SegmentText(RichText.Segment segment) => SolutionContent.SegmentText(segment);

    // Wszystkie kontrolki potomne (bez wnętrza kart).
    private static IEnumerable<Control> Descendants(Control root)
    {
        // Dla każdego dziecka…
        foreach (Control child in root.Controls)
        {
            // …zwracamy…
            yield return child;
            // …nie karta…
            if (child is not ResultCard)
            {
                // …dla każdego potomka…
                foreach (Control nested in Descendants(child))
                {
                    // …zwracamy.
                    yield return nested;
                }
            }
        }
    }

    // Kolory treści.
    private void Style(Control root) => Style(root, _palette);

    /// <summary>Colours the tagged labels and buttons (muted, strong, selected, problem) under <paramref name="root"/>; also used by sections that rebuild themselves.</summary>
    // Kolory kontrolek według znaczników.
    internal static void Style(Control root, ThemePalette palette)
    {
        // Motyw.
        Theme.Apply(root, palette);
        // Dla każdej kontrolki…
        foreach (Control control in Descendants(root).Prepend(root))
        {
            // …według rodzaju…
            switch (control)
            {
                // …panele…
                case StackPanel or FlowLayoutPanel:
                    // …tło…
                    control.BackColor = palette.Surface;
                    // …koniec.
                    break;
                // Wybrany przycisk…
                case Button { Tag: Selected } selected:
                    // …tło akcentu…
                    selected.BackColor = palette.Accent;
                    // …tekst…
                    selected.ForeColor = palette.AccentText;
                    // …ramka…
                    selected.FlatAppearance.BorderColor = palette.Accent;
                    // …najechanie…
                    selected.FlatAppearance.MouseOverBackColor = palette.Accent;
                    // …koniec.
                    break;
                // Przygaszona etykieta…
                case Label { Tag: Muted } muted:
                    // …kolor…
                    muted.ForeColor = palette.TextMuted;
                    // …koniec.
                    break;
                // Poprawna odpowiedź…
                case Label { Tag: Selected + "ok" } ok:
                    // …tekst…
                    ok.ForeColor = palette.Text;
                    // …tło zielone…
                    ok.BackColor = palette.HlNew;
                    // …koniec.
                    break;
                // Problem…
                case Label { Tag: Problem } problem:
                    // …tekst…
                    problem.ForeColor = palette.ErrorText;
                    // …tło…
                    problem.BackColor = palette.ErrorBg;
                    // …koniec.
                    break;
                // Odnośnik…
                case LinkLabel:
                    // …bez zmian.
                    break;
                // Pogrubiona…
                case Label { Tag: Strong } strong:
                    // …kolor…
                    strong.ForeColor = palette.Text;
                    // …niepogrubiona czcionka…
                    if (!strong.Font.Bold)
                    {
                        // …pogrubiamy…
                        strong.Font = new Font(strong.Font, FontStyle.Bold);
                    }

                    // …koniec.
                    break;
                // Etykieta…
                case Label label:
                    // …kolor…
                    label.ForeColor = palette.Text;
                    // …koniec.
                    break;
                // Wzór…
                case MathView math:
                    // …kolor…
                    math.ForeColor = palette.Text;
                    // …koniec.
                    break;
                // Tekst z wzorami…
                case RichTextView rich:
                    // …kolor…
                    rich.ForeColor = palette.Text;
                    // …koniec.
                    break;
            }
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
