namespace BlokLab.Algebra.Numeric;

/// <summary>
/// The quotient rule written out: (f/g)′ = (f′g − fg′)/g² with every part named, so that a solution can show the formula,
/// the substitution and the result.
/// </summary>
/// <param name="Numerator">f.</param>
/// <param name="Denominator">g.</param>
/// <param name="NumeratorDerivative">f′.</param>
/// <param name="DenominatorDerivative">g′.</param>
/// <param name="ResultNumerator">f′g − fg′ (not reduced).</param>
/// <param name="ResultDenominator">g² (not reduced).</param>
public sealed record DerivativeStep(
    UnivariatePolynomial Numerator,
    UnivariatePolynomial Denominator,
    UnivariatePolynomial NumeratorDerivative,
    UnivariatePolynomial DenominatorDerivative,
    UnivariatePolynomial ResultNumerator,
    UnivariatePolynomial ResultDenominator);
