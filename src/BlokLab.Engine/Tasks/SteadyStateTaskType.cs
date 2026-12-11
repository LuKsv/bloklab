using BlokLab.Algebra;
using BlokLab.Engine.SteadyState;

namespace BlokLab.Engine.Tasks;

/// <summary>The type of a unity-feedback system, the error constants and the steady-state error for a step, a ramp and a parabola.</summary>
public sealed class SteadyStateTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "uchyb";

    /// <inheritdoc/>
    public string Name => "Uchyb ustalony";

    /// <inheritdoc/>
    public string Description => "Typ układu, stałe Kp, Kv, Ka i uchyb ustalony dla skoku, rampy i paraboli (wpisz transmitancję toru otwartego).";

    /// <inheritdoc/>
    public string IconName => "error";

    /// <inheritdoc/>
    public string Route => "/uchyb";

    /// <summary>An example input.</summary>
    public static string Example => "4/(s*(s+2))";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        RationalFunction? openLoop = TaskInput.Function(input, out string? error);
        if (openLoop is null)
        {
            return TaskResult.Failure([error!]);
        }

        return new TaskResult([ErrorConstants.Of(openLoop).Explain(), SteadyStateExplainer.Explain(openLoop)]);
    }
}
