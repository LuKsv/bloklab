using System.Xml.Linq;
using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

/// <summary>The formula nodes for the Laplace section (LAL-006): root, function, derivative, evaluated, step, delta, highlight, cancel, limit, box.</summary>
public class FunctionNodesTests
{
    private const string Ns = "xmlns=\"http://www.w3.org/1998/Math/MathML\"";

    private static MathNode N(long value) => new MathNode.Number(new BigRational(value));

    private static MathNode Sym(string letter, string? subscript = null) => new MathNode.Symbol(letter, subscript);

    private static MathNode Sum(MathNode left, MathNode right) => MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right));

    private static MathNode Difference(MathNode left, MathNode right) => MathNode.SumOf(MathNode.Plus(left), MathNode.Minus(right));

    private static MathNode Call(MathNode name, MathNode argument) => MathNode.RowOf(name, new MathNode.Group(argument));

    public static TheoryData<string, MathNode, string, string, string, string> Cases() => new()
    {
        {
            "square root",
            new MathNode.Root(N(2)),
            "sqrt(2)",
            "√2",
            @"\sqrt{2}",
            "<msqrt><mn>2</mn></msqrt>"
        },
        {
            "root of a sum",
            new MathNode.Root(Sum(Sym("x"), N(1))),
            "sqrt(x + 1)",
            "√(x + 1)",
            @"\sqrt{x + 1}",
            "<msqrt><mrow><mi>x</mi><mo>+</mo><mn>1</mn></mrow></msqrt>"
        },
        {
            "cube root",
            new MathNode.Root(Sym("x"), N(3)),
            "root(3, x)",
            "³√x",
            @"\sqrt[3]{x}",
            "<mroot><mi>x</mi><mn>3</mn></mroot>"
        },
        {
            "sine with round brackets",
            new MathNode.Function("sin", MathNode.ProductOf(N(3), Sym("t"))),
            "sin(3*t)",
            "sin(3t)",
            @"\sin\left(3 t\right)".Replace(@"\left(", "(").Replace(@"\right)", ")"),
            "<mrow><mi mathvariant=\"normal\">sin</mi><mo>⁡</mo><mo>(</mo><mrow><mn>3</mn><mo>⁢</mo><mi>t</mi></mrow><mo>)</mo></mrow>"
        },
        {
            "cosh without brackets",
            new MathNode.Function("cosh", Sym("t"), FunctionBrackets.None),
            "cosh t",
            "cosh t",
            @"\cosh t",
            "<mrow><mi mathvariant=\"normal\">cosh</mi><mo>⁡</mo><mi>t</mi></mrow>"
        },
        {
            "Laplace transform with curly brackets",
            new MathNode.Function("ℒ", Call(Sym("f"), Sym("t")), FunctionBrackets.Curly),
            "L{f (t)}",
            "ℒ{f (t)}",
            @"\mathcal{L}\{f (t)\}",
            "<mrow><mi>ℒ</mi><mo>⁡</mo><mo>{</mo><mrow><mi>f</mi><mrow><mo>(</mo><mi>t</mi><mo>)</mo></mrow></mrow><mo>}</mo></mrow>"
        },
        {
            "inverse Laplace transform",
            new MathNode.Function("ℒ⁻¹", Call(Sym("F"), Sym("s")), FunctionBrackets.Curly),
            "L^-1{F (s)}",
            "ℒ⁻¹{F (s)}",
            @"\mathcal{L}^{-1}\{F (s)\}",
            "<mrow><msup><mi>ℒ</mi><mrow><mo>−</mo><mn>1</mn></mrow></msup><mo>⁡</mo><mo>{</mo><mrow><mi>F</mi><mrow><mo>(</mo><mi>s</mi><mo>)</mo></mrow></mrow><mo>}</mo></mrow>"
        },
        {
            "first derivative with a prime",
            new MathNode.Derivative(Sym("x")),
            "x'",
            "x′",
            "x'",
            "<msup><mi>x</mi><mo>′</mo></msup>"
        },
        {
            "third derivative with primes",
            new MathNode.Derivative(Sym("x"), 3),
            "x'''",
            "x‴",
            "x'''",
            "<msup><mi>x</mi><mo>‴</mo></msup>"
        },
        {
            "fourth derivative",
            new MathNode.Derivative(Sym("x"), 4),
            "x^(4)",
            "x⁽⁴⁾",
            "x^{(4)}",
            "<msup><mi>x</mi><mo>(4)</mo></msup>"
        },
        {
            "Leibniz first derivative",
            new MathNode.Derivative(Sym("x"), 1, DerivativeNotation.Leibniz),
            "dx/dt",
            "dx/dt",
            @"\frac{\mathrm{d}x}{\mathrm{d}t}",
            "<mfrac><mrow><mi>d</mi><mi>x</mi></mrow><mrow><mi>d</mi><mi>t</mi></mrow></mfrac>"
        },
        {
            "Leibniz second derivative",
            new MathNode.Derivative(Sym("v"), 2, DerivativeNotation.Leibniz),
            "d^2v/dt^2",
            "d²v/dt²",
            @"\frac{\mathrm{d}^{2}v}{\mathrm{d}t^{2}}",
            "<mfrac><mrow><msup><mi>d</mi><mn>2</mn></msup><mi>v</mi></mrow><mrow><mi>d</mi><msup><mi>t</mi><mn>2</mn></msup></mrow></mfrac>"
        },
        {
            "initial value x(0+)",
            new MathNode.Evaluated(Sym("x"), new MathNode.OneSided(N(0))),
            "x(0+)",
            "x(0⁺)",
            "x(0^{+})",
            "<mrow><mi>x</mi><mrow><mo>(</mo><msup><mn>0</mn><mo>+</mo></msup><mo>)</mo></mrow></mrow>"
        },
        {
            "initial derivative x'(0+)",
            new MathNode.Evaluated(new MathNode.Derivative(Sym("x")), new MathNode.OneSided(N(0))),
            "x'(0+)",
            "x′(0⁺)",
            "x'(0^{+})",
            "<mrow><msup><mi>x</mi><mo>′</mo></msup><mrow><mo>(</mo><msup><mn>0</mn><mo>+</mo></msup><mo>)</mo></mrow></mrow>"
        },
        {
            "left-sided zero",
            new MathNode.OneSided(N(0), FromRight: false),
            "0-",
            "0⁻",
            "0^{-}",
            "<msup><mn>0</mn><mo>−</mo></msup>"
        },
        {
            "value with a bar",
            new MathNode.Evaluated(Call(Sym("F"), Sym("s")), MathNode.Negate(N(2)), Sym("s")),
            "F (s)|_(s=-2)",
            "F (s)|ₛ₌₋₂",
            @"\left. F (s) \right|_{s=-2}",
            "<msub><mrow><mrow><mi>F</mi><mrow><mo>(</mo><mi>s</mi><mo>)</mo></mrow></mrow><mo>|</mo></mrow><mrow><mi>s</mi><mo>=</mo><mrow><mo>−</mo><mn>2</mn></mrow></mrow></msub>"
        },
        {
            "unit step",
            new MathNode.Step(Sym("t")),
            "1(t)",
            "1(t)",
            @"1(t)",
            "<mrow><mn>1</mn><mrow><mo>(</mo><mi>t</mi><mo>)</mo></mrow></mrow>"
        },
        {
            "shifted step",
            new MathNode.Step(Difference(Sym("t"), Sym("τ"))),
            "1(t - τ)",
            "1(t − τ)",
            @"1(t - \tau)",
            "<mrow><mn>1</mn><mrow><mo>(</mo><mrow><mi>t</mi><mo>−</mo><mi>τ</mi></mrow><mo>)</mo></mrow></mrow>"
        },
        {
            "Dirac delta",
            new MathNode.Delta(Sym("t")),
            "delta(t)",
            "δ(t)",
            @"\delta(t)",
            "<mrow><mi>δ</mi><mrow><mo>(</mo><mi>t</mi><mo>)</mo></mrow></mrow>"
        },
        {
            "new part highlighted",
            new MathNode.Highlight(Sym("x"), HighlightKind.New),
            "x",
            "x",
            @"\textcolor{#2e7d32}{x}",
            "<mrow class=\"bl-new\"><mi>x</mi></mrow>"
        },
        {
            "replaced part highlighted",
            new MathNode.Highlight(Sym("x"), HighlightKind.Replaced),
            "x",
            "x",
            @"\textcolor{#c62828}{x}",
            "<mrow class=\"bl-replaced\"><mi>x</mi></mrow>"
        },
        {
            "noted part highlighted",
            new MathNode.Highlight(Sym("x"), HighlightKind.Note),
            "x",
            "x",
            @"\textcolor{#ef6c00}{x}",
            "<mrow class=\"bl-note\"><mi>x</mi></mrow>"
        },
        {
            "cancelled factor",
            new MathNode.Cancel(Group(Sum(Sym("s"), N(1)))),
            "cancel((s + 1))",
            "(̸s̸ ̸+̸ ̸1̸)̸".Replace(" ̸", " "),
            @"\cancel{(s + 1)}",
            "<mrow class=\"bl-cancel\"><mrow><mo>(</mo><mrow><mi>s</mi><mo>+</mo><mn>1</mn></mrow><mo>)</mo></mrow></mrow>"
        },
        {
            "limit",
            new MathNode.Limit(Sym("F"), Sym("s"), Sym("s", "k")),
            "lim(s -> s_k) F",
            "lim(s→sₖ) F",
            @"\lim_{s \to s_{k}} F",
            "<mrow><munder><mo>lim</mo><mrow><mi>s</mi><mo>→</mo><msub><mi>s</mi><mi>k</mi></msub></mrow></munder><mi>F</mi></mrow>"
        },
        {
            "boxed result",
            new MathNode.Boxed(Sym("x")),
            "box(x)",
            "⟦x⟧",
            @"\boxed{x}",
            "<mrow class=\"bl-boxed\"><mi>x</mi></mrow>"
        },
    };

    private static MathNode Group(MathNode inner) => new MathNode.Group(inner);

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryNode_IsFormattedInAllFourFormats(string name, MathNode node, string text, string unicode, string latex, string mathMl)
    {
        Assert.True(TextFormatter.Format(node) == text, $"{name}: text {TextFormatter.Format(node)}");
        Assert.True(UnicodeFormatter.Format(node) == unicode, $"{name}: unicode {UnicodeFormatter.Format(node)}");
        Assert.True(LatexFormatter.Format(node) == latex, $"{name}: latex {LatexFormatter.Format(node)}");
        Assert.True(MathMLFormatter.Format(node) == $"<math {Ns}>{mathMl}</math>", $"{name}: mathml {MathMLFormatter.Format(node)}");
    }

    [Fact]
    public void MathML_IsWellFormedXml_ForEveryNode()
    {
        foreach (MathNode node in Cases().Select(row => row.Data.Item2))
        {
            XDocument document = XDocument.Parse(MathMLFormatter.Format(node, block: true));
            Assert.Equal("block", (string?)document.Root!.Attribute("display"));
        }
    }

    [Fact]
    public void Root_AsABase_GetsParentheses_InEveryFormat()
    {
        var node = new MathNode.Power(new MathNode.Root(N(2)), N(2));

        Assert.Equal("(√2)²", UnicodeFormatter.Format(node));
        Assert.Equal("sqrt(2)^2", TextFormatter.Format(node));
        Assert.Equal(@"\sqrt{2}^{2}", LatexFormatter.Format(node));
    }

    [Fact]
    public void Highlight_KeepsThePrecedenceOfItsContent()
    {
        MathNode sum = new MathNode.Highlight(Sum(Sym("a"), Sym("b")), HighlightKind.New);
        var product = MathNode.ProductOf(Sym("c"), sum);

        Assert.Equal("c*(a + b)", TextFormatter.Format(product));
        Assert.Equal("c(a + b)", UnicodeFormatter.Format(product));
    }

    [Fact]
    public void Function_WithoutBrackets_ParenthesizesASumArgument()
    {
        var node = new MathNode.Function("sin", Sum(Sym("t"), N(1)), FunctionBrackets.None);

        Assert.Equal("sin (t + 1)", TextFormatter.Format(node));
        Assert.Equal("sin (t + 1)", UnicodeFormatter.Format(node));
        Assert.Equal(@"\sin (t + 1)", LatexFormatter.Format(node));
    }

    [Fact]
    public void Limit_OfANamedFunction_NeedsNoParentheses()
    {
        var node = new MathNode.Limit(Call(Sym("F"), Sym("s")), Sym("s"), N(0));

        Assert.Equal("lim(s -> 0) F (s)", TextFormatter.Format(node));
        Assert.Equal("lim(s→0) F (s)", UnicodeFormatter.Format(node));
    }

    [Fact]
    public void Derivative_Validation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MathNode.Derivative(Sym("x"), 0));
        Assert.Throws<ArgumentException>(() => new MathNode.Function("", Sym("x")));
        Assert.Throws<ArgumentNullException>(() => new MathNode.Boxed(null!));
    }

    [Fact]
    public void Leibniz_OfASum_WrapsTheSubject()
    {
        var node = new MathNode.Derivative(Sum(Sym("x"), N(1)), 1, DerivativeNotation.Leibniz);

        Assert.Equal("d(x + 1)/dt", TextFormatter.Format(node));
    }

    [Fact]
    public void ValueAtAPoint_FallsBackWhenThereIsNoSubscriptForm()
    {
        var node = new MathNode.Evaluated(Sym("F"), Sym("a"), Sym("s"));

        Assert.Equal("F|ₛ₌ₐ", UnicodeFormatter.Format(node));
        var other = new MathNode.Evaluated(Sym("F"), Sym("b"), Sym("s"));
        Assert.Equal("F|_(s=b)", UnicodeFormatter.Format(other));
    }
}
