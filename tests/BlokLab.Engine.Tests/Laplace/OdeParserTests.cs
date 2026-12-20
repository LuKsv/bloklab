using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The task notation of differential equations (docs/DSL.md §10): what is accepted and what is refused with a Polish message.</summary>
public class OdeParserTests
{
    private const string NotAtZero = "warunki podaj w t = 0";

    [Theory]
    [InlineData("x' + x = 0, x(1) = 2", 14)]
    [InlineData("x' + x = 0, x(2) = 1", 14)]
    [InlineData("x'' + x = 0, x(0) = 1, x'(1/2) = 0", 26)]
    [InlineData("x' + x = 0, x(-1) = 2", 14)]
    [InlineData("x' + x = 0, x(t) = 2", 14)]
    public void AConditionAtAnotherPoint_IsRefused_NotTakenAsZero(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Contains(NotAtZero, error.Message, StringComparison.Ordinal);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("x' + x = 0, x(0) = 2")]
    [InlineData("x' + x = 0, x(0+) = 2")]
    [InlineData("x' + x = 0, x(0⁺) = 2")]
    [InlineData("x' + x = 0, x(0-) = 2")]
    [InlineData("x' + x = 0, x(0⁻) = 2")]
    public void TheInitialPoint_MayBeWrittenAsZeroPlusOrMinus(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out ParseError? error), error?.Message);

        Assert.True(task.Conditions.ContainsKey(0));
    }

    [Fact]
    public void AConditionWithoutThePoint_AsksForIt()
    {
        Assert.False(OdeParser.TryParse("x' + x = 0, x = 2", out _, out ParseError? error));

        Assert.Contains("x(0) = 1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ATowerOfExponents_IsReadFromTheRight()
    {
        Assert.False(OdeParser.TryParse("x' + x = e^t^2", out _, out ParseError? error));
        Assert.Contains("a·t", error.Message, StringComparison.Ordinal);

        Assert.False(OdeParser.TryParse("x' + x = e^(t)^2", out _, out error));
        Assert.Contains("a·t", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x' + x = t^2^1", "x' + x = t^2")]
    [InlineData("x' + x = 2^3^2", "x' + x = 512")]
    [InlineData("x' + x = 2^(3^2)", "x' + x = 512")]
    [InlineData("x' + x = (2^3)^2", "x' + x = 64")]
    [InlineData("x' + x = e^-2t", "x' + x = e^(-2t)")]
    public void Towers_AgreeWithTheParenthesizedForm(string text, string same)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? a, out ParseError? e1), e1?.Message);
        Assert.True(OdeParser.TryParse(same, out OdeTask? b, out ParseError? e2), e2?.Message);

        Assert.Equal(b.Equation.ToMathNode(), a.Equation.ToMathNode());
    }

    [Fact]
    public void ATooHighTower_IsRefused()
    {
        Assert.False(OdeParser.TryParse("x' + x = t^3^3", out _, out ParseError? error));

        Assert.Contains("do 20", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Order8_IsSolved_Quickly()
    {
        // (s + 1)⁸ X(s) = 1/s: eight equal poles and one more, the hardest task of the highest allowed order.
        const string Text = "x'''''''' + 8x''''''' + 28x'''''' + 56x''''' + 70x'''' + 56x''' + 28x'' + 8x' + x = 1";
        var clock = System.Diagnostics.Stopwatch.StartNew();

        Assert.True(OdeParser.TryParse(Text, out OdeTask? task, out ParseError? error), error?.Message);
        Assert.Equal(8, task.Equation.Order);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);

        Assert.Empty(solution.Solution.Warnings);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(1), $"Order 8 took {clock.Elapsed}.");
    }

    [Theory]
    [InlineData("x' + x == 0", 8, "Wpisz jeden znak „=”, a nie „==”.")]
    [InlineData("x(t)' + x = 0", 4, "Zapisz pochodną jako x'(t) albo x'.")]
    [InlineData("x' + x'(0) = 0", 7, "Warunek początkowy oddziel od równania przecinkiem, np. x' + x = 0, x(0) = 1.")]
    [InlineData("x' + x = 1e5", 9, "Zapis 1e5 nie jest obsługiwany: wpisz 100000.")]
    [InlineData("x' + x = 2.5e-3", 9, "Zapis 2.5e-3 nie jest obsługiwany: wpisz 0.0025.")]
    [InlineData("x' + x = e", 9, "„e” to liczba niewymierna, jak π, a program liczy dokładnie na ułamkach. Funkcję wykładniczą wpisz z wykładnikiem, np. e^(-2t).")]
    [InlineData("x' + e x = 1", 5, "„e” to liczba niewymierna, jak π, a program liczy dokładnie na ułamkach. Funkcję wykładniczą wpisz z wykładnikiem, np. e^(-2t).")]
    public void ATypo_GetsAnExactMessage_AtItsPlace(string text, int position, string message)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Equal(message, error.Message);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("x' + x = t^(1/2)", 12)]
    [InlineData("x' + x = t^(3/2), x(0) = 1", 12)]
    [InlineData("x' + x = t^(2t)", 12)]
    public void AFractionInTheExponentOfT_IsNotAMissingParenthesis(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Equal("Wykładnik potęgi musi być liczbą całkowitą do 20, np. t^2.", error.Message);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("x' + x = 2e^(-t)")]
    [InlineData("x' + x = 2 e^(-t)")]
    public void ANumberBeforeTheExponential_IsStillAProduct(string text) =>
        Assert.True(OdeParser.TryParse(text, out _, out _));

    [Theory]
    [InlineData("x''''''''' + x = 0", 0)]
    [InlineData("x' + x''''''''''''''''''''''' = 0", 5)]
    [InlineData("d9x/dt9 + x = 0", 0)]
    public void AnOrderAbove8_IsRefused(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.StartsWith("Program rozwiązuje równania do rzędu 8", error.Message, StringComparison.Ordinal);
        Assert.Contains("primów", error.Message, StringComparison.Ordinal);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("d/dt x + x = 0, x(0) = 1", "x' + x = 0, x(0) = 1")]
    [InlineData("d/dt(x) + x = 0, x(0) = 1", "x' + x = 0, x(0) = 1")]
    [InlineData("d/dt x(t) + x = 0, x(0) = 1", "x' + x = 0, x(0) = 1")]
    [InlineData("d^2/dt^2 x + x = 0, x(0) = 1", "x'' + x = 0, x(0) = 1")]
    [InlineData("d2/dt2 x + 4 d/dt x + 4x = 1", "x'' + 4x' + 4x = 1")]
    [InlineData("(d)/(dt) x + x = 0, x(0) = 1", "x' + x = 0, x(0) = 1")]
    [InlineData("(d)/dt x + x = 0, x(0) = 1", "x' + x = 0, x(0) = 1")]
    [InlineData("(d^(2))/(dt^(2)) y + y = 0, y(0) = 1", "y'' + y = 0, y(0) = 1")]
    [InlineData("(dx)/(dt) + x = 0, x(0) = 1", "x' + x = 0, x(0) = 1")]
    public void TheOperatorDdt_BeforeTheFunction_IsTheDerivative(string text, string same)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? a, out ParseError? e1), e1?.Message);
        Assert.True(OdeParser.TryParse(same, out OdeTask? b, out ParseError? e2), e2?.Message);

        Assert.Equal(b.Equation.Order, a.Equation.Order);
        Assert.Equal(b.Equation.Unknown, a.Equation.Unknown);
        Assert.Equal(DerivativeNotation.Leibniz, a.Equation.Notation);
        Assert.True(OdeSolver.TrySolve(a.Equation, a.ConditionsOrZero(), out OdeSolution? first, out string? m1), m1);
        Assert.True(OdeSolver.TrySolve(b.Equation, b.ConditionsOrZero(), out OdeSolution? second, out string? m2), m2);
        Assert.Equal(TextFormatter.Format(second.Solution.Result), TextFormatter.Format(first.Solution.Result));
    }

    [Theory]
    [InlineData("d/dt + x = 0")]
    [InlineData("x' + d/dt = 0")]
    [InlineData("x' + d/dt 2 = 0")]
    public void TheOperatorDdt_WithoutAFunction_AsksForOne(string text)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Equal("Po d/dt wpisz niewiadomą funkcję, np. d/dt x, albo zapisz pochodną jako dx/dt lub x'.", error.Message);
    }

    [Theory]
    [InlineData("x' + x = 3e^{-2t}", "x' + x = 3e^(-2t)")]
    [InlineData("x' + x = t^{2}", "x' + x = t^2")]
    [InlineData("x' + x = e^{-t}sin(2t)", "x' + x = e^(-t)sin(2t)")]
    [InlineData("x' + x = 2^{3^{2}}", "x' + x = 512")]
    public void BracesAfterTheCaret_AreTheParenthesesOfTheExponent(string text, string same)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? a, out ParseError? e1), e1?.Message);
        Assert.True(OdeParser.TryParse(same, out OdeTask? b, out ParseError? e2), e2?.Message);

        Assert.Equal(b.Equation.ToMathNode(), a.Equation.ToMathNode());
    }

    [Theory]
    [InlineData("x' + {x} = 1", 5)]
    [InlineData("x' + x = [1 + t]", 9)]
    public void OtherBraces_AskForParentheses(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Equal("Użyj zwykłych nawiasów ( ).", error.Message);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("x' + y = 0", "y")]
    [InlineData("u' + R i + q = 0", "i,q")]
    [InlineData("L i' + R i = E", "")]
    [InlineData("x' + a x = x_0", "")]
    public void SmallLettersOfFunctions_AmongTheParameters_AreFound(string text, string expected)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out ParseError? error), error?.Message);

        Assert.Equal(expected, string.Join(",", task.Equation.FunctionLikeParameters));
    }
}
