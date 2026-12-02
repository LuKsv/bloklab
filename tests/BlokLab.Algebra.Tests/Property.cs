namespace BlokLab.Algebra.Tests;

/// <summary>
/// Minimal property-based testing (docs/TESTING.md §2.4): random cases from an explicit seed;
/// on failure the message names the seed, the number of failing cases and the smallest failing case.
/// </summary>
internal static class Property
{
    /// <summary>Checks <paramref name="check"/> on <paramref name="count"/> generated cases.</summary>
    /// <param name="seed">Seed of the case generator; the same seed always gives the same cases.</param>
    /// <param name="count">Number of cases.</param>
    /// <param name="generate">Creates one case from the random source.</param>
    /// <param name="size">Size of a case; the smallest failing case is reported.</param>
    /// <param name="check">Throws (e.g. a failed assertion) when the property does not hold.</param>
    public static void ForAll<T>(int seed, int count, Func<Random, T> generate, Func<T, int> size, Action<T> check)
    {
        var random = new Random(seed);
        var failures = new List<(int Index, T Case, Exception Error)>();

        for (int i = 0; i < count; i++)
        {
            T testCase = generate(random);
            try
            {
                check(testCase);
            }
            catch (Exception error)
            {
                failures.Add((i, testCase, error));
            }
        }

        if (failures.Count == 0)
        {
            return;
        }

        (int index, T smallest, Exception smallestError) = failures
            .OrderBy(f => size(f.Case))
            .ThenBy(f => f.Index)
            .First();

        Assert.Fail(
            $"Property failed for {failures.Count} of {count} cases (seed {seed}).{Environment.NewLine}" +
            $"Smallest failing case (#{index}): {smallest}{Environment.NewLine}" +
            $"{smallestError.GetType().Name}: {smallestError.Message}");
    }
}
