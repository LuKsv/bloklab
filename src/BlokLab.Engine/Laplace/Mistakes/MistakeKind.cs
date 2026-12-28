// Przestrzeń nazw typowych błędów.
namespace BlokLab.Engine.Laplace.Mistakes;

/// <summary>A typical mistake of a student in a Laplace task (LRR-021, docs/MATH.md §12.10).</summary>
// Rodzaj typowego błędu.
public enum MistakeKind
{
    /// <summary>An initial condition left out in ℒ of a derivative.</summary>
    // Zgubiony warunek początkowy.
    LostCondition,

    /// <summary>sX(s) + x(0⁺) instead of sX(s) − x(0⁺).</summary>
    // Zły znak przy x(0⁺).
    ConditionSign,

    /// <summary>s·x(0⁺) and x′(0⁺) swapped in ℒ of the second derivative.</summary>
    // Zamienione s·x(0⁺) i x′(0⁺).
    SwappedConditions,

    /// <summary>The transform of a constant written without 1/s (4 instead of 4/s).</summary>
    // Stała bez 1/s.
    ConstantWithoutS,

    /// <summary>A pole with the wrong sign (e^(2t) instead of e^(−2t)).</summary>
    // Zły znak bieguna.
    PoleSign,

    /// <summary>The factor 1/(n−1)! of a multiple pole left out.</summary>
    // Pominięte 1/(n−1)!.
    MissingFactorial,

    /// <summary>The constant taken out in front of ℒ⁻¹ lost.</summary>
    // Zgubiona stała sprzed ℒ⁻¹.
    LostConstant,

    /// <summary>A mistake in completing the square: the sine without 1/ω or the second part of the numerator lost.</summary>
    // Błąd w dopełnieniu do kwadratu.
    CompletingSquare,
}
