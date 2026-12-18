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

    [Fact]
    public void APositionOfTheText_InAFraction_IsMappedToTheNumeratorOrTheDenominator()
    {
        var document = new EquationDocument();
        document.Load("x' + x = (1)/(2a)");
        EquationFraction fraction = Assert.IsType<EquationFraction>(document.Root.Items[^1]);
        string text = document.ToText();

        Assert.Equal(new EquationCaret(fraction.Numerator, 0), document.CaretAt(text.IndexOf('1', StringComparison.Ordinal)));
        Assert.Equal(new EquationCaret(fraction.Denominator, 1), document.CaretAt(text.IndexOf('a', StringComparison.Ordinal)));
        Assert.Same(fraction, document.NodeAt(text.IndexOf(")/(", StringComparison.Ordinal)));
        Assert.Same(fraction, document.NodeAt(text.Length - 1));
    }

    [Fact]
    public void APositionOfTheText_InAnExponent_IsMappedIntoIt()
    {
        var document = new EquationDocument();
        document.Load("x' + x = e^(-2t)");
        EquationPower power = Assert.IsType<EquationPower>(document.Root.Items[^1]);
        string text = document.ToText();

        Assert.Equal(new EquationCaret(power.Exponent, 2), document.CaretAt(text.IndexOf('t', StringComparison.Ordinal)));
        Assert.Same(power, document.NodeAt(text.IndexOf('^', StringComparison.Ordinal)));
        Assert.Same(power, document.NodeAt(text.Length - 1));
    }

    [Fact]
    public void APositionAfterASpace_IsTheElementThere_AndPastTheEndIsTheEnd()
    {
        var document = new EquationDocument();
        document.Load("x'  +  x == 0");
        string text = document.ToText();
        int position = text.IndexOf("==", StringComparison.Ordinal);

        Assert.Equal(new EquationCaret(document.Root, position), document.CaretAt(position));
        Assert.Equal('=', Assert.IsType<EquationSymbol>(document.NodeAt(position)).Value);
        Assert.Equal(new EquationCaret(document.Root, document.Root.Items.Count), document.CaretAt(text.Length));
        Assert.Null(document.NodeAt(text.Length + 3));
    }

    [Fact]
    public void ALeibnizFraction_IsOneElementForEveryPositionOfItsText()
    {
        var document = new EquationDocument();
        document.Load("dx/dt + x = 0");
        EquationFraction fraction = Assert.IsType<EquationFraction>(document.Root.Items[0]);

        Assert.All(Enumerable.Range(0, 5), position => Assert.Same(fraction, document.NodeAt(position)));
        Assert.Equal(new EquationCaret(document.Root, 2), document.CaretAt(6));
    }

    private static EquationDocument TypedOneByOne(string keys)
    {
        var document = new EquationDocument();
        foreach (char key in keys)
        {
            document.Type(key);
        }

        return document;
    }

    [Theory]
    [InlineData("x'/2+x=1", "(x')/(2)+x=1")]
    [InlineData("t/2+1", "(t)/(2)+1")]
    [InlineData("e^-2t + 1", "e^(-2t) + 1")]
    [InlineData("x' + x = e^-t, x(0) = 1", "x' + x = e^(-t), x(0) = 1")]
    [InlineData("e^(-2t+1)", "e^((-2t+1))")]
    [InlineData("(t+1)/(2+s)", "(t+1)/((2+s))")]
    [InlineData("1/s^2+1", "(1)/(s^(2))+1")]
    [InlineData("e^-t^2 + 1", "e^(-t^(2)) + 1")]
    public void ASign_AtTheEndOfATypedDenominatorOrExponent_LeavesIt_AsInWord(string keys, string expected) =>
        Assert.Equal(expected, TypedOneByOne(keys).ToText());

    [Fact]
    public void ThePlaceOfTheButton_KeepsTheSigns()
    {
        var document = new EquationDocument();
        document.InsertFraction();
        document.Type('1');
        document.MoveDown();
        foreach (char key in "s+1")
        {
            document.Type(key);
        }

        Assert.Equal("(1)/(s+1)", document.ToText());
    }

    [Fact]
    public void AfterAMoveOfTheCaret_TheSignStaysInThePlace()
    {
        EquationDocument document = TypedOneByOne("1/s");
        document.MoveLeft();
        document.MoveRight();
        document.Type('+');
        document.Type('1');

        Assert.Equal("(1)/(s+1)", document.ToText());
    }

    private static EquationDocument Loaded(string text)
    {
        var document = new EquationDocument();
        document.Load(text);
        return document;
    }

    [Fact]
    public void ShiftArrows_SelectInTheRow_AndAMoveTakesTheSelectionAway()
    {
        EquationDocument document = Loaded("x' + 4x = 1");
        document.MoveHome();
        document.ExtendRight();
        document.ExtendRight();

        Assert.Equal(new EquationSelection(document.Root, 0, 2), document.Selection);
        document.ExtendLeft();
        Assert.Equal(new EquationSelection(document.Root, 0, 1), document.Selection);
        document.ExtendEnd();
        Assert.Equal(document.Root.Items.Count, document.Selection!.Value.End);
        document.MoveLeft();
        Assert.Null(document.Selection);
    }

    [Fact]
    public void Typing_ReplacesTheSelection_AndBackspaceDeletesIt()
    {
        EquationDocument document = Loaded("x' + 4x = 1");
        document.Select(new EquationSelection(document.Root, 5, 7));
        document.Type('9');
        Assert.Equal("x' + 9 = 1", document.ToText());

        document.Select(new EquationSelection(document.Root, 2, 6));
        document.Backspace();
        Assert.Equal("x' = 1", document.ToText());

        document.SelectAll();
        document.Delete();
        Assert.True(document.IsEmpty);
    }

    [Fact]
    public void SlashAndTheFractionButton_PutTheSelectionIntoTheNumerator()
    {
        EquationDocument document = Loaded("x' + 4x = 1");
        document.Select(new EquationSelection(document.Root, 5, 7));
        document.Type('/');
        document.Type('3');
        Assert.Equal("x' + (4x)/(3) = 1", document.ToText());

        document = Loaded("y = a + b");
        document.Select(new EquationSelection(document.Root, 4, 9));
        document.InsertFraction();
        document.Type('2');
        Assert.Equal("y = (a + b)/(2)", document.ToText());
    }

    [Fact]
    public void TheParenthesesTemplate_GoesAroundTheSelection()
    {
        EquationDocument document = Loaded("y = a + b");
        document.Select(new EquationSelection(document.Root, 4, 9));
        document.InsertTemplate("(▯)", '▯');

        Assert.Equal("y = (a + b)", document.ToText());
        Assert.Null(document.Selection);
    }

    [Theory]
    [InlineData(6, 5, 10)]
    [InlineData(10, 5, 10)]
    [InlineData(14, 13, 17)]
    [InlineData(2, 2, 3)]
    public void ADoubleClick_SelectsTheWordOrTheNumber(int index, int start, int end)
    {
        EquationDocument document = Loaded("x' + 12.5x = sinh(2)");

        document.SelectWordAt(new EquationCaret(document.Root, index));

        Assert.Equal(new EquationSelection(document.Root, start, end), document.Selection);
    }

    [Fact]
    public void ADrag_IntoAFraction_SelectsTheWholeFraction()
    {
        EquationDocument document = Loaded("x' + x = 1/2 + t");
        EquationFraction fraction = document.Root.Items.OfType<EquationFraction>().Single();
        int at = document.Root.IndexOf(fraction);

        document.SelectBetween(new EquationCaret(document.Root, at - 2), new EquationCaret(fraction.Denominator, 1));
        Assert.Equal(new EquationSelection(document.Root, at - 2, at + 1), document.Selection);

        document.SelectBetween(new EquationCaret(document.Root, at + 3), new EquationCaret(fraction.Numerator, 0));
        Assert.Equal(new EquationSelection(document.Root, at, at + 3), document.Selection);
    }

    [Fact]
    public void AWordTyped_IsUndoneInOneStep_AndRedoneAgain()
    {
        var document = new EquationDocument();
        foreach (char key in "x' + 12x")
        {
            document.Type(key);
        }

        Assert.True(document.Undo());
        Assert.Equal("x' + ", document.ToText());
        Assert.Equal(document.Root.Items.Count, document.Caret.Index);
        Assert.True(document.Redo());
        Assert.Equal("x' + 12x", document.ToText());
        Assert.Equal(document.Root.Items.Count, document.Caret.Index);
    }

    [Fact]
    public void AFractionOfTheToolbox_IsAChangeOfItsOwn_AndTheCaretComesBackIntoIt()
    {
        var document = new EquationDocument();
        document.Type('y');
        document.Type('=');
        document.InsertFraction();
        document.Type('1');
        document.MoveDown();
        document.Type('2');

        Assert.True(document.Undo());
        Assert.Equal("y=(1)/()", document.ToText());
        EquationFraction fraction = Assert.IsType<EquationFraction>(document.Root.Items[^1]);
        Assert.Equal(new EquationCaret(fraction.Denominator, 0), document.Caret);
        Assert.True(document.Undo());
        Assert.Equal("y=()/()", document.ToText());
        Assert.True(document.Undo());
        Assert.Equal("y=", document.ToText());
    }

    [Fact]
    public void ANewChange_ClearsRedo_AndAMoveIsNoChange()
    {
        var document = new EquationDocument();
        document.Type('a');
        document.Type('b');
        document.Undo();
        Assert.True(document.CanRedo);

        document.Type('c');
        Assert.False(document.CanRedo);
        Assert.False(document.Redo());

        document.MoveHome();
        document.Backspace();
        Assert.True(document.Undo());
        Assert.Equal("", document.ToText());
        Assert.False(document.CanUndo);
        Assert.False(document.Undo());
    }

    [Fact]
    public void TheHistory_KeepsTheLast200Changes()
    {
        var document = new EquationDocument();
        for (int i = 0; i < 250; i++)
        {
            document.Type(' ');
        }

        int undone = 0;
        while (document.Undo())
        {
            undone++;
        }

        Assert.Equal(200, undone);
    }

    [Theory]
    [InlineData("x' + x = 1/2", "x' + x = 1/2")]
    [InlineData("x' + x = e^(-2t)", "x' + x = e^(-2t)")]
    [InlineData("y = 1/s^2 + t^2", "y = 1/s^2 + t^2")]
    [InlineData("y = (t + 1)/(s + 2)", "y = (t + 1)/(s + 2)")]
    [InlineData("dx/dt + x = 0", "dx/dt + x = 0")]
    [InlineData("y = 2x/3", "y = 2x/3")]
    public void TheTextToCopy_IsAsOnPaper_AndReadsBackTheSame(string text, string copied)
    {
        EquationDocument document = Loaded(text);

        Assert.Equal(copied, document.CopyText());
        Assert.Equal(document.ToText(), Loaded(copied).ToText());
    }

    [Fact]
    public void CtrlRight_JumpsOverWordsNumbersOperatorsAndAWholeFraction()
    {
        EquationDocument document = Loaded("x'' + 12.5x = 1/2 + t");
        document.MoveHome();
        var stops = new List<int>();
        for (int i = 0; i < 6; i++)
        {
            document.MoveWordRight();
            stops.Add(document.Caret.Index);
        }

        // x'' | + | 12.5x | = | (1/2) | + …
        Assert.Equal([4, 6, 12, 14, 16, 18], stops);
    }

    [Fact]
    public void CtrlLeft_IsTheMirror()
    {
        EquationDocument document = Loaded("x'' + 12.5x = 1/2 + t");
        var stops = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            document.MoveWordLeft();
            stops.Add(document.Caret.Index);
        }

        Assert.Equal([18, 16, 14, 12], stops);
    }

    [Fact]
    public void CtrlBackspaceAndCtrlDelete_DeleteAWord()
    {
        EquationDocument document = Loaded("x'' + 12.5x = 1");
        document.MoveTo(new EquationCaret(document.Root, 11));
        document.DeleteWordLeft();
        Assert.Equal("x'' +  = 1", document.ToText());

        document.MoveHome();
        document.DeleteWordRight();
        Assert.Equal("+  = 1", document.ToText());
        Assert.True(document.Undo());
        Assert.Equal("x'' +  = 1", document.ToText());
    }

    [Fact]
    public void InAFraction_TheWordKeysStayInThePlace_AndLeaveItAtItsEnd()
    {
        EquationDocument document = Loaded("y = (2s + 10)/(s + 4)");
        EquationFraction fraction = document.Root.Items.OfType<EquationFraction>().Single();
        document.MoveTo(new EquationCaret(fraction.Numerator, 0));

        document.MoveWordRight();
        Assert.Equal(new EquationCaret(fraction.Numerator, 3), document.Caret);
        document.MoveWordRight();
        document.MoveWordRight();
        Assert.Equal(new EquationCaret(fraction.Numerator, fraction.Numerator.Items.Count), document.Caret);
        document.MoveWordRight();
        Assert.Equal(new EquationCaret(fraction.Denominator, 0), document.Caret);

        document.MoveTo(new EquationCaret(fraction.Numerator, fraction.Numerator.Items.Count));
        document.DeleteWordLeft();
        Assert.Equal("y = (2s + )/(s + 4)", document.ToText());
        document.MoveTo(new EquationCaret(fraction.Denominator, 0));
        document.DeleteWordRight();
        Assert.Equal("y = (2s + )/(+ 4)", document.ToText());
    }
}
