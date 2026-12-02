using System.Numerics;

namespace BlokLab.Algebra.Tests;

public class BigRationalArithmeticTests
{
    private const int Seed = 20261202;
    private const int Cases = 500;

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    // Examples

    [Fact]
    public void Add_TwoFractions_ReturnsReducedSum()
    {
        Assert.Equal(R(5, 6), R(1, 2) + R(1, 3));
        Assert.Equal(R(1), R(1, 2) + R(1, 2));
        Assert.Equal(R(0), R(-2, 3) + R(2, 3));
    }

    [Fact]
    public void Subtract_TwoFractions_ReturnsReducedDifference()
    {
        Assert.Equal(R(1, 6), R(1, 2) - R(1, 3));
        Assert.Equal(R(-1, 6), R(1, 3) - R(1, 2));
    }

    [Fact]
    public void Multiply_TwoFractions_ReturnsReducedProduct()
    {
        Assert.Equal(R(1, 2), R(2, 3) * R(3, 4));
        Assert.Equal(R(-3), R(-3, 5) * R(5));
        Assert.Equal(R(0), R(7, 9) * BigRational.Zero);
    }

    [Fact]
    public void Divide_TwoFractions_ReturnsReducedQuotient()
    {
        Assert.Equal(R(2), R(1, 2) / R(1, 4));
        Assert.Equal(R(-9, 10), R(3, 5) / R(-2, 3));
    }

    [Fact]
    public void Divide_ByZero_ThrowsDivideByZeroException()
    {
        Assert.Throws<DivideByZeroException>(() => R(1, 2) / BigRational.Zero);
        Assert.Throws<DivideByZeroException>(() => BigRational.Zero / default(BigRational));
    }

    [Fact]
    public void Operators_MixedWithIntegers_UseImplicitConversion()
    {
        Assert.Equal(R(3, 2), R(1, 2) + 1);
        Assert.Equal(R(1, 4), 1 / R(4));
        Assert.Equal(R(2, 3), 2L * R(1, 3));
    }

    [Fact]
    public void UnaryMinus_NegatesValue()
    {
        Assert.Equal(R(1, 2), -R(-1, 2));
        Assert.Equal(R(-3), -R(3));
        Assert.Equal(BigRational.Zero, -BigRational.Zero);
        Assert.Equal(BigInteger.One, (-default(BigRational)).Denominator);
    }

    [Theory]
    [InlineData(-1, 2, 1, 3, -1)]
    [InlineData(1, 3, -1, 2, 1)]
    [InlineData(1, 2, 2, 4, 0)]
    [InlineData(1, 3, 1, 2, -1)]
    [InlineData(-1, 3, -1, 2, 1)]
    [InlineData(0, 1, -1, 1000, 1)]
    [InlineData(7, 1, 7, 1, 0)]
    public void CompareTo_TwoValues_OrdersByValue(long n1, long d1, long n2, long d2, int expected)
    {
        BigRational left = R(n1, d1);
        BigRational right = R(n2, d2);

        Assert.Equal(expected, Math.Sign(left.CompareTo(right)));
        Assert.Equal(expected < 0, left < right);
        Assert.Equal(expected > 0, left > right);
        Assert.Equal(expected <= 0, left <= right);
        Assert.Equal(expected >= 0, left >= right);
    }

    [Fact]
    public void Sort_MixedValues_IsAscending()
    {
        var values = new List<BigRational> { R(1, 2), R(-3), R(2, 3), R(0), R(-1, 2), R(5, 10) };

        values.Sort();

        Assert.Equal([R(-3), R(-1, 2), R(0), R(1, 2), R(1, 2), R(2, 3)], values);
    }

    [Theory]
    [InlineData(-3, 4, 3, 4)]
    [InlineData(3, 4, 3, 4)]
    [InlineData(0, 1, 0, 1)]
    public void Abs_ReturnsNonNegativeValue(long n, long d, long expectedN, long expectedD)
    {
        Assert.Equal(R(expectedN, expectedD), R(n, d).Abs());
    }

    [Theory]
    [InlineData(-3, 4, -1)]
    [InlineData(0, 1, 0)]
    [InlineData(2, 9, 1)]
    public void Sign_ReturnsSignOfValue(long n, long d, int expected)
    {
        Assert.Equal(expected, R(n, d).Sign);
    }

    [Theory]
    [InlineData(2, 3, 3, 2)]
    [InlineData(-2, 3, -3, 2)]
    [InlineData(5, 1, 1, 5)]
    [InlineData(-1, 7, -7, 1)]
    public void Inverse_NonZero_SwapsNumeratorAndDenominatorKeepingSignOnTop(long n, long d, long expectedN, long expectedD)
    {
        BigRational inverse = R(n, d).Inverse();

        Assert.Equal(new BigInteger(expectedN), inverse.Numerator);
        Assert.Equal(new BigInteger(expectedD), inverse.Denominator);
    }

    [Fact]
    public void Inverse_Zero_ThrowsDivideByZeroException()
    {
        Assert.Throws<DivideByZeroException>(() => BigRational.Zero.Inverse());
    }

