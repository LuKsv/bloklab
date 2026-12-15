namespace BlokLab.Algebra;

/// <summary>What the roots of a quadratic trinomial are like, decided by the sign of the discriminant.</summary>
public enum QuadraticRootsKind
{
    /// <summary>Δ &gt; 0: two different real roots.</summary>
    TwoReal,

    /// <summary>Δ = 0: one double real root.</summary>
    Double,

    /// <summary>Δ &lt; 0: a pair of complex conjugate roots σ ± jω.</summary>
    Complex,
}
