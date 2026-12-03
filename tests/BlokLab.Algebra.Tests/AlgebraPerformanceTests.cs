using System.Diagnostics;

namespace BlokLab.Algebra.Tests;

/// <summary>
/// Time limits of the algebra (docs/TESTING.md, performance tests). The limits hold in Release; a Debug build gets
/// <see cref="DebugSlack"/> times more, so that a plain <c>dotnet test</c> is not flaky. Each case is run once to warm
/// up the JIT, then the best of <see cref="Runs"/> timed runs is compared with the limit.
/// </summary>
[Trait("Category", "Perf")]
[Collection(PerfCollection.Name)]
public class AlgebraPerformanceTests(ITestOutputHelper output)
{
    private const int Runs = 3;

#if DEBUG
    private const int DebugSlack = 5;
#else
    private const int DebugSlack = 1;
#endif

    private const int LoopCount = 10;

    [Fact]
    public void MasonNormalization_TenLoops_Under100Milliseconds()
    {
        // Ten loops L_i = −G_i·H_i; loops i and j touch unless |i − j| ≥ 4, so Δ has 1 + 10 + 21 + 4 = 36 terms.
        RationalFunction[] g = [.. Enumerable.Range(1, LoopCount).Select(i => RationalFunction.Of(new Symbol($"G{i}")))];
        RationalFunction[] h = [.. Enumerable.Range(1, LoopCount).Select(i => RationalFunction.Of(new Symbol($"H{i}")))];
        RationalFunction[] loops = [.. Enumerable.Range(0, LoopCount).Select(i => -(g[i] * h[i]))];

        // Two forward paths: through every G (touches every loop), and G1·G10 (touches loops 1, 2, 9 and 10).
        RationalFunction path1 = g.Aggregate(RationalFunction.One, (product, gi) => product * gi);
        RationalFunction path2 = g[0] * g[LoopCount - 1];
        int[] free2 = [2, 3, 4, 5, 6, 7];

        RationalFunction result = null!;
        TimeSpan elapsed = BestTime(() =>
        {
            RationalFunction delta = Delta(loops, [.. Enumerable.Range(0, LoopCount)]);
            RationalFunction delta2 = Delta(loops, free2);
            result = ((path1 * RationalFunction.One) + (path2 * delta2)) / delta;
        });

        Assert.Equal(36, result.Denominator.Terms.Count);
        Assert.True(RationalFunction.IsEquivalent(result * Delta(loops, [.. Enumerable.Range(0, LoopCount)]), path1 + (path2 * Delta(loops, free2))));
        AssertUnder(elapsed, 100);
    }

    [Fact]
    public void RationalFunctionOperations_ThousandInThreeVariables_Under500Milliseconds()
    {
        var random = new Random(20261303);
        RationalFunction[] pool = [.. Enumerable.Range(0, 60).Select(_ => RandomFunction(random))];
        (int A, int B, int Op)[] operations = [.. Enumerable.Range(0, 1000).Select(_ => (random.Next(pool.Length), random.Next(pool.Length), random.Next(4)))];

        int nonZero = 0;
        TimeSpan elapsed = BestTime(() =>
        {
            nonZero = 0;
            foreach ((int a, int b, int op) in operations)
            {
                RationalFunction x = pool[a];
                RationalFunction y = pool[b];
                RationalFunction r = op switch
                {
                    0 => x + y,
                    1 => x - y,
                    2 => x * y,
                    _ => x / y,
                };
                nonZero += r.IsZero ? 0 : 1;
            }
        });

        Assert.True(nonZero > 900);
        AssertUnder(elapsed, 500);
    }

    [Fact]
    public void Gcd_CommonFactorInThreeVariables_Under100Milliseconds()
    {
        // A common factor forces the full remainder sequence (the coprimality proof cannot shortcut it). The cofactors are
        // the numerator and denominator of a difference that took 36 s before the remainders were made primitive.
        Polynomial common = Poly("1 + G1*s");
        Polynomial a = common * Poly(
            "72*G1^2 + 216*H1^2 + 27*G1^3 + 12*G1^2*H1 + 36*H1^3 - 18*G1^3*H1 - 3*G1^3*s^2 - 648*G1^2*H1^2*s + 81*G1^2*s^3"
            + " + 432*G1^2*H1^3*s - 54*G1^2*H1*s^3 + 72*G1^2*H1^2*s^3 - 9*G1^2*s^5");
        Polynomial b = common * Poly("8*G1^3 + 24*G1*H1^2 - 192*G1^2*H1^2*s + 24*G1^2*s^3 - 576*H1^4*s + 72*H1^2*s^3");

        Polynomial gcd = Polynomial.Zero;
        TimeSpan elapsed = BestTime(() => gcd = Polynomial.Gcd(a, b));

        Assert.Equal(common, gcd);
        AssertUnder(elapsed, 100);
    }

