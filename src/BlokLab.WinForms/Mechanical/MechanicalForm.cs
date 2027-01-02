// Biblioteki: projektant, wzory, rysunek, dział mechaniczny, rozwiązania i kontrolki.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using BlokLab.Algebra.Display;
using BlokLab.Editing.Circuits;
using BlokLab.Editing.Mechanics;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu mechanicznego.
namespace BlokLab.WinForms.Mechanical;

/// <summary>
/// The window of the section „Układy mechaniczne” (MEC-011): the drawing of the system, its notation, „Rozwiąż” (Ctrl+Enter), the
/// steps with the result, the plot of the response, the menu „Przykłady” with the tasks of the notebook and „Zmień dział”.
/// </summary>
// Okno działu mechanicznego (dziedziczy po wspólnej powłoce działu).
public partial class MechanicalForm : SectionShell
{
    // Typ zadania.
    private readonly MechanicalTaskType _type = new();

    // Panel wyników.
    private StackPanel _results = new();

    // Zapis rozwiązanego zadania (dla PDF).
    private string? _solvedText;

    // Element pod menu na rysunku.
    private string? _menuPart;

    /// <summary>Creates the window in the theme of the system.</summary>
    // Konstruktor domyślny (dla projektanta).
    public MechanicalForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>Creates the window in the given theme, with the first task of the notebook.</summary>
    // Konstruktor z paletą.
    public MechanicalForm(ThemePalette palette)
    {
        // Paleta musi być podana.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Paleta.
        Palette = palette;
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka zapisu.
        scriptTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Kolory.
        ApplyTheme();
        // Pierwszy przykład.
        ScriptText = Ui.MechanicalExample1Task;
        // Fokus w polu zapisu.
        ActiveControl = scriptTextBox;
    }

    /// <summary>The palette of the window.</summary>
    // Paleta.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; }

    /// <summary>The notation of the system.</summary>
    // Zapis układu.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ScriptText
    {
        // Odczyt.
        get => scriptTextBox.Text;
        // Zapis.
        set => scriptTextBox.Text = value;
    }

    /// <summary>The drawing canvas.</summary>
    // Płótno.
    [Browsable(false)]
    public MechanicalCanvas Canvas => mechanicalCanvas;

    /// <summary>The examples of the menu with their tasks.</summary>
    // Przykłady z menu.
    [Browsable(false)]
    public IReadOnlyList<(ToolStripMenuItem Item, string Task)> Examples =>
    [
        // Zadanie 18.
        (example1MenuItem, Ui.MechanicalExample1Task),
        // Zadanie 18: odpowiedź.
        (example2MenuItem, Ui.MechanicalExample2Task),
        // Zestaw, zadanie 1.
        (example3MenuItem, Ui.MechanicalExample3Task),
        // Zestaw, zadanie 6.
        (example4MenuItem, Ui.MechanicalExample4Task),
        // Zadanie 15 cd.
        (example5MenuItem, Ui.MechanicalExample5Task),
        // Zadanie 3: dwie masy.
        (example6MenuItem, Ui.MechanicalExample6Task),
        // Kolokwium, zadanie 1.
        (example7MenuItem, Ui.MechanicalExample7Task),
        // Kolokwium, zadanie 2.
        (example8MenuItem, Ui.MechanicalExample8Task),
        // Zadanie 3 TMS.
        (example9MenuItem, Ui.MechanicalExample9Task),
        // Zestaw, zadanie 7.
        (example10MenuItem, Ui.MechanicalExample10Task),
    ];

    /// <summary>The last result of „Rozwiąż”.</summary>
    // Ostatni wynik.
    [Browsable(false)]
    public TaskResult? LastResult { get; private set; }

    /// <summary>The text of the status bar.</summary>
    // Pasek stanu.
    [Browsable(false)]
    public string Status => statusLabel.Text ?? string.Empty;

