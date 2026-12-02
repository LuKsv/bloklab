namespace BlokLab.Algebra.Tests;

/// <summary>
/// Performance tests run alone, after the parallel tests, so that other tests do not slow them down
/// (time limits measured on a busy CPU are noise).
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PerfCollection
{
    /// <summary>The collection name for <c>[Collection(PerfCollection.Name)]</c>.</summary>
    public const string Name = "Perf";
}
