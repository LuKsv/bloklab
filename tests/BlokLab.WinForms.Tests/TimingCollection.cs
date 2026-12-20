namespace BlokLab.WinForms.Tests;

/// <summary>
/// Tests that measure time or count the handles of the whole process: they run alone, after the parallel tests, because other
/// tests drawing at the same time slow them down and create handles of their own.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TimingCollection
{
    /// <summary>The name of the collection.</summary>
    public const string Name = "Timing";
}
