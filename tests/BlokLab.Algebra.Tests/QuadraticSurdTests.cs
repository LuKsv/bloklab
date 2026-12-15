using System.Numerics;

namespace BlokLab.Algebra.Tests;

/// <summary>Exact numbers a + b√d (LAL-001).</summary>
public class QuadraticSurdTests
{
    private static readonly int[] Radicands = [2, 3, 5, 6, 7, 10];

    private static BigRational Q(long n, long d = 1) => new(n, d);

    private static QuadraticSurd S(long a, long b, int d) => QuadraticSurd.Create(Q(a), Q(b), d);

    private static double Approx(QuadraticSurd x) =>
        (double)x.Rational.Numerator / (double)x.Rational.Denominator
        + ((double)x.Irrational.Numerator / (double)x.Irrational.Denominator * Math.Sqrt((double)x.Radicand));

    [Fact]
    public void Create_RationalPart_HasNoRadicand()
    {
        QuadraticSurd x = QuadraticSurd.Create(Q(3, 2), Q(0), 7);

        Assert.True(x.IsRational);
        Assert.Equal(BigInteger.One, x.Radicand);
        Assert.Equal(new QuadraticSurd(Q(3, 2)), x);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(4)]
    [InlineData(12)]
    [InlineData(18)]
    public void Create_RadicandNotSquareFree_Throws(int radicand) =>
        Assert.Throws<ArgumentException>(() => QuadraticSurd.Create(Q(1), Q(1), radicand));

    [Fact]
    public void Sqrt_KnownValues()
    {
        Assert.Equal(S(0, 2, 2), QuadraticSurd.Sqrt(Q(8)));
        Assert.Equal(S(0, 5, 2), QuadraticSurd.Sqrt(Q(50)));
        Assert.Equal(QuadraticSurd.Create(Q(0), Q(1, 2), 2), QuadraticSurd.Sqrt(Q(1, 2)));
        Assert.Equal(new QuadraticSurd(Q(3, 2)), QuadraticSurd.Sqrt(Q(9, 4)));
        Assert.Equal(QuadraticSurd.Zero, QuadraticSurd.Sqrt(Q(0)));
        Assert.Equal(S(0, 6, 5), QuadraticSurd.Sqrt(Q(180)));
    }

    [Fact]
    public void Sqrt_Negative_Throws() =>
        Assert.Throws<ArgumentException>(() => QuadraticSurd.Sqrt(Q(-2)));

    [Fact]
    public void Arithmetic_KnownResults()
    {
        QuadraticSurd a = S(1, 1, 2);   // 1 + √2
        QuadraticSurd b = S(1, -1, 2);  // 1 − √2

        Assert.Equal(new QuadraticSurd(Q(2)), a + b);
        Assert.Equal(S(0, 2, 2), a - b);
        Assert.Equal(new QuadraticSurd(Q(-1)), a * b);
        Assert.Equal(S(3, 2, 2), a * a);
        Assert.Equal(S(-3, -2, 2), a / b);                   // (1+√2)/(1−√2) = −3 − 2√2
        Assert.Equal(QuadraticSurd.Create(Q(0), Q(1, 4), 2), QuadraticSurd.One / S(0, 2, 2));  // 1/(2√2) = √2/4
    }

    [Fact]
    public void Division_RationalisesTheDenominator()
    {
        // 1/√2 = √2/2
        Assert.Equal(QuadraticSurd.Create(Q(0), Q(1, 2), 2), QuadraticSurd.One / S(0, 1, 2));
        // 1/(1 + √2) = √2 − 1
        Assert.Equal(S(-1, 1, 2), QuadraticSurd.One / S(1, 1, 2));
        // (1 + √2)/(2 − √2) = (1+√2)(2+√2)/2 = (4 + 3√2)/2
        Assert.Equal(QuadraticSurd.Create(Q(2), Q(3, 2), 2), S(1, 1, 2) / S(2, -1, 2));
    }

    [Fact]
    public void Division_ByZero_Throws() =>
        Assert.Throws<DivideByZeroException>(() => S(1, 1, 2) / QuadraticSurd.Zero);

    [Fact]
    public void Pow_PositiveZeroAndNegative()
    {
        QuadraticSurd a = S(1, 1, 2);

        Assert.Equal(QuadraticSurd.One, a.Pow(0));
        Assert.Equal(a, a.Pow(1));
        Assert.Equal(S(7, 5, 2), a.Pow(3));
        Assert.Equal(S(-1, 1, 2), a.Pow(-1));
        Assert.Equal(S(3, -2, 2), a.Pow(-2));   // (√2 − 1)² = 3 − 2√2
    }

    [Fact]
    public void Sign_IsExact_EvenWhenTheDoubleWouldBeClose()
    {
        // 99 − 70√2 > 0 although 70√2 = 98.99494...
        Assert.Equal(1, S(99, -70, 2).Sign);
        Assert.Equal(-1, S(-99, 70, 2).Sign);
        Assert.Equal(1, S(-1, 1, 2).Sign);
        Assert.Equal(-1, S(1, -1, 2).Sign);
        Assert.Equal(-1, S(-3, 2, 2).Sign);      // 2√2 < 3
        Assert.Equal(1, S(-2, 2, 2).Sign);
        Assert.Equal(0, QuadraticSurd.Zero.Sign);
        Assert.Equal(0, (S(1, 1, 2) - S(1, 1, 2)).Sign);
    }

