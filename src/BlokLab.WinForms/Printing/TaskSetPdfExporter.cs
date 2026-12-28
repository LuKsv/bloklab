// Biblioteki: liczby, wzory, wykres numeryczny, zadania zestawu, zapis PDF i bloki zeszytu.
using System.Globalization;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Pdf;
using BlokLab.WinForms.Solving;

// Przestrzeń nazw drukowania i PDF.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// The PDF of a whole set of tasks (LDZ-018): a title page with the name of the set and the date, then for every task its
/// text, all the steps with their formulas, the result in a frame and the plot of a differential equation; or, as a crib
/// for checking, only the text and the framed result of every task.
/// </summary>
// Eksport zestawu zadań do PDF.
public static class TaskSetPdfExporter
{
    // Szerokość wykresu w jednostkach rysunku.
    private const double PlotWidth = 460;
    // Wysokość wykresu.
    private const double PlotHeight = 220;
    // Margines na opisy osi z lewej.
    private const double PlotLeft = 56;
    // Margines u dołu (opis osi czasu).
    private const double PlotBottom = 28;
    // Margines u góry (podpis wykresu).
    private const double PlotTop = 18;
    // Margines z prawej.
    private const double PlotRight = 12;

    /// <summary>
    /// The blocks of the PDF: for every task a heading „Zadanie n” (level 1), its text, then the steps, the framed result and
    /// the plot (or only the framed result when <paramref name="resultsOnly"/>); a task not solved shows why. With
    /// <paramref name="notebook"/> the steps are written „jak w zeszycie” (LDZ-038): the same <see cref="NotebookBlock"/>s
    /// as in the window. With <paramref name="theoryLevel"/> (LDZ-033) the full PDF has „Wstęp teoretyczny” at that level:
    /// one chapter before the tasks with the theory any of them used (<paramref name="introOnce"/>), or at every task.
    /// </summary>
    // Bloki PDF zestawu.
    public static IReadOnlyList<PdfBlock> Blocks(IReadOnlyList<SolvedSetTask> tasks, bool resultsOnly, bool notebook = false, int? theoryLevel = null, bool introOnce = true)
    {
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(tasks);
        // Bloki.
        var blocks = new List<PdfBlock>();
        // Wstęp tylko w pełnym rozwiązaniu.
        int? intro = resultsOnly ? null : theoryLevel;
        // Wspólny wstęp na początku…
        if (intro is int shared && introOnce && TheoryIntroLevels.IntroOfAll([.. tasks.Select(task => task.Solution).OfType<Engine.Solutions.Solution>()], shared) is { } common)
        {
            // …rozdział przed zadaniami.
            blocks.Add(new PdfBlock.Heading(Ui.LaplaceTheoryTitle, 1));
            // Treść.
            AddIntro(blocks, common);
        }
        // Każde zadanie…
        foreach (SolvedSetTask task in tasks)
        {
            // …nagłówek z numerem…
            blocks.Add(new PdfBlock.Heading(string.Format(CultureInfo.CurrentCulture, Ui.LaplacePdfTaskFormat, task.Task.Number), 1));
            // …treść…
            blocks.Add(new PdfBlock.Line(string.Format(CultureInfo.CurrentCulture, Ui.LaplacePdfTaskTextFormat, task.Task.Text.ReplaceLineEndings(" "))));
            // …nierozwiązane…
            if (task.Solution is not { } solution)
            {
                // …powód.
                blocks.Add(new PdfBlock.Line(string.Format(CultureInfo.CurrentCulture, Ui.LaplacePdfNotSolvedFormat, task.Error), Muted: true));
                // Dalej.
                continue;
            }

            // Wstęp przy zadaniu…
            if (intro is int own && !introOnce)
            {
                // …nagłówek…
                blocks.Add(new PdfBlock.Heading(Ui.LaplaceTheoryTitle, 4));
                // …i treść.
                AddIntro(blocks, TheoryIntroLevels.Intro(solution, own));
            }

            // Kroki: żadne (ściąga), jak w zeszycie albo wszystkie z wzorami.
            IReadOnlyList<PdfBlock> steps = resultsOnly ? [] : notebook ? NotebookPdf(solution, task.Task.Number) : SolutionPdfBlocks.Of(solution);
            // Kroki do PDF.
            blocks.AddRange(steps);
            // Wynik w ramce, gdy kroki go jeszcze nie mają (w zeszycie ramka bywa też wewnątrz wzoru)…
            if (!steps.OfType<PdfBlock.Formula>().Any(formula => formula.Node is MathNode.Boxed || (notebook && UnicodeFormatter.Format(formula.Node).Contains('⟦', StringComparison.Ordinal))))
            {
                // …nagłówek…
                blocks.Add(new PdfBlock.Heading(Ui.PdfCoverResult, 4));
                // …i wynik w ramce.
                blocks.Add(new PdfBlock.Formula(new MathNode.Boxed(solution.Result)));
            }
            // Wykres równania (tylko w pełnym rozwiązaniu).
            if (!resultsOnly && task.Equation is { } equation && PlotOf(equation) is { } plot)
            {
                // Rysunek.
                blocks.Add(plot);
            }
        }

        // Bloki.
        return blocks;
    }

