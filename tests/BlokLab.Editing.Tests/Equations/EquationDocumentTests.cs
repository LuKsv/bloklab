using BlokLab.Editing.Equations;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Editing.Tests.Equations;

public sealed class EquationDocumentTests
{
    private static EquationDocument Typed(string keys)
    {
        var document = new EquationDocument();
        foreach (char key in keys)
        {
            document.Type(key);
        }

        return document;
    }

    [Fact]
    public void Characters_GoIntoTheRow()
    {
        Assert.Equal("x'' + 4x' + 13x = 0", Typed("x'' + 4x' + 13x = 0").ToText());
    }

    [Fact]
    public void Slash_TakesTheNumberBefore_AndGoesBelowTheBar()
    {
        EquationDocument document = Typed("1/2");

        EquationFraction fraction = Assert.IsType<EquationFraction>(Assert.Single(document.Root.Items));
        Assert.Single(fraction.Numerator.Items);
        Assert.Single(fraction.Denominator.Items);
        Assert.Equal("(1)/(2)", document.ToText());
    }

    [Fact]
    public void Slash_AfterAGroup_TakesItWithoutTheParentheses()
    {
        EquationDocument document = Typed("(z'+z)/2");

        Assert.Equal("(z'+z)/(2)", document.ToText());
        Assert.Equal(4, Assert.IsType<EquationFraction>(document.Root.Items[0]).Numerator.Items.Count);
    }

    [Fact]
    public void RightArrow_LeavesTheDenominator()
    {
        EquationDocument document = Typed("1/2");
        document.MoveRight();
        document.Type('x');

        Assert.Equal("(1)/(2)x", document.ToText());
    }

    [Fact]
    public void TheButton_MakesAnEmptyFraction_AndTheArrowsWalkThroughIt()
    {
        var document = new EquationDocument();
        document.InsertFraction();
        document.Type('a');
        document.MoveDown();
        document.Type('b');
        document.MoveUp();
        document.MoveEnd();
        document.Type('c');

        Assert.Equal("(ac)/(b)", document.ToText());
    }

    [Fact]
    public void AFractionOfDOverDt_IsWrittenAsTheOperator()
    {
        var document = new EquationDocument();
        document.InsertFraction();
        document.Type('d');
        document.MoveDown();
        document.Type('d');
        document.Type('t');
        document.MoveRight();
        document.Type(' ');
        document.Type('x');

        Assert.Equal("d/dt x", document.ToText());
    }

    [Fact]
    public void Caret_RaisesTheExponent_UntilTheArrowRight()
    {
        EquationDocument document = Typed("e^-2t");
        document.MoveRight();
        document.Type('+');
        document.Type('1');

        Assert.Equal("e^(-2t)+1", document.ToText());
    }

    [Fact]
    public void Backspace_DeletesAnEmptyFraction()
    {
        var document = new EquationDocument();
        document.Type('x');
        document.InsertFraction();
        document.Backspace();

        Assert.Equal("x", document.ToText());
        Assert.Equal(1, document.Caret.Index);
    }

    [Fact]
    public void Backspace_EntersAFilledFraction()
    {
        EquationDocument document = Typed("1/2");
        document.MoveRight();
        document.Backspace();
        document.Backspace();

        Assert.Equal("(1)/()", document.ToText());
    }

    [Fact]
    public void LeftArrow_IsTheMirrorOfTheRight()
    {
        EquationDocument document = Typed("a/b");
        document.MoveRight();
        document.MoveLeft();
        document.MoveLeft();
        document.MoveLeft();

        Assert.Same(Assert.IsType<EquationFraction>(document.Root.Items[0]).Numerator, document.Caret.Row);
    }

    [Theory]
    [InlineData("x'' + ω^2 x = 0, x(0) = A", "x'' + ω^(2) x = 0, x(0) = A")]
    [InlineData("y' + 2y = t e^(-2t)", "y' + 2y = t e^(-2t)")]
    [InlineData("½(z' + z) = e^-t", "½(z' + z) = e^(-t)")]
    public void Load_RaisesTheExponents(string text, string expected)
    {
        var document = new EquationDocument();
        document.Load(text);

        Assert.Equal(expected, document.ToText());
        Assert.Contains(document.Root.Items, node => node is EquationPower);
    }

