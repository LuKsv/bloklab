using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

/// <summary>The spoken Polish words of formulas for screen readers (LDZ-027).</summary>
public class SpokenFormatterTests
{
    private static MathNode N(long value) => new MathNode.Number(new BigRational(value));

    private static MathNode Sym(string letter, string? subscript = null) => new MathNode.Symbol(letter, subscript);

    private static MathNode Of(string letter, MathNode argument) => new MathNode.Evaluated(Sym(letter), argument);

    private static MathNode AtZero(MathNode expression) => new MathNode.Evaluated(expression, new MathNode.OneSided(N(0)));

    private static MathNode Pow(MathNode @base, MathNode exponent) => new MathNode.Power(@base, exponent);

    private static MathNode Frac(MathNode numerator, MathNode denominator) => new MathNode.Fraction(numerator, denominator);

    // The five examples of the step.

    [Fact]
    public void Response_IsSpokenAsInTheClass()
    {
        // x(t) = 2e^(−2t)
        MathNode node = MathNode.EquationOf(Of("x", Sym("t")), MathNode.ProductOf(N(2), Pow(Sym("e"), MathNode.SumOf(MathNode.Minus(MathNode.ProductOf(N(2), Sym("t")))))));

        Assert.Equal("x od t równa się dwa e do potęgi minus dwa t", SpokenFormatter.Format(node));
    }

    [Fact]
    public void Transform_WithACompoundFraction_SaysNumeratorAndDenominator()
    {
        // F(s) = (s + 1)/(s² + 4)
        MathNode node = MathNode.EquationOf(Of("F", Sym("s")), Frac(MathNode.SumOf(MathNode.Plus(Sym("s")), MathNode.Plus(N(1))), MathNode.SumOf(MathNode.Plus(Pow(Sym("s"), N(2))), MathNode.Plus(N(4)))));

        Assert.Equal("F od s równa się ułamek, licznik: s plus jeden, mianownik: s kwadrat plus cztery", SpokenFormatter.Format(node));
    }

    [Fact]
    public void Equation_WithDerivatives_SaysPrimAndBis()
    {
        // y″ + 4y′ + 13y = 0
        MathNode node = MathNode.EquationOf(
            MathNode.SumOf(MathNode.Plus(new MathNode.Derivative(Sym("y"), 2)), MathNode.Plus(MathNode.ProductOf(N(4), new MathNode.Derivative(Sym("y")))), MathNode.Plus(MathNode.ProductOf(N(13), Sym("y")))),
            N(0));

        Assert.Equal("y bis plus cztery y prim plus trzynaście y równa się zero", SpokenFormatter.Format(node));
    }

    [Fact]
    public void InitialCondition_SaysZeroPlus()
    {
        // y′(0+) = −1/2
        MathNode node = MathNode.EquationOf(AtZero(new MathNode.Derivative(Sym("y"))), MathNode.SumOf(MathNode.Minus(new MathNode.Number(new BigRational(1, 2)))));

        Assert.Equal("y prim od zero plus równa się minus jeden przez dwa", SpokenFormatter.Format(node));
    }

    [Fact]
    public void LaplaceOfASine_SaysTheTransformAndGreekLetters()
    {
        // ℒ{sin(ωt)} = ω/(s² + ω²)
        MathNode node = MathNode.EquationOf(
            new MathNode.Function("ℒ", new MathNode.Function("sin", MathNode.ProductOf(Sym("ω"), Sym("t"))), FunctionBrackets.Curly),
            Frac(Sym("ω"), MathNode.SumOf(MathNode.Plus(Pow(Sym("s"), N(2))), MathNode.Plus(Pow(Sym("ω"), N(2))))));

        Assert.Equal("transformata Laplace’a z sinus od omega t równa się ułamek, licznik: omega, mianownik: s kwadrat plus omega kwadrat", SpokenFormatter.Format(node));
    }

    // Other nodes.

    [Theory]
    [MemberData(nameof(Cases))]
    public void OtherNodes_AreSpoken(MathNode node, string expected) => Assert.Equal(expected, SpokenFormatter.Format(node));

    public static TheoryData<MathNode, string> Cases() => new()
    {
        { Frac(N(1), Sym("s")), "jeden przez s" },
        { new MathNode.Step(Sym("t")), "skok jednostkowy od t" },
        { Pow(Sym("s"), N(3)), "s sześcian" },
        { Pow(Sym("s"), N(5)), "s do potęgi pięć" },
        { MathNode.ProductOf(N(3), N(4)), "trzy razy cztery" },
        { N(125), "125" },
        { Sym("G", "1"), "G 1" },
        { MathNode.RowOf(Sym("Y"), new MathNode.Group(Sym("s"))), "Y od s" },
        { new MathNode.Root(Sym("x")), "pierwiastek z x" },
        { new MathNode.Derivative(Sym("x"), 1, DerivativeNotation.Leibniz), "pochodna x po t" },
        { Pow(MathNode.SumOf(MathNode.Plus(Sym("s")), MathNode.Plus(N(1))), N(2)), "nawias s plus jeden zamknij nawias kwadrat" },
        { new MathNode.Boxed(Of("x", Sym("t"))), "w ramce: x od t" },
    };

    [Fact]
    public void Null_IsRejected() => Assert.Throws<ArgumentNullException>(() => SpokenFormatter.Format(null!));
}
