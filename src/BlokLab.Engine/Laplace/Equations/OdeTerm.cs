using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// One term of a side of a linear differential equation as the user typed it: <c>Coefficient · x⁽ᴼʳᵈᵉʳ⁾(t)</c> for the
/// unknown, or <c>Coefficient · f(t)</c> for a known function of time (<see cref="Known"/> has the coefficient 1).
/// </summary>
/// <param name="Coefficient">The factor in front (never zero).</param>
/// <param name="Order">The order of the derivative of the unknown (0 for the unknown itself); 0 for a known function.</param>
/// <param name="Known">The known function of time with the coefficient 1, or null for the unknown.</param>
public sealed record OdeTerm(BigRational Coefficient, int Order, TimeTerm? Known)
{
    /// <summary>True for a derivative of the unknown (or the unknown itself).</summary>
    public bool IsUnknown => Known is null;

    /// <summary>The known function with its coefficient; null for the unknown.</summary>
    public TimeTerm? KnownWithCoefficient =>
        Known is null ? null : new TimeTerm(Coefficient * Known.Coefficient, Known.Power, Known.Rate, Known.Shape, Known.Frequency);

    /// <summary>The same term with the opposite sign.</summary>
    public OdeTerm Negated() => this with { Coefficient = -Coefficient };
}
