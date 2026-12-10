using System.Collections.Immutable;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tasks;

/// <summary>The outcome of solving a task: the solutions, or Polish messages saying what is wrong with the input.</summary>
public sealed record TaskResult
{
    /// <summary>A successful result.</summary>
    public TaskResult(IEnumerable<Solution> solutions)
    {
        ArgumentNullException.ThrowIfNull(solutions);
        Solutions = [.. solutions];
    }

    private TaskResult(ImmutableArray<string> errors) => Errors = errors;

    /// <summary>The solutions, in the order the type gives them; empty when the input had mistakes.</summary>
    public ImmutableArray<Solution> Solutions { get; } = [];

    /// <summary>What is wrong with the input and how to fix it; empty on success.</summary>
    public ImmutableArray<string> Errors { get; } = [];

    /// <summary>Whether the input was solved.</summary>
    public bool Succeeded => Errors.IsEmpty;

    /// <summary>A failed result with the given messages (at least one).</summary>
    public static TaskResult Failure(IEnumerable<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        ImmutableArray<string> list = [.. errors];
        return list.IsEmpty ? throw new ArgumentException("A failure needs a message.", nameof(errors)) : new TaskResult(list);
    }
}
