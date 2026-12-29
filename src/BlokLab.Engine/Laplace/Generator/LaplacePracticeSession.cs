// Biblioteka kolekcji niezmiennych; potem równania, typowe błędy, zapis zadań i funkcje czasu.
using System.Collections.Immutable;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Mistakes;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>
/// The practice mode of the Laplace section (LDZ-022): tasks from <see cref="LaplaceTaskGenerator"/> (originals and equations
/// in turn), the student types f(t) and gets a verdict: the same function by the transform of the difference (exactly), and on
/// a wrong answer the typical mistakes (<see cref="MistakeDiagnosis"/>). A task counts once, and not after its solution was shown.
/// </summary>
// Sesja ćwiczeń działu Laplace’a: zadania, odpowiedzi i licznik poprawnych.
public sealed class LaplacePracticeSession
{
    // Ziarno startowe.
    private readonly int _startSeed;

    /// <summary>A session at <paramref name="level"/> whose tasks come from <paramref name="startSeed"/>.</summary>
    // Konstruktor: poziom i ziarno.
    public LaplacePracticeSession(LaplaceTaskLevel level = LaplaceTaskLevel.Easy, int startSeed = 1)
    {
        // Poziom.
        Level = level;
        // Ziarno.
        _startSeed = startSeed;
    }

    /// <summary>The level of the next tasks.</summary>
    // Poziom zadań.
    public LaplaceTaskLevel Level { get; set; }

    /// <summary>The task being solved, or null before the first <see cref="NewTask"/>.</summary>
    // Bieżące zadanie.
    public GeneratedLaplaceTask? Current { get; private set; }

    /// <summary>How many tasks were given.</summary>
    // Ile zadań wylosowano.
    public int Asked { get; private set; }

    /// <summary>How many tasks were solved correctly.</summary>
    // Ile rozwiązano poprawnie.
    public int Correct { get; private set; }

    /// <summary>True when the current task was already answered correctly.</summary>
    // Czy bieżące rozwiązane.
    public bool IsSolved { get; private set; }

    /// <summary>True when the solution of the current task was shown.</summary>
    // Czy pokazano rozwiązanie.
    public bool SolutionShown { get; private set; }

    /// <summary>Starts the next task of the current level: an original and an equation in turn.</summary>
    // Losuje nowe zadanie.
    public GeneratedLaplaceTask NewTask()
    {
        // Rodzaj na zmianę.
        GeneratedTaskKind kind = Asked % 2 == 0 ? GeneratedTaskKind.Original : GeneratedTaskKind.Equation;
        // Zadanie z kolejnym ziarnem.
        GeneratedLaplaceTask task = LaplaceTaskGenerator.Generate(unchecked(_startSeed + Asked), Level, kind);
        // Licznik.
        Asked++;
        // Bieżące.
        Current = task;
        // Nierozwiązane.
        IsSolved = false;
        // Rozwiązanie ukryte.
        SolutionShown = false;
        // Zadanie.
        return task;
    }

    /// <summary>Checks the typed answer („f(t) = …” or only the function) against the current task.</summary>
    /// <exception cref="InvalidOperationException">There is no task yet.</exception>
    // Sprawdza odpowiedź.
    public LaplaceAnswerCheck Submit(string answer)
    {
        // Odpowiedź nie może być null.
        ArgumentNullException.ThrowIfNull(answer);
        // Zadanie albo błąd.
        GeneratedLaplaceTask task = Current ?? throw new InvalidOperationException("Najpierw poproś o nowe zadanie.");
        // Sprawdzenie.
        LaplaceAnswerCheck check = Check(task, answer);
        // Poprawna pierwszy raz i bez podglądu rozwiązania…
        if (check.IsCorrect && !IsSolved && !SolutionShown)
        {
            // …punkt.
            Correct++;
        }

        // Rozwiązane, gdy poprawna.
        IsSolved |= check.IsCorrect;
        // Wynik sprawdzenia.
        return check;
    }

    /// <summary>Marks the solution of the current task as shown (the task will not score) and returns the task.</summary>
    /// <exception cref="InvalidOperationException">There is no task yet.</exception>
    // Pokazuje rozwiązanie.
    public GeneratedLaplaceTask ShowSolution()
    {
        // Zadanie albo błąd.
        GeneratedLaplaceTask task = Current ?? throw new InvalidOperationException("Najpierw poproś o nowe zadanie.");
        // Pokazane.
        SolutionShown = true;
        // Zadanie.
        return task;
    }

    /// <summary>Checks <paramref name="answer"/> against <paramref name="task"/> (without a session).</summary>
    // Sprawdza odpowiedź do zadania.
    public static LaplaceAnswerCheck Check(GeneratedLaplaceTask task, string answer)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Odpowiedź nie może być null.
        ArgumentNullException.ThrowIfNull(answer);
        // Pusta…
        if (string.IsNullOrWhiteSpace(answer))
        {
            // …komunikat.
            return new LaplaceAnswerCheck(LaplaceAnswerVerdict.Unreadable, "Wpisz wynik, np. f(t) = 2e^(-t) - e^(-2t).", []);
        }

        // Nieczytelna…
        if (!TimeExprParser.TryParse(answer.Trim(), out TimeExpr? typed, out _, out ParseError? error))
        {
            // …co jest nie tak i jak poprawić.
            return new LaplaceAnswerCheck(LaplaceAnswerVerdict.Unreadable, $"Nie rozumiem wyniku: {error.Message} Wpisz funkcję czasu, np. f(t) = 2e^(-t) - e^(-2t).", []);
        }

        // Ta sama funkcja (w dowolnej postaci)…
        if (TimeEquivalence.Same(typed, task.Answer))
        {
            // …dobrze.
            return new LaplaceAnswerCheck(LaplaceAnswerVerdict.Correct, "Dobrze! Wynik jest poprawny.", []);
        }

        // Typowe błędy.
        ImmutableArray<Mistake> mistakes = Diagnose(task, typed);
        // Komunikat: rozpoznane błędy albo ogólna rada.
        string message = new MistakeReport(false, mistakes).Message;
        // Błędna.
        return new LaplaceAnswerCheck(LaplaceAnswerVerdict.Wrong, message, mistakes);
    }

    // Rozpoznane błędy według rodzaju zadania.
    private static ImmutableArray<Mistake> Diagnose(GeneratedLaplaceTask task, TimeExpr typed)
    {
        // Oryginał…
        if (task.Kind == GeneratedTaskKind.Original)
        {
            // …z F(s).
            return TaskSFunctionParser.TryParse(task.Text, out SFunctionTask? function, out _) ? MistakeDiagnosis.Diagnose(function, typed).Mistakes : [];
        }

        // Równanie.
        return OdeParser.TryParse(task.Text, out OdeTask? ode, out _) ? MistakeDiagnosis.Diagnose(ode, typed).Mistakes : [];
    }
}
