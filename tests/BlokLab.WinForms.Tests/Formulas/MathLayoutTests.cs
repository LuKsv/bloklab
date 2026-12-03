using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.WinForms.Formulas;
using static BlokLab.WinForms.Formulas.MathPrimitive;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>The boxes of formulas (docs/UX.md §9.2), checked with <see cref="FakeMathFont"/> at 20 px per em.</summary>
public class MathLayoutTests
{
    private const float Em = 20F;
    private const float Tolerance = 0.01F;
    private static readonly MathLayout Layout = new(new FakeMathFont());

    private static MathBox Of(string formula, bool block = true) =>
        Layout.Layout(DisplayBuilder.FromExpr(ExprParser.Parse(formula).Value!), Em, block);

    private static TextRun Run(MathBox box, string text) => box.Items.OfType<TextRun>().Single(t => t.Text == text);

    private static float Char(float size) => FakeMathFont.CharWidthEm * size;


    [Fact]
    public void Symbol_IsOneItalicLetter()
    {
        MathBox box = Of("s");

        TextRun s = Assert.IsType<TextRun>(Assert.Single(box.Items));
        Assert.Equal("𝑠", s.Text);
        Assert.Equal((0F, 0F, Em), (s.X, s.Baseline, s.Size));
        Assert.Equal(Char(Em), box.Width);
        Assert.Equal(0.45F * Em, box.Ascent, Tolerance);
        Assert.Equal((0.45F * Em, 0F), (s.Ascent, s.Descent));
    }

    [Theory]
    [InlineData("n", 0.45F, 0F)]
    [InlineData("g", 0.45F, 0.21F)]
    [InlineData("G", 0.68F, 0F)]
    [InlineData("12", 0.68F, 0F)]
    [InlineData("ζ", 0.70F, 0.21F)]
    [InlineData("(", 0.75F, 0.25F)]
    public void LetterExtents_FollowTheShapeOfTheLetters(string text, float ascent, float descent)
    {
        Assert.Equal((ascent, descent), MathLayout.Extent(text));
    }

    [Fact]
    public void Subscript_IsSmallerLowerAndAfterTheLetter()
    {
        MathBox box = Of("G1");

        TextRun g = Run(box, "𝐺");
        TextRun one = Run(box, "1");
        Assert.Equal(MathLayout.ScriptScale * Em, one.Size, Tolerance);
        Assert.Equal(g.X + g.Width, one.X, Tolerance);
        Assert.True(one.Baseline > g.Baseline, "The subscript sits below the baseline.");
        Assert.True(one.Top < g.Baseline, "The subscript still overlaps the letter vertically.");
        Assert.True(box.Descent > 0);
    }

    [Fact]
    public void Power_IsSmallerAndRaised()
    {
        MathBox box = Of("s^2");

        TextRun s = Run(box, "𝑠");
        TextRun two = Run(box, "2");
        Assert.Equal(MathLayout.ScriptScale * Em, two.Size, Tolerance);
        Assert.True(two.Baseline < s.Baseline, "The exponent is raised.");
        Assert.True(two.Bottom < s.Baseline, "The exponent is above the baseline.");
        Assert.Equal(s.X + s.Width, two.X, Tolerance);
    }

    [Fact]
    public void SubscriptAndPower_AreStackedAtTheSamePlace()
    {
        MathBox box = Of("ω_n^2");

        TextRun n = Run(box, "𝑛");
        TextRun two = Run(box, "2");
        Assert.Equal(n.X, two.X, Tolerance);
        float gap = n.Top - two.Bottom;
        Assert.True(gap >= 4 * 0.066F * Em * 0.99F, $"Gap between the scripts {gap}.");
    }

    [Fact]
    public void Fraction_NumeratorAboveBarDenominatorBelow_Centred()
    {
        MathBox box = Of("1/(s+1)");

        Bar bar = Assert.Single(box.Items.OfType<Bar>());
        TextRun[] runs = [.. box.Items.OfType<TextRun>()];
        TextRun numerator = runs[0];
        Assert.Equal("1", numerator.Text);
        Assert.True(numerator.Bottom < bar.Top, "The numerator is above the bar.");
        Assert.All(runs[1..], r => Assert.True(r.Baseline > bar.Top + bar.Thickness, "The denominator is below the bar."));

        // The bar is on the math axis and as wide as the wider part plus padding on both sides.
        Assert.Equal(-0.25F * Em, bar.Top + (bar.Thickness / 2), Tolerance);
        float denominatorWidth = runs[^1].X + runs[^1].Width - runs[1].X;
        Assert.True(bar.Width > denominatorWidth);
        Assert.Equal(bar.Width / 2, numerator.X + (numerator.Width / 2), Tolerance);
        Assert.Equal(bar.Width / 2, runs[1].X + (denominatorWidth / 2), Tolerance);
        Assert.Equal(bar.Width, box.Width, Tolerance);
    }

    [Fact]
    public void Fraction_InBlockKeepsTheSize_InlineIsSmaller()
    {
        TextRun block = Run(Of("1/s", block: true), "𝑠");
        TextRun inline = Run(Of("1/s", block: false), "𝑠");

        Assert.Equal(Em, block.Size, Tolerance);
        Assert.Equal(MathLayout.ScriptScale * Em, inline.Size, Tolerance);
    }

