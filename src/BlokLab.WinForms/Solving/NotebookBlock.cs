// Biblioteki: wzory, tekst z wzorami i rozwiązania.
using System.Globalization;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// One block of a solution written „jak w zeszycie” (LDZ-037, docs/STYL.md): a heading, a line of text, a formula or the
/// verdict of a check. <see cref="Of"/> turns a <see cref="Solution"/> into the blocks in the order of the notebook; the
/// window draws them (<see cref="NotebookContent"/>) and the PDF writes them.
/// </summary>
// Blok rozwiązania w układzie zeszytu (klasa bazowa).
public abstract record NotebookBlock
{
    /// <summary>A heading: level 1 „Zadanie N”, level 2 „Wynik”, „Uwagi”, „Sprawdzenie”.</summary>
    // Nagłówek.
    public sealed record Heading(string Text, int Level) : NotebookBlock;

    /// <summary>A line of text with formulas inside (an announcement of the method, a comment).</summary>
    // Linia tekstu.
    public sealed record Line(RichText Content) : NotebookBlock;

    /// <summary>A line of plain text: the announcement of a step („Rozpiszemy każdy element po kolei”) or a warning.</summary>
    // Linia zwykłego tekstu.
    public sealed record Remark(string Text) : NotebookBlock;

    /// <summary>A formula on its own line (a line of the calculation); the result is <see cref="MathNode.Boxed"/>.</summary>
    // Wzór w osobnej linii.
    public sealed record Formula(MathNode Node) : NotebookBlock;

    /// <summary>The verdict of a check, e.g. „zgodne z warunkiem początkowym”.</summary>
    // Werdykt sprawdzenia.
    public sealed record Verdict(string Text) : NotebookBlock;

    /// <summary>
    /// The blocks of <paramref name="solution"/>: „Zadanie N” (or „Zadanie” without <paramref name="taskNumber"/>), the data,
    /// each step as its announcement and its lines, „Wynik” with the result in a frame, „Uwagi”, one „Sprawdzenie” over all
    /// the checks with their verdicts, and the warnings.
    /// </summary>
    // Bloki zeszytu dla rozwiązania.
    public static IReadOnlyList<NotebookBlock> Of(Solution solution, int? taskNumber)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Bloki.
        var blocks = new List<NotebookBlock>
        {
            // Nagłówek zadania.
            new Heading(taskNumber is int number ? string.Format(CultureInfo.CurrentCulture, Ui.LaplaceNotebookTaskFormat, number) : Ui.LaplaceNotebookTask, 1),
        };
        // Czy któryś wzór ma już ramkę.
        bool framed = solution.Steps.SelectMany(step => step.Formulas).Any(HasFrame);
        // Nagłówek sprawdzenia już był.
        bool checkShown = false;
        // Każdy krok…
        foreach (SolutionStep step in solution.Steps)
        {
            // …według rodzaju.
            switch (KindOf(step))
            {
                // Dane: wzory, potem opis.
                case StepKind.Data:
                    // Wzory.
                    blocks.AddRange(step.Formulas.Select(formula => new Formula(formula)));
                    // Opis.
                    AddLine(blocks, step.Body);
                    // Dalej.
                    break;
                // Wynik: nagłówek, opis i wzory, ostatni w ramce, gdy żaden jej nie ma.
                case StepKind.Result:
                    // Nagłówek.
                    blocks.Add(new Heading(Ui.SolutionResultTitle, 2));
                    // Opis.
                    AddLine(blocks, step.Body);
                    // Wzory.
                    for (int i = 0; i < step.Formulas.Length; i++)
                    {
                        // Ostatni bez ramki dostaje ramkę.
                        blocks.Add(new Formula(!framed && i == step.Formulas.Length - 1 ? new MathNode.Boxed(step.Formulas[i]) : step.Formulas[i]));
                    }

                    // Dalej.
                    break;
                // Uwagi.
                case StepKind.Notes:
                    // Nagłówek.
                    blocks.Add(new Heading(Ui.LaplaceNotebookNotes, 2));
                    // Treść.
                    AddLine(blocks, step.Body);
                    // Dalej.
                    break;
                // Sprawdzenie: jeden nagłówek nad wszystkimi.
                case StepKind.Check:
                    // Pierwsze sprawdzenie…
                    if (!checkShown)
                    {
                        // …nagłówek.
                        blocks.Add(new Heading(Ui.LaplaceNotebookCheck, 2));
                        // Już był.
                        checkShown = true;
                    }

                    // Opis, wzory i werdykt.
                    AddLine(blocks, step.Body);
                    // Wzory.
                    blocks.AddRange(step.Formulas.Select(formula => new Formula(formula)));
                    // Werdykt.
                    if (step.Verdict is { Length: > 0 } verdict)
                    {
                        // Linia werdyktu.
                        blocks.Add(new Verdict(verdict));
                    }

                    // Dalej.
                    break;
                // Zwykły krok: zapowiedź (tytuł kroku zwykłym tekstem), opis i linie rachunku.
                default:
                    // Tytuł, gdy opis nie zaczyna się od niego.
                    if (step.Title.Length > 0 && !step.Body.ToPlainText().StartsWith(step.Title, StringComparison.Ordinal))
                    {
                        // Zapowiedź.
                        blocks.Add(new Remark(step.Title));
                    }

                    // Opis.
                    AddLine(blocks, step.Body);
                    // Linie rachunku.
                    blocks.AddRange(step.Formulas.Select(formula => new Formula(formula)));
                    // Dalej.
                    break;
            }
        }

        // Ostrzeżenia na końcu.
        if (!solution.Warnings.IsEmpty)
        {
            // Nagłówek.
            blocks.Add(new Heading(Ui.SolutionWarningsTitle, 2));
            // Każde ostrzeżenie.
            blocks.AddRange(solution.Warnings.Select(warning => new Remark(warning)));
        }

        // Bloki.
        return blocks;
    }

    // Rodzaj kroku w zeszycie: krok „Dane”, „Wynik” albo „Sprawdzenie” równania liczy się jak dane, wynik i sprawdzenie.
    private static StepKind KindOf(SolutionStep step) => step.Kind switch
    {
        // Zwykły krok o tytule „Dane”.
        StepKind.Step when step.Title == Ui.LaplaceNotebookData => StepKind.Data,
        // Zwykły krok o tytule „Wynik”.
        StepKind.Step when step.Title == Ui.SolutionResultTitle => StepKind.Result,
        // Zwykły krok o tytule „Sprawdzenie…”.
        StepKind.Step when step.Title.StartsWith(Ui.LaplaceNotebookCheck, StringComparison.Ordinal) => StepKind.Check,
        // Inne bez zmian.
        _ => step.Kind,
    };

    // Dodaje linię tekstu, gdy nie jest pusta.
    private static void AddLine(List<NotebookBlock> blocks, RichText body)
    {
        // Niepusta…
        if (body.ToPlainText().Trim().Length > 0)
        {
            // …linia.
            blocks.Add(new Line(body));
        }
    }

    // Czy wzór ma gdzieś ramkę.
    private static bool HasFrame(MathNode node) => UnicodeFormatter.Format(node).Contains('⟦', StringComparison.Ordinal);
}
