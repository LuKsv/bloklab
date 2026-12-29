// Biblioteki: atrybuty projektanta, wzory, rozwiązania, typy zadań i kontrolki programu.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Photo;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>
/// The window of the section „Układy elektryczne” (ELE-009): the circuit in the text notation on the left, the choice of what
/// to compute, „Rozwiąż” (Ctrl+Enter) and the solution step by step on the right. Inherits the common frame
/// <see cref="SectionShell"/>; the solving is done by <see cref="ElectricalCircuitTaskType"/>.
/// </summary>
// Okno działu „Układy elektryczne” (dziedziczy wspólną ramę działów).
public partial class ElectricalForm : SectionShell
{
    // Typ zadania, który rozwiązuje obwody.
    private readonly ElectricalCircuitTaskType _type = new();

    // Treść panelu kroków.
    private StackPanel _results = new();

    // Edytor rysunku obwodu.
    private readonly CircuitEditor _editor = new();

    // Trwa przepisywanie rysunku do tekstu albo tekstu do rysunku.
    private bool _syncing;

    // Element, dla którego otwarto menu.
    private string? _menuPart;

    // Otwarte okno zdjęcia obwodu (albo brak).
    private PhotoForm? _photoWindow;

    /// <summary>The window in the theme of the system.</summary>
    // Konstruktor dla projektanta.
    public ElectricalForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>The window in the given theme.</summary>
    // Konstruktor z motywem.
    public ElectricalForm(ThemePalette palette)
    {
        // Motyw musi być podany.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Okno wartości modalnie nad tym oknem.
        ShowValues = dialog => dialog.ShowDialog(this);
        // Okno wartości nowego elementu (tylko w widocznym oknie, testy bez okien).
        ShowPartValue = dialog => Visible ? dialog.ShowDialog(this) : DialogResult.Cancel;
        // Motyw.
        Palette = palette;
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka pola zapisu.
        scriptTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Płótno rysuje i zmienia szkic edytora.
        circuitCanvas.Editor = _editor;
        // Zmiana rysunku odświeża zapis.
        _editor.Changed += Editor_Changed;
        // Zmiana narzędzia zaznacza przycisk.
        circuitCanvas.ToolChanged += circuitCanvas_ToolChanged;
        // Prawy przycisk na elemencie otwiera jego menu.
        circuitCanvas.PartMenuRequested += circuitCanvas_PartMenuRequested;
        // Nowy element: okno wartości z jednostką.
        circuitCanvas.PartPlaced += circuitCanvas_PartPlaced;
        // Przyciski: narzędzie i podpowiedź z klawiszem.
        foreach ((ToolStripButton button, CircuitTool tool) in ToolButtons)
        {
            // Narzędzie przycisku.
            button.Tag = tool;
            // Podpowiedź.
            button.ToolTipText = string.Format(CultureInfo.CurrentCulture, Ui.ElectricalToolTipFormat, button.Text, CircuitTools.Key(tool));
        }

        // Zaznaczony przycisk.
        circuitCanvas_ToolChanged(this, EventArgs.Empty);
        // Kolory.
        ApplyTheme();
        // Kursor na płótnie (zapis tekstowy ukryty).
        ActiveControl = circuitCanvas;
    }

    /// <summary>The theme.</summary>
    // Motyw okna.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; }

    /// <summary>The text of the circuit.</summary>
    // Zapis obwodu.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ScriptText
    {
        // Odczyt.
        get => scriptTextBox.Text;
        // Zapis.
        set => scriptTextBox.Text = value;
    }

    /// <summary>The field of the text (for tests).</summary>
    // Pole zapisu.
    [Browsable(false)]
    public TextBox ScriptBox => scriptTextBox;

    /// <summary>The drawing of the circuit.</summary>
    // Płótno obwodu.
    [Browsable(false)]
    public CircuitCanvas Canvas => circuitCanvas;

    /// <summary>The editor of the drawing.</summary>
    // Edytor rysunku.
    [Browsable(false)]
    public CircuitEditor Editor => _editor;

    /// <summary>The buttons of the bar of elements with their tools.</summary>
    // Przyciski paska elementów.
    [Browsable(false)]
    public IReadOnlyList<(ToolStripButton Button, CircuitTool Tool)> ToolButtons =>
    [
        (selectToolButton, CircuitTool.Select),
        (resistorToolButton, CircuitTool.Resistor),
        (inductorToolButton, CircuitTool.Inductor),
        (capacitorToolButton, CircuitTool.Capacitor),
        (voltageSourceToolButton, CircuitTool.VoltageSource),
        (currentSourceToolButton, CircuitTool.CurrentSource),
        (groundToolButton, CircuitTool.Ground),
        (wireToolButton, CircuitTool.Wire),
    ];

