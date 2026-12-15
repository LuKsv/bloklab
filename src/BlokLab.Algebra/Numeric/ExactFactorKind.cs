namespace BlokLab.Algebra.Numeric;

/// <summary>How the roots of a factor of an <see cref="ExactFactorization"/> are known.</summary>
public enum ExactFactorKind
{
    /// <summary>A linear factor s − r with a rational root r.</summary>
    RationalRoot,

    /// <summary>A quadratic factor with two real irrational roots p ± q√d (exact).</summary>
    IrrationalRealRoots,

    /// <summary>A quadratic factor with a complex pair σ ± jω (exact, ω may contain a square root).</summary>
    ComplexPair,

    /// <summary>A factor of degree 3 or more that has no exact form; its roots are numeric approximations.</summary>
    Approximate,
}
