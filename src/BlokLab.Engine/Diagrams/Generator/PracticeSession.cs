// Przestrzeń nazw sprawdzania rozwiązań.
using BlokLab.Engine.Diagrams.Checking;

// Przestrzeń nazw generatora zadań.
namespace BlokLab.Engine.Diagrams.Generator;

/// <summary>
/// A practice run: the student asks for a new task, types the transfer function and gets a verdict; the session counts the tasks
/// solved correctly without looking at the key. The same start seed always gives the same sequence of tasks.
/// </summary>
// Sesja ćwiczeń: kolejne zadania, odpowiedzi i wynik.
public sealed class PracticeSession
{
    // Ziarno startowe.
    private readonly int _startSeed;

    /// <summary>A session at <paramref name="level"/> whose tasks come from <paramref name="startSeed"/>.</summary>
    // Konstruktor: poziom i ziarno.
    public PracticeSession(ProblemLevel level = ProblemLevel.Easy, int startSeed = 1)
    {
        // Poziom.
        Level = level;
        // Ziarno.
        _startSeed = startSeed;
    }

    /// <summary>The level of the next tasks.</summary>
    // Poziom zadań.
    public ProblemLevel Level { get; set; }

    /// <summary>The task being solved, or null before the first <see cref="NewProblem"/>.</summary>
    // Bieżące zadanie.
    public GeneratedProblem? Current { get; private set; }

    /// <summary>How many tasks were given.</summary>
    // Ile zadań wylosowano.
    public int Asked { get; private set; }

    /// <summary>How many tasks were solved correctly (a task counts once, and not when its key was shown first).</summary>
    // Ile rozwiązano poprawnie.
    public int Correct { get; private set; }

    /// <summary>The number of wrong or unreadable answers to the current task.</summary>
    // Liczba błędnych odpowiedzi w bieżącym zadaniu.
    public int Mistakes { get; private set; }

    /// <summary>True when the current task was already answered correctly.</summary>
    // Czy bieżące rozwiązane.
    public bool IsSolved { get; private set; }

    /// <summary>True when the key of the current task was shown.</summary>
    // Czy pokazano klucz.
    public bool KeyShown { get; private set; }

    /// <summary>Starts the next task of the current level.</summary>
    // Losuje nowe zadanie.
    public GeneratedProblem NewProblem()
    {
        // Zadanie z kolejnym ziarnem.
        GeneratedProblem problem = ProblemGenerator.Generate(Level, unchecked(_startSeed + Asked));
        // Licznik.
        Asked++;
        // Bieżące.
        Current = problem;
        // Zerujemy błędy.
        Mistakes = 0;
        // Nierozwiązane.
        IsSolved = false;
        // Klucz ukryty.
        KeyShown = false;
        // Zadanie.
        return problem;
    }

    /// <summary>Checks the typed transfer function against the answer key.</summary>
    /// <exception cref="InvalidOperationException">There is no task yet (call <see cref="NewProblem"/> first).</exception>
    // Sprawdza odpowiedź.
    public AnswerCheck Submit(string answer)
    {
        // Odpowiedź nie może być null.
        ArgumentNullException.ThrowIfNull(answer);
        // Zadanie albo błąd.
        GeneratedProblem problem = Current ?? throw new InvalidOperationException("Najpierw poproś o nowe zadanie.");
        // Sprawdzenie.
        AnswerCheck check = AnswerChecker.Check(problem.Diagram, problem.InputName, problem.OutputName, answer);
        // Dobra…
        if (check.IsCorrect)
        {
            // …pierwszy raz i bez klucza…
            if (!IsSolved && !KeyShown)
            {
                // …punkt.
                Correct++;
            }

            // …rozwiązane.
            IsSolved = true;
        }
        // Zła i nierozwiązane…
        else if (!IsSolved)
        {
            // …błąd.
            Mistakes++;
        }

        // Wynik sprawdzenia.
        return check;
    }

    /// <summary>Gives up on the current task and returns its key; the task will not count as solved.</summary>
    /// <exception cref="InvalidOperationException">There is no task yet.</exception>
    // Pokazuje klucz.
    public GeneratedProblem ShowKey()
    {
        // Zadanie albo błąd.
        GeneratedProblem problem = Current ?? throw new InvalidOperationException("Najpierw poproś o nowe zadanie.");
        // Klucz pokazany.
        KeyShown = true;
        // Zadanie.
        return problem;
    }
}
