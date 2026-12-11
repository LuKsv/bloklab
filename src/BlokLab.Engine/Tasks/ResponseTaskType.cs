using BlokLab.Algebra;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tasks;

/// <summary>The exact step, impulse and ramp response y(t) of a transfer function.</summary>
public sealed class ResponseTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "odpowiedz";

    /// <inheritdoc/>
    public string Name => "Odpowiedź czasowa";

    /// <inheritdoc/>
    public string Description => "Odpowiedź y(t) na skok, impuls i rampę policzona dokładnie transformatą Laplace'a.";

    /// <inheritdoc/>
    public string IconName => "response";

    /// <inheritdoc/>
    public string Route => "/odpowiedz";

    /// <summary>An example input.</summary>
    public static string Example => "5/(s^2+2*s+5)";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        RationalFunction? transfer = TaskInput.Function(input, out string? error);
        if (transfer is null)
        {
            return TaskResult.Failure([error!]);
        }

        List<Solution> solutions = [];
        List<string> notes = [];
        foreach (ResponseInput signal in new[] { ResponseInput.Step, ResponseInput.Impulse, ResponseInput.Ramp })
        {
            try
            {
                solutions.Add(AnalyticResponse.Of(transfer, signal).Explain());
            }
            catch (ArgumentException exception)
            {
                notes.Add(exception.Message);
            }
        }

        return solutions.Count > 0 ? new TaskResult(solutions) : TaskResult.Failure(notes);
    }
}
