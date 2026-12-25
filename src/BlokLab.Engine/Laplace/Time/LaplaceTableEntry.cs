// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>One entry of the table of transforms in docs/MATH.md §12.2, written exactly as there.</summary>
/// <param name="Number">1…20.</param>
/// <param name="Original">The original f(t), e.g. <c>e^(at)·sin ωt</c>.</param>
/// <param name="Transform">The transform F(s), e.g. <c>ω/((s − a)² + ω²)</c>.</param>
// Pozycja tablicy transformat: numer, oryginał, transformata.
public sealed record LaplaceTableEntry(int Number, string Original, string Transform)
{
    /// <summary>The label used in solutions: T1…T20.</summary>
    // Etykieta T1, T2…
    public string Label => $"T{Number}";
}
