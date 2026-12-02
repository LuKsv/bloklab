namespace BlokLab.Algebra.Tests;

public class PropertyTests
{
    private const int Seed = 12345;

    [Fact]
    public void ForAll_PropertyHolds_DoesNotThrow()
    {
        Property.ForAll(Seed, 100, r => r.Next(0, 100), n => n, n => Assert.InRange(n, 0, 99));
    }

    [Fact]
    public void ForAll_PropertyFails_ReportsSeedCountAndSmallestCase()
    {
        var random = new Random(Seed);
        int[] cases = [.. Enumerable.Range(0, 50).Select(_ => random.Next(0, 100))];
        int failing = cases.Count(n => n >= 10);
        int smallest = cases.Where(n => n >= 10).Min();

        var error = Assert.ThrowsAny<Exception>(() =>
            Property.ForAll(Seed, 50, r => r.Next(0, 100), n => n, n => Assert.True(n < 10)));

        Assert.Contains($"Property failed for {failing} of 50 cases (seed {Seed}).", error.Message);
        Assert.Contains($"): {smallest}{Environment.NewLine}", error.Message);
    }

    [Fact]
    public void ForAll_SameSeed_GeneratesSameCases()
    {
        var first = new List<int>();
        var second = new List<int>();

        Property.ForAll(Seed, 20, r => r.Next(), _ => 0, first.Add);
        Property.ForAll(Seed, 20, r => r.Next(), _ => 0, second.Add);

        Assert.Equal(first, second);
    }
}