    /// <summary>The items of the menu „Edycja”: undo, redo, turn, delete.</summary>
    // Pozycje menu „Edycja”.
    [Browsable(false)]
    public IReadOnlyList<ToolStripMenuItem> EditItems => [undoMenuItem, redoMenuItem, rotateMenuItem, deleteMenuItem];

    /// <summary>The menu of an element (right click on the canvas).</summary>
    // Menu elementu.
    [Browsable(false)]
    public ContextMenuStrip PartMenu => partMenu;

    /// <summary>The examples of the menu with their texts.</summary>
    // Przykłady z menu.
    [Browsable(false)]
    public IReadOnlyList<(ToolStripMenuItem Item, string Task)> Examples =>
    [
        (example2MenuItem, Ui.ElectricalExample2Task),
        (example3MenuItem, Ui.ElectricalExample3Task),
        (example4MenuItem, Ui.ElectricalExample4Task),
        (example5MenuItem, Ui.ElectricalExample5Task),
        (example6MenuItem, Ui.ElectricalExample6Task),
        (example7MenuItem, Ui.ElectricalExample7Task),
        (example8MenuItem, Ui.ElectricalExample8Task),
        (example9MenuItem, Ui.ElectricalExample9Task),
        (example10MenuItem, Ui.ElectricalExample10Task),
        (example11MenuItem, Ui.ElectricalExample11Task),
        (example12MenuItem, Ui.ElectricalExample12Task),
        (example13MenuItem, Ui.ElectricalExample13Task),
        (example14MenuItem, Ui.ElectricalExample14Task),
        (example15MenuItem, Ui.ElectricalExample15Task),
    ];

    /// <summary>The result of the last „Rozwiąż”, or null.</summary>
    // Wynik ostatniego rozwiązania.
    [Browsable(false)]
    public TaskResult? LastResult { get; private set; }

    /// <summary>The text of the status bar.</summary>
    // Napis paska stanu.
    [Browsable(false)]
    public string Status => statusLabel.Text ?? string.Empty;

