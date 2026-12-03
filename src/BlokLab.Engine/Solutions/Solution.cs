using System.Collections.Immutable;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>An immutable, step-by-step solution to a control systems task.</summary>
public sealed record Solution
{
    /// <summary>Creates a solution and copies all supplied lists.</summary>
    public Solution(
        string title,
        string method,
        IEnumerable<SolutionStep> steps,
        MathNode result,
        IEnumerable<string>? warnings = null,
        IEnumerable<string>? verifiedBy = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(result);
        Title = title;
        Method = method;
        Steps = [.. steps];
        Result = result;
        Warnings = warnings is null ? [] : [.. warnings];
        VerifiedBy = verifiedBy is null ? [] : [.. verifiedBy];
        if (Steps.Any(step => step is null) || Warnings.Any(warning => warning is null) || VerifiedBy.Any(name => name is null))
        {
            throw new ArgumentException("Solution lists cannot contain null entries.");
        }
    }

    /// <summary>Task title.</summary>
    public string Title { get; }

    /// <summary>Name of the method that produced this solution.</summary>
    public string Method { get; }

    /// <summary>Steps in presentation order.</summary>
    public ImmutableArray<SolutionStep> Steps { get; }

    /// <summary>Final exact result.</summary>
    public MathNode Result { get; }

    /// <summary>Explanations or limitations to show with the solution.</summary>
    public ImmutableArray<string> Warnings { get; }

    /// <summary>Independent methods that confirmed the result.</summary>
    public ImmutableArray<string> VerifiedBy { get; }
}
