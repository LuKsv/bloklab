namespace BlokLab.Engine.Tests;

/// <summary>Performance tests run without parallel tests to reduce timing noise.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PerfCollection
{
    /// <summary>The collection name for isolated performance tests.</summary>
    public const string Name = "Perf";
}