    [Fact]
    public void NestedFraction_InnerPartsAreSmaller_WholeIsTaller()
    {
        MathBox single = Of("1/(1+s)");
        MathBox nested = Of("1/(1+1/s)");

        Assert.Equal(2, nested.Items.OfType<Bar>().Count());
        Assert.Equal(MathLayout.ScriptScale * Em, Run(nested, "𝑠").Size, Tolerance);
        Assert.True(nested.Height > single.Height);

        // The inner bar is below the outer one, inside the denominator.
        Bar[] bars = [.. nested.Items.OfType<Bar>().OrderBy(b => b.Top)];
        Assert.True(bars[1].Top > bars[0].Top + bars[0].Thickness);
        Assert.True(bars[1].Width < bars[0].Width);
    }

    [Fact]
    public void Parentheses_AroundOneLine_AreGlyphs()
    {
        MathBox box = Of("(s+1)^2");

        Assert.Empty(box.Items.OfType<Fence>());
        Assert.Single(box.Items.OfType<TextRun>(), t => t.Text == "(");
        Assert.Single(box.Items.OfType<TextRun>(), t => t.Text == ")");
    }

    [Fact]
    public void Parentheses_AroundAFraction_StretchOverIt()
    {
        MathBox box = Of("(1/(s+1))^2");

        Fence[] fences = [.. box.Items.OfType<Fence>()];
        Assert.Equal(2, fences.Length);
        Assert.True(fences[0].Opening);
        Assert.False(fences[1].Opening);
        TextRun numerator = box.Items.OfType<TextRun>().First(t => t.Text == "1");
        float numeratorTop = numerator.Top;
        float denominatorBottom = box.Items.OfType<TextRun>().Where(t => t.Text is "𝑠" or "+").Max(t => t.Bottom);
        Assert.All(fences, f => Assert.True(f.Top < numeratorTop && f.Bottom > denominatorBottom, "The parenthesis covers the fraction."));

        // Symmetric about the math axis, and the exponent goes after the closing one, near its top.
        Assert.Equal(-0.25F * Em, (fences[0].Top + fences[0].Bottom) / 2, Tolerance);
        TextRun two = Run(box, "2");
        Assert.Equal(fences[1].X + fences[1].Width, two.X, Tolerance);
        Assert.True(two.Baseline < numerator.Baseline, "The exponent is higher than the numerator baseline.");
    }

    [Fact]
    public void Operators_HaveSpacingOfTheMathMLDictionary()
    {
        // a + b: medium space (4/18 em) on both sides of +.
        Assert.Equal((3 * Char(Em)) + (8F / 18 * Em), Of("a+b").Width, Tolerance);

        // −a: a prefix minus has no space.
        Assert.Equal(2 * Char(Em), Of("-a").Width, Tolerance);
    }

    [Fact]
    public void InvisibleTimes_IsNotDrawn()
    {
        MathBox box = Of("G1G2H1");

        Assert.DoesNotContain(box.Items.OfType<TextRun>(), t => t.Text == "⁢");
        Assert.Equal(["𝐺", "1", "𝐺", "2", "𝐻", "1"], box.Items.OfType<TextRun>().Select(t => t.Text));
    }

    [Fact]
    public void Equation_HasThickSpacesAroundEquals()
    {
        MathNode equation = MathNode.EquationOf(new MathNode.Symbol("y"), new MathNode.Number(new BigRational(2)));

        MathBox box = Layout.Layout(equation, Em, block: true);

        Assert.Equal((3 * Char(Em)) + (10F / 18 * Em), box.Width, Tolerance);
    }

    [Fact]
    public void DecimalNumber_UsesComma_TextIsUpright()
    {
        MathNode row = MathNode.RowOf(new MathNode.Text("dla "), MathNode.FromNumber(new BigRational(1, 2), NumberStyle.Decimal));

        MathBox box = Layout.Layout(row, Em);

        Assert.Equal(["dla ", "0,5"], box.Items.OfType<TextRun>().Select(t => t.Text));
    }

    [Theory]
    [InlineData("G", "𝐺")]
    [InlineData("s", "𝑠")]
    [InlineData("h", "ℎ")]
    [InlineData("ω", "𝜔")]
    [InlineData("ζ", "𝜁")]
    [InlineData("Ω", "𝛺")]
    [InlineData("1", "1")]
    [InlineData("sin", "sin")]
    [InlineData("(", "(")]
    public void MathItalic_SingleLettersOnly(string text, string expected)
    {
        Assert.Equal(expected, MathLayout.MathItalic(text));
    }

    [Fact]
    public void Box_ContainsEveryRunAndBar()
    {
        MathBox box = Of("ω_n^2/(s^2+2ζω_n s+ω_n^2) - (1/(s+1))^2");

        foreach (MathPrimitive item in box.Items)
        {
            (float left, float right, float top, float bottom) = item switch
            {
                TextRun t => (t.X, t.X + t.Width, t.Top, t.Bottom),
                Bar b => (b.X, b.X + b.Width, b.Top, b.Top + b.Thickness),
                Fence f => (f.X, f.X + f.Width, f.Top, f.Bottom),
                _ => throw new InvalidOperationException(),
            };
            Assert.True(left >= -Tolerance && right <= box.Width + Tolerance, $"{item} is outside horizontally.");
            Assert.True(top >= -box.Ascent - Tolerance && bottom <= box.Descent + Tolerance, $"{item} is outside vertically.");
        }
    }
}
