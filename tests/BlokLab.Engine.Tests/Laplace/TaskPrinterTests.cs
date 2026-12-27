using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The task printed back (LWE-011): canonical text and a formula in the user's notation; the property
/// <c>parse(print(m)) == m</c> on 200 random models (fixed seed; a failure names the seed and the smallest failing case).
/// </summary>
public sealed class TaskPrinterTests
{
    private const int Seed = 20261227;

    private static readonly BigRational[] Numbers = [1, 2, 3, -1, -4, new(1, 2), new(-3, 2), new(2, 3), new(5, 4)];

    private static readonly BigRational[] Rates = [0, -1, -2, 1, new(1, 2), new(-1, 3)];

    private static readonly BigRational[] Frequencies = [1, 2, 3, new(3, 2)];

    private static readonly BigRational[] Delays = [1, 2, new(1, 2), new(5, 2)];

    private static readonly string[] Unknowns = ["x", "y", "z", "v", "q"];

    private sealed record Spec(
        string Unknown,
        DerivativeNotation Notation,
        ImmutableArray<RationalFunction> Coefficients,
        ImmutableArray<ParamTimeTerm> Forcing,
        ImmutableArray<(RationalFunction Coefficient, BigRational Delay, bool Impulse)> Shifted,
        ImmutableSortedDictionary<int, RationalFunction> Conditions,
        ConditionInstant Instant)
    {
        public OdeTask Build()
        {
            IEnumerable<OdeTerm> left = Coefficients.Select((c, order) => new OdeTerm(c, order, null)).Where(term => !term.Coefficient.IsZero);
            IEnumerable<OdeTerm> right = Forcing.Select(term => new OdeTerm(RationalFunction.One, 0, term))
                .Concat(Shifted.Select(s => new OdeTerm(s.Coefficient, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero)) { Delay = s.Delay, Impulse = s.Impulse }));
            return new OdeTask(new LinearOde(Unknown, left, right, Notation), Conditions) { Instant = Instant };
        }