    /// <summary>The texts shown in the panel of the solution (labels and formulas), in order.</summary>
    // Napisy panelu kroków.
    [Browsable(false)]
    public IEnumerable<string> StepTexts => Descendants(resultsPanel).Select(control => control switch
    {
        // Wzór jako tekst.
        MathView { Node: { } node } => TextFormatter.Format(node),
        // Inne kontrolki: napis.
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>
    /// The text that goes to the solver: the circuit without any „policz:” line of the text, and a line asking for
    /// everything in order (the equation, the transfer function, the response when there is a forcing, and, when
    /// <paramref name="withState"/>, the state equations). The window does not show this line.
    /// </summary>
    // Tekst dla rozwiązania: zawsze wszystko po kolei.
    public string TaskText(bool withState = true)
    {
        // Linie zapisu bez „policz:”.
        string body = WithoutAsk(ScriptText).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');
        // Słowa pytań: równanie, transmitancja, odpowiedź, stan.
        string[] words = Ui.ElectricalAskWords.Split(',');
        // Wymuszenie podane?
        bool forced = CircuitScript.Parse(body, out _) is { Forcing: not null };
        // Pytania po kolei.
        IEnumerable<string> asked = [words[0], words[1], .. forced ? [words[2]] : Array.Empty<string>(), .. withState ? [words[3]] : Array.Empty<string>()];
        // Zapis z linią pytań.
        return body + "\n" + Ui.ElectricalAskKeyword + ": " + string.Join(", ", asked) + "\n";
    }

    /// <summary>The text without its „policz:” lines (the window always computes everything), with the line ends of <paramref name="text"/>.</summary>
    // Zapis bez linii „policz:”.
    public static string WithoutAsk(string text)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Koniec linii jak w tekście.
        string end = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        // Linie bez „policz:”.
        IEnumerable<string> lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Where(line => !line.TrimStart().StartsWith(Ui.ElectricalAskKeyword, StringComparison.OrdinalIgnoreCase));
        // Złożone z powrotem.
        return string.Join(end, lines);
    }

    // Tekst ostatniego rozwiązania (dla PDF).
    private string? _solvedText;

    /// <summary>Solves the circuit and shows the steps or the mistakes; true when solved.</summary>
    // Rozwiązuje obwód i pokazuje kroki albo błędy.
    public bool Solve()
    {
        // Rozwiązanie z równaniami stanu.
        string text = TaskText();
        // Liczymy.
        TaskResult result = _type.Solve(text);
        // Bez równań stanu, gdy z nimi się nie da (np. obwód bez C i L)…
        if (!result.Succeeded && _type.Solve(TaskText(withState: false)) is { Succeeded: true } simpler)
        {
            // …wynik bez nich.
            (text, result) = (TaskText(withState: false), simpler);
        }

        // Tekst rozwiązania.
        _solvedText = text;
        // Zapamiętujemy.
        LastResult = result;
        // Nowa treść panelu.
        StackPanel content = new() { AccessibleName = Ui.ElectricalSolution, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Błędy.
        if (!result.Succeeded)
        {
            // Nagłówek błędów.
            content.Controls.Add(new WrapLabel(Ui.TasksErrorsTitle) { Tag = "problem", AccessibleName = Ui.TasksErrorsTitle, AccessibleRole = AccessibleRole.Alert, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
            // Każdy błąd.
            foreach (string error in result.Errors)
            {
                // Punkt listy.
                content.Controls.Add(new WrapLabel("• " + error) { Tag = "problem", AccessibleName = error });
            }
        }
        // Rozwiązanie.
        else
        {
            // Każde rozwiązanie (jedno).
            foreach (Solution solution in result.Solutions)
            {
                // Kroki z wynikiem na końcu.
                SolutionContent.Add(content, solution, WindowsClipboard.SetText, null, resultAtTheEnd: false);
            }

            // Wykres odpowiedzi, gdy zadanie ją liczy.
            if (ResponsePlotOf(text) is { } plot)
            {
                // Pod rozwiązaniem.
                content.Controls.Add(plot);
            }
        }

        // Pokazujemy.
        ShowResults(content);
        // Pasek stanu.
        statusLabel.Text = result.Succeeded ? Ui.ElectricalSolved : Ui.ElectricalFailed;
        // Wynik.
        return result.Succeeded;
    }

    /// <summary>Shows the window of the values (the program: a dialog over this window; tests: a fake).</summary>
    // Atrybut: projektant tego nie zapisuje (pokazanie okna wartości).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<CircuitValuesForm, DialogResult> ShowValues { get; set; }

    /// <summary>Shows the value window of a new element (the program: a dialog when the window is visible; tests: a fake).</summary>
    // Atrybut: projektant tego nie zapisuje (pokazanie okna wartości elementu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<PartValueForm, DialogResult> ShowPartValue { get; set; }

    /// <summary>
    /// „Rozwiąż”: first the window with the values of all the elements (R, L, C), then the solution with these values; an
    /// empty field keeps the symbol. False when the window was cancelled or the circuit was not solved.
    /// </summary>
    // Okno wartości, potem rozwiązanie.
    public bool AskValuesAndSolve()
    {
        // Elementy z wartościami (R, L, C) w kolejności rysunku.
        PassivePart[] parts = [.. _editor.Sketch.Parts.Select(part => part.Part).OfType<PassivePart>()];
        // Bez nich: od razu rozwiązanie.
        if (parts.Length == 0)
        {
            // Rozwiązanie.
            return Solve();
        }

        // Okno wartości.
        using var dialog = new CircuitValuesForm(parts, Palette);
        // Anulowane…
        if (ShowValues(dialog) != DialogResult.OK)
        {
            // …bez rozwiązania.
            return false;
        }

        // Każda zmieniona wartość…
        foreach (PassivePart part in parts.Where(part => !dialog.Values[part.Name].Equals(part.Value)))
        {
            // …do rysunku (i tekstu).
            _ = _editor.SetValue(part.Name, dialog.Values[part.Name]);
        }

        // Rozwiązanie.
        return Solve();
    }

    /// <summary>The plot of the response of the task text, or null when the task does not ask for the response.</summary>
    // Wykres odpowiedzi zadania.
    public static ResponsePlotPanel? ResponsePlotOf(string text)
    {
        // Zadanie z odpowiedzią i wyjściem.
        if (CircuitScript.Parse(text, out _) is not { Forcing: not null, Circuit.Output: { } output } task || !task.Questions.HasFlag(CircuitQuestion.Response))
        {
            // Bez wykresu.
            return null;
        }

        // Odpowiedź może się nie dać policzyć (komunikat jest już w krokach).
        try
        {
            // Wykres odpowiedzi.
            return new ResponsePlotPanel(CircuitResponse.Solve(task).Output, output.Label + "(t)");
        }
        // Nie da się: bez wykresu.
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            // Brak.
            return null;
        }
    }

    /// <summary>Writes the PDF of the last solution to the file; false (with a message in the status bar) when it can't.</summary>
    // Zapisuje PDF ostatniego rozwiązania.
    public bool SaveSolutionPdf(string path)
    {
        // Ścieżka musi być podana.
        ArgumentNullException.ThrowIfNull(path);
        // Bez rozwiązania albo bez poprawnego zapisu nic.
        if (LastResult is not { Succeeded: true } result || CircuitScript.Parse(_solvedText ?? TaskText(), out _) is not { } task)
        {
            // Komunikat.
            statusLabel.Text = Ui.ElectricalPdfNothing;
            // Nie zapisano.
            return false;
        }

        // Plik PDF.
        byte[]? bytes = Printing.CircuitPdfExporter.Render(task, result.Solutions, Ui.ElectricalPdfTitle);
        // Zapis może się nie udać.
        try
        {
            // Brak czcionek.
            if (bytes is null)
            {
                // Komunikat.
                statusLabel.Text = Ui.PdfFailed;
                // Nie zapisano.
                return false;
            }

            // Zapis.
            File.WriteAllBytes(path, bytes);
        }
        // Plik zajęty albo brak prawa zapisu.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Komunikat.
            statusLabel.Text = Ui.PdfFailed;
            // Nie zapisano.
            return false;
        }

        // Komunikat.
        statusLabel.Text = Ui.PdfSaved;
        // Zapisano.
        return true;
    }

    /// <summary>The item „Obwód ze zdjęcia…” of the menu „Plik”.</summary>
    // Pozycja menu zdjęcia.
    [Browsable(false)]
    public ToolStripMenuItem PhotoMenuItem => photoMenuItem;

    /// <summary>
    /// Opens the photo window for a circuit (one at a time, ELE-015): the circuit read from the photo is loaded into the text and the
    /// canvas, its uncertain parts are marked, and the user corrects it before „Rozwiąż”.
    /// </summary>
    // Pokazuje okno zdjęcia obwodu (zależności do testów).
    public PhotoForm ShowPhotoWindow(PhotoSettingsStore? store = null, Func<string, IDiagramRecognizer>? recognizerFactory = null)
    {
        // Już otwarte…
        if (_photoWindow is { IsDisposed: false } open)
        {
            // …na wierzch…
            open.Activate();
            // …zwracamy.
            return open;
        }

        // Nowe okno z odczytem obwodu.
        var window = new PhotoForm(Palette, store ?? PhotoSettingsStore.ForCurrentUser(), recognizerFactory, CircuitPhotoReading.Instance);
        // Odczytano obwód: wczytujemy go.
        window.ScriptRecognized += (_, recognized) =>
        {
            // Tylko obwód.
            if (recognized is RecognizedCircuit circuit)
            {
                // Wczytanie.
                OpenRecognized(circuit);
            }
        };
        // Potwierdzenie niepewnego elementu zdejmuje zaznaczenie.
        window.UncertainConfirmed += (_, name) => ConfirmUncertain(name);
        // Po zamknięciu…
        window.FormClosed += (_, _) =>
        {
            // …zapominamy…
            _photoWindow = null;
            // …zwalniamy.
            window.Dispose();
        };
        // Zapamiętujemy.
        _photoWindow = window;
        // Pokazujemy.
        window.Show(this);
        // Zwracamy.
        return window;
    }

    /// <summary>Loads a circuit read from a photo: its text (and so the canvas), the marks of the uncertain parts and the status line.</summary>
    // Wczytuje obwód rozpoznany ze zdjęcia.
    public void OpenRecognized(RecognizedCircuit recognized)
    {
        // Wynik musi być podany.
        ArgumentNullException.ThrowIfNull(recognized);
        // Tekst bez „policz:” (płótno odświeży się samo).
        ScriptText = WithoutAsk(recognized.Script).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);
        // Niepewne elementy.
        ImmutableSortedSet<string> uncertain = recognized.UncertainParts;
        // Zaznaczenie na płótnie.
        circuitCanvas.Marked = uncertain;
        // Odświeżenie płótna.
        circuitCanvas.Invalidate();
        // Komunikat: z niepewnymi albo bez.
        statusLabel.Text = uncertain.IsEmpty ? Ui.ElectricalPhotoLoaded : string.Format(CultureInfo.CurrentCulture, Ui.ElectricalPhotoUncertainFormat, string.Join(", ", uncertain));
    }

    /// <summary>Drops the mark of an uncertain part the user has checked (what „Zatwierdź zaznaczone” of the photo window does).</summary>
    // Zdejmuje zaznaczenie sprawdzonego elementu.
    public void ConfirmUncertain(string? name)
    {
        // Bez nazwy: nic.
        if (name is null)
        {
            // Koniec.
            return;
        }

        // Bez tego elementu.
        circuitCanvas.Marked = circuitCanvas.Marked.Remove(name);
        // Odświeżenie płótna.
        circuitCanvas.Invalidate();
    }

    /// <summary>Loads an example of the menu.</summary>
    // Wczytuje przykład.
    public void LoadExample(string task)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(task);
        // Tekst bez „policz:” (okno zawsze liczy wszystko).
        ScriptText = WithoutAsk(task);
        // Kursor na płótnie.
        circuitCanvas.Focus();
    }

