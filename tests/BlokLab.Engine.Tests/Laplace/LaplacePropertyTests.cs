using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Random properties of the Laplace section (LWZ-009), 1000 cases each with a fixed seed: ℒ{ℒ⁻¹{F}} = F for random F(s)
/// (also with a delay), the result of a random equation satisfies the equation and its conditions, and ℒ⁻¹{ℒ{f}} = f for random
/// functions of time (t·sin and t·cos at most: a triple complex pole is not in the table; also three oscillating parts at once, LWZ-013). On a failure the seed of the case and its smallest failing part list are reported.
/// </summary>
[Collection(PerfCollection.Name)]
public sealed class LaplacePropertyTests
{
    private const int Cases = 1000;

    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);

    private static RationalFunction Number(BigRational value) => RationalFunction.Constant(value);

    private static int Pick(Random random, params int[] values) => values[random.Next(values.Length)];

    // Runs the cases; a failing case is shrunk by dropping its parts (after the first <paramref name="keep"/>) while it still fails.
    private static void Check<T>(int baseSeed, int keep, Func<Random, List<T>> generate, Func<IReadOnlyList<T>, string?> failure, Func<IReadOnlyList<T>, string> describe)
    {
        var problems = new List<string>();
        for (int i = 0; i < Cases; i++)
        {
            int seed = baseSeed + i;
            List<T> parts = generate(new Random(seed));
            string? message = failure(parts);
            if (message is null)
            {
                continue;
            }

            bool smaller = true;
            while (smaller)
            {
                smaller = false;
                for (int k = keep; k < parts.Count && parts.Count > keep + 1; k++)
                {
                    List<T> candidate = [.. parts.Where((_, index) => index != k)];
                    if (failure(candidate) is { } shrunk)
                    {
                        (parts, message, smaller) = (candidate, shrunk, true);
                        break;
                    }
                }
            }

            problems.Add($"ziarno {seed}: najmniejszy przypadek {describe(parts)}: {message}");
            if (problems.Count >= 5)
            {
                break;
            }
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    // A factor of D(s): (s − p)ᵐ or ((s − σ)² + ω²).
    private static List<RationalFunction> RandomFactors(Random random)
    {
        var factors = new List<RationalFunction>();
        int degree = 0;
        int count = random.Next(1, 4);
        var poles = new HashSet<int>();
        for (int i = 0; i < count && degree < 5; i++)
        {
            if (random.Next(4) == 0 && degree <= 3)
            {
                (int sigma, int omega) = (random.Next(-3, 2), random.Next(1, 4));
                factors.Add(((S - sigma) * (S - sigma)) + (omega * omega));
                degree += 2;
            }
            else
            {
                int pole = random.Next(-4, 3);
                int power = degree <= 3 && random.Next(3) == 0 ? 2 : 1;
                if (poles.Add(pole))
                {
                    factors.Add(Enumerable.Repeat(S - pole, power).Aggregate(RationalFunction.One, (product, factor) => product * factor));
                    degree += power;
                }
            }
        }

        return factors;
    }

    // F(s) = N(s)/Π factors with deg N < deg D.
    private static RationalFunction FunctionOf(Random random, IReadOnlyList<RationalFunction> factors)
    {
        RationalFunction denominator = factors.Aggregate(RationalFunction.One, (product, factor) => product * factor);
        int degree = denominator.Denominator.IsConstant ? denominator.Numerator.Degree(Symbol.S) : 0;
        RationalFunction numerator = RationalFunction.Zero;
        RationalFunction power = RationalFunction.One;
        for (int k = 0; k < degree; k++)
        {
            numerator += random.Next(-4, 5) * power;
            power *= S;
        }

        return numerator.IsZero ? RationalFunction.One / denominator : numerator / denominator;
    }

    private static bool SameImages(IEnumerable<DelayedImage> images, IEnumerable<DelayedImage> expected) =>
        images.Select(image => (image.Function, image.Delay, Sign: 1)).Concat(expected.Select(image => (image.Function, image.Delay, Sign: -1)))
            .GroupBy(item => item.Delay)
            .All(group => Surds.Reduce(group.Aggregate(RationalFunction.Zero, (sum, item) => item.Sign > 0 ? sum + item.Function : sum - item.Function)).IsZero);

    // ℒ{f} term by term: the table and the properties (multiplication by t, damping, delay), as in „znajdź transformatę”.
    private static ImmutableArray<DelayedImage>? Forward(TimeExpr function)
    {
        var images = new List<DelayedImage>();
        foreach (TimeExprTerm term in function.Terms)
        {
            if (!PropertyTransform.TryTransform(term, out TermTransform? transform))
            {
                return null;
            }

            images.Add(transform.Image);
        }

        return [.. images];
    }

    [Fact]
    public void TheTransformOfTheInverse_IsTheFunction_ForRandomFunctionsOfS()
    {
        Check<RationalFunction>(
            baseSeed: 10_000,
            keep: 2,
            generate: random =>
            {
                List<RationalFunction> factors = RandomFactors(random);
                int delay = random.Next(4) == 0 ? random.Next(1, 3) : 0;
                // The parts: the factors of the denominator, the numerator seed and the delay as the first item.
                return [Number(delay), Number(random.Next()), .. factors];
            },
            failure: parts =>
            {
                if (parts.Count < 3)
                {
                    return null;
                }

                BigRational delay = ParamValue.AsNumber(parts[0]) ?? BigRational.Zero;
                RationalFunction function = FunctionOf(new Random((int)(ParamValue.AsNumber(parts[1])!.Value.Numerator % int.MaxValue)), [.. parts.Skip(2)]);
                if (!DelayedInverse.TrySolve([new DelayedImage(function, delay)], out TimeExpr? original, out string? message))
                {
                    return $"ℒ⁻¹ nie wyszło: {message}";
                }

                ImmutableArray<DelayedImage>? back = Forward(original);
                return back is null ? $"ℒ{{{original}}} nie wyszło"
                    : SameImages(back.Value, [new DelayedImage(function, delay)]) ? null
                    : $"ℒ{{ℒ⁻¹{{F}}}} = {string.Join(" + ", back.Value.Select(image => $"({image.Function})e^(−{image.Delay}s)"))}, a F(s) = {function}";
            },
            describe: parts => parts.Count < 3 ? "(pusty)" : $"F(s) = {FunctionOf(new Random((int)(ParamValue.AsNumber(parts[1])!.Value.Numerator % int.MaxValue)), [.. parts.Skip(2)])}, τ = {parts[0]}");
    }

    // An equation as text: the left side built from random roots (integers or a pair σ ± jω, order 1–3), so its poles can be
    // written exactly; then forcing terms and integer conditions.
    private static string EquationText(int seed, IReadOnlyList<string> forcing)
    {
        var random = new Random(seed);
        int order = random.Next(1, 4);
        int lead = Pick(random, 1, 1, 2);
        long[] coefficients = [lead];
        int degree = 0;
        while (degree < order)
        {
            long[] factor;
            if (order - degree >= 2 && random.Next(3) == 0)
            {
                (int sigma, int omega) = (random.Next(-3, 2), random.Next(1, 3));
                factor = [1, -2 * sigma, (sigma * sigma) + (omega * omega)];
                degree += 2;
            }
            else
            {
                factor = [1, -random.Next(-3, 3)];
                degree++;
            }

            long[] product = new long[coefficients.Length + factor.Length - 1];
            for (int i = 0; i < coefficients.Length; i++)
            {
                for (int j = 0; j < factor.Length; j++)
                {
                    product[i + j] += coefficients[i] * factor[j];
                }
            }

            coefficients = product;
        }

        var left = new List<string>();
        for (int i = 0; i <= order; i++)
        {
            long a = coefficients[i];
            int k = order - i;
            if (a != 0)
            {
                string magnitude = Math.Abs(a) == 1 ? "" : Math.Abs(a).ToString(System.Globalization.CultureInfo.InvariantCulture);
                left.Add((left.Count == 0 ? (a < 0 ? "-" : "") : a < 0 ? " - " : " + ") + magnitude + "x" + new string('\'', k));
            }
        }

        string conditions = string.Join("", Enumerable.Range(0, order).Select(k => $", x{new string('\'', k)}(0+) = {random.Next(-3, 4)}"));
        return string.Join("", left) + " = " + (forcing.Count == 0 ? "0" : string.Join(" + ", forcing)) + conditions;
    }

    [Fact]
    public void TheResultOfARandomEquation_SatisfiesTheEquationAndItsConditions()
    {
        string[] inputs = ["1", "3", "-2", "e^(-t)", "2e^(-3t)", "e^(2t)", "t", "sin(t)", "cos(2t)", "3sin(2t)", "t·e^(-t)", "e^(-t)·sin(t)"];
        Check<string>(
            baseSeed: 20_000,
            keep: 1,
            generate: random => [random.Next().ToString(System.Globalization.CultureInfo.InvariantCulture), .. Enumerable.Range(0, random.Next(0, 3)).Select(_ => inputs[random.Next(inputs.Length)])],
            failure: parts =>
            {
                string text = EquationText(int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), [.. parts.Skip(1)]);
                if (!OdeParser.TryParse(text, out OdeTask? task, out var error))
                {
                    return $"{text}: nie czyta się: {error.Message}";
                }

                ImmutableArray<RationalFunction> conditions = task.ConditionsOrZero();
                if (!OdeSolver.TrySolve(task.Equation, conditions, out OdeSolution? solution, out string? message))
                {
                    return $"{text}: {message}";
                }

                if (!OdeSubstitution.Holds(task.Equation, solution.Result))
                {
                    return $"{text}: reszta {TimeExpr.From(OdeSubstitution.Residual(task.Equation, solution.Result))}";
                }

                ImmutableArray<ImmutableArray<ParamTimeTerm>> derivatives = TimeCalculus.Derivatives(solution.Result, task.Equation.Order);
                for (int k = 0; k < task.Equation.Order; k++)
                {
                    if (TimeCalculus.ValueAtZero(derivatives[k]) != conditions[k])
                    {
                        return $"{text}: x⁽{k}⁾(0⁺) = {TimeCalculus.ValueAtZero(derivatives[k])} zamiast {conditions[k]}";
                    }
                }

                return null;
            },
            describe: parts => EquationText(int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), [.. parts.Skip(1)]));
    }

    [Fact]
    public void TheInverseOfTheTransform_IsTheFunction_ForRandomFunctionsOfTime() =>
        TransformAndBack(30_000, random => random.Next(1, 5), (random, _) => (WaveShape)Pick(random, (int)WaveShape.Plain, (int)WaveShape.Plain, (int)WaveShape.Cosine, (int)WaveShape.Sine));

    [Fact]
    public void TheInverseOfTheTransform_IsTheFunction_WithThreeOscillatingParts() =>
        TransformAndBack(50_000, _ => 3, (random, _) => (WaveShape)Pick(random, (int)WaveShape.Cosine, (int)WaveShape.Sine));

    // ℒ⁻¹{ℒ{f}} = f for random sums of terms: the number of terms and the shape of each are chosen by the caller.
    private static void TransformAndBack(int baseSeed, Func<Random, int> count, Func<Random, int, WaveShape> shapeOf)
    {
        Check<TimeWave>(
            baseSeed: baseSeed,
            keep: 0,
            generate: random => [.. Enumerable.Range(0, count(random)).Select(index =>
            {
                WaveShape shape = shapeOf(random, index);
                RationalFunction frequency = shape == WaveShape.Plain ? RationalFunction.Zero : Number(random.Next(1, 4));
                BigRational delay = random.Next(5) == 0 ? random.Next(1, 3) : BigRational.Zero;
                return new TimeWave(Number(Pick(random, -3, -2, -1, 1, 2, 3, 5)), random.Next(0, shape == WaveShape.Plain ? 3 : 2), Number(random.Next(-3, 3)), shape, frequency, delay);
            })],
            failure: parts =>
            {
                TimeExpr function = TimeExpr.Of(parts);
                if (function.IsZero)
                {
                    return null;
                }

                ImmutableArray<DelayedImage>? images = Forward(function);
                if (images is null)
                {
                    return "ℒ{f} nie wyszło";
                }

                List<DelayedImage> grouped = [.. images.Value.GroupBy(image => image.Delay).OrderBy(group => group.Key)
                    .Select(group => new DelayedImage(Surds.Reduce(group.Aggregate(RationalFunction.Zero, (sum, image) => sum + image.Function)), group.Key))
                    .Where(image => !image.Function.IsZero)];
                if (!DelayedInverse.TrySolve(grouped, out TimeExpr? back, out string? message))
                {
                    return $"ℒ⁻¹ obrazu nie wyszło: {message}";
                }

                return TimeEquivalence.Same(back, function) ? null : $"ℒ⁻¹{{ℒ{{f}}}} = {back}";
            },
            describe: parts => $"f(t) = {TimeExpr.Of(parts)}");
    }
}
