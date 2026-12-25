// Biblioteka wzorów.
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>The blocks of a solution in the style of the classes (LTR-025): data, result, notes and checks with their verdicts.</summary>
// Wspólne bloki rozwiązań: dane, wynik, uwagi i sprawdzenia.
public static class SolutionBlocks
{
    /// <summary>The verdict object for a check against an initial condition.</summary>
    // Nazwa sprawdzenia: warunek początkowy.
    public const string InitialCondition = "warunkiem początkowym";

    /// <summary>The verdict object for a check by the initial value theorem.</summary>
    // Nazwa sprawdzenia: wartość początkowa.
    public const string InitialValueTheorem = "twierdzeniem o wartości początkowej";

    /// <summary>The verdict object for a check by the final value theorem.</summary>
    // Nazwa sprawdzenia: wartość końcowa.
    public const string FinalValueTheorem = "twierdzeniem o wartości końcowej";

    /// <summary>The verdict object for a check by the transform of the result.</summary>
    // Nazwa sprawdzenia: transformata.
    public const string Transform = "transformatą wyniku";

    /// <summary>The heading of a block of the given kind („Dane”, „Wynik”, „Uwagi”, „Sprawdzenie”), null for an ordinary step.</summary>
    // Etykieta rodzaju kroku.
    public static string? Label(StepKind kind) => kind switch
    {
        // Dane.
        StepKind.Data => "Dane",
        // Wynik.
        StepKind.Result => "Wynik",
        // Uwagi.
        StepKind.Notes => "Uwagi",
        // Sprawdzenie.
        StepKind.Check => "Sprawdzenie",
        // Wstęp teoretyczny.
        StepKind.Theory => "Wstęp teoretyczny",
        // Zwykły krok bez etykiety.
        _ => null,
    };

    /// <summary>The heading of a step: „3. Title” for an ordinary step, „Wynik” or „Sprawdzenie: what” for a block.</summary>
    // Nagłówek kroku (z numerem albo etykietą).
    public static string Heading(SolutionStep step)
    {
        // Krok musi być podany.
        ArgumentNullException.ThrowIfNull(step);
        // Zwykły krok z numerem, inaczej etykieta z tytułem.
        return Label(step.Kind) is not { } label ? $"{step.Number}. {step.Title}"
            : step.Title == label || step.Title.Length == 0 ? label
            : step.Title.StartsWith(label, StringComparison.Ordinal) ? step.Title
            : $"{label}: {step.Title}";
    }

    /// <summary>The formulas of a step as they are shown: in a frame for the result.</summary>
    // Wzory do pokazania (wynik w ramce).
    public static IEnumerable<MathNode> Shown(SolutionStep step)
    {
        // Krok musi być podany.
        ArgumentNullException.ThrowIfNull(step);
        // W kroku z wynikiem wzory obramowane.
        return step.Kind == StepKind.Result ? step.Formulas.Select(formula => formula is MathNode.Boxed ? formula : new MathNode.Boxed(formula)) : step.Formulas;
    }

    /// <summary>„Dane”: the task and the given formulas.</summary>
    // Krok z danymi.
    public static SolutionStep Data(int number, string task, params MathNode[] given) =>
        new(number, "Dane", "blocks.data", Text(task), given, kind: StepKind.Data);

    /// <summary>„Wynik”: the expanded form and, when it differs, the collapsed form.</summary>
    // Krok z wynikiem (postać rozwinięta i zwinięta).
    public static SolutionStep Result(int number, MathNode expanded, MathNode? collapsed = null)
    {
        // Wynik musi być podany.
        ArgumentNullException.ThrowIfNull(expanded);
        // Czy są dwie różne postacie.
        bool both = collapsed is not null && collapsed != expanded;
        // Krok z wynikiem.
        return new SolutionStep(number, "Wynik", "blocks.result",
            Text(both ? "Postać rozwinięta i zwinięta." : string.Empty), both ? [expanded, collapsed!] : [expanded], kind: StepKind.Result);
    }

    /// <summary>„Uwagi”: one comment per line.</summary>
    // Krok z uwagami.
    public static SolutionStep Notes(int number, IEnumerable<string> notes)
    {
        // Uwagi muszą być podane.
        ArgumentNullException.ThrowIfNull(notes);
        // Krok z uwagami w liniach.
        return new SolutionStep(number, "Uwagi", "blocks.notes", Text(string.Join(Environment.NewLine, notes.Select(note => "• " + note))), kind: StepKind.Notes);
    }

    /// <summary>„Sprawdzenie: what” with the verdict „zgodne z …” or „niezgodne z …”.</summary>
    // Krok sprawdzenia z werdyktem „zgodne” albo „niezgodne”.
    public static SolutionStep Check(int number, string what, string against, bool agrees, string explanation, params MathNode[] formulas)
    {
        // Nazwa sprawdzenia musi być podana.
        ArgumentNullException.ThrowIfNull(what);
        // Z czym porównujemy musi być podane.
        ArgumentNullException.ThrowIfNull(against);
        // Werdykt.
        string verdict = agrees ? $"zgodne z {against}" : $"niezgodne z {against}: to błąd programu";
        // Krok sprawdzenia.
        return new SolutionStep(number, what, "blocks.check", Text(explanation), formulas, kind: StepKind.Check, verdict: verdict);
    }

    // Tekst jako tekst sformatowany.
    private static RichText Text(string text) => new RichTextBuilder().AddText(text).Build();
}
