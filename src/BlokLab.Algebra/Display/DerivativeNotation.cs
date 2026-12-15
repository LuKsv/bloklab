namespace BlokLab.Algebra.Display;

/// <summary>How a <see cref="MathNode.Derivative"/> is written.</summary>
public enum DerivativeNotation
{
    /// <summary>Primes: x′, x″, x‴ (x⁽⁴⁾ for higher orders).</summary>
    Prime,

    /// <summary>Leibniz fraction: dx/dt, d²x/dt².</summary>
    Leibniz,
}
