using BlokLab.Algebra.Parsing;

namespace BlokLab.Algebra.Tests;

public class RationalMatrixTests
{
    private static RationalFunction R(string text) => ExprParser.Parse(text).Value!.ToRationalFunction();

    private static RationalMatrix M(params string[][] rows) => new(rows.Select(row => row.Select(R)));

    // A = [[0, 1], [-2, -3]]: sI - A = [[s, -1], [2, s + 3]], det = s(s + 3) + 2 = s² + 3s + 2 = (s + 1)(s + 2).
    private static readonly RationalMatrix A2 = M(["0", "1"], ["-2", "-3"]);

    [Fact]
    public void SMinusA_OfA2x2_IsTheHandMatrix()
    {
        RationalMatrix m = RationalMatrix.SMinusA(A2, Symbol.S);

        Assert.Equal(M(["s", "-1"], ["2", "s+3"]), m);
        Assert.Equal(R("s^2+3*s+2"), m.Determinant());
    }

    [Fact]
    public void Inverse_OfSMinusA_2x2_IsTheAdjugateOverTheDeterminant()
    {
        RationalMatrix m = RationalMatrix.SMinusA(A2, Symbol.S);

        // (sI - A)⁻¹ = 1/(s² + 3s + 2) · [[s + 3, 1], [-2, s]]
        Assert.Equal(M(["(s+3)/(s^2+3*s+2)", "1/(s^2+3*s+2)"], ["-2/(s^2+3*s+2)", "s/(s^2+3*s+2)"]), m.Inverse());
        Assert.Equal(RationalMatrix.Identity(2), m * m.Inverse());
        Assert.Equal(RationalMatrix.Identity(2), m.Inverse() * m);
    }

    // The companion matrix of s³ + 6s² + 11s + 6: sI - A = [[s, -1, 0], [0, s, -1], [6, 11, s + 6]].
    private static readonly RationalMatrix A3 = M(["0", "1", "0"], ["0", "0", "1"], ["-6", "-11", "-6"]);

    [Fact]
    public void Determinant_Of3x3_IsTheCharacteristicPolynomial() =>
        Assert.Equal(R("s^3+6*s^2+11*s+6"), RationalMatrix.SMinusA(A3, Symbol.S).Determinant());

    [Fact]
    public void Cofactors_Of3x3_MatchTheHandValues()
    {
        RationalMatrix m = RationalMatrix.SMinusA(A3, Symbol.S);

        Assert.Equal(R("s^2+6*s+11"), m.Cofactor(0, 0));   // det [[s, -1], [11, s + 6]]
        Assert.Equal(R("1"), m.Cofactor(2, 0));            // det [[-1, 0], [s, -1]], sign +
        Assert.Equal(R("s"), m.Cofactor(2, 1));            // -det [[s, 0], [0, -1]] = s
        Assert.Equal(R("s^2"), m.Cofactor(2, 2));          // det [[s, -1], [0, s]]
    }

    [Fact]
    public void Inverse_Of3x3_MultipliesBackToTheIdentity_AndItsLastColumnIsOneSS2OverTheDeterminant()
    {
        RationalMatrix m = RationalMatrix.SMinusA(A3, Symbol.S);
        RationalMatrix inverse = m.Inverse();

        Assert.Equal(RationalMatrix.Identity(3), m * inverse);
        Assert.Equal(RationalMatrix.Identity(3), inverse * m);
        RationalFunction d = R("s^3+6*s^2+11*s+6");
        Assert.Equal([R("1") / d, R("s") / d, R("s^2") / d], [inverse[0, 2], inverse[1, 2], inverse[2, 2]]);
    }

    [Fact]
    public void AdjugateTimesTheMatrix_IsTheDeterminantTimesTheIdentity()
    {
        RationalMatrix m = RationalMatrix.SMinusA(A3, Symbol.S);

        Assert.Equal(RationalMatrix.Identity(3).Scale(m.Determinant()), m * m.Adjugate());
    }

    [Fact]
    public void Entries_WithAParameter_StayExact()
    {
        // [[K, 1], [1, s]]: det = K s - 1; the inverse is 1/(K s - 1) · [[s, -1], [-1, K]].
        RationalMatrix m = M(["K", "1"], ["1", "s"]);

        Assert.Equal(R("K*s-1"), m.Determinant());
        Assert.Equal(RationalMatrix.Identity(2), m * m.Inverse());
    }

    [Fact]
    public void Arithmetic_AddsSubtractsMultipliesAndTransposes()
    {
        RationalMatrix a = M(["1", "2"], ["3", "4"]);
        RationalMatrix b = M(["0", "1"], ["1", "0"]);

        Assert.Equal(M(["1", "3"], ["4", "4"]), a + b);
        Assert.Equal(M(["1", "1"], ["2", "4"]), a - b);
        Assert.Equal(M(["2", "1"], ["4", "3"]), a * b);
        Assert.Equal(M(["1", "3"], ["2", "4"]), a.Transpose());
        Assert.Equal(R("-2"), a.Determinant());
        Assert.Equal(3, M(["1", "2", "3"]).Transpose().RowCount);
    }

    [Fact]
    public void ARowSwap_ChangesTheSignOfTheDeterminant() =>
        Assert.Equal(R("-1"), M(["0", "1"], ["1", "0"]).Determinant());

    [Fact]
    public void SingularMatrix_HasZeroDeterminant_AndNoInverse()
    {
        RationalMatrix singular = M(["1", "2"], ["2", "4"]);

        Assert.True(singular.Determinant().IsZero);
        Assert.Contains("osobliwa", Assert.Throws<InvalidOperationException>(singular.Inverse).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OneByOne_AndRectangular_Behave()
    {
        Assert.Equal(R("s+2"), M(["s+2"]).Determinant());
        Assert.Equal(M(["1/(s+2)"]), M(["s+2"]).Inverse());
        RationalMatrix wide = M(["1", "2", "3"]);
        Assert.Equal(1, wide.RowCount);
        Assert.Equal(3, wide.ColumnCount);
        Assert.Throws<ArgumentException>(wide.Determinant);
        Assert.Throws<ArgumentException>(() => wide * wide);
        Assert.Throws<ArgumentException>(() => wide + M(["1"]));
        Assert.Throws<ArgumentException>(() => RationalMatrix.SMinusA(wide, Symbol.S));
    }

    [Fact]
    public void Construction_RejectsRaggedAndEmptyMatrices()
    {
        Assert.Throws<ArgumentException>(() => M(["1"], ["1", "2"]));
        Assert.Throws<ArgumentException>(() => new RationalMatrix([]));
        Assert.Throws<ArgumentException>(() => new RationalMatrix([[]]));
    }
}