    /// <summary>Prepares the menu of the element: only the items that fit it are visible; false when there is no such part.</summary>
    // Przygotowuje menu elementu.
    public bool OpenPartMenu(string name)
    {
        // Element obwodu o tej nazwie (masa nie ma menu wartości).
        SketchPart? part = _editor.Sketch.Find(name) as SketchPart;
        // Zapamiętujemy element.
        _menuPart = name;
        // Wyjścia tylko dla elementów obwodu.
        outputVoltageMenuItem.Available = outputCurrentMenuItem.Available = part is not null;
        // Wartość dla R, L, C.
        valueMenuItem.Available = part?.Part is PassivePart;
        // Wymuszenie dla źródeł.
        forcingMenuItem.Available = part?.Part is VoltageSourcePart or CurrentSourcePart;
        // Warunek dla C i L.
        initialMenuItem.Available = part?.Part is CapacitorPart or InductorPart;
        // Obrót dla elementów obwodu.
        partRotateMenuItem.Available = part is not null;
        // Jest element.
        return _editor.Sketch.Find(name) is not null;
    }

    /// <summary>Applies a text of the value window to the element: the value, the forcing or the initial value; or a message.</summary>
    // Ustawia wartość, wymuszenie albo warunek z tekstu.
    public bool ApplyPartText(PartValueKind kind, string name, string text, out string? error)
    {
        // Element obwodu.
        if (_editor.Sketch.Find(name) is not SketchPart part)
        {
            // Brak elementu.
            error = null;
            // Nie da się.
            return false;
        }

        // Odczyt tekstu.
        if (!PartValueForm.TryRead(kind, part.Part, text, out RationalFunction? value, out TimeExpr? forcing, out error))
        {
            // Zły tekst.
            return false;
        }

        // Według rodzaju.
        return Apply(kind, name, value, forcing);
    }

