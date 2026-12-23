// Przestrzeń nazw liczb przybliżonych i wielomianów jednej zmiennej.
namespace BlokLab.Algebra.Numeric;

/// <summary>How the roots of a factor of an <see cref="ExactFactorization"/> are known.</summary>
// Wyliczenie: jak znamy pierwiastki czynnika.
public enum ExactFactorKind
{
    /// <summary>A linear factor s − r with a rational root r.</summary>
    // Czynnik liniowy s − r z pierwiastkiem wymiernym.
    RationalRoot,

    /// <summary>A quadratic factor with two real irrational roots p ± q√d (exact).</summary>
    // Czynnik kwadratowy z dwoma pierwiastkami rzeczywistymi niewymiernymi p ± q√d.
    IrrationalRealRoots,

    /// <summary>A quadratic factor with a complex pair σ ± jω (exact, ω may contain a square root).</summary>
    // Czynnik kwadratowy z parą zespoloną σ ± jω.
    ComplexPair,

    /// <summary>A factor of degree 3 or more that has no exact form; its roots are numeric approximations.</summary>
    // Czynnik stopnia 3 lub wyższego bez wzoru dokładnego; pierwiastki tylko przybliżone.
    Approximate,
}
