using System.Numerics;

namespace BlokLab.Algebra.Tests;

/// <summary>Exact complex numbers over a + b√d (LAL-002).</summary>
public class ExactComplexTests
{
    private static BigRational Q(long n, long d = 1) => new(n, d);

    private static ExactComplex C(long re, long im) => new(new QuadraticSurd(Q(re)), new QuadraticSurd(Q(im)));

    private static QuadraticSurd S(long a, long b, int d) => QuadraticSurd.Create(Q(a), Q(b), d);

    [Fact]
    public void ProductWithTheConjugate_IsTheModulusSquared()
    {
        ExactComplex z = C(-2, 3);

        Assert.Equal(C(13, 0), z * z.Conjugate());          // (−2 + 3j)(−2 − 3j) = 13
        Assert.Equal(new QuadraticSurd(Q(13)), z.ModulusSquared);
    }

    [Fact]
    public void Arithmetic_KnownResults()
    {
        ExactComplex a = C(1, 2);
        ExactComplex b = C(3, -1);

        Assert.Equal(C(4, 1), a + b);
        Assert.Equal(C(-2, 3), a - b);
        Assert.Equal(C(5, 5), a * b);                       // (1+2j)(3−j) = 3 − j + 6j + 2 = 5 + 5j
        Assert.Equal(new ExactComplex(new QuadraticSurd(Q(1, 10)), new QuadraticSurd(Q(7, 10))), a / b);  // (1+2j)(3+j)/10 = (1 + 7j)/10
        Assert.Equal(C(-1, 0), ExactComplex.J * ExactComplex.J);
        Assert.Equal(C(-3, 4), C(1, 2).Pow(2));
        Assert.Equal(C(-1, 0), ExactComplex.J.Pow(6));
        Assert.Equal(new ExactComplex(new QuadraticSurd(Q(1, 5)), new QuadraticSurd(Q(-2, 5))), a.Pow(-1));
    }

    [Fact]
    public void RootsWithSquareRoots_AreExact()
    {
        // s = −1 ± j√2: (s + 1)² = −2, so s² + 2s + 3 = 0.
        var s = new ExactComplex(new QuadraticSurd(Q(-1)), S(0, 1, 2));
        ExactComplex value = (s * s) + (2 * s) + 3;

        Assert.True(value.IsZero);
        Assert.Equal(new QuadraticSurd(Q(3)), s.ModulusSquared);
        Assert.True((s * s.Conjugate()).IsReal);
    }

    [Fact]
    public void DivisionByZero_Throws() =>
        Assert.Throws<DivideByZeroException>(() => C(1, 1) / ExactComplex.Zero);

    [Fact]
    public void Argument_IsApproximate_AndMatchesTheNumericValue()
    {
        Assert.Equal(Math.PI / 4, C(1, 1).ApproximateArgument, 1e-12);
        Assert.Equal(Math.PI, C(-5, 0).ApproximateArgument, 1e-12);
        Assert.Equal(-Math.PI / 2, C(0, -2).ApproximateArgument, 1e-12);
        Assert.Equal(0, ExactComplex.Zero.ApproximateArgument);
        Assert.Equal(new Complex(-2, 3), C(-2, 3).ToApproximate());
    }

    [Fact]
    public void Equality_IsStructural()
    {
        Assert.Equal(C(1, 2), C(1, 2));
        Assert.NotEqual(C(1, 2), C(2, 1));
        Assert.True(C(1, 2) == C(1, 2));
        Assert.True(C(1, 2) != C(1, 3));
        Assert.Equal(C(1, 2).GetHashCode(), C(1, 2).GetHashCode());
    }

    [Fact]
    public void ToString_IsReadable()
    {
        Assert.Equal("-2 + 3j", C(-2, 3).ToString());
        Assert.Equal("1 - 4j", C(1, -4).ToString());
        Assert.Equal("j", ExactComplex.J.ToString());
        Assert.Equal("-j", (-ExactComplex.J).ToString());
        Assert.Equal("5", C(5, 0).ToString());
        Assert.Equal("-1 + (√2)j", new ExactComplex(new QuadraticSurd(Q(-1)), S(0, 1, 2)).ToString());
    }

    [Fact]
    public void FieldLaws_AndNumericAgreement_HoldOnRandomData()
    {
        Property.ForAll(
            seed: 20260103,
            count: 1500,
            random =>
            {
                int d = new[] { 2, 3, 5, 7 }[random.Next(4)];
                QuadraticSurd Part() => QuadraticSurd.Create(Q(random.Next(-6, 7), random.Next(1, 4)), Q(random.Next(-6, 7), random.Next(1, 4)), d);
                return (new ExactComplex(Part(), Part()), new ExactComplex(Part(), Part()), new ExactComplex(Part(), Part()));
            },
            t => (int)(BigInteger.Abs(t.Item1.Real.Rational.Numerator) + BigInteger.Abs(t.Item2.Real.Rational.Numerator)),
            t =>
            {
                (ExactComplex x, ExactComplex y, ExactComplex z) = t;
                Assert.Equal(x * y, y * x);
                Assert.Equal((x * y) * z, x * (y * z));
                Assert.Equal(x * (y + z), (x * y) + (x * z));
                if (!y.IsZero)
                {
                    Assert.Equal(x, (x * y) / y);
                }

                Complex product = x.ToApproximate() * y.ToApproximate();
                Complex exact = (x * y).ToApproximate();
                Assert.True(Complex.Abs(product - exact) < 1e-9, $"{product} vs {exact}");
            });
    }
}