    // Dodaje opis i wzory wstępu.
    private static void AddIntro(List<PdfBlock> blocks, Engine.Solutions.SolutionStep intro)
    {
        // Opis.
        blocks.Add(new PdfBlock.Prose(intro.Body));
        // Wzory.
        blocks.AddRange(intro.Formulas.Select(formula => new PdfBlock.Formula(formula)));
    }

    // Bloki zeszytu jako bloki PDF (bez nagłówka zadania, który PDF ma już wyżej).
    private static List<PdfBlock> NotebookPdf(Engine.Solutions.Solution solution, int number) =>
    [
        // Każdy blok zeszytu poza nagłówkiem zadania…
        .. NotebookBlock.Of(solution, number).Where(block => block is not NotebookBlock.Heading { Level: 1 }).Select(block => block switch
        {
            // …nagłówek „Wynik”, „Uwagi”, „Sprawdzenie”…
            NotebookBlock.Heading heading => (PdfBlock)new PdfBlock.Heading(heading.Text, 4),
            // …linia tekstu z wzorami…
            NotebookBlock.Line line => new PdfBlock.Prose(line.Content),
            // …zwykły tekst…
            NotebookBlock.Remark remark => new PdfBlock.Line(remark.Text),
            // …werdykt sprawdzenia po strzałce…
            NotebookBlock.Verdict verdict => new PdfBlock.Line("→ " + verdict.Text, Muted: true),
            // …linia rachunku.
            NotebookBlock.Formula formula => new PdfBlock.Formula(formula.Node),
            // Inny blok: błąd programu.
            _ => throw new InvalidOperationException($"Unknown notebook block {block.GetType().Name}."),
        }),
    ];

    /// <summary>The plot of the solution of an equation as a vector drawing (axes, values at the ends, the curve), or null without a curve.</summary>
    // Wykres rozwiązania równania.
    public static PdfBlock.Drawing? PlotOf(OdeSolution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Koniec osi czasu i punkty krzywej…
        if (OdePlot.EndTime(solution) is not { } end || OdePlot.Curve(solution, end) is not { Count: > 1 } points)
        {
            // …brak wykresu.
            return null;
        }

        // Najmniejsza wartość (z zerem na osi).
        double low = Math.Min(0, points.Min(point => point.Value));
        // Największa.
        double high = Math.Max(0, points.Max(point => point.Value));
        // Stała zero: zakres ±1.
        (low, high) = high - low < 1e-12 ? (low - 1, high + 1) : (low, high);
        // Rysunek.
        return new PdfBlock.Drawing(PlotWidth, PlotHeight, (page, font, left, top, scale) => Paint(page, font, points, end, low, high, left, top, scale));
    }

