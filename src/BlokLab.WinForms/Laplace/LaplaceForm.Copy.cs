// Biblioteki: atrybuty projektanta, rozwiązania i drukowanie.
using System.ComponentModel;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Printing;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Edit → Copy solution (Unicode and MathML, or LaTeX), Copy plot (a picture); File → Print and Print preview (LDZ-019).
public partial class LaplaceForm
{
    /// <summary>The size of the copied plot in pixels.</summary>
    // Rozmiar obrazu wykresu.
    public static readonly Size CopiedPlotSize = new(1000, 560);

    /// <summary>Puts data on the clipboard (the program: the Windows clipboard; tests: a fake); false when it is busy.</summary>
    // Atrybut: projektant tego nie zapisuje (schowek na dane).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<IDataObject, bool> CopyData { get; set; } = WindowsClipboard.SetData;

    /// <summary>The solution shown now: the classical method, the equation, the system or the original; null without one.</summary>
    // Atrybut: projektant tego nie pokazuje (bieżące rozwiązanie).
    [Browsable(false)]
    public Solution? ShownSolution => LastClassical ?? LastSolution?.Solution ?? LastSystem ?? LastOriginal;

    /// <summary>Edit → Kopiuj rozwiązanie: the steps as Unicode text and MathML (Word pastes the formulas as equations).</summary>
    // Kopiuje rozwiązanie (tekst i MathML).
    public bool CopySolution() => ShownSolution is { } solution
        ? Copied(CopyData(SolutionCopy.Data(solution)), Ui.LaplaceStatusCopiedSolution)
        : Nothing(Ui.LaplaceCopyNothing);

    /// <summary>Edit → Kopiuj rozwiązanie jako LaTeX: every formula in display math, the result framed.</summary>
    // Kopiuje rozwiązanie w LaTeX.
    public bool CopyLatex() => ShownSolution is { } solution
        ? Copied(CopyToClipboard(SolutionCopy.Latex(solution)), Ui.LaplaceStatusCopiedLatex)
        : Nothing(Ui.LaplaceCopyNothing);

    /// <summary>Edit → Kopiuj wykres: the plot of the solved equation or system as a picture (<see cref="CopiedPlotSize"/>).</summary>
    // Kopiuje wykres jako obraz.
    public bool CopyPlot()
    {
        // Okno wykresu (niepokazane) albo brak…
        using SolutionPlotForm? plot = PlotWindow();
        // Brak…
        if (plot is null)
        {
            // …komunikat.
            return Nothing(Ui.LaplaceCopyPlotNothing);
        }

        // Rozmiar okna, żeby wykres miał wielkość obrazu.
        plot.ClientSize = CopiedPlotSize;
        // Układ kontrolek.
        plot.PerformLayout();
        // Obraz.
        using var picture = new Bitmap(Math.Max(1, plot.Chart.Width), Math.Max(1, plot.Chart.Height));
        // Wykres na obraz.
        plot.Chart.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
        // Dane z obrazem.
        var data = new DataObject();
        // Obraz (kopia, bo ten zwolnimy).
        data.SetData(DataFormats.Bitmap, true, new Bitmap(picture));
        // Do schowka.
        return Copied(CopyData(data), Ui.LaplaceStatusCopiedPlot);
    }

    // Okno wykresu dla bieżącego rozwiązania (bez pokazywania), albo null.
    private SolutionPlotForm? PlotWindow() => LastSolution is { } solution && _plotEquation is { } equation
        ? new SolutionPlotForm(Palette, equation, _plotConditions, solution)
        : LastSystem is not null && !_systemOriginals.IsEmpty ? new SolutionPlotForm(Palette, _systemOriginals) : null;

    // Komunikat po kopiowaniu.
    private bool Copied(bool done, string message)
    {
        // Pasek stanu: udało się albo schowek zajęty.
        statusLabel.Text = done ? message : Ui.CopyFailedWindows;
        // Wynik.
        return done;
    }

    // Komunikat, że nie ma czego kopiować.
    private bool Nothing(string message)
    {
        // Pasek stanu.
        statusLabel.Text = message;
        // Porażka.
        return false;
    }

    /// <summary>
    /// The printout of the tasks (File → Drukuj, Podgląd wydruku): the same pages as the PDF of the set; null with a message
    /// when there is no task.
    /// </summary>
    // Dokument wydruku zadań.
    public SolutionPrintDocument? CreatePrintDocument()
    {
        // Rozwiązane zadania.
        IReadOnlyList<Engine.Laplace.Notation.SolvedSetTask> tasks = SolvedTasks();
        // Brak…
        if (tasks.Count == 0)
        {
            // …komunikat.
            statusLabel.Text = Ui.LaplacePdfNothing;
            // Nic.
            return null;
        }

        // Dokument z pozycjami jak w PDF.
        return new SolutionPrintDocument(TaskSetPrintModel.Build(tasks, resultsOnly: false), Ui.LaplacePrintDocumentName);
    }

    // Podgląd wydruku.
    private void ShowPrintPreview()
    {
        // Dokument (using zwolni go).
        using SolutionPrintDocument? document = CreatePrintDocument();
        // Brak…
        if (document is null)
        {
            // …koniec.
            return;
        }

        // Okno podglądu.
        using var preview = new PrintPreviewDialog { Document = document, Text = Ui.PrintPreviewTitle, WindowState = FormWindowState.Maximized };
        // Pokazujemy.
        preview.ShowDialog(this);
    }

