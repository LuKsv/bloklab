using BlokLab.Algebra;

namespace BlokLab.Engine.SteadyState;

/// <summary>One error constant (Kp, Kv or Ka): a finite value (a number or a function of the parameters) or infinity.</summary>
public sealed record ErrorConstant
{
    private ErrorConstant(RationalFunction? value) => Value = value;

    /// <summary>The value, or null for infinity.</summary>
    public RationalFunction? Value { get; }

    /// <summary>Whether the constant is infinite (the loop has enough integrators).</summary>
    public bool IsInfinite => Value is null;

    /// <summary>Infinity.</summary>
    public static ErrorConstant Infinity { get; } = new((RationalFunction?)null);

    /// <summary>A finite constant.</summary>
    public static ErrorConstant Of(RationalFunction value) => new(value ?? throw new ArgumentNullException(nameof(value)));
}
