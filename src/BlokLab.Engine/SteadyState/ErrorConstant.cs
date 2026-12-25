// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>One error constant (Kp, Kv or Ka): a finite value (a number or a function of the parameters) or infinity.</summary>
// Stała uchybowa: wartość albo nieskończoność.
public sealed record ErrorConstant
{
    // Konstruktor prywatny.
    private ErrorConstant(RationalFunction? value) => Value = value;

    /// <summary>The value, or null for infinity.</summary>
    // Wartość (brak = nieskończoność).
    public RationalFunction? Value { get; }

    /// <summary>Whether the constant is infinite (the loop has enough integrators).</summary>
    // Czy nieskończona.
    public bool IsInfinite => Value is null;

    /// <summary>Infinity.</summary>
    // Nieskończoność.
    public static ErrorConstant Infinity { get; } = new((RationalFunction?)null);

    /// <summary>A finite constant.</summary>
    // Stała o wartości.
    public static ErrorConstant Of(RationalFunction value) => new(value ?? throw new ArgumentNullException(nameof(value)));
}
