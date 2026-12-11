using BlokLab.Algebra;
using BlokLab.Engine.Laplace;

namespace BlokLab.Engine.Tasks;

/// <summary>Partial fraction expansion of a rational function of s.</summary>
public sealed class PartialFractionsTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "ulamki";

    /// <inheritdoc/>
    public string Name => "Ułamki proste";

    /// <inheritdoc/>
    public string Description => "Rozkład funkcji wymiernej na ułamki proste krok po kroku (zasłanianie, porównanie współczynników).";

    /// <inheritdoc/>
    public string IconName => "fractions";

    /// <inheritdoc/>
    public string Route => "/ulamki";

    /// <summary>An example input.</summary>
    public static string Example => "1/(s*(s+1)*(s+2))";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        RationalFunction? function = TaskInput.Function(input, out string? error);
        if (function is null)
        {
            return TaskResult.Failure([error!]);
        }

        return new TaskResult([PartialFractionsExplainer.Explain(function, Symbol.S)]);
    }
}
