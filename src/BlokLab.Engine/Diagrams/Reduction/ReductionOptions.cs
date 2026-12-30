// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Settings of <see cref="ReductionEngine"/>.</summary>
// Ustawienia przekształceń.
public sealed record ReductionOptions
{
    /// <summary>Rules in order of priority; the simple rules when null.</summary>
    // Reguły (domyślne, gdy null).
    public ImmutableArray<IReductionRule>? Rules { get; init; }

    /// <summary>
    /// Compare transfer functions exactly after every step (tests, Debug builds); otherwise a quick test at random
    /// points is used (Schwartz–Zippel, docs/MATH.md §9).
    /// </summary>
    // Dokładne sprawdzanie kroków (w wersji Debug włączone).
    public bool ExactCheck { get; init; } =
#if DEBUG
        true;
#else // W wersji Release…
        false;
#endif // …koniec warunku.

    /// <summary>
    /// First turn every loop with a block <c>H</c> in the feedback path into a unity-feedback loop (<see cref="UnityFeedbackRule"/>,
    /// used in error tasks); off by default.
    /// </summary>
    public bool UnityFeedback { get; init; }

    /// <summary>Rules that move branches and junction inputs, used when the simple rules are stuck; the standard ones when null.</summary>
    // Reguły przesuwania.
    public ImmutableArray<IReductionRule>? MoveRules { get; init; }

    /// <summary>Try the advanced rule of moving a branch through a junction (docs/MATH.md §3.8) when the standard moves fail.</summary>
    // Czy używać przeniesienia rozgałęzienia przez sumator.
    public bool UseBranchThroughSum { get; init; } = true;

    /// <summary>Prefer the sequences of moves with fewer inverse blocks 1/G (docs/MATH.md §8, point 4.2); when false they are not counted.</summary>
    // Czy unikać bloków odwrotnych.
    public bool AvoidInverseBlocks { get; init; } = true;

    /// <summary>Largest number of moves in a sequence.</summary>
    // Limit przesunięć.
    public int MaxMoves { get; init; } = 3;

    /// <summary>Largest number of states the search of moves looks at.</summary>
    // Limit stanów.
    public int MaxStates { get; init; } = 20_000;

    /// <summary>
    /// Time limit of the search of moves, in milliseconds: only a safety net well above the time of <see cref="MaxStates"/> states,
    /// so the steps do not depend on the speed of the computer (RED-031).
    /// </summary>
    // Limit czasu: tylko bezpiecznik, o wyniku decyduje limit stanów.
    public int TimeLimitMilliseconds { get; init; } = 15_000;

    /// <summary>When the reduction does not finish, give the result by Mason's formula with a message (docs/MATH.md §8, point 6).</summary>
    // Czy wzór Masona, gdy brak drogi.
    public bool MasonFallback { get; init; } = true;

    /// <summary>Draw every step in the layout with fewer wire crossings (display only, costs time); the application turns it on.</summary>
    // Czytelniejszy układ.
    public bool ClearerLayout { get; init; }

    /// <summary>Seed of the random points of the quick test.</summary>
    // Ziarno.
    public int Seed { get; init; } = 20260101;
}
