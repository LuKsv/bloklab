using BlokLab.Engine.Diagrams.Checking;

namespace BlokLab.Engine.Diagrams.Generator;

/// <summary>
/// A practice run: the student asks for a new task, types the transfer function and gets a verdict; the session counts the tasks
/// solved correctly without looking at the key. The same start seed always gives the same sequence of tasks.
/// </summary>
public sealed class PracticeSession
{
    private readonly int _startSeed;

    /// <summary>A session at <paramref name="level"/> whose tasks come from <paramref name="startSeed"/>.</summary>
    public PracticeSession(ProblemLevel level = ProblemLevel.Easy, int startSeed = 1)
    {
        Level = level;
        _startSeed = startSeed;
    }

    /// <summary>The level of the next tasks.</summary>
    public ProblemLevel Level { get; set; }

    /// <summary>The task being solved, or null before the first <see cref="NewProblem"/>.</summary>
    public GeneratedProblem? Current { get; private set; }

    /// <summary>How many tasks were given.</summary>
    public int Asked { get; private set; }

    /// <summary>How many tasks were solved correctly (a task counts once, and not when its key was shown first).</summary>
    public int Correct { get; private set; }

    /// <summary>The number of wrong or unreadable answers to the current task.</summary>
    public int Mistakes { get; private set; }

    /// <summary>True when the current task was already answered correctly.</summary>
    public bool IsSolved { get; private set; }

    /// <summary>True when the key of the current task was shown.</summary>
    public bool KeyShown { get; private set; }

    /// <summary>Starts the next task of the current level.</summary>
    public GeneratedProblem NewProblem()
    {
        GeneratedProblem problem = ProblemGenerator.Generate(Level, unchecked(_startSeed + Asked));
        Asked++;
        Current = problem;
        Mistakes = 0;
        IsSolved = false;
        KeyShown = false;
        return problem;
    }

    /// <summary>Checks the typed transfer function against the answer key.</summary>
    /// <exception cref="InvalidOperationException">There is no task yet (call <see cref="NewProblem"/> first).</exception>
    public AnswerCheck Submit(string answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        GeneratedProblem problem = Current ?? throw new InvalidOperationException("Najpierw poproś o nowe zadanie.");
        AnswerCheck check = AnswerChecker.Check(problem.Diagram, problem.InputName, problem.OutputName, answer);
        if (check.IsCorrect)
        {
            if (!IsSolved && !KeyShown)
            {
                Correct++;
            }

            IsSolved = true;
        }
        else if (!IsSolved)
        {
            Mistakes++;
        }

        return check;
    }

    /// <summary>Gives up on the current task and returns its key; the task will not count as solved.</summary>
    /// <exception cref="InvalidOperationException">There is no task yet.</exception>
    public GeneratedProblem ShowKey()
    {
        GeneratedProblem problem = Current ?? throw new InvalidOperationException("Najpierw poproś o nowe zadanie.");
        KeyShown = true;
        return problem;
    }
}
