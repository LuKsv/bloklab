// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>How a <see cref="MathNode.Derivative"/> is written.</summary>
// Typ wyliczeniowy: sposób zapisu pochodnej.
public enum DerivativeNotation
{
    /// <summary>Primes: x′, x″, x‴ (x⁽⁴⁾ for higher orders).</summary>
    // Primy: x′, x″, x‴.
    Prime,

    /// <summary>Leibniz fraction: dx/dt, d²x/dt².</summary>
    // Ułamek Leibniza: dx/dt.
    Leibniz,
}
