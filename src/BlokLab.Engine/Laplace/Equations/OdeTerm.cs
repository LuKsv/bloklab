// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// One term of a side of a linear differential equation as the user typed it: <c>Coefficient · x⁽ᴼʳᵈᵉʳ⁾(t)</c> for the
/// unknown, or <c>Coefficient · f(t)</c> for a known function of time (<see cref="Known"/> has the coefficient 1).
/// The coefficient is a number or an expression of the parameters (<see cref="ParamValue"/>).
/// </summary>
/// <param name="Coefficient">The factor in front (never zero).</param>
/// <param name="Order">The order of the derivative of the unknown (0 for the unknown itself); 0 for a known function.</param>
/// <param name="Known">The known function of time with the coefficient 1, or null for the unknown.</param>
// Wyraz równania: współczynnik razy pochodna niewiadomej albo znany sygnał.
public sealed record OdeTerm(RationalFunction Coefficient, int Order, ParamTimeTerm? Known)
{
    /// <summary>True for a derivative of the unknown (or the unknown itself).</summary>
    // Czy to pochodna niewiadomej.
    public bool IsUnknown => Known is null;

    /// <summary>The name of the unknown of this term in a system (LWE-007); null for a known term.</summary>
    // Nazwa niewiadomej wyrazu (w układzie).
    public string? Function { get; init; }

    /// <summary>τ of a delayed step <c>1(t − τ)</c> or of an impulse <c>δ(t − τ)</c>; null for an ordinary term.</summary>
    // Opóźnienie (dla skoku lub impulsu przesuniętego).
    public BigRational? Delay { get; init; }

    /// <summary>True for an impulse <c>δ(t − τ)</c> (<see cref="Delay"/> holds τ, possibly 0).</summary>
    // Czy impuls.
    public bool Impulse { get; init; }

    /// <summary>True for a delayed step or an impulse: solved by the shift theorem, not by the table of the forcing.</summary>
    // Czy przesunięty.
    public bool IsShifted => Delay is not null;

    /// <summary>True for the integral of the unknown from 0 to t (<see cref="Order"/> is −1, LRR-016).</summary>
    // Czy całka niewiadomej.
    public bool IsIntegral => IsUnknown && Order < 0;

    /// <summary>The known function with its coefficient; null for the unknown.</summary>
    // Znany sygnał razy współczynnik.
    public ParamTimeTerm? KnownWithCoefficient => Known?.WithCoefficient(Coefficient * Known.Coefficient);

    /// <summary>The same term with the opposite sign.</summary>
    // Wyraz z przeciwnym znakiem.
    public OdeTerm Negated() => this with { Coefficient = -Coefficient };
}
