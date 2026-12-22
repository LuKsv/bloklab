using System.Collections.Immutable;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>One immutable explanation and state snapshot within a solution.</summary>
public sealed record SolutionStep
{
    /// <summary>Creates a step; formulas and highlight lists are copied.</summary>
    public SolutionStep(
        int number,
        string title,
        string ruleId,
        RichText body,
        IEnumerable<MathNode>? formulas = null,
        object? snapshot = null,
        ElementHighlights? highlights = null,
        IEnumerable<MathNode>? legend = null,
        StepKind kind = StepKind.Step,
        string? verdict = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(ruleId);
        ArgumentNullException.ThrowIfNull(body);
        Number = number;
        Title = title;
        RuleId = ruleId;
        Body = body;
        Formulas = formulas is null ? [] : [.. formulas];
        if (Formulas.Any(formula => formula is null))
        {
            throw new ArgumentException("Formula lists cannot contain null entries.", nameof(formulas));
        }

        Legend = legend is null ? [] : [.. legend];
        Snapshot = snapshot;
        Highlights = highlights ?? ElementHighlights.Empty;
        Kind = kind;
        Verdict = verdict;
    }

    /// <summary>One-based position in the solution.</summary>
    public int Number { get; }

    /// <summary>Short step heading.</summary>
    public string Title { get; }

    /// <summary>Stable identifier of the rule used in this step.</summary>
    public string RuleId { get; }

    /// <summary>Explanation with text, formulas and diagram references.</summary>
    public RichText Body { get; }

    /// <summary>Formulas associated with the step.</summary>
    public ImmutableArray<MathNode> Formulas { get; }

    /// <summary>Definitions of blocks whose expression is too long to show inside the block, shown under the drawing (for example <c>G_z3 = …</c>).</summary>
    public ImmutableArray<MathNode> Legend { get; }

    /// <summary>Optional immutable state after the step, for example a <see cref="Diagrams.Diagram"/>.</summary>
    public object? Snapshot { get; }

    /// <summary>The kind of the block: an ordinary step, the data, the result, the notes or a check (LTR-025).</summary>
    public StepKind Kind { get; }

    /// <summary>The verdict of a check („zgodne z warunkiem początkowym”), otherwise null.</summary>
    public string? Verdict { get; }

    /// <summary>Diagram elements added, removed or changed by the step.</summary>
    public ElementHighlights Highlights { get; }

    /// <summary>Element Ids changed by one step.</summary>
    public sealed record ElementHighlights
    {
        /// <summary>No diagram changes.</summary>
        public static ElementHighlights Empty { get; } = new([], [], []);

        /// <summary>Creates highlights and copies all Id lists.</summary>
        public ElementHighlights(IEnumerable<string> added, IEnumerable<string> removed, IEnumerable<string> changed)
        {
            ArgumentNullException.ThrowIfNull(added);
            ArgumentNullException.ThrowIfNull(removed);
            ArgumentNullException.ThrowIfNull(changed);
            Added = [.. added];
            Removed = [.. removed];
            Changed = [.. changed];
            if (Added.Any(string.IsNullOrWhiteSpace) || Removed.Any(string.IsNullOrWhiteSpace) || Changed.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Highlighted element Ids cannot be empty.");
            }
        }

        /// <summary>Ids of added elements.</summary>
        public ImmutableArray<string> Added { get; }

        /// <summary>Ids of removed elements.</summary>
        public ImmutableArray<string> Removed { get; }

        /// <summary>Ids of changed elements.</summary>
        public ImmutableArray<string> Changed { get; }
    }
}