    [Fact]
    public void Comparison_WithRationalNumbers()
    {
        QuadraticSurd root = S(0, 1, 2);

        Assert.True(root > new QuadraticSurd(Q(7, 5)));     // 1.4142 > 1.4
        Assert.True(root < new QuadraticSurd(Q(3, 2)));
        Assert.True(root <= S(0, 1, 2));
        Assert.True(root >= S(0, 1, 2));
        Assert.Equal(0, root.CompareTo(root));
    }

    [Fact]
    public void DifferentRadicands_ThrowWithADescription()
    {
        var error = Assert.Throws<InvalidOperationException>(() => S(0, 1, 2) + S(0, 1, 3));

        Assert.Contains("√2", error.Message, StringComparison.Ordinal);
        Assert.Contains("√3", error.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => S(0, 1, 2) * S(0, 1, 5));
        Assert.Throws<InvalidOperationException>(() => S(0, 1, 2).CompareTo(S(0, 1, 5)));
    }

    [Fact]
    public void RationalNumbers_MixWithAnyRadicand()
    {
        Assert.Equal(S(2, 1, 5), S(0, 1, 5) + 2);
        Assert.Equal(S(0, 3, 7), S(0, 1, 7) * 3);
    }

    [Fact]
    public void Equality_IsStructural_AndHashesAgree()
    {
        Assert.Equal(S(1, 2, 3), S(1, 2, 3));
        Assert.NotEqual(S(1, 2, 3), S(1, 2, 5));
        Assert.Equal(S(1, 2, 3).GetHashCode(), S(1, 2, 3).GetHashCode());
        Assert.True(S(1, 2, 3) == S(1, 2, 3));
        Assert.True(S(1, 2, 3) != S(1, 3, 3));
        Assert.Equal(new QuadraticSurd(Q(2)), S(1, 1, 3) + S(1, -1, 3));
    }

    [Fact]
    public void ToString_IsReadable()
    {
        Assert.Equal("1 + √2", S(1, 1, 2).ToString());
        Assert.Equal("1 - 3√5", S(1, -3, 5).ToString());
        Assert.Equal("-√3", S(0, -1, 3).ToString());
        Assert.Equal("5/2", new QuadraticSurd(Q(5, 2)).ToString());
    }

    private static QuadraticSurd Random(Random random, int radicand)
    {
        BigRational Part() => new(random.Next(-9, 10), random.Next(1, 6));
        return QuadraticSurd.Create(Part(), Part(), radicand);
    }

    private static (QuadraticSurd X, QuadraticSurd Y, QuadraticSurd Z) Triple(Random random)
    {
        int d = Radicands[random.Next(Radicands.Length)];
        return (Random(random, d), Random(random, d), Random(random, d));
    }

    [Fact]
    public void FieldLaws_HoldOnRandomData()
    {
        Property.ForAll(
            seed: 20260101,
            count: 2000,
            Triple,
            t => (int)(BigInteger.Abs(t.X.Rational.Numerator) + BigInteger.Abs(t.Y.Rational.Numerator) + BigInteger.Abs(t.Z.Rational.Numerator)),
            t =>
            {
                (QuadraticSurd x, QuadraticSurd y, QuadraticSurd z) = t;
                Assert.Equal(x + y, y + x);
                Assert.Equal(x * y, y * x);
                Assert.Equal((x + y) + z, x + (y + z));
                Assert.Equal((x * y) * z, x * (y * z));
                Assert.Equal(x * (y + z), (x * y) + (x * z));
                Assert.Equal(x, (x + y) - y);
                Assert.Equal(QuadraticSurd.Zero, x + -x);
                if (!y.IsZero)
                {
                    Assert.Equal(x, (x * y) / y);
                    Assert.Equal(QuadraticSurd.One, y * y.Inverse());
                }
            });
    }

    [Fact]
    public void SignAndOrder_AgreeWithDoubles_OnRandomData()
    {
        Property.ForAll(
            seed: 20260102,
            count: 2000,
            Triple,
            t => (int)BigInteger.Abs(t.X.Rational.Numerator),
            t =>
            {
                QuadraticSurd x = t.X;
                double value = Approx(x);
                if (Math.Abs(value) > 1e-9)
                {
                    Assert.Equal(Math.Sign(value), x.Sign);
                }

                double difference = Approx(t.X) - Approx(t.Y);
                if (Math.Abs(difference) > 1e-9)
                {
                    Assert.Equal(Math.Sign(difference), t.X.CompareTo(t.Y));
                }

                Assert.Equal(Approx(t.X) * Approx(t.Y), Approx(t.X * t.Y), 1e-9);
            });
    }
}
