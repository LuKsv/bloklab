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
    public void AStepWithSpaces_IsTheSameAsWithout() =>
        Assert.Equal(Result(Solve("x'' + x = 1(t-3)")), Result(Solve("x'' + x = 1(t - 3)")));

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
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        bool ordered = OdeNormalization.TryExplain(task.Equation, 2, out _, out _);
        Assert.Equal(ordered ? 9 : 8, solution.Solution.Steps.Length);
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
    public void PolesBeyondSquareRoots_GiveAPolishMessage()
    {
        // s³ + s + 1 has no rational root: its poles need cube roots.
        Assert.True(OdeParser.TryParse("x''' + x' + x = 0, x(0) = 1", out OdeTask? task, out _));
        Assert.False(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out _, out string? error));
        Assert.Contains("pierwiastki kwadratowe", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x'' + 2x = 0, x(0) = 1", "x(t) = cos(sqrt(2)*t)")]
    [InlineData("x'' + 3x = 1", "x(t) = 1/3 - 1/3*cos(sqrt(3)*t)")]
    [InlineData("x'' + x' + x = 0, x(0) = 1", "x(t) = e^(-t/2)*(cos(sqrt(3)*t/2) + sqrt(3)/3*sin(sqrt(3)*t/2))")]
    [InlineData("x''' + x = 0, x(0) = 1", "x(t) = 1/3*e^(-t) + 2/3*e^(t/2)*cos(sqrt(3)*t/2)")]
    [InlineData("x''' - x = 1", "x(t) = 1/3*e^(t) - 1 + 2/3*e^(-t/2)*cos(sqrt(3)*t/2)")]
    [InlineData("x'' + 0,001x = 0, x(0) = 1", "x(t) = cos(sqrt(10)*t/100)")]
    [InlineData("x'' + x' - x = 0, x(0) = 1", "x(t) = (5 + sqrt(5))/10*e^((-1 + sqrt(5))*t/2) + (5 - sqrt(5))/10*e^(-(1 + sqrt(5))*t/2)")]
    public void IrrationalRoots_GiveAnExactResult_ThatAgreesWithASimulation(string text, string expected)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Empty(solution.Solution.Warnings);
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.DoesNotContain("sqrt", SolutionTextWriter.Write(solution.Solution), StringComparison.Ordinal);
        Assert.DoesNotContain("√", SolutionTextWriter.Write(solution.Solution).Split("2. ")[0], StringComparison.Ordinal);

        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.Equal(Evaluate(solution.Result, 3), Simulate(task, 3), 1e-6);
    }

    [Fact]
    public void ARoot_IsReducedAndFreedFromTheDenominator()
    {
        RationalFunction r = RationalFunction.Of(Surds.Of(3));
        RationalFunction one = RationalFunction.One;

        Assert.Equal(ParamValue.Of(3), Surds.Reduce(r * r));
        Assert.Equal(r / 3, Surds.Reduce(one / r));
        Assert.Equal((r - one) / 2, Surds.Reduce(one / (r + one)));
        Assert.Equal(ParamValue.Of(Q(1, 2)) * RationalFunction.Of(Surds.Of(2)), Surds.Sqrt(Q(1, 2)));
        Assert.Equal(ParamValue.Of(Q(1, 100)) * RationalFunction.Of(Surds.Of(10)), Surds.Sqrt(Q(1, 1000)));
        Assert.Equal(ParamValue.Of(Q(3, 2)), Surds.Sqrt(Q(9, 4)));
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
    [InlineData("x'' + x = sin(t)", "x(t) = 1/2*sin(t) - 1/2*t*cos(t)")]
    [InlineData("x'' + 4x = cos(2t)", "x(t) = 1/4*t*sin(2*t)")]
    [InlineData("x'' + 9x = sin(3t)", "x(t) = 1/18*sin(3*t) - 1/6*t*cos(3*t)")]
    [InlineData("x'''' + 2x'' + x = 0, x(0) = 1", "x(t) = cos(t) + 1/2*t*sin(t)")]
    [InlineData("x'' + 2x' + 5x = e^(-t) sin(2t)", "x(t) = 1/8*e^(-t)*(sin(2*t) - 2*t*cos(2*t))")]
    [InlineData("x'''' + 2x'' + x = sin(t)", "x(t) = 3/8*sin(t) - 3/8*t*cos(t) - 1/8*t^2*sin(t)")]
    public void Resonance_IsSolved_AndAgreesWithASimulation(string text, string expected)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Empty(solution.Solution.Warnings);
        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        Assert.Contains("T13", SolutionTextWriter.Write(solution.Solution), StringComparison.Ordinal);

        // The second, independent method: the equation integrated numerically (RK4) from the same initial values.
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.Equal(Evaluate(solution.Result, 4), Simulate(task, 4), 1e-6);
    }

    // RK4 with step 10⁻³ from t = 0 to the given time; the value of the unknown.
    private static double Simulate(OdeTask task, double until)
    {
        LinearOde ode = task.Equation;
        double[] a = [.. ode.Coefficients.Select(Numeric)];
        double[] state = [.. task.ConditionsOrZero().Select(Numeric)];
        double[] Rates(double t, double[] y)
        {
            double highest = (Evaluate(ode.Forcing, t) - y.Select((v, k) => a[k] * v).Sum()) / a[^1];
            return [.. y.Skip(1), highest];
        }

        const double H = 1e-3;
        int steps = (int)Math.Round(until / H);
        for (int step = 0; step < steps; step++)
        {
            double t = step * H;
            double[] k1 = Rates(t, state);
            double[] k2 = Rates(t + (H / 2), [.. state.Select((v, i) => v + (H / 2 * k1[i]))]);
            double[] k3 = Rates(t + (H / 2), [.. state.Select((v, i) => v + (H / 2 * k2[i]))]);
            double[] k4 = Rates(t + H, [.. state.Select((v, i) => v + (H * k3[i]))]);
            state = [.. state.Select((v, i) => v + (H / 6 * (k1[i] + (2 * k2[i]) + (2 * k3[i]) + k4[i])))];
        }

        return state[0];
    }

    // A number, possibly with square roots (D26), as a double.
    private static double Numeric(RationalFunction value)
    {
        double Of(Polynomial p) => p.Terms.Sum(term => term.Coefficient.ToDouble() * term.Monomial.Factors.Aggregate(1.0, (product, f) => product * Math.Pow(Math.Sqrt((double)Surds.RadicandOf(f.Symbol)!.Value), f.Exponent)));
        return Of(value.Numerator) / Of(value.Denominator);
    }

    private static double Evaluate(IEnumerable<ParamTimeTerm> terms, double t) =>
        terms.Sum(term =>
        {
            double value = Numeric(term.Coefficient) * Math.Pow(t, term.Power) * Math.Exp(Numeric(term.Rate) * t);
            double angle = Numeric(term.Frequency) * t;
            return term.Shape switch
            {
                TimeShape.Sine => value * Math.Sin(angle),
                TimeShape.Cosine => value * Math.Cos(angle),
                _ => value,
            };
        });

    [Theory]
    [InlineData("x'' + x = t sin(t)", "x(t) = 1/4*t*sin(t) - 1/4*t^2*cos(t)", "")]
    [InlineData("y' + y = sin(t) cos(t)", "y(t) = 1/5*e^(-t) - 1/5*cos(2*t) + 1/10*sin(2*t)", "sin(t)cos(t) = (1/2)sin(2t)")]
    [InlineData("y' + y = sin(t)^2", "y(t) = 1/2 - 2/5*e^(-t) - 1/10*cos(2*t) - 1/5*sin(2*t)", "sin(t)² = 1/2 − (1/2)cos(2t)")]
    [InlineData("y' + y = cos(t)^2, y(0) = 1", "y(t) = 1/2 + 2/5*e^(-t) + 1/10*cos(2*t) + 1/5*sin(2*t)", "cos(t)² = 1/2 + (1/2)cos(2t)")]
    public void ProductsInTheForcing_AreSolved_AndTheFormulaIsShown(string text, string expected, string identity)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Empty(solution.Solution.Warnings);
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.Equal(Evaluate(solution.Result, 3), Simulate(task, 3), 1e-6);
        if (identity.Length > 0)
        {
            string elements = SolutionTextWriter.Write(solution.Solution).Split("2. ")[1].Split("3. ")[0];
            Assert.Contains("wzorami na iloczyn", elements, StringComparison.Ordinal);
            Assert.Contains(identity, elements, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("y' + y = 1(t-1)", "y(t) = (1 - e^(-(t - 1)))*1(t - 1)")]
    [InlineData("y' + y = δ(t)", "y(t) = e^(-t)")]
    [InlineData("y'' + y = δ(t-1), y(0) = 1", "y(t) = cos(t) + sin(t - 1)*1(t - 1)")]
    [InlineData("x'' + 3x' + 2x = 2·1(t-2) - 2·1(t-3) + δ(t-1)", "x(t) = (e^(-(t - 1)) - e^(-2*(t - 1)))*1(t - 1) + (1 - 2*e^(-(t - 2)) + e^(-2*(t - 2)))*1(t - 2) + (-1 + 2*e^(-(t - 3)) - e^(-2*(t - 3)))*1(t - 3)")]
    [InlineData("x' + x = e^(-t) + 3 δ(t - 1/2), x(0) = 2", "x(t) = 2*e^(-t) + t*e^(-t) + 3*e^(-(t - 1/2))*1(t - 1/2)")]
    public void DelayedStepsAndImpulses_AreSolvedByTheShiftTheorem_AndAgreeWithASimulation(string text, string expected)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Empty(solution.Solution.Warnings);
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.Contains("przedziałami", solution.Solution.VerifiedBy[1], StringComparison.Ordinal);

        // The second method: RK4 with the step switched on at τ and the impulse as a jump of the highest derivative.
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        LinearOde ode = task.Equation;
        double[] a = [.. ode.Coefficients.Select(Numeric)];
        double[] state = [.. task.ConditionsOrZero().Select(Numeric)];
        double Input(double t) => Evaluate(ode.Forcing, t) + ode.Shifted.Where(s => !s.Impulse && t >= s.Delay.ToDouble()).Sum(s => Numeric(s.Coefficient));
        double[] Rates(double t, double[] y) => [.. y.Skip(1), (Input(t) - y.Select((v, k) => a[k] * v).Sum()) / a[^1]];
        const double H = 1e-3;
        for (int step = 0; step < 3000; step++)
        {
            double t = step * H;
            foreach (ShiftedInput kick in ode.Shifted.Where(s => s.Impulse && Math.Abs(s.Delay.ToDouble() - t) < H / 2))
            {
                state[^1] += Numeric(kick.Coefficient) / a[^1];
            }

            // Half steps around a switching time keep RK4 accurate: the input is evaluated just after the switch.
            double[] k1 = Rates(t + 1e-10, state);
            double[] k2 = Rates(t + (H / 2), [.. state.Select((v, i) => v + (H / 2 * k1[i]))]);
            double[] k3 = Rates(t + (H / 2), [.. state.Select((v, i) => v + (H / 2 * k2[i]))]);
            double[] k4 = Rates(t + H - 1e-10, [.. state.Select((v, i) => v + (H * k3[i]))]);
            state = [.. state.Select((v, i) => v + (H / 6 * (k1[i] + (2 * k2[i]) + (2 * k3[i]) + k4[i])))];
        }

        double symbolic = Evaluate(solution.Result, 3) + solution.Shifted.Where(p => p.Delay.ToDouble() <= 3).Sum(p => Evaluate(p.Terms, 3 - p.Delay.ToDouble()));
        Assert.Equal(symbolic, state[0], 1e-6);
    }

    [Fact]
    public void AnImpulseAtZero_SaysTheConditionJumps()
    {
        string given = SolutionTextWriter.Write(Solve("y' + y = δ(t)").Solution).Split("2. ")[0];

        Assert.Contains("y(0⁺) = y(0⁻) + 1", given, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTableEntriesWithT_AgreeWithTheShiftTheorem()
    {
        // T13 and T14, and the same shifted by W2: ℒ{e^(at)f(t)} = F(s − a).
        Symbol sSymbol = new("s");
        RationalFunction s = RationalFunction.Of(sSymbol);
        RationalFunction two = ParamValue.Of(2);
        RationalFunction four = ParamValue.Of(4);
        RationalFunction t13 = two * two * s / ((s * s) + four).Pow(2);
        RationalFunction t14 = ((s * s) - four) / ((s * s) + four).Pow(2);
        var shift = new Dictionary<Symbol, RationalFunction> { [sSymbol] = s + ParamValue.Of(3) };

        Assert.True(RationalFunction.IsEquivalent(new ParamTimeTerm(ParamValue.Of(1), 1, ParamValue.Of(0), TimeShape.Sine, two).ToLaplace(), t13));
        Assert.True(RationalFunction.IsEquivalent(new ParamTimeTerm(ParamValue.Of(1), 1, ParamValue.Of(0), TimeShape.Cosine, two).ToLaplace(), t14));
        Assert.True(RationalFunction.IsEquivalent(new ParamTimeTerm(ParamValue.Of(1), 1, ParamValue.Of(-3), TimeShape.Sine, two).ToLaplace(), t13.SubstituteAll(shift)));
        Assert.True(RationalFunction.IsEquivalent(new ParamTimeTerm(ParamValue.Of(1), 1, ParamValue.Of(-3), TimeShape.Cosine, two).ToLaplace(), t14.SubstituteAll(shift)));
    }

    [Fact]
    public void TheTransformOfTTimesASine_IsTheTableEntry()
    {
        // T13: ℒ{t sin 2t} = 4s/(s² + 4)²; T14: ℒ{t cos 2t} = (s² − 4)/(s² + 4)².
        RationalFunction s = RationalFunction.Of(new Symbol("s"));
        RationalFunction four = ParamValue.Of(4);
        Assert.True(RationalFunction.IsEquivalent(new ParamTimeTerm(ParamValue.Of(1), 1, ParamValue.Of(0), TimeShape.Sine, ParamValue.Of(2)).ToLaplace(), four * s / ((s * s) + four).Pow(2)));
        Assert.True(RationalFunction.IsEquivalent(new ParamTimeTerm(ParamValue.Of(1), 1, ParamValue.Of(0), TimeShape.Cosine, ParamValue.Of(2)).ToLaplace(), ((s * s) - four) / ((s * s) + four).Pow(2)));
    }

    [Theory]
    [InlineData("x'' + ω^2 x = sin(ω t)", "x(t) = 1/(2*ω^2)*sin(ω*t) - 1/(2*ω)*t*cos(ω*t)")]
    public void ResonanceWithAParameter_IsSolved(string text, string expected)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
    }

    [Theory]
    [InlineData("m x'' + k x = 0, x(0) = A", "m=2;k=8;A=3", "x(t) = A*cos(ω*t)", "ω = √(k/m) (zakładamy k/m > 0")]
    [InlineData("m x'' + b x' + k x = F", "m=2;b=1;k=8;F=4", "x(t) = F/k - F/k*e^(-b*t/(2*m))*cos(ω_d*t) - b*F/(2*k*m*ω_d)*e^(-b*t/(2*m))*sin(ω_d*t)", "ω_d = √(−b² + 4km)/(2m)")]
    [InlineData("x'' + 2ζω x' + ω^2 x = 0, x(0) = 1", "ζ=1/4;ω=3", "x(t) = e^(-ζ*ω*t)*(cos(ω_d*t) + ζ*ω/ω_d*sin(ω_d*t))", "ω_d = ω√(1 − ζ²) (zakładamy 1 − ζ² > 0")]
    [InlineData("L C u'' + u = E", "L=1/2;C=2;E=5", "u(t) = E - E*cos(ω*t)", "Oznaczmy ω = √(")]
    public void TheOscillatorWithParameters_GetsANewFrequency_AndAgreesWithNumbers(string text, string values, string expected, string note)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Empty(solution.Solution.Warnings);
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.Contains(note, SolutionTextWriter.Write(solution.Solution).Split("2. ")[0], StringComparison.Ordinal);

        // The second method: the numbers put into the result agree with the equation with numbers integrated numerically.
        var numbers = new Dictionary<string, double>(StringComparer.Ordinal);
        string numeric = text;
        foreach (string pair in values.Split(';'))
        {
            string[] parts = pair.Split('=');
            numbers[parts[0]] = BigRational.Parse(parts[1]).ToDouble();
            numeric = numeric.Replace(parts[0], "(" + parts[1] + ")", StringComparison.Ordinal);
        }

        double Get(string name) => numbers.TryGetValue(name, out double v) ? v : 0;
        numbers["ω_d"] = text.Contains('ζ', StringComparison.Ordinal)
            ? Get("ω") * Math.Sqrt(1 - (Get("ζ") * Get("ζ")))
            : Math.Sqrt((4 * Get("k") * Get("m")) - (Get("b") * Get("b"))) / (2 * Get("m"));
        if (!numbers.ContainsKey("ω"))
        {
            numbers["ω"] = text.StartsWith("L C", StringComparison.Ordinal) ? 1 / Math.Sqrt(Get("L") * Get("C")) : Math.Sqrt(Get("k") / Get("m"));
        }

        Assert.True(OdeParser.TryParse(numeric, out OdeTask? task, out var error), error?.Message);
        double ValueOf(RationalFunction f)
        {
            double Of(Polynomial p) => p.Terms.Sum(term => term.Coefficient.ToDouble() * term.Monomial.Factors.Aggregate(1.0, (product, x) => product * Math.Pow(numbers[x.Symbol.Name], x.Exponent)));
            return Of(f.Numerator) / Of(f.Denominator);
        }

        const double T = 2.5;
        double symbolic = solution.Result.Sum(term =>
        {
            double value = ValueOf(term.Coefficient) * Math.Pow(T, term.Power) * Math.Exp(ValueOf(term.Rate) * T);
            double angle = ValueOf(term.Frequency) * T;
            return term.Shape switch { TimeShape.Sine => value * Math.Sin(angle), TimeShape.Cosine => value * Math.Cos(angle), _ => value };
        });
        Assert.Equal(Simulate(task, T), symbolic, 1e-6);
    }

    [Theory]
    [InlineData("a x''' + x' + x = 0, x(0) = 1", "nie rozkłada się")]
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

    [Fact]
    public void PartialFractions_AreWrittenWithLetters_AndEveryLetterByTheResidueFormula()
    {
        string text = SolutionTextWriter.Write(Solve("4/3 x' + x'' = G").Solution);

        Assert.Contains("X(s) = G/(s²(s + 4/3)) = A/s + B/s² + C/(s + 4/3)", text, StringComparison.Ordinal);
        Assert.Contains("B = (s²X(s))|ₛ₌₀ = (G/(s + 4/3))|ₛ₌₀ = 3G/4", text, StringComparison.Ordinal);
        Assert.Contains("A = ((d/(ds))(s²X(s)))|ₛ₌₀ = ((d/(ds))(G/(s + 4/3)))|ₛ₌₀ = (−G/(s + 4/3)²)|ₛ₌₀ = −9G/16", text, StringComparison.Ordinal);
        Assert.Contains("C = ((s + 4/3)X(s))|_(s=−4/3) = (G/s²)|_(s=−4/3) = 9G/16", text, StringComparison.Ordinal);
        Assert.Contains("X(s) = −9G/(16s) + 3G/(4s²) + 9G/(16(s + 4/3))", text, StringComparison.Ordinal);
        Assert.Contains("metodą residuów", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ATripleNumericPole_UsesTheSecondDerivativeOverTwoFactorial()
    {
        string text = SolutionTextWriter.Write(Solve("x''' + x'' = 1").Solution);

        Assert.Contains("A/s + B/s² + C/s³ + D/(s + 1)", text, StringComparison.Ordinal);
        Assert.Contains("A = (1/2!)((d²/(ds²))(s³X(s)))|ₛ₌₀", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLetters_SkipTheNamesOfParameters()
    {
        string text = SolutionTextWriter.Write(Solve("x'' + 3x' + 2x = A").Solution);

        Assert.Contains("= B/s + C/(s + 1) + D/(s + 2)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AParameterInTheConstant_GoesUnderTheBar()
    {
        string text = SolutionTextWriter.Write(Solve("L i' + R i = E").Solution);

        Assert.Contains("I(s) = E/(Ls(s + R/L)) = A/s + B/(s + R/L)", text, StringComparison.Ordinal);
        Assert.Contains("I(s) = E/(Rs) − E/(R(s + R/L))", text, StringComparison.Ordinal);
    }
}
