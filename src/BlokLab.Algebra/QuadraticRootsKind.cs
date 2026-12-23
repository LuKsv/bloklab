// Przestrzeń nazw silnika algebry.
namespace BlokLab.Algebra;

/// <summary>What the roots of a quadratic trinomial are like, decided by the sign of the discriminant.</summary>
// Typ wyliczeniowy: rodzaj pierwiastków trójmianu według znaku Δ.
public enum QuadraticRootsKind
{
    /// <summary>Δ &gt; 0: two different real roots.</summary>
    // Δ > 0: dwa różne pierwiastki rzeczywiste.
    TwoReal,

    /// <summary>Δ = 0: one double real root.</summary>
    // Δ = 0: jeden pierwiastek podwójny.
    Double,

    /// <summary>Δ &lt; 0: a pair of complex conjugate roots σ ± jω.</summary>
    // Δ < 0: para zespolona sprzężona.
    Complex,
}