    // Drukowanie.
    private void PrintTasks()
    {
        // Dokument.
        using SolutionPrintDocument? document = CreatePrintDocument();
        // Brak…
        if (document is null)
        {
            // …koniec.
            return;
        }

        // Okno drukarki.
        using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
        // Zatwierdzono…
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // …drukujemy.
            document.Print();
        }
    }

    // Poziom szczegółowości kroków (LDZ-020).
    private DetailLevel _detail = DetailLevel.Normal;

    /// <summary>
    /// How many steps are shown (LDZ-020): „Krótko”, „Jak na zajęciach” (the default) or „Bardzo szczegółowo”; a change solves
    /// the shown task again (the result stays the same) and is remembered with the window settings; the PDF uses it too.
    /// </summary>
    // Atrybut: projektant tego nie zapisuje (szczegółowość kroków).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DetailLevel Detail
    {
        // Bieżący poziom.
        get => _detail;
        // Nowy poziom…
        set
        {
            // …zapamiętany…
            _detail = value;
            // …zaznaczenie w przełączniku…
            ShowDetail();
            // …rozwiązane zadanie (nie metoda klasyczna) rozwiązujemy jeszcze raz.
            if (LastClassical is null && (LastSolution is not null || LastOriginal is not null))
            {
                // Ponownie.
                Solve();
            }
        }
    }

    /// <summary>The switch of the level in the status bar.</summary>
    // Atrybut: projektant tego nie zapisuje (przełącznik).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolStripDropDownButton DetailSwitch => detailDropDown;

    // Napis przełącznika i zaznaczony poziom.
    private void ShowDetail()
    {
        // Zaznaczenia.
        (detailBriefMenuItem.Checked, detailNormalMenuItem.Checked, detailDetailedMenuItem.Checked) = (_detail == DetailLevel.Brief, _detail == DetailLevel.Normal, _detail == DetailLevel.Detailed);
        // Napis z nazwą poziomu.
        detailDropDown.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.LaplaceDetailFormat, _detail switch
        {
            // Krótko.
            DetailLevel.Brief => Ui.LaplaceDetailBrief,
            // Bardzo szczegółowo.
            DetailLevel.Detailed => Ui.LaplaceDetailDetailed,
            // Jak na zajęciach.
            _ => Ui.LaplaceDetailNormal,
        });
    }

    // Wybór poziomu w przełączniku: poziom według klikniętej pozycji.
    private void detailMenuItem_Click(object? sender, EventArgs e) => Detail = sender == detailBriefMenuItem ? DetailLevel.Brief : sender == detailDetailedMenuItem ? DetailLevel.Detailed : DetailLevel.Normal;

    // Postać wyniku (LDZ-021).
    private ResultDisplay _resultForm = ResultDisplay.Default;
    // Wynik bez zmienionej postaci.
    private MathNode? _rawResult;

    /// <summary>
    /// The form of the result above the steps (Widok → Postać wyniku, LDZ-021): fractions or decimals, no note, „·1(t)” or
    /// „t ≥ 0”; a change redraws only the result, the solution stays.
    /// </summary>
    // Atrybut: projektant tego nie zapisuje (postać wyniku).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ResultDisplay ResultForm
    {
        // Bieżąca postać.
        get => _resultForm;
        // Nowa postać…
        set
        {
            // …nie null…
            _resultForm = value ?? throw new ArgumentNullException(nameof(value));
            // …zaznaczenia w menu…
            ShowResultForm();
            // …wynik w nowej postaci (bez nowego rozwiązania).
            ShowResultBar(_rawResult);
        }
    }

    /// <summary>The submenu Widok → Postać wyniku.</summary>
    // Atrybut: projektant tego nie zapisuje (podmenu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolStripMenuItem ResultFormMenu => resultFormMenuItem;

    // Zaznaczenia w podmenu postaci wyniku.
    private void ShowResultForm()
    {
        // Ułamki.
        (fractionsMenuItem.Checked, decimalsMenuItem.Checked) = (_resultForm.Numbers == ResultNumbers.Fractions, _resultForm.Numbers == ResultNumbers.Decimals);
        // Dopisek.
        (plainResultMenuItem.Checked, stepResultMenuItem.Checked, positiveTimeMenuItem.Checked) = (_resultForm.Domain == ResultDomain.Plain, _resultForm.Domain == ResultDomain.WithStep, _resultForm.Domain == ResultDomain.ForPositiveTime);
    }

    // Kliknięcie pozycji postaci wyniku.
    private void resultFormMenuItem_Click(object? sender, EventArgs e)
    {
        // Liczby: według ułamków albo bez zmian.
        ResultNumbers numbers = sender == fractionsMenuItem ? ResultNumbers.Fractions : sender == decimalsMenuItem ? ResultNumbers.Decimals : _resultForm.Numbers;
        // Dopisek: według pozycji albo bez zmian.
        ResultDomain domain = sender == plainResultMenuItem ? ResultDomain.Plain : sender == stepResultMenuItem ? ResultDomain.WithStep : sender == positiveTimeMenuItem ? ResultDomain.ForPositiveTime : _resultForm.Domain;
        // Nowa postać.
        ResultForm = _resultForm with { Numbers = numbers, Domain = domain };
    }

    // Menu „Kopiuj rozwiązanie”.
    private void copySolutionMenuItem_Click(object? sender, EventArgs e) => CopySolution();

    // Menu „Kopiuj rozwiązanie jako LaTeX”.
    private void copyLatexMenuItem_Click(object? sender, EventArgs e) => CopyLatex();

    // Menu „Kopiuj wykres”.
    private void copyPlotMenuItem_Click(object? sender, EventArgs e) => CopyPlot();

    // Menu „Drukuj…”.
    private void printMenuItem_Click(object? sender, EventArgs e) => PrintTasks();

    // Menu „Podgląd wydruku…”.
    private void printPreviewMenuItem_Click(object? sender, EventArgs e) => ShowPrintPreview();
}
