using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The equations of the review of the program (NAP-072, file <c>OdeCorpus.txt</c>): every solved one is checked by substituting
/// the result into the equation and the conditions, every refused one gives its Polish message. New support (NAP-008…012) moves
/// lines from „no” to „ok”.
/// </summary>
public sealed class OdeCorpusTests
{
    private const string Separator = " => ";

    private static readonly double[] Times = [0.3, 0.7, 1.3, 2.9];

    /// <summary>One line of the file: the kind, the equation and what follows the separator.</summary>
    public sealed record Line(string Kind, string Equation, string Expected)
    {
        public override string ToString() => $"{Kind}: {Equation}";
    }

    public static TheoryData<Line> Lines()
    {
        var data = new TheoryData<Line>();
        foreach (string raw in File.ReadLines(RepositoryFiles.PathOf("tests/BlokLab.Engine.Tests/Laplace/OdeCorpus.txt")))
        {
            if (raw.Length == 0 || raw.StartsWith('#'))
            {
                continue;
            }

            int colon = raw.IndexOf(": ", StringComparison.Ordinal);
            string rest = raw[(colon + 2)..];
            int separator = rest.IndexOf(Separator, StringComparison.Ordinal);
            data.Add(separator < 0
                ? new Line(raw[..colon], rest, string.Empty)
                : new Line(raw[..colon], rest[..separator], rest[(separator + Separator.Length)..]));
        }

        return data;
    }

    [Fact]
    public void TheFile_HasAboutOneHundredFiftyEquations_OfEveryKind()
    {
        Line[] lines = [.. Lines().Select(row => row.Data)];

        Assert.InRange(lines.Length, 140, 200);
        Assert.True(lines.Count(line => line.Kind == "ok") >= 100);
        Assert.Contains(lines, line => line.Kind == "no");
        Assert.Contains(lines, line => line.Kind == "err");
        Assert.All(lines, line => Assert.Contains(line.Kind, new[] { "ok", "no", "err", "no?" }));
    }

    [Theory]
    [MemberData(nameof(Lines))]
    public void EveryEquation_IsSolvedAndChecked_OrRefusedInPolish(Line line)
    {
        bool parsed = OdeParser.TryParse(line.Equation, out OdeTask? task, out var parseError);
        string? message = parseError?.Message;
        OdeSolution? solution = null;
        if (parsed && !OdeSolver.TrySolve(task!.Equation, task.ConditionsOrZero(), task.NotGiven(), out solution, out string? solveError))
        {
            message = solveError;
        }

        if (line.Kind != "ok")
        {
            Assert.True(solution is null, $"'{line.Equation}' is solved, but the file says it is refused: move it to „ok”.");
            Assert.False(string.IsNullOrWhiteSpace(message));
            Assert.DoesNotContain("exception", message, StringComparison.OrdinalIgnoreCase);
            if (line.Kind != "no?")
            {
                Assert.Contains(line.Expected, message, StringComparison.Ordinal);
            }

            return;
        }

        Assert.True(solution is not null, $"'{line.Equation}' is not solved: {message}");
        if (line.Expected.Length > 0)
        {
            AssertNumerically(task!, solution, Values(line.Expected));
        }
        else if (task!.Equation.Shifted.Length > 0 || solution.Shifted.Length > 0)
        {
            AssertShiftedNumerically(task, solution);
        }
        else
        {
            AssertBySubstitution(task, solution);
        }
    }

    // Σ aₖ x⁽ᵏ⁾ − f = 0 exactly, and x⁽ᵏ⁾(0) as given.
    private static void AssertBySubstitution(OdeTask task, OdeSolution solution)
    {
        var terms = new List<ParamTimeTerm>();
        for (int k = 0; k < task.Equation.Coefficients.Length; k++)
        {
            terms.AddRange(TimeCalculus.Derivative(solution.Result, k).Select(term => term.WithCoefficient(task.Equation.Coefficients[k] * term.Coefficient)));
        }

        terms.AddRange(task.Equation.Forcing.Select(term => term.WithCoefficient(-term.Coefficient)));
        Assert.All(TimeCalculus.Combine(terms), term => Assert.True(term.Coefficient.IsZero, $"the residual has {term}"));
        IReadOnlyList<RationalFunction> given = task.ConditionsOrZero();
        for (int k = 0; k < task.Equation.Order; k++)
        {
            Assert.True((TimeCalculus.ValueAtZero(TimeCalculus.Derivative(solution.Result, k)) - given[k]).IsZero, $"x^({k})(0)");
        }
    }

