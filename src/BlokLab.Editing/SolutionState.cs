// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// Runs the solvers for the editor's diagram and keeps the results. A later edit does not erase them;
/// it marks them outdated until the user solves again.
/// <paramref name="solver"/> replaces the real solvers in tests; null uses <see cref="TransferSolutions.SolveAll"/>.
/// </summary>
// Stan rozwiązania: wyniki dla par wejście–wyjście, wybrana para, karta i błędy (konstruktor główny).
public sealed class SolutionState(EditorState editor, EditorTexts texts, Func<Diagram, ImmutableArray<TransferSolutions>>? solver = null)
{
    /// <summary>Raised when results, error or the chosen tab change.</summary>
    // Zdarzenie: stan się zmienił.
    public event EventHandler? Changed;

    /// <summary>The diagram the current results belong to, or null before the first solve.</summary>
    // Schemat, który rozwiązano.
    public Diagram? SolvedDiagram { get; private set; }

    /// <summary>Solutions of every input → output pair of <see cref="SolvedDiagram"/>.</summary>
    // Rozwiązania dla wszystkich par.
    public ImmutableArray<TransferSolutions> Transfers { get; private set; } = [];

    /// <summary>Index of the input → output pair shown in the Result tab.</summary>
    // Numer wybranej pary.
    public int PairIndex { get; private set; }

    /// <summary>The pair shown in the Result tab, or null without results.</summary>
    // Wybrana para albo null.
    public TransferSolutions? SelectedPair => Transfers.IsEmpty ? null : Transfers[PairIndex];

    /// <summary>Why the last solve produced no results (Polish), or null.</summary>
    // Komunikat, dlaczego nie da się rozwiązać.
    public string? Error { get; private set; }

    /// <summary>Whether the last solve failed because the methods disagreed (a program error, not the user's).</summary>
    // Czy metody dały różne wyniki (błąd programu).
    public bool IsInconsistent { get; private set; }

    /// <summary>The tab shown in the solution panel.</summary>
    // Wybrana karta rozwiązania.
    public SolutionTab Tab { get; private set; } = SolutionTab.Result;

    /// <summary>Whether results exist but the diagram has changed since they were computed.</summary>
    // Czy schemat zmienił się od rozwiązania.
    public bool IsOutdated => SolvedDiagram is not null && !ReferenceEquals(SolvedDiagram, editor.Diagram);

    /// <summary>Solves the current diagram with both methods; on a blocked diagram stores the reason instead.</summary>
    /// <returns>True when results were produced.</returns>
    // Rozwiązuje bieżący schemat.
    public bool Solve()
    {
        // Bieżący schemat.
        Diagram diagram = editor.Diagram;
        // Poprzednio wybrana para (żeby ją zachować).
        (string Input, string Output)? previousPair = SelectedPair is TransferSolutions selected ? (selected.InputName, selected.OutputName) : null;
        // Zapamiętujemy rozwiązywany schemat.
        SolvedDiagram = diagram;
        // Czyścimy wyniki.
        Transfers = [];
        // Czyścimy błąd.
        Error = null;
        // Czyścimy flagę niespójności.
        IsInconsistent = false;
        // Schemat ma błędy…
        if (BlockedReason(diagram) is string reason)
        {
            // …zapamiętujemy powód.
            Error = reason;
        }
        // Schemat poprawny…
        else
        {
            // …próbujemy rozwiązać…
            try
            {
                // …wszystkie pary (własny solver w testach albo domyślny).
                Transfers = (solver ?? TransferSolutions.SolveAll)(diagram);
            }
            // Metody się nie zgodziły…
            catch (InternalConsistencyException)
            {
                // Correctness first: when the two methods disagree no result is shown.
                Error = texts.SolutionInconsistent;
                // …flaga niespójności.
                IsInconsistent = true;
            }
        }

        // After solving again the same pair stays chosen when it still exists.
        int kept = previousPair is (string input, string output)
            ? Transfers.IndexOf(Transfers.FirstOrDefault(transfer => transfer.InputName == input && transfer.OutputName == output)!)
            : -1;
        // Wybieramy tę samą parę co poprzednio albo pierwszą.
        PairIndex = Math.Max(kept, 0);
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces, gdy brak błędu.
        return Error is null;
    }

    /// <summary>Chooses the input → output pair shown in the Result tab.</summary>
    // Wybiera parę wejście–wyjście.
    public void SelectPair(int index)
    {
        // Zły numer albo ta sama para…
        if (index < 0 || index >= Transfers.Length || index == PairIndex)
        {
            // …nic nie robimy.
            return;
        }

        // Zapamiętujemy.
        PairIndex = index;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Shows another tab of the solution panel.</summary>
    // Pokazuje kartę.
    public void Show(SolutionTab tab)
    {
        // Ta sama karta…
        if (Tab == tab)
        {
            // …nic nie robimy.
            return;
        }

        // Zapamiętujemy.
        Tab = tab;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Why <paramref name="diagram"/> cannot be solved (Polish: empty, or the number of errors and the first one), or null.</summary>
    // Powód, dla którego schematu nie da się rozwiązać, albo null.
    public string? BlockedReason(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Pusty schemat…
        if (diagram.Elements.IsEmpty)
        {
            // …komunikat.
            return texts.EditorSolveNeedsDiagram;
        }

        // Błędy walidacji.
        Issue[] errors = [.. DiagramValidator.Validate(diagram).Where(issue => issue.Severity == IssueSeverity.Error)];
        // Brak błędów: null; inaczej komunikat z liczbą i pierwszym błędem.
        return errors.Length == 0 ? null : string.Format(texts.EditorSolveBlocked, errors.Length, errors[0].Message);
    }
}
