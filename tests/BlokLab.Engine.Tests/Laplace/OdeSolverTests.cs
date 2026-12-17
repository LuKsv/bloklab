using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

public sealed class OdeSolverTests
{
    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var parseError), parseError?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? error), error);
        return solution;
    }

    private static string Result(OdeSolution solution) => TextFormatter.Format(solution.Solution.Result);

    private static BigRational Q(int numerator, int denominator = 1) => new(numerator, denominator);

    private static ParamTimeTerm T(BigRational coefficient, int power, BigRational rate, TimeShape shape = TimeShape.Plain, BigRational frequency = default) =>
        new(ParamValue.Of(coefficient), power, ParamValue.Of(rate), shape, ParamValue.Of(frequency));

    [Fact]
    public void Task3_HalfOfTheSum_GivesTwoEToMinusTTimesTPlusOne()
    {
        OdeSolution solution = Solve("½(z' + z) = e^(-t), z(0+) = 2");
        Assert.Equal(
            [T(2, 0, -1), T(2, 1, -1)],
            solution.Result.OrderBy(t => t.Power));
        Assert.Equal("z(t) = 2*e^(-t)*(1 + t)", Result(solution));
    }

    [Fact]
    public void Task3_WithASlash_IsTheSame() =>
        Assert.Equal(Result(Solve("½(z' + z) = e^(-t), z(0+) = 2")), Result(Solve("1/2(z'+z)=e^-t, z(0)=2")));

    [Fact]
    public void Task4_TermsOnBothSides()
    {
        OdeSolution solution = Solve("3x' + e^(-t) + x = 4, x(0+) = 1");
        Assert.Equal(
            [T(4, 0, 0), T(Q(-7, 2), 0, Q(-1, 3)), T(Q(1, 2), 0, -1)],
            solution.Result);
    }

    [Fact]
    public void Task5_DoublePole()
    {
        OdeSolution solution = Solve("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4");
        Assert.Equal("v(t) = 2*e^(-2*t)*(1 + 4*t)", Result(solution));
    }

    [Fact]
    public void Task6_ComplexPair()
    {
        OdeSolution solution = Solve("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");
        Assert.Equal(
            [T(1, 0, -2, TimeShape.Cosine, 3), T(Q(2, 3), 0, -2, TimeShape.Sine, 3)],
            solution.Result);
    }

    [Theory]
    [InlineData("½(z' + z) = e^(-t), z(0+) = 2")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0")]
    [InlineData("x''' + 6x'' + 11x' + 6x = 6, x(0)=0, x'(0)=0, x''(0)=0")]
    [InlineData("x'''' - x = 0, x(0)=1, x'(0)=0, x''(0)=0, x'''(0)=0")]
    [InlineData("x'' + 4x = sin(t)")]
    [InlineData("x'' + x = t, x(0) = 1")]
    [InlineData("y' + 2y = t e^(-2t), y(0) = 1")]
    [InlineData("d2x/dt2 + 3 dx/dt + 2x = 1(t)")]
    [InlineData("x'' + 2x' + 5x = e^(-t), x(0) = 0, x'(0) = 1")]
    [InlineData("x'' + 3x' + 2x = e^(-3t)cos(2t), x(0) = 0, x'(0) = 1")]
    [InlineData("x' - x = cosh(t)")]
    [InlineData("2x'' = -8x + 4, x(0) = 1")]
    public void EverySolution_IsCheckedByThreeMethods(string text)
    {
        OdeSolution solution = Solve(text);
        Assert.Empty(solution.Solution.Warnings);
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.Equal(8, solution.Solution.Steps.Length);
    }

    [Fact]
    public void Steps_FollowTheStyleOfTheClasses()
    {
        string text = SolutionTextWriter.Write(Solve("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4").Solution);
        Assert.Contains("Rozpiszemy każdy element po kolei", text, StringComparison.Ordinal);
        Assert.Contains("s²V(s) − 2s − 4", text, StringComparison.Ordinal);
        Assert.Contains("V(s)(s² + 4s + 4) = 2s + 12", text, StringComparison.Ordinal);
        Assert.Contains("(2(s + 2) + 8)/(s + 2)²", text, StringComparison.Ordinal);
        Assert.Contains("zgodne z warunkami początkowymi", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x'' + 3x' + 2x = 1, x(0) = 1", "Warunku x′(0⁺) nie podano, więc przyjmujemy go równe 0.")]
    [InlineData("x'' + 3x' + 2x = 1", "Warunków x(0⁺) i x′(0⁺) nie podano, więc przyjmujemy je równe 0.")]
    [InlineData("x''' + x'' = 1, x'(0) = 2", "Warunków x(0⁺) i x″(0⁺) nie podano, więc przyjmujemy je równe 0.")]
    public void ConditionsNotGiven_AreShownAsAnAssumption(string text, string sentence)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var parseError), parseError?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), out OdeSolution? solution, out string? error), error);

        string given = SolutionTextWriter.Write(solution.Solution).Split("2. ")[0];
        Assert.Contains(sentence, given, StringComparison.Ordinal);
    }

    [Fact]
    public void AllConditionsGiven_MakeNoAssumption()
    {
        Assert.True(OdeParser.TryParse("x'' + 3x' + 2x = 1, x(0) = 1, x'(0) = 0", out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), out OdeSolution? solution, out _));

        Assert.DoesNotContain("nie podano", SolutionTextWriter.Write(solution.Solution), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("½(z' + z) = e^(-t), z(0+) = 2", "1/2*z'(t) + 1/2*z(t) = e^(-t)")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "3*x'(t) + x(t) = 4 - e^(-t)")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "v''(t) + 4*v'(t) + 4*v(t) = 0")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "y''(t) + 4*y'(t) + 13*y(t) = 0")]
    [InlineData("x'' + 3x' + 2x = e^(-3t)cos(2t), x(0) = 0, x'(0) = 1", "x''(t) + 3*x'(t) + 2*x(t) = e^(-3*t)*cos(2*t)")]
    public void TheCheck_SubstitutesTheResultIntoTheEquation(string text, string line)
    {
        SolutionStep check = Solve(text).Solution.Steps[^1];

        Assert.Equal("Sprawdzenie", check.Title);
        Assert.Contains(line, check.Formulas.Select(TextFormatter.Format));
        Assert.DoesNotContain(Solve(text).Solution.VerifiedBy, method => method.Contains('ℒ', StringComparison.Ordinal));
    }

    [Fact]
    public void CompletingTheSquare_IsShownForTask6()
    {
        string text = SolutionTextWriter.Write(Solve("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0").Solution);
        Assert.Contains("(s + 2)/((s + 2)² + 3²)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ZeroConditionsWithoutForcing_GiveTheZeroFunction()
    {
        OdeSolution solution = Solve("x'' + x' - x = 0");
        Assert.Empty(solution.Result);
        Assert.Equal("x(t) = 0", Result(solution));
        Assert.Equal(6, solution.Solution.Steps.Length);
    }

    [Fact]
    public void IrrationalPoles_GiveAPolishMessage()
    {
        Assert.True(OdeParser.TryParse("x'' + x' - x = 0, x(0) = 1", out OdeTask? task, out _));
        Assert.False(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out _, out string? error));
        Assert.Contains("niewymierne", error, StringComparison.Ordinal);
    }
    [Theory]
    [InlineData("L i' + R i = E, i(0) = 0", "L=2;R=3;E=5")]
    [InlineData("L di/dt + R i(t) = E, i(0) = I_0", "L=1/2;R=4;E=3;I_0=7")]
    [InlineData("x'' + ω^2 x = 0, x(0) = A", "ω=3;A=2")]
    [InlineData("x' + a x = A e^(-b t), x(0) = x_0", "a=1;b=2;A=3;x_0=-1")]
    [InlineData("m x'' + b x' = F, x(0) = 0, x'(0) = 0", "m=2;b=4;F=8")]
    [InlineData("x'' + 2a x' + a^2 x = 0, x(0) = 1, x'(0) = 0", "a=3")]
    [InlineData("x'' - a^2 x = 0, x(0) = 1", "a=2")]
    [InlineData("x'' + 4x' + 13x = U, x(0) = 0, x'(0) = 0", "U=13")]
    [InlineData("y' + y/τ = K/τ, y(0) = 0", "τ=5;K=2")]
    [InlineData("x'' + ω^2 x = A cos(2t)", "ω=3;A=5")]
    public void WithParameters_TheResultIsCheckedAndAgreesWithNumbers(string text, string values)
    {
        OdeSolution symbolic = Solve(text);
        Assert.Empty(symbolic.Solution.Warnings);
        Assert.Equal(3, symbolic.Solution.VerifiedBy.Length);

        // The second method: the same task with numbers instead of the parameters, solved without parameters.
        var substitution = new Dictionary<Symbol, RationalFunction>();
        string numeric = text;
        foreach (string pair in values.Split(';'))
        {
            string[] parts = pair.Split('=');
            substitution[new Symbol(parts[0])] = ParamValue.Of(BigRational.Parse(parts[1]));
            numeric = numeric.Replace(parts[0], "(" + parts[1] + ")", StringComparison.Ordinal);
        }

        OdeSolution expected = Solve(numeric);
        RationalFunction back = symbolic.Result.Aggregate(RationalFunction.Zero, (sum, t) => sum + t.ToLaplace());
        Assert.True(RationalFunction.IsEquivalent(back.SubstituteAll(substitution), expected.Transform), $"{text}: {Result(symbolic)} vs {Result(expected)}");
    }

    [Fact]
    public void TheRLCircuit_IsWrittenWithTheTimeConstant()
    {
        OdeSolution solution = Solve("L i' + R i = E, i(0) = 0");
        Assert.Equal("i(t) = E/R - E/R*e^(-R*t/L)", Result(solution));
        string text = SolutionTextWriter.Write(solution.Solution);
        Assert.Contains("Parametry E, L, R są stałymi", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("L i' + R i = E, i(0) = 0", "Zakładamy: L ≠ 0, R ≠ 0.")]
    [InlineData("x' + a x = e^(-b t), x(0) = 0", "Zakładamy: a ≠ b.")]
    [InlineData("x'' + ω^2 x = 0, x(0) = A", "Zakładamy: ω ≠ 0.")]
    [InlineData("y' + y/τ = K/τ, y(0) = 0", "Zakładamy: τ ≠ 0.")]
    public void TheAssumptions_AreWrittenOutOneByOne(string text, string sentence)
    {
        string given = SolutionTextWriter.Write(Solve(text).Solution).Split("2. ")[0];

        Assert.Contains(sentence, given, StringComparison.Ordinal);
        Assert.DoesNotContain("przez które dzielimy", given, StringComparison.Ordinal);
    }

    [Fact]
    public void ANumericTask_HasNoAssumptions() =>
        Assert.DoesNotContain("Zakładamy", SolutionTextWriter.Write(Solve("x'' + 3x' + 2x = 1, x(0) = 1, x'(0) = 0").Solution), StringComparison.Ordinal);

    [Fact]
    public void TheOscillator_GivesACosine()
    {
        Assert.Equal("x(t) = A*cos(ω*t)", Result(Solve("x'' + ω^2 x = 0, x(0) = A")));
    }

    [Theory]
    [InlineData("L C u'' + u = E", "pierwiastek")]
    [InlineData("x'' + ω^2 x = sin(ω t)", "rezonans")]
    public void UnsupportedParameterTasks_GiveAPolishMessage(string text, string fragment)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.False(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out _, out string? error));
        Assert.Contains(fragment, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x + 2 = 0", "nie ma niewiadomej")]
    [InlineData("x' + y' = 0", "jedna niewiadoma")]
    [InlineData("x'(t) + y(t) = 1", "jedna niewiadoma")]
    public void TheUnknown_MustBeMarked(string text, string fragment)
    {
        Assert.False(OdeParser.TryParse(text, out _, out var error));
        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LettersWithoutMarks_AreParameters()
    {
        Assert.True(OdeParser.TryParse("A x'(t) + B x(t) = C", out OdeTask? task, out _));
        Assert.Equal("x", task.Equation.Unknown);
        Assert.Equal(["A", "B", "C"], task.Equation.Parameters);
    }
}
