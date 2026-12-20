using System.Globalization;
using BlokLab.Algebra.Parsing;
using BlokLab.Editing.Equations;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Editing.Tests.Equations;

/// <summary>
/// A property of the equation editor (NAP-071): a random equation (derivatives, fractions, powers, functions, parameters, conditions)
/// typed key by key into <see cref="EquationDocument"/> gives a text that the parser reads as the same equation as the typed keys
/// themselves. On a failure the test names the seed and the smallest equation that still fails.
/// </summary>
public sealed class EquationTypingPropertyTests
{
    private const int Seed = 20261220;
    private const int Cases = 2000;

    private static readonly string[] Parameters = ["a", "k", "R", "L"];

    /// <summary>One random equation: the terms of both sides and the conditions, each already in the typed form.</summary>
    private sealed record Equation(IReadOnlyList<string> Left, IReadOnlyList<string> Right, IReadOnlyList<string> Conditions)
    {
        public string Keys()
        {
            string left = Join(Left);
            string right = Right.Count == 0 ? "0" : Join(Right);
            string conditions = string.Concat(Conditions.Select(condition => ", " + condition));
            return $"{left} = {right}{conditions}";
        }

        private static string Join(IReadOnlyList<string> terms)
        {
            var text = new System.Text.StringBuilder(terms[0]);
            foreach (string term in terms.Skip(1))
            {
                text.Append(term.StartsWith('-') ? " - " + term[1..] : " + " + term);
            }

            return text.ToString();
        }
    }

    [Fact]
    public void TypedKeyByKey_TheEquationReadsAsTheKeysThemselves()
    {
        var random = new Random(Seed);
        for (int i = 0; i < Cases; i++)
        {
            Equation equation = Make(random);
            if (Fails(equation) is string reason)
            {
                Equation smallest = Shrink(equation);
                Assert.Fail($"Seed {Seed}, case {i}: {reason}\nKeys:     {equation.Keys()}\nSmallest: {smallest.Keys()} ({Fails(smallest)})");
            }
        }
    }

    [Fact]
    public void TheRandomEquations_TypeFractionsAndPowers()
    {
        var random = new Random(Seed);
        int fractions = 0;
        int powers = 0;
        for (int i = 0; i < Cases; i++)
        {
            var document = new EquationDocument();
            foreach (char key in Make(random).Keys())
            {
                document.Type(key);
            }

            fractions += document.AllRows().Any(row => row.Owner is EquationFraction) ? 1 : 0;
            powers += document.AllRows().Any(row => row.Owner is EquationPower) ? 1 : 0;
        }

        Assert.True(fractions >= Cases / 5, $"{fractions} equations with a fraction");
        Assert.True(powers >= Cases / 5, $"{powers} equations with a power");
    }

    [Theory]
    [InlineData("x'' + 3/4 x' + x = e^(-2t) + 1, x(0) = 1")]
    [InlineData("2x' - a x = sin(3t)")]
    [InlineData("x''' + x = t^2 + 5")]
    public void HandPicked_TypedKeys_ReadAsTheKeys(string keys) =>
        Assert.Null(Fails(keys));

    // Null when the typed text and the keys read as the same equation, otherwise what differs.
    private static string? Fails(Equation equation) => Fails(equation.Keys());

    private static string? Fails(string keys)
    {
        if (!OdeParser.TryParse(keys, out OdeTask? expected, out ParseError? keysError))
        {
            return $"the keys themselves do not parse: {keysError.Message}";
        }

        var document = new EquationDocument();
        foreach (char key in keys)
        {
            document.Type(key);
        }

        string typed = document.ToText();
        if (!OdeParser.TryParse(typed, out OdeTask? actual, out ParseError? typedError))
        {
            return $"the typed text '{typed}' does not parse: {typedError.Message}";
        }

        string want = expected.Equation.ToMathNode().ToString();
        string got = actual.Equation.ToMathNode().ToString();
        if (want != got)
        {
            return $"typed '{typed}' reads as {got}, the keys as {want}";
        }

        string wantConditions = string.Join("; ", expected.Conditions.Select(pair => $"{pair.Key}:{pair.Value}"));
        string gotConditions = string.Join("; ", actual.Conditions.Select(pair => $"{pair.Key}:{pair.Value}"));
        return wantConditions == gotConditions ? null : $"conditions {gotConditions} instead of {wantConditions}";
    }

    private static Equation Make(Random random)
    {
        int order = random.Next(1, 4);
        var left = new List<string> { Coefficient(random, first: true) + "x" + new string('\'', order) };
        for (int k = order - 1; k >= 0; k--)
        {
            if (random.Next(3) > 0)
            {
                left.Add(Signed(random, Coefficient(random, first: false) + "x" + new string('\'', k)));
            }
        }

        var right = new List<string>();
        int forcing = random.Next(0, 3);
        for (int j = 0; j < forcing; j++)
        {
            right.Add(right.Count == 0 ? Forcing(random) : Signed(random, Forcing(random)));
        }

        var conditions = new List<string>();
        for (int k = 0; k < order; k++)
        {
            if (random.Next(2) == 0)
            {
                conditions.Add($"x{new string('\'', k)}(0) = {Number(random)}");
            }
        }

        return new Equation(left, right, conditions);
    }

    private static string Signed(Random random, string term) => random.Next(3) == 0 ? "-" + term : term;

    // Nothing, a whole number, a fraction typed with „/” (then a space leaves the denominator) or a parameter.
    private static string Coefficient(Random random, bool first) => random.Next(first ? 3 : 5) switch
    {
        0 => string.Empty,
        1 => Whole(random),
        2 => $"{Whole(random)}/{Whole(random)} ",
        3 => Parameters[random.Next(Parameters.Length)] + " ",
        _ => Whole(random),
    };

    private static string Whole(Random random) => random.Next(1, 10).ToString(CultureInfo.InvariantCulture);

    private static string Number(Random random) => random.Next(3) == 0 ? "-" + Whole(random) : Whole(random);

    private static string Forcing(Random random) => random.Next(7) switch
    {
        0 => Whole(random),
        1 => $"t^{random.Next(1, 4)}",
        2 => $"e^(-{Whole(random)}t)",
        3 => $"sin({Whole(random)}t)",
        4 => $"cos({Whole(random)}t)",
        5 => "1(t)",
        _ => $"{Whole(random)}/{Whole(random)} e^(-t)",
    };

    // Drops terms and conditions one by one while the equation still fails, so the message shows the smallest case.
    private static Equation Shrink(Equation equation)
    {
        bool smaller = true;
        while (smaller)
        {
            smaller = false;
            foreach (Equation candidate in Smaller(equation))
            {
                if (Fails(candidate) is not null)
                {
                    equation = candidate;
                    smaller = true;
                    break;
                }
            }
        }

        return equation;
    }

    private static IEnumerable<Equation> Smaller(Equation equation)
    {
        for (int i = 1; i < equation.Left.Count; i++)
        {
            yield return equation with { Left = [.. equation.Left.Where((_, j) => j != i)] };
        }

        for (int i = 0; i < equation.Right.Count; i++)
        {
            yield return equation with { Right = [.. equation.Right.Where((_, j) => j != i)] };
        }

        for (int i = 0; i < equation.Conditions.Count; i++)
        {
            yield return equation with { Conditions = [.. equation.Conditions.Where((_, j) => j != i)] };
        }
    }
}