    /// <summary>The keys of the history of the drawing: Ctrl+Z undoes, Ctrl+Y and Ctrl+Shift+Z redo; true when handled.</summary>
    // Skróty historii rysunku.
    public bool HandleDrawingKey(Keys keyData)
    {
        // Cofnij.
        if (keyData == (Keys.Control | Keys.Z))
        {
            // Cofamy.
            _editor.Undo();
            // Obsłużony.
            return true;
        }

        // Ponów (dwa skróty).
        if (keyData is (Keys.Control | Keys.Y) or (Keys.Control | Keys.Shift | Keys.Z))
        {
            // Ponawiamy.
            _editor.Redo();
            // Obsłużony.
            return true;
        }

        // Inny klawisz.
        return false;
    }

    /// <inheritdoc/>
    // Ctrl+Enter rozwiązuje.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Na płótnie: historia rysunku (w polu tekstowym zostaje jego Ctrl+Z).
        if (circuitCanvas.Focused && HandleDrawingKey(keyData))
        {
            // Obsłużony.
            return true;
        }

        // Skrót.
        if (keyData == (Keys.Control | Keys.Enter))
        {
            // Wartości i rozwiązanie.
            _ = AskValuesAndSolve();
            // Obsłużony.
            return true;
        }

        // Reszta jak zwykle.
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <inheritdoc/>
    // Motyw po utworzeniu uchwytu.
    protected override void OnHandleCreated(EventArgs e)
    {
        // Baza.
        base.OnHandleCreated(e);
        // Kolory.
        ApplyTheme();
    }

