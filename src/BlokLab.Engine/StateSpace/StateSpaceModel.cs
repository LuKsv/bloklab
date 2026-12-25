// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>
/// A linear state-space model <c>ẋ = Ax + Bu, y = Cx + Du</c> with exact matrices (entries may contain parameters).
/// <c>A</c> is n×n, <c>B</c> is n×m, <c>C</c> is p×n and <c>D</c> is p×m.
/// </summary>
// Model w przestrzeni stanu: macierze A, B, C, D.
public sealed class StateSpaceModel
{
    /// <summary>The largest order the step-by-step solution accepts.</summary>
    // Najwyższy rząd.
    public const int MaxOrder = 6;

    /// <summary>A model from the four matrices.</summary>
    /// <exception cref="ArgumentException">The sizes do not fit, or the order is zero or higher than <see cref="MaxOrder"/>.</exception>
    // Tworzy model i sprawdza rozmiary.
    public StateSpaceModel(RationalMatrix a, RationalMatrix b, RationalMatrix c, RationalMatrix d)
    {
        // A musi być podana.
        ArgumentNullException.ThrowIfNull(a);
        // B musi być podana.
        ArgumentNullException.ThrowIfNull(b);
        // C musi być podana.
        ArgumentNullException.ThrowIfNull(c);
        // D musi być podana.
        ArgumentNullException.ThrowIfNull(d);
        // A kwadratowa.
        if (!a.IsSquare)
        {
            // Błąd.
            throw new ArgumentException($"Macierz A musi być kwadratowa, a ma rozmiar {a.RowCount}×{a.ColumnCount}.", nameof(a));
        }

        // Za wysoki rząd.
        if (a.RowCount > MaxOrder)
        {
            // Błąd.
            throw new ArgumentException($"Rząd układu jest za wysoki (najwyżej {MaxOrder}).", nameof(a));
        }

        // B tyle wierszy co A.
        if (b.RowCount != a.RowCount)
        {
            // Błąd.
            throw new ArgumentException($"Macierz B musi mieć tyle wierszy co A ({a.RowCount}), a ma {b.RowCount}.", nameof(b));
        }

        // C tyle kolumn co A.
        if (c.ColumnCount != a.RowCount)
        {
            // Błąd.
            throw new ArgumentException($"Macierz C musi mieć tyle kolumn co A ({a.RowCount}), a ma {c.ColumnCount}.", nameof(c));
        }

        // D zgodna z C i B.
        if (d.RowCount != c.RowCount || d.ColumnCount != b.ColumnCount)
        {
            // Błąd.
            throw new ArgumentException($"Macierz D musi mieć rozmiar {c.RowCount}×{b.ColumnCount} (wyjścia × wejścia), a ma {d.RowCount}×{d.ColumnCount}.", nameof(d));
        }

        // Zapamiętujemy A.
        A = a;
        // B.
        B = b;
        // C.
        C = c;
        // D.
        D = d;
    }

    /// <summary>The state matrix.</summary>
    // Macierz stanu.
    public RationalMatrix A { get; }

    /// <summary>The input matrix.</summary>
    // Macierz wejścia.
    public RationalMatrix B { get; }

    /// <summary>The output matrix.</summary>
    // Macierz wyjścia.
    public RationalMatrix C { get; }

    /// <summary>The feedthrough matrix.</summary>
    // Macierz bezpośrednia.
    public RationalMatrix D { get; }

    /// <summary>The number of states n.</summary>
    // Rząd.
    public int Order => A.RowCount;

    /// <summary>The number of inputs m.</summary>
    // Liczba wejść.
    public int Inputs => B.ColumnCount;

    /// <summary>The number of outputs p.</summary>
    // Liczba wyjść.
    public int Outputs => C.RowCount;

    /// <summary>The transfer matrix <c>G(s) = C(sI − A)⁻¹B + D</c>, p×m.</summary>
    // Transmitancja C(sI − A)⁻¹B + D.
    public RationalMatrix Transfer() => (C * RationalMatrix.SMinusA(A, Symbol.S).Inverse() * B) + D;
}
