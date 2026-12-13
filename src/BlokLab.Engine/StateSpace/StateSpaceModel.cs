using BlokLab.Algebra;

namespace BlokLab.Engine.StateSpace;

/// <summary>
/// A linear state-space model <c>ẋ = Ax + Bu, y = Cx + Du</c> with exact matrices (entries may contain parameters).
/// <c>A</c> is n×n, <c>B</c> is n×m, <c>C</c> is p×n and <c>D</c> is p×m.
/// </summary>
public sealed class StateSpaceModel
{
    /// <summary>The largest order the step-by-step solution accepts.</summary>
    public const int MaxOrder = 6;

    /// <summary>A model from the four matrices.</summary>
    /// <exception cref="ArgumentException">The sizes do not fit, or the order is zero or higher than <see cref="MaxOrder"/>.</exception>
    public StateSpaceModel(RationalMatrix a, RationalMatrix b, RationalMatrix c, RationalMatrix d)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(c);
        ArgumentNullException.ThrowIfNull(d);
        if (!a.IsSquare)
        {
            throw new ArgumentException($"Macierz A musi być kwadratowa, a ma rozmiar {a.RowCount}×{a.ColumnCount}.", nameof(a));
        }

        if (a.RowCount > MaxOrder)
        {
            throw new ArgumentException($"Rząd układu jest za wysoki (najwyżej {MaxOrder}).", nameof(a));
        }

        if (b.RowCount != a.RowCount)
        {
            throw new ArgumentException($"Macierz B musi mieć tyle wierszy co A ({a.RowCount}), a ma {b.RowCount}.", nameof(b));
        }

        if (c.ColumnCount != a.RowCount)
        {
            throw new ArgumentException($"Macierz C musi mieć tyle kolumn co A ({a.RowCount}), a ma {c.ColumnCount}.", nameof(c));
        }

        if (d.RowCount != c.RowCount || d.ColumnCount != b.ColumnCount)
        {
            throw new ArgumentException($"Macierz D musi mieć rozmiar {c.RowCount}×{b.ColumnCount} (wyjścia × wejścia), a ma {d.RowCount}×{d.ColumnCount}.", nameof(d));
        }

        A = a;
        B = b;
        C = c;
        D = d;
    }

    /// <summary>The state matrix.</summary>
    public RationalMatrix A { get; }

    /// <summary>The input matrix.</summary>
    public RationalMatrix B { get; }

    /// <summary>The output matrix.</summary>
    public RationalMatrix C { get; }

    /// <summary>The feedthrough matrix.</summary>
    public RationalMatrix D { get; }

    /// <summary>The number of states n.</summary>
    public int Order => A.RowCount;

    /// <summary>The number of inputs m.</summary>
    public int Inputs => B.ColumnCount;

    /// <summary>The number of outputs p.</summary>
    public int Outputs => C.RowCount;

    /// <summary>The transfer matrix <c>G(s) = C(sI − A)⁻¹B + D</c>, p×m.</summary>
    public RationalMatrix Transfer() => (C * RationalMatrix.SMinusA(A, Symbol.S).Inverse() * B) + D;
}