    /// <inheritdoc/>
    // Zwalnia menu elementu (nie jest kontrolką okna).
    protected override void Dispose(bool disposing)
    {
        // Przy jawnym zwalnianiu.
        if (disposing)
        {
            // Menu elementu.
            partMenu.Dispose();
        }

        // Baza.
        base.Dispose(disposing);
    }

    // Kolory okna i paneli.
    private void ApplyTheme()
    {
        // Całe okno.
        Theme.Apply(this, Palette);
        // Obszar zapisu.
        SolutionPanel.Style(canvasArea, Palette);
        // Panel kroków.
        SolutionPanel.Style(workspace.Panel2, Palette);
        // Płótno.
        circuitCanvas.ApplyTheme(Palette);
        // Ikony narzędzi w kolorze tekstu.
        foreach ((ToolStripButton button, CircuitTool tool) in ToolButtons)
        {
            // Stara ikona.
            Image? old = button.Image;
            // Nowa.
            button.Image = CircuitToolIcons.Of(tool, Palette.Text);
            // Stara do zwolnienia.
            old?.Dispose();
        }
    }

    // Pokazuje nową treść panelu kroków.
    private void ShowResults(StackPanel content)
    {
        // Poprzednia treść.
        StackPanel old = _results;
        // Nowa.
        _results = content;
        // Wstrzymujemy układ.
        resultsPanel.SuspendLayout();
        // Bez starej treści.
        resultsPanel.Controls.Clear();
        // Z nową.
        resultsPanel.Controls.Add(content);
        // Stara do zwolnienia.
        old.Dispose();
        // Kolory.
        ApplyTheme();
        // Układ.
        ArrangeResults();
        // Wznawiamy.
        resultsPanel.ResumeLayout();
        // Na górę.
        resultsPanel.AutoScrollPosition = Point.Empty;
    }

    // Układa treść panelu na jego szerokość.
    private void ArrangeResults()
    {
        // Bez treści nic.
        if (!resultsPanel.Controls.Contains(_results))
        {
            // Koniec.
            return;
        }

        // Szerokość.
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        // Układ.
        _results.Arrange(width);
        // Z paskiem przewijania węższy.
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            // Ponowny układ.
            _results.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        // Położenie z przewinięciem.
        _results.Location = new Point(resultsPanel.AutoScrollPosition.X, resultsPanel.AutoScrollPosition.Y);
    }

    // Wszystkie kontrolki potomne.
    private static IEnumerable<Control> Descendants(Control root)
    {
        // Każde dziecko.
        foreach (Control child in root.Controls)
        {
            // Dziecko.
            yield return child;
            // Jego potomkowie.
            foreach (Control nested in Descendants(child))
            {
                // Potomek.
                yield return nested;
            }
        }
    }

    // Zmiana zapisu: poprawny obwód trafia na płótno.
    private void scriptTextBox_TextChanged(object? sender, EventArgs e)
    {
        // Zmiana z rysunku: bez powrotu.
        if (_syncing)
        {
            // Koniec.
            return;
        }

        // Przepisujemy tekst do rysunku.
        _syncing = true;
        // Poprawny zapis daje nowy szkic.
        _ = _editor.LoadText(ScriptText);
        // Koniec przepisywania.
        _syncing = false;
    }

    // Zmiana rysunku: nowy zapis tekstowy.
    private void Editor_Changed(object? sender, EventArgs e)
    {
        // Zmiana z tekstu: bez powrotu.
        if (_syncing)
        {
            // Koniec.
            return;
        }

        // Przepisujemy rysunek do tekstu.
        _syncing = true;
        // Zapis z końcami linii okna.
        ScriptText = WithoutAsk(_editor.Text).Replace("\n", "\r\n", StringComparison.Ordinal);
        // Koniec przepisywania.
        _syncing = false;
    }

    // Przycisk narzędzia.
    private void toolButton_Click(object? sender, EventArgs e)
    {
        // Narzędzie przycisku.
        if (sender is ToolStripButton { Tag: CircuitTool tool })
        {
            // Wybór.
            circuitCanvas.Tool = tool;
            // Klawisze trafiają na płótno.
            _ = circuitCanvas.Focus();
        }
    }

