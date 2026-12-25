// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw residuów.
namespace BlokLab.Engine.Laplace.Residues;

/// <summary>One differentiation of a <see cref="ResidueExpression"/> with the quotient rule of every coefficient written out.</summary>
/// <param name="Source">The expression before differentiation.</param>
/// <param name="QuotientRules">The quotient rule <c>(f/g)′</c> of each coefficient <c>Rₖ</c>, in the order of <see cref="ResidueExpression.Coefficients"/>.</param>
/// <param name="Result">The derivative, reduced.</param>
// Krok pochodnej przy residuum bieguna wielokrotnego.
public sealed record ResidueDerivativeStep(ResidueExpression Source, ImmutableArray<DerivativeStep> QuotientRules, ResidueExpression Result);
