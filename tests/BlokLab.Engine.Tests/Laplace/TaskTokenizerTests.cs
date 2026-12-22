using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

public sealed class TaskTokenizerTests
{
    private static string[] Kinds(string text)
    {
        Assert.True(TaskTokenizer.TryTokenize(text, out var tokens, out var error), error?.Message);
        return [.. tokens.Select(t => t.ToString())];
    }

    [Theory]
    [InlineData("12", "Number(12)")]
    [InlineData("0,5", "Number(1/2)")]
    [InlineData("2.75", "Number(11/4)")]
    [InlineData("1/2", "Number(1) Divide Number(2)")]
    [InlineData("t", "Variable(t)")]
    [InlineData("s", "Variable(s)")]
    [InlineData("x", "Name(x)")]
    [InlineData("x1", "Name(x1)")]
    [InlineData("i_L", "Name(i_L)")]
    [InlineData("ω", "Name(ω)")]
    [InlineData("s1", "Name(s1)")]
    [InlineData("e", "Function(e)")]
    [InlineData("exp", "Function(exp)")]
    [InlineData("sin", "Function(sin)")]
    [InlineData("cos", "Function(cos)")]
    [InlineData("sinh", "Function(sinh)")]
    [InlineData("cosh", "Function(cosh)")]
    [InlineData("sqrt", "Function(sqrt)")]
    [InlineData("ln", "Function(ln)")]
    [InlineData("pi", "Pi")]
    [InlineData("π", "Pi")]
    public void SingleItems_HaveTheirKind(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Theory]
    [InlineData("1(t)", "UnitStep LeftParenthesis Variable(t) RightParenthesis")]
    [InlineData("u(t)", "UnitStep LeftParenthesis Variable(t) RightParenthesis")]
    [InlineData("h(t-2)", "UnitStep LeftParenthesis Variable(t) Minus Number(2) RightParenthesis")]
    [InlineData("1(t−2)", "UnitStep LeftParenthesis Variable(t) Minus Number(2) RightParenthesis")]
    [InlineData("1(t - 3)", "UnitStep LeftParenthesis Variable(t) Minus Number(3) RightParenthesis")]
    [InlineData("1( t )", "UnitStep LeftParenthesis Variable(t) RightParenthesis")]
    [InlineData("δ(t - 1)", "Delta LeftParenthesis Variable(t) Minus Number(1) RightParenthesis")]
    [InlineData("δ(t)", "Delta LeftParenthesis Variable(t) RightParenthesis")]
    [InlineData("delta(t-1)", "Delta LeftParenthesis Variable(t) Minus Number(1) RightParenthesis")]
    [InlineData("d(t)", "Delta LeftParenthesis Variable(t) RightParenthesis")]
    [InlineData("1(t+2)", "Number(1) LeftParenthesis Variable(t) Plus Number(2) RightParenthesis")]
    [InlineData("u(x)", "Name(u) LeftParenthesis Name(x) RightParenthesis")]
    public void StepAndImpulse_AreRecognizedOnlyBeforeT(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Theory]
    [InlineData("x'", "Name(x) Prime(1)")]
    [InlineData("x''", "Name(x) Prime(2)")]
    [InlineData("x′", "Name(x) Prime(1)")]
    [InlineData("x″", "Name(x) Prime(2)")]
    [InlineData("x‴", "Name(x) Prime(3)")]
    [InlineData("dx/dt", "Derivative(x,1)")]
    [InlineData("d/dt", "Derivative(,1)")]
    [InlineData("d2x/dt2", "Derivative(x,2)")]
    [InlineData("d^2x/dt^2", "Derivative(x,2)")]
    [InlineData("d^(2)x/dt^(2)", "Derivative(x,2)")]
    [InlineData("d²x/dt²", "Derivative(x,2)")]
    [InlineData("d2/dt2", "Derivative(,2)")]
    [InlineData("di_L/dt", "Derivative(i_L,1)")]
    [InlineData("d3x/dt", "Derivative(x,3)")]
    public void Derivatives_AreOneTokenWithTheirOrder(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Theory]
    [InlineData("x(0+)", "Name(x) LeftParenthesis ZeroPlus RightParenthesis")]
    [InlineData("x(0⁺)", "Name(x) LeftParenthesis ZeroPlus RightParenthesis")]
    [InlineData("x(0-)", "Name(x) LeftParenthesis ZeroMinus RightParenthesis")]
    [InlineData("x(0⁻)", "Name(x) LeftParenthesis ZeroMinus RightParenthesis")]
    [InlineData("x(0)", "Name(x) LeftParenthesis Number(0) RightParenthesis")]
    [InlineData("x'(0+ )", "Name(x) Prime(1) LeftParenthesis ZeroPlus RightParenthesis")]
    [InlineData("0+1", "Number(0) Plus Number(1)")]
    public void ZeroWithSign_IsATimeOnlyBeforeAClosingParenthesis(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Theory]
    [InlineData("L{f(t)}", "Laplace LeftBracket Name(f) LeftParenthesis Variable(t) RightParenthesis RightBracket")]
    [InlineData("ℒ[x]", "Laplace LeftBracket Name(x) RightBracket")]
    [InlineData("L^-1{F(s)}", "InverseLaplace LeftBracket Name(F) LeftParenthesis Variable(s) RightParenthesis RightBracket")]
    [InlineData("L-1[F]", "InverseLaplace LeftBracket Name(F) RightBracket")]
    [InlineData("ℒ⁻¹[F]", "InverseLaplace LeftBracket Name(F) RightBracket")]
    [InlineData("L", "Name(L)")]
    public void TransformOperators_AreRecognized(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Theory]
    [InlineData("s^2", "Variable(s) Caret Number(2)")]
    [InlineData("s**2", "Variable(s) Caret Number(2)")]
    [InlineData("s²", "Variable(s) Caret Number(2)")]
    [InlineData("t³", "Variable(t) Caret Number(3)")]
    [InlineData("2*3·4×5∗6", "Number(2) Times Number(3) Times Number(4) Times Number(5) Times Number(6)")]
    [InlineData("-1 − 2", "Minus Number(1) Minus Number(2)")]
    [InlineData("x = 1, y = 2; z", "Name(x) Equals Number(1) Comma Name(y) Equals Number(2) Semicolon Name(z)")]
    public void OperatorsAndPunctuation_AreRecognized(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Theory]
    [InlineData("2s(s+1)", "Number(2) Variable(s) LeftParenthesis Variable(s) Plus Number(1) RightParenthesis")]
    [InlineData("3te^(-2t)", "Number(3) Variable(t) Function(e) Caret LeftParenthesis Minus Number(2) Variable(t) RightParenthesis")]
    [InlineData("e^-t", "Function(e) Caret Minus Variable(t)")]
    [InlineData("sin3t", "Function(sin) Number(3) Variable(t)")]
    [InlineData("sinh t", "Function(sinh) Variable(t)")]
    [InlineData("tsin2t", "Variable(t) Function(sin) Number(2) Variable(t)")]
    [InlineData("exp(-t)", "Function(exp) LeftParenthesis Minus Variable(t) RightParenthesis")]
    [InlineData("xy", "Name(x) Name(y)")]
    public void ImplicitProducts_AreSplitIntoTheirParts(string text, string expected) =>
        Assert.Equal(expected.Split(' '), Kinds(text));

