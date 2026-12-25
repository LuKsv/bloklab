// Kolekcje niezmienne; potem przestrzenie nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>A function of time for t ≥ 0 as a sum of table entries: the exact inverse Laplace transform of a rational function.</summary>
// Funkcja czasu z liczbowych wyrazów.
public sealed class TimeFunction
{
    /// <summary>Creates a function from its terms (in display order).</summary>
    // Konstruktor.
    public TimeFunction(IEnumerable<TimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Wyrazy.
        Terms = [.. terms];
    }

    /// <summary>The terms; empty means the zero function.</summary>
    // Wyrazy.
    public ImmutableArray<TimeTerm> Terms { get; }

    /// <summary>Adds the transforms of all terms; equal to the original function of s.</summary>
    // Transformata.
    public RationalFunction ToLaplace() => Terms.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());

    /// <summary>The sum as a display tree, e.g. <c>1 − e^(−t)</c>.</summary>
    // Wzór.
    public MathNode ToMathNode() =>
        Terms.IsEmpty
            ? new MathNode.Number(BigRational.Zero)
            : MathNode.SumOf(Terms.Select(term => new MathNode.SumTerm(term.Coefficient.Sign < 0, term.ToMathNode())));

    /// <summary>Whether every term decays: the response settles (poles with negative real parts only).</summary>
    // Czy wygasa do zera.
    public bool Decays => Terms.All(term => term.Rate.Sign < 0);
}
