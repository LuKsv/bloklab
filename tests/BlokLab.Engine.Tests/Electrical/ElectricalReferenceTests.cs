using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.StateSpace;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>
/// The reference results of the electrical tasks 2–5 in docs/STYL.md §5 (ELE-001), checked by a second method with the existing
/// engine: the equation solved by the Laplace method for numbers, and the transfer function from the state equations (exact).
/// </summary>
public sealed class ElectricalReferenceTests
{
    // R = 2, C = 3/2 (RC = 3), L = 5, u0 = 4.
    private const double R = 2, C = 1.5, L = 5, U0 = 4, Rc = R * C;

    private static double Numeric(RationalFunction value) => ParamValue.AsNumber(value)!.Value.ToDouble();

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

    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return solution;
    }

    [Fact]
    public void TheTableOfTheDocument_HasTheFourTasks()
    {
        string style = File.ReadAllText(RepositoryFiles.PathOf("docs/STYL.md"));

        Assert.Contains("| RC·u_C′ + u_C = e | 1/(RCs + 1) | u_C(t) = u₀[1 − (1 + t/(RC))·e^(−t/(RC))] |", style, StringComparison.Ordinal);
        Assert.Contains("| RC·u_R′ + u_R = RC·e′ | RCs/(RCs + 1) | u_R(t) = u₀(1 − t/(RC))·e^(−t/(RC)) |", style, StringComparison.Ordinal);
        Assert.Contains("| (L/R)·u_R′ + u_R = e | R/(Ls + R) | u_R(t) = 5(1 − e^(−Rt/L)), u_L(t) = 5e^(−Rt/L) |", style, StringComparison.Ordinal);
        Assert.Contains("| LC·u_R″ + RC·u_R′ + u_R = RC·e′ | RCs/(LCs² + RCs + 1) |", style, StringComparison.Ordinal);
    }

    [Fact]
    public void Task2_TheVoltageOfTheCapacitor()
    {
        // RC·u′ + u = u0(1 − e^(−t/RC)), u(0) = 0.
        OdeSolution solution = Solve("3u' + u = 4 - 4e^(-t/3), u(0+) = 0");

        foreach (double t in new[] { 0.0, 0.5, 1, 2, 5, 10 })
        {
            Assert.Equal(U0 * (1 - ((1 + (t / Rc)) * Math.Exp(-t / Rc))), Evaluate(solution.Result, t), 1e-9);
        }
    }

    [Fact]
    public void Task3_TheVoltageOfTheResistor_StartsAtU0()
    {
        // RC·u′ + u = RC·e′ = −u0·e^(−t/RC); u(0⁺) = e(0⁺) = u0 because the capacitor is not charged.
        OdeSolution solution = Solve("3u' + u = -4e^(-t/3), u(0+) = 4");

        foreach (double t in new[] { 0.0, 0.5, 1, 2, 5, 10 })
        {
            Assert.Equal(U0 * (1 - (t / Rc)) * Math.Exp(-t / Rc), Evaluate(solution.Result, t), 1e-9);
        }
    }

    [Fact]
    public void Task4_TheVoltagesOfTheResistorAndOfTheInductor()
    {
        // (L/R)·u′ + u = 5, u(0) = 0 (no current in the inductor).
        OdeSolution solution = Solve("5/2u' + u = 5, u(0+) = 0");

        foreach (double t in new[] { 0.0, 0.5, 1, 2, 5, 10 })
        {
            double resistor = Evaluate(solution.Result, t);
            Assert.Equal(5 * (1 - Math.Exp(-R * t / L)), resistor, 1e-9);
            Assert.Equal(5 * Math.Exp(-R * t / L), 5 - resistor, 1e-9);
        }
    }

    [Fact]
    public void Task5_TheStateEquations_GiveTheTransferFunction()
    {
        StateSpaceModel? model = StateSpaceInput.ParseModel("A = [0 1/C; -1/L -R/L]\nB = [0; 1/L]\nC = [0 R]", out string? error);

        Assert.NotNull(model);
        Assert.Null(error);
        Assert.Equal(BlockValues.Parse("R*C*s/(L*C*s^2 + R*C*s + 1)"), model.Transfer()[0, 0]);
    }
}