    [Theory]
    [InlineData("x' + x = (1)/(2)", "x' + x = (1)/(2)")]
    [InlineData("x' + x = 1/2", "x' + x = (1)/(2)")]
    [InlineData("y = (t + 1)/(s^2 + 4)", "y = (t + 1)/(s^(2) + 4)")]
    [InlineData("i' + R/L i = 0", "i' + (R)/(L) i = 0")]
    [InlineData("y = 1/s^2 + 1", "y = (1)/(s^(2)) + 1")]
    public void Load_GivesTheFractionsTheirBar(string text, string expected)
    {
        var document = new EquationDocument();
        document.Load(text);

        Assert.Equal(expected, document.ToText());
        Assert.Contains(document.Root.Items, node => node is EquationFraction);
        Assert.DoesNotContain(document.Root.Items, node => node is EquationSymbol { Value: '/' });
    }

    [Theory]
    [InlineData("y = e^t^2", "y = e^(t^(2))")]
    [InlineData("y = e^(t)^(2)", "y = e^(t^(2))")]
    [InlineData("y = 2^3^2^1", "y = 2^(3^(2^(1)))")]
    public void Load_ReadsATowerOfExponentsFromTheRight(string text, string expected)
    {
        var document = new EquationDocument();
        document.Load(text);

        Assert.Equal(expected, document.ToText());
    }

    [Theory]
    [InlineData("x' + x = 3e^{-2t}", "x' + x = 3e^(-2t)")]
    [InlineData("y = t^{2} + 1", "y = t^(2) + 1")]
    [InlineData("y = e^{-t^{2}}", "y = e^(-t^(2))")]
    public void Load_ReadsBracesAfterTheCaretAsTheExponent(string text, string expected)
    {
        var document = new EquationDocument();
        document.Load(text);

        Assert.Equal(expected, document.ToText());
        Assert.Contains(document.Root.Items, node => node is EquationPower);
        Assert.DoesNotContain(document.Root.Items, node => node is EquationSymbol { Value: '{' or '}' });
    }

    [Theory]
    [InlineData("x' + x = sin(t)/2", "sin(t)", "x' + x = 1/2 sin(t)")]
    [InlineData("x' + x = 2sin(3t)/5", "2sin(3t)", "x' + x = 2/5 sin(3t)")]
    [InlineData("x' + x = 1(t)/2", "1(t)", "x' + x = 1/2")]
    [InlineData("x' + x = (t+1)/2", "t+1", "x' + x = 1/2 t + 1/2")]
    [InlineData("x' + x = e^(-t)/2", "e^(-t)", "x' + x = 1/2 e^(-t)")]
    public void TheFractionAfterAFunction_TakesTheWholeFunction_AndMeansWhatItShows(string keys, string numerator, string same)
    {
        EquationDocument typed = Typed(keys);
        var loaded = new EquationDocument();
        loaded.Load(keys);

        // Typing after ^ stays in the exponent until NAP-018, so a typed e^(…)/2 is checked only when loaded.
        foreach (EquationDocument document in keys.Contains('^', StringComparison.Ordinal) ? new[] { loaded } : new[] { typed, loaded })
        {
            EquationFraction fraction = Assert.IsType<EquationFraction>(document.Root.Items.Last(node => node is EquationFraction));
            var top = new System.Text.StringBuilder();
            fraction.Numerator.WriteText(top);
            Assert.Equal(numerator, top.ToString());
            Assert.True(OdeParser.TryParse(document.ToText(), out OdeTask? a, out var e1), e1?.Message);
            Assert.True(OdeParser.TryParse(same, out OdeTask? b, out var e2), e2?.Message);
            Assert.Equal(b.Equation.ToMathNode().ToString(), a.Equation.ToMathNode().ToString());
        }
    }

    [Fact]
    public void AnEmptyNumeratorOrDenominator_IsAnEmptyPlace()
    {
        var document = new EquationDocument();
        document.TypeText("x' + x = ");
        document.InsertFraction();
        Assert.True(document.HasEmptyPlace);

        document.Type('1');
        Assert.True(document.HasEmptyPlace);

        document.MoveDown();
        document.Type('2');
        Assert.False(document.HasEmptyPlace);
    }

    [Fact]
    public void Templates_PutTheCaretInsideTheParentheses()
    {
        var document = new EquationDocument();
        document.InsertTemplate("sin(▯)", '▯');
        document.Type('3');
        document.Type('t');

        Assert.Equal("sin(3t)", document.ToText());
    }

    [Fact]
    public void Changes_AreAnnounced_ButMovesAreNot()
    {
        var document = new EquationDocument();
        int changes = 0;
        document.Changed += (_, _) => changes++;

        document.Type('x');
        document.MoveLeft();
        document.InsertFraction();

        Assert.Equal(2, changes);
    }
}