    // Zmiana narzędzia: zaznaczony przycisk.
    private void circuitCanvas_ToolChanged(object? sender, EventArgs e)
    {
        // Każdy przycisk.
        foreach ((ToolStripButton button, CircuitTool tool) in ToolButtons)
        {
            // Zaznaczony, gdy to jego narzędzie.
            button.Checked = tool == circuitCanvas.Tool;
        }
    }

    // Przycisk „Rozwiąż”.
    private void solveButton_Click(object? sender, EventArgs e) => AskValuesAndSolve();

    // Zmiana rozmiaru panelu kroków.
    private void resultsPanel_Resize(object? sender, EventArgs e) => ArrangeResults();

    // Menu „Zmień dział”.
    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    // Menu „Edycja”: dostępność pozycji.
    private void editMenu_DropDownOpening(object? sender, EventArgs e)
    {
        // Cofnij.
        undoMenuItem.Enabled = _editor.CanUndo;
        // Ponów.
        redoMenuItem.Enabled = _editor.CanRedo;
        // Obróć.
        rotateMenuItem.Enabled = !_editor.SelectedElements.IsEmpty;
        // Usuń.
        deleteMenuItem.Enabled = !_editor.SelectedElements.IsEmpty || !_editor.SelectedWires.IsEmpty;
    }

    // Menu „Cofnij”.
    private void undoMenuItem_Click(object? sender, EventArgs e) => _editor.Undo();

    // Menu „Ponów”.
    private void redoMenuItem_Click(object? sender, EventArgs e) => _editor.Redo();

    // Menu „Obróć zaznaczone”.
    private void rotateMenuItem_Click(object? sender, EventArgs e) => _editor.RotateSelection();

    // Menu „Usuń zaznaczone”.
    private void deleteMenuItem_Click(object? sender, EventArgs e) => _editor.DeleteSelection();

    // Ustawia odczytaną wartość w edytorze.
    private bool Apply(PartValueKind kind, string name, RationalFunction? value, TimeExpr? forcing) => kind switch
    {
        // Wartość elementu.
        PartValueKind.Value => (value ?? SymbolOf(name)) is { } given && _editor.SetValue(name, given),
        // Wymuszenie.
        PartValueKind.Forcing => _editor.SetForcing(name, forcing),
        // Warunek początkowy.
        _ => _editor.SetInitialValue(name, value),
    };

    // Symbol z nazwy elementu (puste pole wartości przywraca symbol), albo null.
    private static RationalFunction? SymbolOf(string name) => Symbol.TryCreate(name, out Symbol? symbol, out _) ? RationalFunction.Of(symbol) : null;

