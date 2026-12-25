// Biblioteki: niezmienne tablice i wzory.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>One immutable explanation and state snapshot within a solution.</summary>
// Jeden krok rozwiązania: numer, tytuł, reguła, opis, wzory, rysunek i werdykt.
public sealed record SolutionStep
{
    /// <summary>Creates a step; formulas and highlight lists are copied.</summary>
    // Tworzy krok.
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
        // Numer dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        // Tytuł musi być podany.
        ArgumentNullException.ThrowIfNull(title);
        // Reguła musi być podana.
        ArgumentNullException.ThrowIfNull(ruleId);
        // Opis musi być podany.
        ArgumentNullException.ThrowIfNull(body);
        // Zapamiętujemy numer.
        Number = number;
        // Zapamiętujemy tytuł.
        Title = title;
        // Zapamiętujemy regułę.
        RuleId = ruleId;
        // Zapamiętujemy opis.
        Body = body;
        // Kopia wzorów.
        Formulas = formulas is null ? [] : [.. formulas];
        // Wzory bez pustych wpisów.
        if (Formulas.Any(formula => formula is null))
        {
            // Błąd programu.
            throw new ArgumentException("Formula lists cannot contain null entries.", nameof(formulas));
        }

        // Kopia legendy.
        Legend = legend is null ? [] : [.. legend];
        // Zapamiętujemy stan schematu.
        Snapshot = snapshot;
        // Zapamiętujemy wyróżnienia.
        Highlights = highlights ?? ElementHighlights.Empty;
        // Zapamiętujemy rodzaj.
        Kind = kind;
        // Zapamiętujemy werdykt.
        Verdict = verdict;
    }

    /// <summary>One-based position in the solution.</summary>
    // Numer kroku.
    public int Number { get; }

    /// <summary>Short step heading.</summary>
    // Tytuł.
    public string Title { get; }

    /// <summary>Stable identifier of the rule used in this step.</summary>
    // Identyfikator reguły.
    public string RuleId { get; }

    /// <summary>Explanation with text, formulas and diagram references.</summary>
    // Opis.
    public RichText Body { get; }

    /// <summary>Formulas associated with the step.</summary>
    // Wzory.
    public ImmutableArray<MathNode> Formulas { get; }

    /// <summary>Definitions of blocks whose expression is too long to show inside the block, shown under the drawing (for example <c>G_z3 = …</c>).</summary>
    // Legenda symboli.
    public ImmutableArray<MathNode> Legend { get; }

    /// <summary>Optional immutable state after the step, for example a <see cref="Diagrams.Diagram"/>.</summary>
    // Stan schematu po kroku (do rysunku).
    public object? Snapshot { get; }

    /// <summary>The kind of the block: an ordinary step, the data, the result, the notes or a check (LTR-025).</summary>
    // Rodzaj kroku.
    public StepKind Kind { get; }

    /// <summary>The verdict of a check („zgodne z warunkiem początkowym”), otherwise null.</summary>
    // Werdykt sprawdzenia.
    public string? Verdict { get; }

    /// <summary>Diagram elements added, removed or changed by the step.</summary>
    // Elementy wyróżnione na rysunku.
    public ElementHighlights Highlights { get; }

    /// <summary>Element Ids changed by one step.</summary>
    // Elementy dodane, usunięte i zmienione w kroku.
    public sealed record ElementHighlights
    {
        /// <summary>No diagram changes.</summary>
        // Brak wyróżnień.
        public static ElementHighlights Empty { get; } = new([], [], []);

        /// <summary>Creates highlights and copies all Id lists.</summary>
        // Tworzy wyróżnienia.
        public ElementHighlights(IEnumerable<string> added, IEnumerable<string> removed, IEnumerable<string> changed)
        {
            // Lista dodanych musi być podana.
            ArgumentNullException.ThrowIfNull(added);
            // Lista usuniętych musi być podana.
            ArgumentNullException.ThrowIfNull(removed);
            // Lista zmienionych musi być podana.
            ArgumentNullException.ThrowIfNull(changed);
            // Kopia dodanych.
            Added = [.. added];
            // Kopia usuniętych.
            Removed = [.. removed];
            // Kopia zmienionych.
            Changed = [.. changed];
            // Bez pustych identyfikatorów.
            if (Added.Any(string.IsNullOrWhiteSpace) || Removed.Any(string.IsNullOrWhiteSpace) || Changed.Any(string.IsNullOrWhiteSpace))
            {
                // Błąd programu.
                throw new ArgumentException("Highlighted element Ids cannot be empty.");
            }
        }

        /// <summary>Ids of added elements.</summary>
        // Dodane elementy.
        public ImmutableArray<string> Added { get; }

        /// <summary>Ids of removed elements.</summary>
        // Usunięte elementy.
        public ImmutableArray<string> Removed { get; }

        /// <summary>Ids of changed elements.</summary>
        // Zmienione elementy.
        public ImmutableArray<string> Changed { get; }
    }
}