    [Fact]
    public void Lines_AreSeparatedByNewLineTokens()
    {
        Assert.Equal(["Name(x)", "NewLine", "Name(y)", "NewLine", "NewLine", "Name(z)"], Kinds("x\ny\r\n\nz"));
        Assert.Equal(["Name(x)", "NewLine", "Name(y)"], Kinds("x\ry"));
    }

    [Fact]
    public void Tokens_HaveCharacterPositions()
    {
        Assert.True(TaskTokenizer.TryTokenize("x'' + 3x(0+)", out var tokens, out _));
        Assert.Equal([0, 1, 4, 6, 7, 8, 9, 11], tokens.Select(t => t.Position));
        Assert.Equal(["x", "''", "+", "3", "x", "(", "0+", ")"], tokens.Select(t => t.Text));
    }

    [Theory]
    [InlineData("F(s) = 2/(s^2(3s+1))")]
    [InlineData("F(s) = (2s+12)/((s+2)^2 (s-3))")]
    [InlineData("x'' + 4x' + 13x = 0, x(0) = 1, x'(0) = 0")]
    [InlineData("x'' + 4x' + 13x = 0; x(0)=1; x'(0)=0")]
    [InlineData("dx/dt + 3x = e^(-t), x(0) = 2")]
    [InlineData("d2x/dt2 + 2 dx/dt + x = 1(t), x(0+) = 0, x'(0+) = 1")]
    [InlineData("L{t e^(-2t) sin 3t}")]
    [InlineData("x'' + 5x' + 6x = 2δ(t) + 3e^(-t)cos 2t")]
    [InlineData("F(s) = (s+4)/(s^2+4s+13)")]
    [InlineData("F(s) = e^(-2s)/(s(s+1))")]
    [InlineData("y' + y = 1(t-1), y(0)=0")]
    public void TypicalTasks_Tokenize(string text)
    {
        Assert.True(TaskTokenizer.TryTokenize(text, out var tokens, out var error), error?.Message);
        Assert.NotEmpty(tokens);
        Assert.Equal(tokens.OrderBy(t => t.Position).ToList(), tokens);
    }

    [Theory]
    [InlineData("1,2,3", 3, "więcej niż jeden")]
    [InlineData("x_ + 1", 1, "indeks")]
    [InlineData("x # 2", 2, "Nieoczekiwany znak „#”")]
    [InlineData("d2x/dt3", 0, "różne rzędy")]
    [InlineData("1.2.3", 3, "więcej niż jeden")]
    public void Mistakes_GiveAPolishMessageWithAPosition(string text, int position, string fragment)
    {
        Assert.False(TaskTokenizer.TryTokenize(text, out var tokens, out var error));
        Assert.Null(tokens);
        Assert.Equal(position, error.Position);
        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyText_GivesNoTokens() => Assert.Empty(Kinds(""));

    [Fact]
    public void NullText_Throws() => Assert.Throws<ArgumentNullException>(() => TaskTokenizer.TryTokenize(null!, out _, out _));
}