    // Otwiera okno wartości dla elementu z menu.
    private void EditPart(PartValueKind kind)
    {
        // Element z menu.
        if (_menuPart is null || _editor.Sketch.Find(_menuPart) is not SketchPart part)
        {
            // Koniec.
            return;
        }

        // Bieżący tekst według rodzaju.
        string text = kind switch
        {
            // Wartość.
            PartValueKind.Value => part.Part is PassivePart passive ? PartValueForm.TextOf(passive.Value) : string.Empty,
            // Wymuszenie.
            PartValueKind.Forcing => _editor.Sketch.Forcing?.ToString() ?? string.Empty,
            // Warunek.
            _ => PartValueForm.TextOf(_editor.Sketch.InitialValues.GetValueOrDefault(part.Name)),
        };
        // Okno wartości.
        using PartValueForm dialog = new(kind, part.Part, text, Palette);
        // Zatwierdzone.
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // Ustawiamy.
            _ = Apply(kind, part.Name, dialog.Value, dialog.Forcing);
        }
    }

    /// <summary>Shows or hides the text of the circuit (hidden by default; menu Widok → „Zapis tekstowy”).</summary>
    // Pokazuje albo ukrywa zapis tekstowy.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ScriptVisible
    {
        // Odczyt.
        get => scriptViewMenuItem.Checked;
        // Zapis: zaznaczenie pozycji menu.
        set => scriptViewMenuItem.Checked = value;
    }

    // Menu Widok → „Zapis tekstowy”: pole, etykieta i podpowiedź.
    private void scriptViewMenuItem_CheckedChanged(object? sender, EventArgs e)
    {
        // Stan pozycji.
        bool shown = scriptViewMenuItem.Checked;
        // Pole zapisu.
        scriptTextBox.Visible = shown;
        // Etykieta.
        scriptLabel.Visible = shown;
        // Podpowiedź.
        hintLabel.Visible = shown;
        // Płótno: górna część nad zapisem albo całe miejsce.
        circuitCanvas.Dock = shown ? DockStyle.Top : DockStyle.Fill;
        // Kolejność dokowania: pod paskiem elementów albo na końcu (wypełnia resztę).
        canvasArea.Controls.SetChildIndex(circuitCanvas, shown ? canvasArea.Controls.Count - 2 : 0);
    }

    // Nowy element R, L albo C: okno wartości (nieobowiązkowej) z jednostką.
    private void circuitCanvas_PartPlaced(object? sender, PartPlacedEventArgs e)
    {
        // Tylko elementy z wartością.
        if (_editor.Sketch.Find(e.Element) is not SketchPart { Part: PassivePart passive })
        {
            // Koniec.
            return;
        }

        // Okno wartości z pustym polem.
        using PartValueForm dialog = new(PartValueKind.Value, passive, string.Empty, Palette);
        // Zatwierdzone z liczbą: ustawiamy (puste zostawia symbol).
        if (ShowPartValue(dialog) == DialogResult.OK && dialog.Value is { } value)
        {
            // Wartość elementu.
            _ = Apply(PartValueKind.Value, e.Element, value, null);
        }
    }

    // Prawy przycisk na elemencie: menu.
    private void circuitCanvas_PartMenuRequested(object? sender, PartMenuEventArgs e)
    {
        // Menu dla elementu.
        if (OpenPartMenu(e.Element))
        {
            // Pokazujemy przy myszy.
            partMenu.Show(circuitCanvas, e.Location);
        }
    }

    // Menu elementu: napięcie wyjściowe.
    private void outputVoltageMenuItem_Click(object? sender, EventArgs e)
    {
        // Element z menu.
        if (_menuPart is not null)
        {
            // Wyjście.
            _editor.SetOutput(CircuitOutput.VoltageOf(_menuPart));
        }
    }

    // Menu elementu: prąd wyjściowy.
    private void outputCurrentMenuItem_Click(object? sender, EventArgs e)
    {
        // Element z menu.
        if (_menuPart is not null)
        {
            // Wyjście.
            _editor.SetOutput(CircuitOutput.CurrentOf(_menuPart));
        }
    }

    // Menu elementu: wartość.
    private void valueMenuItem_Click(object? sender, EventArgs e) => EditPart(PartValueKind.Value);

    // Menu elementu: wymuszenie.
    private void forcingMenuItem_Click(object? sender, EventArgs e) => EditPart(PartValueKind.Forcing);

    // Menu elementu: warunek początkowy.
    private void initialMenuItem_Click(object? sender, EventArgs e) => EditPart(PartValueKind.InitialValue);

    // Menu elementu: obrót.
    private void partRotateMenuItem_Click(object? sender, EventArgs e) => _editor.RotateSelection();

    // Menu elementu: usunięcie.
    private void partDeleteMenuItem_Click(object? sender, EventArgs e) => _editor.DeleteSelection();

    // Menu „Zapisz rozwiązanie jako PDF…”.
    // Menu „Obwód ze zdjęcia…”.
    private void photoMenuItem_Click(object? sender, EventArgs e) => ShowPhotoWindow();

    // Menu „Zapisz PDF”.
    private void savePdfMenuItem_Click(object? sender, EventArgs e)
    {
        // Bez rozwiązania: komunikat.
        if (LastResult is not { Succeeded: true })
        {
            // Komunikat.
            statusLabel.Text = Ui.ElectricalPdfNothing;
            // Koniec.
            return;
        }

        // Okno zapisu.
        using SaveFileDialog dialog = new() { Title = Ui.PdfTitle, Filter = Ui.PdfFilter, DefaultExt = "pdf", AddExtension = true, OverwritePrompt = true };
        // Wybrany plik.
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // Zapis.
            _ = SaveSolutionPdf(dialog.FileName);
        }
    }

    // Menu „Zakończ”.
    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    // Menu „Przykłady”: zadanie z menu.
    private void exampleMenuItem_Click(object? sender, EventArgs e)
    {
        // Przykład klikniętej pozycji.
        if (Examples.FirstOrDefault(example => example.Item == sender) is { Item: not null } example)
        {
            // Wczytujemy i rozwiązujemy.
            LoadExample(example.Task);
            // Rozwiązanie.
            _ = Solve();
        }
    }
}
