using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>A complex number Re + j·Im with exact parts that may hold parameters and roots: for e^((a + jω)t) in integrals.</summary>
internal readonly record struct ExactPair(RationalFunction Re, RationalFunction Im)
{
    public bool IsZero => Re.IsZero && Im.IsZero;

    public static ExactPair operator +(ExactPair x, ExactPair y) => new(Surds.Reduce(x.Re + y.Re), Surds.Reduce(x.Im + y.Im));

    public static ExactPair operator -(ExactPair x, ExactPair y) => new(Surds.Reduce(x.Re - y.Re), Surds.Reduce(x.Im - y.Im));

    public static ExactPair operator *(ExactPair x, ExactPair y) =>
        new(Surds.Reduce((x.Re * y.Re) - (x.Im * y.Im)), Surds.Reduce((x.Re * y.Im) + (x.Im * y.Re)));

    public ExactPair Times(RationalFunction factor) => new(Surds.Reduce(Re * factor), Surds.Reduce(Im * factor));

    // 1/(x + jy) = (x − jy)/(x² + y²).
    public ExactPair Inverse()
    {
        RationalFunction norm = Surds.Reduce((Re * Re) + (Im * Im));
        return new(Surds.Reduce(Re / norm), Surds.Reduce(-Im / norm));
    }
}