    // Rysuje wykres: ramka osi, zero, opisy i krzywa.
    private static void Paint(PdfPage page, PdfFont font, IReadOnlyList<(double Time, double Value)> points, double end, double low, double high, double left, double top, double scale)
    {
        // Szerokość pola krzywej.
        double width = PlotWidth - PlotLeft - PlotRight;
        // Wysokość pola krzywej.
        double height = PlotHeight - PlotTop - PlotBottom;
        // Współrzędna x strony dla czasu.
        double X(double time) => left + ((PlotLeft + (time / end * width)) * scale);
        // Współrzędna y strony dla wartości (w dół rośnie).
        double Y(double value) => top + ((PlotTop + ((high - value) / (high - low) * height)) * scale);
        // Wielkość opisów.
        double size = 8 * scale;
        // Szara ramka pola.
        page.LineWidth(0.6 * scale).StrokeColor(PdfColor.Grey(160)).Rectangle(X(0), Y(high), width * scale, height * scale).Stroke();
        // Oś zera przerywana.
        page.Dash(2 * scale, 2 * scale).Line(X(0), Y(0), X(end), Y(0)).Dash(0, 0);
        // Opisy w kolorze czarnym.
        page.FillColor(PdfColor.Black);
        // Podpis wykresu.
        page.Text(font, 9 * scale, X(0), top + (12 * scale), Ui.SolutionPlotTitle);
        // Wartość największa.
        page.Text(font, size, left, Y(high) + (3 * scale), Number(high));
        // Wartość najmniejsza.
        page.Text(font, size, left, Y(low) + (3 * scale), Number(low));
        // Początek osi czasu.
        page.Text(font, size, X(0), Y(low) + (12 * scale), "0");
        // Koniec osi czasu.
        page.Text(font, size, X(end) - (font.Measure(Number(end), size) + (2 * scale)), Y(low) + (12 * scale), Number(end));
        // Opis osi czasu.
        page.Text(font, size, X(end / 2), Y(low) + (22 * scale), Ui.LaplacePdfPlotTime);
        // Krzywa: czarna, grubsza.
        page.LineWidth(1.4 * scale).StrokeColor(PdfColor.Black).MoveTo(X(points[0].Time), Y(points[0].Value));
        // Kolejne punkty…
        foreach ((double time, double value) in points.Skip(1))
        {
            // …odcinek.
            page.LineTo(X(time), Y(value));
        }

        // Obrys krzywej.
        page.Stroke();
    }

    // Liczba z najwyżej trzema miejscami po przecinku (po polsku).
    private static string Number(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.GetCultureInfo("pl-PL"));

    /// <summary>
    /// The PDF file of the set: a title page (<paramref name="name"/>, the number of tasks, the results, the date) and the
    /// blocks of <see cref="Blocks"/> (as in the notebook with <paramref name="notebook"/>); null when the fonts of the
    /// system are missing; <paramref name="theoryLevel"/> and <paramref name="introOnce"/> as in <see cref="Blocks"/>.
    /// </summary>
    // Plik PDF zestawu albo null bez czcionek.
    public static byte[]? Render(string name, IReadOnlyList<SolvedSetTask> tasks, bool resultsOnly, bool notebook = false, int? theoryLevel = null, bool introOnce = true)
    {
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(name);
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(tasks);
        // Folder czcionek systemu.
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        // Arial zwykły.
        string regularFile = Path.Combine(fonts, "arial.ttf");
        // Arial pogrubiony.
        string boldFile = Path.Combine(fonts, "arialbd.ttf");
        // Bez czcionek nie ma PDF z tekstem.
        if (!File.Exists(regularFile) || !File.Exists(boldFile))
        {
            // Brak.
            return null;
        }

        // Tytuł dokumentu.
        string title = resultsOnly ? Ui.LaplacePdfResultsTitle : Ui.LaplacePdfTitle;
        // Dokument.
        PdfDocument document = new(title);
        // Czcionka zwykła.
        PdfFont regular = document.AddFont(new TrueTypeFont(File.ReadAllBytes(regularFile)), "Arial");
        // Czcionka pogrubiona.
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(boldFile)), "ArialBold");
        // Strony ze stroną tytułową i nazwą zestawu w nagłówku.
        new PdfFlowComposer(regular, bold, Ui.PrintPageNumber).Compose(document, Blocks(tasks, resultsOnly, notebook, theoryLevel, introOnce), CoverOf(title, name, tasks), name);
        // Bajty pliku.
        return document.ToBytes();
    }

    // Strona tytułowa: tytuł, nazwa zestawu i liczba zadań, wyniki, data i wersja programu.
    private static PdfCover CoverOf(string title, string name, IReadOnlyList<SolvedSetTask> tasks)
    {
        // Data.
        string date = DateTime.Now.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("pl-PL"));
        // Wersja.
        string version = typeof(TaskSetPdfExporter).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
        // Strona tytułowa: tytuł, nazwa zestawu i liczba zadań, bez schematu, wyniki rozwiązanych zadań, data i wersja.
        return new PdfCover(title, string.Format(CultureInfo.CurrentCulture, Ui.LaplacePdfCoverTaskFormat, name, tasks.Count), null, Ui.PdfCoverResult, [.. tasks.Select(task => task.Solution?.Result).OfType<MathNode>()], string.Format(CultureInfo.InvariantCulture, Ui.PdfCoverFooter, date, version));
    }
}