    // The same check in numbers, for results with new symbols (ω = √(k/m)) whose values the file gives with the parameters.
    private static void AssertNumerically(OdeTask task, OdeSolution solution, IReadOnlyDictionary<string, double> values)
    {
        double[] a = [.. task.Equation.Coefficients.Select(c => Value(c, values))];
        foreach (double t in Times)
        {
            double residual = a.Select((ak, k) => ak * Evaluate(TimeCalculus.Derivative(solution.Result, k), t, values)).Sum()
                - Evaluate(task.Equation.Forcing, t, values);
            Assert.True(Math.Abs(residual) < 1e-9, $"residual {residual} at t = {t}");
        }

        IReadOnlyList<RationalFunction> given = task.ConditionsOrZero();
        for (int k = 0; k < task.Equation.Order; k++)
        {
            Assert.Equal(Value(given[k], values), Evaluate(TimeCalculus.Derivative(solution.Result, k), 0, values), 9);
        }
    }

    // A step or an impulse at τ: between the switching times the whole solution satisfies the equation with the steps that are on.
    private static void AssertShiftedNumerically(OdeTask task, OdeSolution solution)
    {
        var none = new Dictionary<string, double>(StringComparer.Ordinal);
        double[] a = [.. task.Equation.Coefficients.Select(c => Value(c, none))];
        double[] delays = [0, .. task.Equation.Shifted.Select(s => s.Delay.ToDouble()), .. solution.Shifted.Select(p => p.Delay.ToDouble())];
        foreach (double t in Times.Where(t => delays.All(d => Math.Abs(t - d) > 0.05)))
        {
            double Derivative(int k) =>
                Evaluate(TimeCalculus.Derivative(solution.Result, k), t, none)
                + solution.Shifted.Where(part => t > part.Delay.ToDouble()).Sum(part => Evaluate(TimeCalculus.Derivative(part.Terms, k), t - part.Delay.ToDouble(), none));
            double steps = task.Equation.Shifted.Where(s => !s.Impulse && t > s.Delay.ToDouble()).Sum(s => Value(s.Coefficient, none));
            double residual = a.Select((ak, k) => ak * Derivative(k)).Sum() - Evaluate(task.Equation.Forcing, t, none) - steps;
            Assert.True(Math.Abs(residual) < 1e-9, $"residual {residual} at t = {t}");
        }
    }

    private static Dictionary<string, double> Values(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('='))
            .ToDictionary(pair => pair[0], pair => double.Parse(pair[1], CultureInfo.InvariantCulture), StringComparer.Ordinal);

    private static double Evaluate(IEnumerable<ParamTimeTerm> terms, double t, IReadOnlyDictionary<string, double> values) =>
        terms.Sum(term =>
        {
            double value = Value(term.Coefficient, values) * Math.Pow(t, term.Power) * Math.Exp(Value(term.Rate, values) * t);
            double angle = Value(term.Frequency, values) * t;
            return term.Shape switch
            {
                TimeShape.Sine => value * Math.Sin(angle),
                TimeShape.Cosine => value * Math.Cos(angle),
                _ => value,
            };
        });

    // A rational function of parameters and square roots (D26) as a number.
    private static double Value(RationalFunction value, IReadOnlyDictionary<string, double> values)
    {
        double Of(Polynomial p) => p.Terms.Sum(term => term.Coefficient.ToDouble() * term.Monomial.Factors.Aggregate(1.0, (product, f) =>
            product * Math.Pow(Surds.RadicandOf(f.Symbol) is { } radicand ? Math.Sqrt((double)radicand) : values[f.Symbol.Name], f.Exponent)));
        return Of(value.Numerator) / Of(value.Denominator);
    }
}
