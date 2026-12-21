using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>The table T1…T20 in code agrees with docs/MATH.md §12.2 and with the definition; terms are found in it (LTR-006).</summary>
public sealed class LaplaceTableTests
{
    private static RationalFunction N(long numerator, long denominator = 1) => ParamValue.Of(new BigRational(numerator, denominator));

    private static TimeExpr F(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    [Fact]
    public void TheEntries_AreTheTableOfTheDocument()
    {
        string math = File.ReadAllText(RepositoryFiles.PathOf("docs/MATH.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int start = math.IndexOf("### 12.2", StringComparison.Ordinal);
        int end = math.IndexOf("### 12.3", start, StringComparison.Ordinal);
        string[][] rows = [.. math[start..end].Split('\n')
            .Where(line => line.StartsWith("| T", StringComparison.Ordinal))
            .Select(line => line.Trim('|').Split(" | ").Select(cell => cell.Trim()).ToArray())];

        Assert.Equal(20, rows.Length);
        Assert.Equal(rows.Select(r => (r[0], r[1], r[2])), LaplaceTable.Entries.Select(e => (e.Label, e.Original, e.Transform)));
    }

    // Each entry with sample parameters: the original as a function of time (null for impulses) and the parameters.
    public static TheoryData<int, string, string> Samples() => new()
    {
        { 2, "1(t)", "" }, { 3, "t", "" }, { 4, "t^3", "n=3" }, { 5, "e^(-t/2)", "a=-1/2" }, { 6, "t^2 e^(-t/2)", "n=2 a=-1/2" },
        { 7, "sin(2t)", "ω=2" }, { 8, "cos(2t)", "ω=2" }, { 9, "e^(-t/2)sin(2t)", "a=-1/2 ω=2" }, { 10, "e^(-t/2)cos(2t)", "a=-1/2 ω=2" },
        { 11, "sinh(t/2)", "b=1/2" }, { 12, "cosh(t/2)", "b=1/2" }, { 13, "t sin(2t)", "ω=2" }, { 14, "t cos(2t)", "ω=2" },
        { 15, "1(t-1)", "τ=1" }, { 17, "sin(2t) - 2t cos(2t)", "ω=2" }, { 18, "e^(-t/2)sinh(t/2)", "a=-1/2 b=1/2" },
        { 19, "e^(-t/2)cosh(t/2)", "a=-1/2 b=1/2" }, { 20, "(e^(-t/2) - e^(t/2))/(-1)", "a=-1/2 b=1/2" },
    };

    [Theory]
    [MemberData(nameof(Samples))]
    public void EveryEntry_AgreesWithTheDefinition(int number, string original, string parameters)
    {
        TableParameter[] values = [.. parameters.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('='))
            .Select(p => new TableParameter(p[0], F(p[1]).Terms.IsEmpty ? N(0) : F(p[1]).Terms[0].Coefficient))];
        RationalFunction transform = LaplaceTable.TransformOf(number, values);
        double delay = values.FirstOrDefault(p => p.Name == "τ") is { } tau ? TimeSamples.Number(tau.Value) : 0;
        TimeExpr f = F(original);
        foreach (double s in new[] { 3.0, 4.5, 6.0 })
        {
            double table = TimeSamples.Number(transform.Evaluate(new Dictionary<Symbol, BigRational> { [Symbol.S] = new BigRational((long)(s * 2), 2) })) * Math.Exp(-delay * s);
            double definition = LaplaceIntegral(f, s, delay);
            Assert.True(Math.Abs(table - definition) < 1e-6, $"T{number} at s = {s}: table {table}, ∫ f e^(−st) dt = {definition}");
        }
    }

    [Theory]
    [InlineData("δ(t)", 1, "")]
    [InlineData("3δ(t-2)", 16, "τ=2")]
    [InlineData("5", 2, "")]
    [InlineData("-t", 3, "")]
    [InlineData("t^4", 4, "n=4")]
    [InlineData("2e^(3t)", 5, "a=3")]
    [InlineData("3te^(-2t)", 6, "n=1 a=-2")]
    [InlineData("sin(3t)", 7, "ω=3")]
    [InlineData("cos ωt", 8, "ω=ω")]
    [InlineData("e^(-2t)sin(3t)", 9, "a=-2 ω=3")]
    [InlineData("e^(-2t)cos(3t)", 10, "a=-2 ω=3")]
    [InlineData("sinh(2t)", 11, "b=2")]
    [InlineData("cosh(2t)", 12, "b=2")]
    [InlineData("t sin t", 13, "ω=1")]
    [InlineData("t cos(sqrt(2)t)", 14, "ω=√2")]
    [InlineData("2·1(t-3)", 15, "τ=3")]
    [InlineData("e^(t)sinh(2t)", 18, "a=1 b=2")]
    [InlineData("e^(-at)cosh(2t)", 19, "a=-a b=2")]
    public void ATerm_IsFoundWithItsParameters(string text, int number, string parameters)
    {
        TimeExprTerm term = Assert.Single(F(text).Terms);

        TableMatch match = Assert.IsType<TableMatch>(LaplaceTable.Match(term));

        Assert.Equal(number, match.Entry.Number);
        Assert.Equal(parameters, string.Join(" ", match.Parameters.Select(p => $"{p.Name}={TextFormatter.Format(Surds.Rewrite(ParamValue.Signed(p.Value)))}"))
            .Replace("sqrt(2)", "√2", StringComparison.Ordinal));
        Assert.Equal(term.Coefficient * LaplaceTable.TransformOf(number, match.Parameters), match.Image.Function);
        Assert.Equal(term.Delay, match.Image.Delay);
    }

    [Theory]
    [InlineData("3te^(-2t)")]
    [InlineData("A cos ωt")]
    [InlineData("e^(-2t)sin(3t)")]
    [InlineData("t cos(2t)")]
    [InlineData("4t^3")]
    public void TheTable_AgreesWithTheTransformOfTheSolver(string text)
    {
        // A second, independent way: the transform used by the equation solver (ParamTimeTerm, LAP).
        var wave = (TimeWave)Assert.Single(F(text).Terms);
        var term = new ParamTimeTerm(wave.Coefficient, wave.Power, wave.Rate, wave.Shape switch
        {
            WaveShape.Sine => TimeShape.Sine,
            WaveShape.Cosine => TimeShape.Cosine,
            _ => TimeShape.Plain,
        }, wave.Frequency);

        Assert.Equal(term.ToLaplace(), LaplaceTable.Match(wave)!.Image.Function);
    }

    [Theory]
    [InlineData("t^2 sin(t)")]
    [InlineData("δ(t)'")]
    [InlineData("e^(-(t-1))1(t-1)")]
    public void ATermThatNeedsAProperty_IsNotInTheTable(string text)
    {
        TimeExprTerm term = text switch
        {
            "δ(t)'" => new TimeImpulse(N(1), 1),
            "e^(-(t-1))1(t-1)" => new TimeWave(N(1), 0, N(-1), delay: BigRational.One),
            _ => Assert.Single(F(text).Terms),
        };

        Assert.Null(LaplaceTable.Match(term));
    }

    [Fact]
    public void AFunction_IsTransformedTermByTerm()
    {
        TimeExpr f = F("3te^(-2t) + sin(3t) + 2·1(t-3) - 4");

        Assert.True(ForwardTransform.TryMatch(f, out var matches, out TimeExprTerm? missing));
        Assert.Null(missing);
        Assert.Equal([2, 7, 6, 15], matches.Select(m => m.Entry.Number));
        var images = ForwardTransform.Sum(matches);
        Assert.Equal(2, images.Length);
        RationalFunction s = RationalFunction.Of(Symbol.S);
        Assert.Equal(Surds.Reduce((N(3) / (s + N(2)).Pow(2)) + (N(3) / ((s * s) + N(9))) - (N(4) / s)), images[0].Function);
        Assert.Equal(new DelayedImage(N(2) / s, new BigRational(3)), images[1]);

        SolutionStep step = ForwardTransform.Step(1, "f", matches);
        Assert.Equal("Transformata z tablicy", step.Title);
        string text = string.Join("\n", step.Formulas.Select(TextFormatter.Format));
        Assert.Contains("T6: ℒ{tⁿ·e^(at)}", text, StringComparison.Ordinal);
        Assert.Contains("a = -2", text, StringComparison.Ordinal);
        Assert.Contains("e^(-3*s)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ATermOutsideTheTable_IsReported()
    {
        Assert.False(ForwardTransform.TryMatch(F("t^2 sin t + 1"), out _, out TimeExprTerm? missing));
        Assert.Equal(WaveShape.Sine, Assert.IsType<TimeWave>(missing).Shape);
    }

    // ∫ f(t)e^(−st) dt from τ (the start of the original) to far enough, by Simpson's rule.
    private static double LaplaceIntegral(TimeExpr f, double s, double start)
    {
        const int Steps = 40000;
        double end = start + 40;
        double h = (end - start) / Steps;
        double Value(double t) => TimeSamples.ValueAt(f, t) * Math.Exp(-s * t);
        double sum = Value(start + 1e-12) + Value(end);
        for (int k = 1; k < Steps; k++)
        {
            sum += Value(start + (k * h)) * (k % 2 == 1 ? 4 : 2);
        }

        return sum * h / 3;
    }
}
