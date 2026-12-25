using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

public sealed class CircuitEquationTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task.Circuit;
    }

    private static string Compact(MathNode node) => UnicodeFormatter.Format(node).Replace(" ", string.Empty, StringComparison.Ordinal).Replace("·", string.Empty, StringComparison.Ordinal);

    [Theory]
    [InlineData(CircuitScriptTests.Task2, "RCu_C′+u_C=e", "Prawo napięciowe Kirchhoffa")]
    [InlineData(CircuitScriptTests.Task3, "RCu_R′+u_R=RCe′", "Prawo napięciowe Kirchhoffa")]
    [InlineData(CircuitScriptTests.Task4, "(L/R)u_R′+u_R=e", "Prawo napięciowe Kirchhoffa")]
    [InlineData(CircuitScriptTests.Task5, "LCu_R″+RCu_R′+u_R=RCe′", "Prawo napięciowe Kirchhoffa")]
    public void TheTasks_HaveTheEquationOfTheDocument(string script, string expected, string method)
    {
        Circuit circuit = Parse(script);

        Solution solution = CircuitEquation.Explain(circuit);

        Assert.Equal(expected, Compact(solution.Result).Replace("ᶜ", "C", StringComparison.Ordinal).Replace("ᴿ", "R", StringComparison.Ordinal).Replace("ₒ", "", StringComparison.Ordinal), ignoreWhiteSpaceDifferences: true);
        Assert.Equal(method, solution.Method);
        Assert.Empty(solution.Warnings);
        Assert.Contains(solution.Steps, step => step.Kind == StepKind.Check && step.Verdict == "Transmitancja z równania jest równa transmitancji obwodu.");
    }

    [Fact]
    public void Task2_HasTheTimeConstantRC()
    {
        CircuitEquation equation = CircuitEquation.Of(Parse(CircuitScriptTests.Task2));

        Assert.Equal(BlockValues.Parse("R*C"), equation.TimeConstant);
        Assert.Equal(1, equation.Order);
        Assert.Contains("stała czasowa", CircuitEquation.Explain(Parse(CircuitScriptTests.Task2)).Steps.Single(step => step.RuleId == "circuit.equation.result").Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2")]
    [InlineData("e 1 0\nR1 1 2\nL1 2 0\nR2 2 3\nC1 3 0\nwyjście: uC1")]
    [InlineData("e 1 0\nL1 1 2\nC1 2 0\nL2 2 3\nR1 3 0\nwyjście: uR1")]
    [InlineData("j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: uC1")]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 0\nwyjście: i(R2)")]
    [InlineData("e 1 0\nR1 2 1\nC1 0 2\nwyjście: uC1")]
    [InlineData("e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: uL")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: i(L)")]
    [InlineData("e 1 0\nC 1 2\nL 2 0\nwyjście: uC")]
    public void TheEquation_HasTheTransferOfTheCircuit(string script)
    {
        Circuit circuit = Parse(script);

        CircuitEquation equation = CircuitEquation.Of(circuit);
        Solution solution = CircuitEquation.Explain(circuit);

        Assert.Equal(CircuitTransfer.Compute(circuit), equation.Transfer());
        Assert.True(equation.OutputCoefficients[0] == RationalFunction.One || equation.OutputCoefficients[^1] == RationalFunction.One);
        Assert.Empty(solution.Warnings);
    }

    [Fact]
    public void ABridge_IsDerivedFromTheTransfer()
    {
        Solution solution = CircuitEquation.Explain(Parse("e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)"));

        Assert.Equal("Z transmitancji", solution.Method);
        Assert.Contains(solution.Steps, step => step.RuleId == "circuit.equation.operator");
    }

    [Fact]
    public void ASeriesLoop_ShowsKirchhoffsLaw_AndTheDerivative()
    {
        Solution solution = CircuitEquation.Explain(Parse(CircuitScriptTests.Task5));

        Assert.Equal("e = u_C + u_R + u_L", UnicodeFormatter.Format(solution.Steps[0].Formulas[0]).Replace("ᶜ", "C", StringComparison.Ordinal));
        Assert.Contains("różniczkujemy", solution.Steps.Single(step => step.RuleId == "circuit.equation.eliminate").Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheOde_OfTask4_GivesTheResponse()
    {
        CircuitEquation equation = CircuitEquation.Of(Parse("e 1 0\nL 1 2 5\nR 2 0 2\nwyjście: uR"));

        LinearOde ode = equation.ToOde(TimeExpr.From([new ParamTimeTerm(RationalFunction.Constant(5), 0, RationalFunction.Zero)]))!;
        Assert.True(OdeSolver.TrySolve(ode, [RationalFunction.Zero], out OdeSolution? solution, out string? error), error);

        TimeExpr expected = TimeExpr.From([new ParamTimeTerm(RationalFunction.Constant(5), 0, RationalFunction.Zero), new ParamTimeTerm(RationalFunction.Constant(-5), 0, RationalFunction.Constant(new BigRational(-2, 5)))]);
        Assert.Equal(expected, TimeExpr.From(solution.Result));
    }

    [Fact]
    public void TheOde_OfTask3_HasTheDerivativeOfTheInput()
    {
        CircuitEquation equation = CircuitEquation.Of(Parse("e 1 0\nC 1 2 3/2\nR 2 0 2\nwyjście: uR"));
        TimeExpr forcing = TimeExpr.From([new ParamTimeTerm(RationalFunction.Constant(4), 0, RationalFunction.Constant(new BigRational(-1, 3)))]);

        LinearOde ode = equation.ToOde(forcing)!;

        Assert.Equal(TimeExpr.From([new ParamTimeTerm(RationalFunction.Constant(-4), 0, RationalFunction.Constant(new BigRational(-1, 3)))]), TimeExpr.From(ode.Forcing));
        Assert.Equal([RationalFunction.One, RationalFunction.Constant(3)], ode.Coefficients);
    }

    [Fact]
    public void AResistiveCircuit_HasNoDifferentialEquation()
    {
        CircuitEquation equation = CircuitEquation.Of(Parse("e 1 0\nR1 1 2\nR2 2 0\nwyjście: uR2"));

        Assert.Equal(0, equation.Order);
        Assert.Null(equation.ToOde(TimeExpr.Zero));
    }
}