        public override string ToString() => TaskPrinter.ToText(Build());
    }

    private static RationalFunction Parameter(string text)
    {
        Assert.True(OdeParser.TryParseValue(text, out RationalFunction value, out var error), error?.Message);
        return value;
    }

    private static Spec Random(Random random)
    {
        int order = random.Next(1, 5);
        var coefficients = new RationalFunction[order + 1];
        for (int k = 0; k <= order; k++)
        {
            coefficients[k] = k < order && random.Next(4) == 0 ? RationalFunction.Zero
                : random.Next(8) == 0 ? Parameter(random.Next(2) == 0 ? "a" : "a + 1")
                : RationalFunction.Constant(Numbers[random.Next(Numbers.Length)]);
        }

        var forcing = new List<ParamTimeTerm>();
        for (int i = random.Next(4); i > 0; i--)
        {
            var shape = (TimeShape)random.Next(3);
            forcing.Add(new ParamTimeTerm(
                RationalFunction.Constant(Numbers[random.Next(Numbers.Length)]),
                random.Next(3),
                RationalFunction.Constant(Rates[random.Next(Rates.Length)]),
                shape,
                shape == TimeShape.Plain ? null : RationalFunction.Constant(Frequencies[random.Next(Frequencies.Length)])));
        }

        var shifted = new List<(RationalFunction, BigRational, bool)>();
        if (random.Next(3) == 0)
        {
            shifted.Add((RationalFunction.Constant(Numbers[random.Next(Numbers.Length)]), Delays[random.Next(Delays.Length)], random.Next(2) == 0));
        }

        var conditions = ImmutableSortedDictionary.CreateBuilder<int, RationalFunction>();
        for (int k = 0; k < order; k++)
        {
            if (random.Next(3) > 0)
            {
                conditions[k] = RationalFunction.Constant(Numbers[random.Next(Numbers.Length)] - 1);
            }
        }

        return new Spec(
            Unknowns[random.Next(Unknowns.Length)],
            random.Next(2) == 0 ? DerivativeNotation.Prime : DerivativeNotation.Leibniz,
            [.. coefficients],
            [.. forcing],
            [.. shifted],
            conditions.ToImmutable(),
            random.Next(4) == 0 ? ConditionInstant.BeforeStart : ConditionInstant.AfterStart);
    }

    private static string? Failure(Spec spec)
    {
        OdeTask model;
        try
        {
            model = spec.Build();
        }
        catch (ArgumentException)
        {
            return null;
        }

        string text = TaskPrinter.ToText(model);
        if (!OdeParser.TryParse(text, out OdeTask? parsed, out var error))
        {
            return $"„{text}” nie daje się odczytać: {error.Message}";
        }

        bool same = parsed.Equation.Unknown == model.Equation.Unknown
            && parsed.Equation.Notation == model.Equation.Notation
            && parsed.Equation.Coefficients.SequenceEqual(model.Equation.Coefficients)
            && parsed.Equation.Forcing.SequenceEqual(model.Equation.Forcing)
            && parsed.Equation.Shifted.SequenceEqual(model.Equation.Shifted)
            && parsed.Conditions.SequenceEqual(model.Conditions)
            && (model.Conditions.IsEmpty || parsed.Instant == model.Instant);
        return same ? null : $"„{text}” daje inny model: {TaskPrinter.ToText(parsed)}";
    }

    private static IEnumerable<Spec> Smaller(Spec spec)
    {
        for (int i = 0; i < spec.Forcing.Length; i++)
        {
            yield return spec with { Forcing = spec.Forcing.RemoveAt(i) };
        }

        for (int i = 0; i < spec.Shifted.Length; i++)
        {
            yield return spec with { Shifted = spec.Shifted.RemoveAt(i) };
        }

        foreach (int key in spec.Conditions.Keys)
        {
            yield return spec with { Conditions = spec.Conditions.Remove(key) };
        }

        if (spec.Coefficients.Length > 2)
        {
            yield return spec with { Coefficients = spec.Coefficients.RemoveAt(spec.Coefficients.Length - 1), Conditions = spec.Conditions.Remove(spec.Coefficients.Length - 2) };
        }

        for (int i = 0; i < spec.Coefficients.Length; i++)
        {
            if (spec.Coefficients[i] != RationalFunction.One)
            {
                yield return spec with { Coefficients = spec.Coefficients.SetItem(i, RationalFunction.One) };
            }
        }
    }

    private static (Spec Spec, string Why) Shrink(Spec spec, string why)
    {
        bool smaller = true;
        while (smaller)
        {
            smaller = false;
            foreach (Spec candidate in Smaller(spec))
            {
                if (Failure(candidate) is { } reason)
                {
                    (spec, why, smaller) = (candidate, reason, true);
                    break;
                }
            }
        }

        return (spec, why);
    }

    [Fact]
    public void ParseOfPrint_GivesTheSameModel_On200RandomModels()
    {
        var random = new Random(Seed);
        for (int i = 0; i < 200; i++)
        {
            Spec spec = Random(random);
            if (Failure(spec) is { } why)
            {
                (Spec smallest, string reason) = Shrink(spec, why);
                Assert.Fail($"Ziarno {Seed}, model {i}: {why}\nNajmniejszy przypadek: {smallest}\n{reason}");
            }
        }
    }

    [Theory]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "v'' + 4*v' + 4*v = 0, v(0+) = 2, v'(0+) = 4")]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "(1/2)*dz/dt + (1/2)*z = e^(-t), z(0+) = 2")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "3*x' + x = 4 - e^(-t), x(0+) = 1")]
    [InlineData("y'' + 4y' + 13y = 0, y(0-) = 1", "y'' + 4*y' + 13*y = 0, y(0-) = 1")]
    public void TheTasksOfTheSet_ArePrintedCanonically(string typed, string canonical)
    {
        Assert.True(OdeParser.TryParse(typed, out OdeTask? task, out var error), error?.Message);

        Assert.Equal(canonical, TaskPrinter.ToText(task));
    }

    [Fact]
    public void TheFormula_KeepsTheLeibnizNotation_AndTheConditions()
    {
        Assert.True(OdeParser.TryParse("d^2v/dt^2 + v = 0, v(0+) = 2, dv/dt(0+) = 4", out OdeTask? task, out _));

        var row = Assert.IsType<MathNode.Row>(TaskPrinter.ToMathNode(task));

        Assert.Equal(5, row.Items.Count);
        Assert.Contains("Notation = Leibniz", row.Items[0].ToString(), StringComparison.Ordinal);
        var condition = Assert.IsType<MathNode.Equation>(row.Items[4]);
        var point = Assert.IsType<MathNode.Evaluated>(condition.Sides[0]);
        Assert.True(Assert.IsType<MathNode.OneSided>(point.Point).FromRight);
    }
}