    [Theory]
    [InlineData(2, 3, 3, 8, 27)]
    [InlineData(-1, 2, 3, -1, 8)]
    [InlineData(-1, 2, 2, 1, 4)]
    [InlineData(2, 3, -2, 9, 4)]
    [InlineData(-1, 2, -3, -8, 1)]
    [InlineData(5, 7, 1, 5, 7)]
    [InlineData(5, 7, 0, 1, 1)]
    [InlineData(0, 1, 0, 1, 1)]
    [InlineData(0, 1, 4, 0, 1)]
    public void Pow_IntegerExponent_ReturnsExactPower(long n, long d, int exponent, long expectedN, long expectedD)
    {
        BigRational power = R(n, d).Pow(exponent);

        Assert.Equal(new BigInteger(expectedN), power.Numerator);
        Assert.Equal(new BigInteger(expectedD), power.Denominator);
    }

    [Fact]
    public void Pow_LargeExponent_IsExact()
    {
        BigRational power = R(3, 2).Pow(100);

        Assert.Equal(BigInteger.Pow(3, 100), power.Numerator);
        Assert.Equal(BigInteger.Pow(2, 100), power.Denominator);
    }

    [Fact]
    public void Pow_ZeroToNegativeExponent_ThrowsDivideByZeroException()
    {
        Assert.Throws<DivideByZeroException>(() => BigRational.Zero.Pow(-1));
    }

    [Fact]
    public void Pow_IntMinValueExponent_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => R(1, 2).Pow(int.MinValue));
    }

    // Properties (500 random cases, fixed seed)

    [Fact]
    public void Add_And_Multiply_AreCommutative()
    {
        Property.ForAll(Seed, Cases, r => (A: NextRational(r), B: NextRational(r)), c => Size(c.A, c.B), c =>
        {
            AssertNormalizedEqual(c.A + c.B, c.B + c.A);
            AssertNormalizedEqual(c.A * c.B, c.B * c.A);
        });
    }

    [Fact]
    public void Add_And_Multiply_AreAssociative()
    {
        Property.ForAll(Seed + 1, Cases, r => (A: NextRational(r), B: NextRational(r), C: NextRational(r)), c => Size(c.A, c.B, c.C), c =>
        {
            AssertNormalizedEqual((c.A + c.B) + c.C, c.A + (c.B + c.C));
            AssertNormalizedEqual((c.A * c.B) * c.C, c.A * (c.B * c.C));
        });
    }

    [Fact]
    public void Multiply_DistributesOverAdd()
    {
        Property.ForAll(Seed + 2, Cases, r => (A: NextRational(r), B: NextRational(r), C: NextRational(r)), c => Size(c.A, c.B, c.C), c =>
        {
            AssertNormalizedEqual(c.A * (c.B + c.C), (c.A * c.B) + (c.A * c.C));
        });
    }

    [Fact]
    public void Divide_ThenMultiply_ReturnsOriginal()
    {
        Property.ForAll(Seed + 3, Cases, r => (A: NextRational(r), B: NextNonZeroRational(r)), c => Size(c.A, c.B), c =>
        {
            AssertNormalizedEqual(c.A, (c.A / c.B) * c.B);
            AssertNormalizedEqual(c.A / c.B, c.A * c.B.Inverse());
        });
    }

    [Fact]
    public void Subtract_IsAddingNegation_AndAgreesWithCompare()
    {
        Property.ForAll(Seed + 4, Cases, r => (A: NextRational(r), B: NextRational(r)), c => Size(c.A, c.B), c =>
        {
            AssertNormalizedEqual(BigRational.Zero, c.A - c.A);
            AssertNormalizedEqual(c.A + -c.B, c.A - c.B);
            Assert.Equal((c.A - c.B).Sign, Math.Sign(c.A.CompareTo(c.B)));
        });
    }

    [Fact]
    public void Pow_AddsExponents()
    {
        Property.ForAll(Seed + 5, Cases, r => (A: NextNonZeroRational(r), M: r.Next(-6, 7), N: r.Next(-6, 7)), c => Size(c.A) + Math.Abs(c.M) + Math.Abs(c.N), c =>
        {
            AssertNormalizedEqual(c.A.Pow(c.M + c.N), c.A.Pow(c.M) * c.A.Pow(c.N));
        });
    }

    // Generators and helpers

    private static BigRational NextRational(Random random) =>
        new(NextInteger(random), NextNonZeroInteger(random));

    private static BigRational NextNonZeroRational(Random random) =>
        new(NextNonZeroInteger(random), NextNonZeroInteger(random));

    // Mostly small values (zeros, ones and common factors are frequent), sometimes up to 128 bits.
    private static BigInteger NextInteger(Random random)
    {
        if (random.Next(4) != 0)
        {
            return random.Next(-20, 21);
        }

        byte[] bytes = new byte[random.Next(1, 17)];
        random.NextBytes(bytes);
        var magnitude = new BigInteger(bytes, isUnsigned: true);
        return random.Next(2) == 0 ? magnitude : -magnitude;
    }

    private static BigInteger NextNonZeroInteger(Random random)
    {
        BigInteger value = NextInteger(random);
        return value.IsZero ? BigInteger.One : value;
    }

    private static int Size(params BigRational[] values) =>
        values.Sum(v => (int)(BigInteger.Abs(v.Numerator).GetBitLength() + v.Denominator.GetBitLength()));

    private static void AssertNormalizedEqual(BigRational expected, BigRational actual)
    {
        Assert.True(actual.Denominator.Sign > 0, $"Denominator of {actual} is not positive.");
        Assert.True(BigInteger.GreatestCommonDivisor(actual.Numerator, actual.Denominator).IsOne, $"{actual} is not in lowest terms.");
        Assert.Equal(expected, actual);
    }
}
