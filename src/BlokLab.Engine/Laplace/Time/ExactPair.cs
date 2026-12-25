// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>A complex number Re + j·Im with exact parts that may hold parameters and roots: for e^((a + jω)t) in integrals.</summary>
// Dokładna liczba zespolona: część rzeczywista i urojona.
internal readonly record struct ExactPair(RationalFunction Re, RationalFunction Im)
{
    // Czy zero.
    public bool IsZero => Re.IsZero && Im.IsZero;

    // Suma.
    public static ExactPair operator +(ExactPair x, ExactPair y) => new(Surds.Reduce(x.Re + y.Re), Surds.Reduce(x.Im + y.Im));

    // Różnica.
    public static ExactPair operator -(ExactPair x, ExactPair y) => new(Surds.Reduce(x.Re - y.Re), Surds.Reduce(x.Im - y.Im));

    // Iloczyn.
    public static ExactPair operator *(ExactPair x, ExactPair y) =>
        new(Surds.Reduce((x.Re * y.Re) - (x.Im * y.Im)), Surds.Reduce((x.Re * y.Im) + (x.Im * y.Re)));

    // Razy liczba rzeczywista.
    public ExactPair Times(RationalFunction factor) => new(Surds.Reduce(Re * factor), Surds.Reduce(Im * factor));

    // 1/(x + jy) = (x − jy)/(x² + y²).
    public ExactPair Inverse()
    {
        // |z|².
        RationalFunction norm = Surds.Reduce((Re * Re) + (Im * Im));
        // Odwrotność.
        return new(Surds.Reduce(Re / norm), Surds.Reduce(-Im / norm));
    }
}