    /// <summary>The texts of the steps shown.</summary>
    // Teksty kroków.
    [Browsable(false)]
    public IEnumerable<string> StepTexts => Descendants(resultsPanel).Select(control => control switch
    {
        // Wzór jako tekst.
        MathView { Node: { } node } => TextFormatter.Format(node),
        // Inne kontrolki: ich napis.
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>The plot of the response, or null when the task has no forcing or no response is asked.</summary>
    // Wykres odpowiedzi.
    public static ResponsePlotPanel? ResponsePlotOf(string text)
    {
        // Zadanie z wymuszeniem i pytaniem o odpowiedź.
        if (MechanicalScript.Parse(text, out _) is not { Forcing: not null } task || !task.Questions.HasFlag(MechanicalQuestion.Response))
        {
            // Brak wykresu.
            return null;
        }

        // Próba.
        try
        {
            // Wykres pierwszego wyjścia.
            return new ResponsePlotPanel(MechanicalResponse.Solve(task).Output, TextFormatter.Format(Engine.Laplace.Equations.LinearOde.SymbolOf(task.System.Output!.Label)) + "(t)");
        }
        // Odpowiedzi nie da się policzyć.
        catch (ArgumentException)
        {
            // Brak wykresu.
            return null;
        }
    }

    /// <summary>Solves the task of the notation and shows the steps; true when it is solved.</summary>
    // Rozwiązuje zadanie.
    public bool Solve()
    {
        // Tekst zadania.
        string text = ScriptText;
        // Wynik.
        TaskResult result = _type.Solve(text);
        // Zapamiętujemy.
        LastResult = result;
        // Zapis rozwiązanego zadania.
        _solvedText = result.Succeeded ? text : null;
        // Panel treści.
        StackPanel content = new() { AccessibleName = Ui.MechanicalSolution, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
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
            // Każde rozwiązanie.
            foreach (Solution solution in result.Solutions)
            {
                // Kroki.
                SolutionContent.Add(content, solution, WindowsClipboard.SetText, null, resultAtTheEnd: false);
            }

            // Wykres odpowiedzi.
            if (ResponsePlotOf(text) is { } plot)
            {
                // Dodajemy.
                content.Controls.Add(plot);
            }
        }

        // Pokazujemy.
        ShowResults(content);
        // Stan.
        statusLabel.Text = result.Succeeded ? Ui.MechanicalSolved : Ui.MechanicalFailed;
        // Wynik.
        return result.Succeeded;
    }

    /// <summary>Writes the PDF of the last solution to the file; false (with a message in the status bar) when it can't.</summary>
    // Zapisuje PDF ostatniego rozwiązania.
    public bool SaveSolutionPdf(string path)
    {
        // Ścieżka musi być podana.
        ArgumentNullException.ThrowIfNull(path);
        // Bez rozwiązania albo bez poprawnego zapisu nic.
        if (LastResult is not { Succeeded: true } result || MechanicalScript.Parse(_solvedText ?? ScriptText, out _) is not { } task)
        {
            // Komunikat.
            statusLabel.Text = Ui.MechanicalPdfNothing;
            // Nie zapisano.
            return false;
        }

        // Plik PDF.
        byte[]? bytes = Printing.MechanicalPdfExporter.Render(task, result.Solutions, Ui.MechanicalPdfTitle);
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

    /// <summary>The part the menu on the drawing speaks about (after a right click on it), or null.</summary>
    // Element menu na rysunku.
    [Browsable(false)]
    public string? MenuPart => _menuPart;

    /// <summary>The menu of a part on the drawing.</summary>
    // Menu elementu.
    [Browsable(false)]
    public ContextMenuStrip PartMenu => partMenu;

    /// <summary>The bar of the parts.</summary>
    // Pasek elementów.
    [Browsable(false)]
    public ToolStrip PartsBar => partsToolStrip;

    /// <summary>Adds a mass (kind <see cref="MechanicalNotation.Mass"/>), a spring or a damper to the notation; the name of the new part.</summary>
    // Dodaje element do zapisu.
    public string InsertPart(char kind, string first, string? second, string? value)
    {
        // Nowy zapis.
        ScriptText = MechanicalNotation.AddPart(ScriptText, kind, first, second, value, out string name);
        // Stan.
        AfterEdit(string.Format(CultureInfo.CurrentCulture, Ui.MechanicalAddedFormat, name));
        // Nazwa.
        return name;
    }

    /// <summary>Sets the value of a part (empty: the symbol of its name).</summary>
    // Zmienia wartość elementu.
    public void ChangeValue(string name, string? value)
    {
        // Nowy zapis.
        ScriptText = MechanicalNotation.SetValue(ScriptText, name, value);
        // Stan.
        AfterEdit(string.Format(CultureInfo.CurrentCulture, Ui.MechanicalValueChangedFormat, name));
    }

    /// <summary>Removes a part from the notation and the drawing.</summary>
    // Usuwa element.
    public void DeletePart(string name)
    {
        // Nowy zapis.
        ScriptText = MechanicalNotation.Remove(ScriptText, name);
        // Stan.
        AfterEdit(string.Format(CultureInfo.CurrentCulture, Ui.MechanicalRemovedFormat, name));
    }

    /// <summary>Sets the input of the system („x”, „v(u)”, „F(h)”).</summary>
    // Ustawia wejście.
    public void SetInput(string notation)
    {
        // Nowy zapis.
        ScriptText = MechanicalNotation.SetInput(ScriptText, notation);
        // Stan.
        AfterEdit(Ui.MechanicalReady);
    }

    /// <summary>Sets the output of the system („y”, „v(h)”, „φ(y, l)”, „F(k)”).</summary>
    // Ustawia wyjście.
    public void SetOutput(string notation)
    {
        // Nowy zapis.
        ScriptText = MechanicalNotation.SetOutput(ScriptText, notation);
        // Stan.
        AfterEdit(Ui.MechanicalReady);
    }

    /// <summary>Opens the menu of the part under the point of the canvas; false when no part is there.</summary>
    // Otwiera menu elementu pod punktem płótna.
    public bool OpenPartMenu(Point location, bool show = true)
    {
        // Rysunek.
        if (mechanicalCanvas.Drawing is not { } layout)
        {
            // Brak.
            return false;
        }

        // Skala rysunku.
        float scale = mechanicalCanvas.DrawingScale;
        // Element pod punktem (w jednostkach rysunku).
        _menuPart = layout.PartAt(new LayoutPoint((int)(location.X / scale), (int)(location.Y / scale)));
        // Brak elementu.
        if (_menuPart is null)
        {
            // Nic.
            return false;
        }

        // Pokazujemy menu.
        if (show)
        {
            // Menu przy kursorze.
            partMenu.Show(mechanicalCanvas, location);
        }

        // Jest element.
        return true;
    }

    /// <summary>Applies a closed window of a part to the notation: adds the part, sets the value, the input or the output.</summary>
    // Stosuje okno elementu.
    public void Apply(MechanicalPartForm window)
    {
        // Okno musi być podane.
        ArgumentNullException.ThrowIfNull(window);
        // Według rodzaju.
        switch (window.Kind)
        {
            // Masa.
            case MechanicalPartKind.Mass:
                // Dodajemy.
                _ = InsertPart(MechanicalNotation.Mass, window.First, null, window.ValueText);
                // Koniec.
                break;
            // Sprężyna.
            case MechanicalPartKind.Spring:
                // Dodajemy.
                _ = InsertPart(MechanicalNotation.Spring, window.First, window.Second, window.ValueText);
                // Koniec.
                break;
            // Tłumik.
            case MechanicalPartKind.Damper:
                // Dodajemy.
                _ = InsertPart(MechanicalNotation.Damper, window.First, window.Second, window.ValueText);
                // Koniec.
                break;
            // Wejście.
            case MechanicalPartKind.Input:
                // Ustawiamy.
                SetInput(window.Notation);
                // Koniec.
                break;
            // Wyjście.
            case MechanicalPartKind.Output:
                // Ustawiamy.
                SetOutput(window.Notation);
                // Koniec.
                break;
            // Wartość.
            default:
                // Zmieniamy.
                ChangeValue(window.PartName, window.ValueText);
                // Koniec.
                break;
        }
    }

    /// <summary>The window of a part of the kind for the current notation (for a new part with its first free name).</summary>
    // Okno elementu dla bieżącego zapisu.
    public MechanicalPartForm PartWindow(MechanicalPartKind kind, string? part = null)
    {
        // Nazwa: nowa, istniejąca albo brak.
        string name = kind switch
        {
            // Nowa masa.
            MechanicalPartKind.Mass => MechanicalNotation.FreeName(ScriptText, MechanicalNotation.Mass),
            // Nowa sprężyna.
            MechanicalPartKind.Spring => MechanicalNotation.FreeName(ScriptText, MechanicalNotation.Spring),
            // Nowy tłumik.
            MechanicalPartKind.Damper => MechanicalNotation.FreeName(ScriptText, MechanicalNotation.Damper),
            // Istniejący element.
            MechanicalPartKind.Value => part ?? string.Empty,
            // Wejście i wyjście.
            _ => string.Empty,
        };
        // Okno.
        return new MechanicalPartForm(kind, name, MechanicalNotation.Points(ScriptText), MechanicalNotation.PartNames(ScriptText), kind == MechanicalPartKind.Value ? MechanicalNotation.ValueOf(ScriptText, name) : string.Empty, Palette);
    }

    /// <summary>Loads the task of an example.</summary>
    // Wczytuje przykład.
    public void LoadExample(string task)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Zapis.
        ScriptText = task;
    }

    /// <inheritdoc/>
    // Skróty klawiszowe okna.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Ctrl+Enter: rozwiąż.
        if (keyData == (Keys.Control | Keys.Enter))
        {
            // Rozwiązanie.
            _ = Solve();
            // Obsłużone.
            return true;
        }

        // Inne klawisze.
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <inheritdoc/>
    // Po utworzeniu uchwytu: kolory.
    protected override void OnHandleCreated(EventArgs e)
    {
        // Bazowa obsługa.
        base.OnHandleCreated(e);
        // Kolory.
        ApplyTheme();
    }

    // Kolory motywu.
    private void ApplyTheme()
    {
        // Całe okno.
        Theme.Apply(this, Palette);
        // Lewa część.
        SolutionPanel.Style(canvasArea, Palette);
        // Prawa część.
        SolutionPanel.Style(workspace.Panel2, Palette);
        // Płótno.
        mechanicalCanvas.ApplyTheme(Palette);
    }

    // Pokazuje nowy panel wyników.
    private void ShowResults(StackPanel content)
    {
        // Stary panel.
        StackPanel old = _results;
        // Nowy.
        _results = content;
        // Wstrzymanie układu.
        resultsPanel.SuspendLayout();
        // Czyścimy.
        resultsPanel.Controls.Clear();
        // Dodajemy.
        resultsPanel.Controls.Add(content);
        // Zwalniamy stary.
        old.Dispose();
        // Kolory.
        ApplyTheme();
        // Układ.
        ArrangeResults();
        // Wznowienie.
        resultsPanel.ResumeLayout();
        // Na górę.
        resultsPanel.AutoScrollPosition = Point.Empty;
    }

    // Układa wyniki na szerokość panelu.
    private void ArrangeResults()
    {
        // Brak wyników.
        if (!resultsPanel.Controls.Contains(_results))
        {
            // Nic.
            return;
        }

        // Szerokość.
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        // Układ.
        _results.Arrange(width);
        // Miejsce na pasek przewijania.
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            // Węższy układ.
            _results.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        // Położenie.
        _results.Location = new Point(resultsPanel.AutoScrollPosition.X, resultsPanel.AutoScrollPosition.Y);
    }

    // Po zmianie zapisu: stan albo brak w zapisie.
    private void AfterEdit(string done)
    {
        // Poprawny zapis albo pierwszy błąd.
        statusLabel.Text = MechanicalScript.Parse(ScriptText, out ImmutableArray<MechanicalScriptError> errors) is not null || errors.IsEmpty
            // Gotowe.
            ? done
            // Czego brakuje.
            : string.Format(CultureInfo.CurrentCulture, Ui.MechanicalNotationProblemFormat, errors[0].Message);
    }

    // Pokazuje okno elementu i stosuje wynik.
    private void ShowPartWindow(MechanicalPartKind kind, string? part = null)
    {
        // Okno.
        using MechanicalPartForm window = PartWindow(kind, part);
        // Zatwierdzone.
        if (window.ShowDialog(this) == DialogResult.OK)
        {
            // Stosujemy.
            Apply(window);
        }
    }

    // Wszystkie kontrolki w głąb.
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

    // Zmiana zapisu: nowy rysunek.
    private void scriptTextBox_TextChanged(object? sender, EventArgs e)
    {
        // Poprawny zapis: rysunek; inaczej zostaje poprzedni.
        if (MechanicalScript.Parse(ScriptText, out _) is { } task)
        {
            // Rysunek.
            mechanicalCanvas.Drawing = MechanicalLayout.Of(task.System);
        }
    }

    // Przycisk: masa.
    private void massToolButton_Click(object? sender, EventArgs e) => ShowPartWindow(MechanicalPartKind.Mass);

    // Przycisk: sprężyna.
    private void springToolButton_Click(object? sender, EventArgs e) => ShowPartWindow(MechanicalPartKind.Spring);

    // Przycisk: tłumik.
    private void damperToolButton_Click(object? sender, EventArgs e) => ShowPartWindow(MechanicalPartKind.Damper);

    // Przycisk: wejście.
    private void inputToolButton_Click(object? sender, EventArgs e) => ShowPartWindow(MechanicalPartKind.Input);

    // Przycisk: wyjście.
    private void outputToolButton_Click(object? sender, EventArgs e) => ShowPartWindow(MechanicalPartKind.Output);

    // Prawy przycisk na rysunku: menu elementu.
    private void mechanicalCanvas_MouseUp(object? sender, MouseEventArgs e)
    {
        // Tylko prawy przycisk.
        if (e.Button == MouseButtons.Right)
        {
            // Menu elementu pod kursorem.
            _ = OpenPartMenu(e.Location);
        }
    }

    // Menu: zmiana wartości.
    private void partValueMenuItem_Click(object? sender, EventArgs e)
    {
        // Element menu.
        if (_menuPart is { } part)
        {
            // Okno wartości.
            ShowPartWindow(MechanicalPartKind.Value, part);
        }
    }

    // Menu: usunięcie.
    private void partDeleteMenuItem_Click(object? sender, EventArgs e)
    {
        // Element menu.
        if (_menuPart is { } part)
        {
            // Usuwamy.
            DeletePart(part);
        }
    }

    // Przycisk Rozwiąż.
    private void solveButton_Click(object? sender, EventArgs e) => Solve();

    // Zmiana rozmiaru panelu wyników.
    private void resultsPanel_Resize(object? sender, EventArgs e) => ArrangeResults();

    // Zmiana działu.
    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    // Menu „Zapisz rozwiązanie jako PDF…”.
    private void savePdfMenuItem_Click(object? sender, EventArgs e)
    {
        // Bez rozwiązania: komunikat.
        if (LastResult is not { Succeeded: true })
        {
            // Komunikat.
            statusLabel.Text = Ui.MechanicalPdfNothing;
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

    // Zamknięcie okna.
    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    // Wybór przykładu.
    private void exampleMenuItem_Click(object? sender, EventArgs e)
    {
        // Przykład z menu.
        if (Examples.FirstOrDefault(example => example.Item == sender) is { Item: not null } example)
        {
            // Wczytujemy.
            LoadExample(example.Task);
            // Rozwiązujemy.
            _ = Solve();
        }
    }
}
