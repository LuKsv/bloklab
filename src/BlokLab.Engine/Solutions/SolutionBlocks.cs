using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>The blocks of a solution in the style of the classes (LTR-025): data, result, notes and checks with their verdicts.</summary>
public static class SolutionBlocks
{
    /// <summary>The verdict object for a check against an initial condition.</summary>
    public const string InitialCondition = "warunkiem początkowym";

    /// <summary>The verdict object for a check by the initial value theorem.</summary>
    public const string InitialValueTheorem = "twierdzeniem o wartości początkowej";

    /// <summary>The verdict object for a check by the final value theorem.</summary>
    public const string FinalValueTheorem = "twierdzeniem o wartości końcowej";

    /// <summary>The verdict object for a check by the transform of the result.</summary>
    public const string Transform = "transformatą wyniku";

    /// <summary>The heading of a block of the given kind („Dane”, „Wynik”, „Uwagi”, „Sprawdzenie”), null for an ordinary step.</summary>
    public static string? Label(StepKind kind) => kind switch
    {
        StepKind.Data => "Dane",
        StepKind.Result => "Wynik",
        StepKind.Notes => "Uwagi",
        StepKind.Check => "Sprawdzenie",
        _ => null,
    };

    /// <summary>The heading of a step: „3. Title” for an ordinary step, „Wynik” or „Sprawdzenie: what” for a block.</summary>
    public static string Heading(SolutionStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return Label(step.Kind) is not { } label ? $"{step.Number}. {step.Title}"
            : step.Title == label || step.Title.Length == 0 ? label
            : step.Title.StartsWith(label, StringComparison.Ordinal) ? step.Title
            : $"{label}: {step.Title}";
    }

    /// <summary>The formulas of a step as they are shown: in a frame for the result.</summary>
    public static IEnumerable<MathNode> Shown(SolutionStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.Kind == StepKind.Result ? step.Formulas.Select(formula => formula is MathNode.Boxed ? formula : new MathNode.Boxed(formula)) : step.Formulas;
    }

    /// <summary>„Dane”: the task and the given formulas.</summary>
    public static SolutionStep Data(int number, string task, params MathNode[] given) =>
        new(number, "Dane", "blocks.data", Text(task), given, kind: StepKind.Data);

    /// <summary>„Wynik”: the expanded form and, when it differs, the collapsed form.</summary>
    public static SolutionStep Result(int number, MathNode expanded, MathNode? collapsed = null)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        bool both = collapsed is not null && collapsed != expanded;
        return new SolutionStep(number, "Wynik", "blocks.result",
            Text(both ? "Postać rozwinięta i zwinięta." : string.Empty), both ? [expanded, collapsed!] : [expanded], kind: StepKind.Result);
    }

    /// <summary>„Uwagi”: one comment per line.</summary>
    public static SolutionStep Notes(int number, IEnumerable<string> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        return new SolutionStep(number, "Uwagi", "blocks.notes", Text(string.Join(Environment.NewLine, notes.Select(note => "• " + note))), kind: StepKind.Notes);
    }

    /// <summary>„Sprawdzenie: what” with the verdict „zgodne z …” or „niezgodne z …”.</summary>
    public static SolutionStep Check(int number, string what, string against, bool agrees, string explanation, params MathNode[] formulas)
    {
        ArgumentNullException.ThrowIfNull(what);
        ArgumentNullException.ThrowIfNull(against);
        string verdict = agrees ? $"zgodne z {against}" : $"niezgodne z {against}: to błąd programu";
        return new SolutionStep(number, what, "blocks.check", Text(explanation), formulas, kind: StepKind.Check, verdict: verdict);
    }

    private static RichText Text(string text) => new RichTextBuilder().AddText(text).Build();
}