    // Moved from PolynomialGcdTests (ALG-016) unchanged, to run in the Perf collection: 10 variables, degree at most 3.

    [Fact]
    public void Gcd_TenVariables_IsFast()
    {
        Symbol[] pool = [.. Enumerable.Range(1, 5).Select(i => new Symbol($"G{i}")), .. Enumerable.Range(1, 4).Select(i => new Symbol($"H{i}")), Symbol.S];
        var random = new Random(20261232);
        Polynomial Random3() => Polynomial.FromTerms(Enumerable.Range(0, 6).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(1, 4)).Select(_ => (pool[random.Next(pool.Length)], 1))), new BigRational(random.Next(1, 6)))))
            + 1;

        var cases = Enumerable.Range(0, 20).Select(_ => (A: Random3(), B: Random3(), C: Random3())).ToArray();
        foreach ((Polynomial a, Polynomial b, Polynomial c) in cases)
        {
            Polynomial.Gcd(a * c, b * c); // warm-up (JIT)
        }

        foreach ((Polynomial a, Polynomial b, Polynomial c) in cases)
        {
            Assert.True(a.Variables.Concat(b.Variables).Concat(c.Variables).Distinct().Count() >= 8);
            Polynomial left = a * c;
            Polynomial right = b * c;

            // Best of three runs: the algorithm's time without garbage collection and scheduler noise.
            long best = long.MaxValue;
            Polynomial gcd = Polynomial.Zero;
            for (int run = 0; run < 3; run++)
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                gcd = Polynomial.Gcd(left, right);
                best = Math.Min(best, stopwatch.ElapsedMilliseconds);
            }

            Assert.Equal((c * Polynomial.Gcd(a, b)).PrimitivePart(), gcd);
            int limit = 50 * DebugSlack;
            Assert.True(best < limit, $"gcd took {best} ms for ({a})({c}), ({b})({c}); the limit is {limit} ms.");
        }
    }

    // Δ = 1 − ΣLi + ΣLiLj − … over the sets of pairwise non-touching loops among the given ones.
    private static RationalFunction Delta(RationalFunction[] loops, int[] indices)
    {
        RationalFunction delta = RationalFunction.One;
        int count = indices.Length;
        for (int mask = 1; mask < 1 << count; mask++)
        {
            List<int> chosen = [.. Enumerable.Range(0, count).Where(k => (mask & (1 << k)) != 0).Select(k => indices[k])];
            if (!chosen.SelectMany(i => chosen.Where(j => j > i), (i, j) => j - i).All(d => d >= 4))
            {
                continue;
            }

            RationalFunction product = chosen.Aggregate(RationalFunction.One, (p, i) => p * loops[i]);
            delta = chosen.Count % 2 == 1 ? delta - product : delta + product;
        }

        return delta;
    }

    private static Polynomial Poly(string text) => BlokLab.Algebra.Parsing.ExprParser.Parse(text).Value!.ToRationalFunction().Numerator;

    private static readonly Symbol[] Variables = [new("G1"), new("H1"), Symbol.S];

    private static RationalFunction RandomFunction(Random random)
    {
        Polynomial denominator = RandomPolynomial(random);
        return new RationalFunction(RandomPolynomial(random), denominator.IsZero ? Polynomial.Of(Symbol.S) + 1 : denominator);
    }

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(1, 5)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Variables[random.Next(Variables.Length)], random.Next(1, 3)))),
             new BigRational(random.Next(-9, 10), random.Next(1, 4)))));

    private TimeSpan BestTime(Action action)
    {
        action();
        TimeSpan best = TimeSpan.MaxValue;
        for (int i = 0; i < Runs; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            action();
            stopwatch.Stop();
            best = stopwatch.Elapsed < best ? stopwatch.Elapsed : best;
        }

        output.WriteLine($"Best of {Runs}: {best.TotalMilliseconds:F1} ms");
        return best;
    }

    private static void AssertUnder(TimeSpan elapsed, int milliseconds)
    {
        int limit = milliseconds * DebugSlack;
        Assert.True(elapsed.TotalMilliseconds < limit, $"Took {elapsed.TotalMilliseconds:F1} ms, the limit is {limit} ms.");
    }
}
