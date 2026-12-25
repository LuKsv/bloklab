// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>One property of the transform in docs/MATH.md §12.3, written exactly as there.</summary>
/// <param name="Number">1…12.</param>
/// <param name="Name">The name, e.g. „przesunięcie w s (tłumienie)”.</param>
/// <param name="Formula">The formula, e.g. <c>ℒ[e^(at)·f(t)] = F(s − a)</c>.</param>
// Jedna własność transformaty: numer, nazwa i wzór.
public sealed record LaplacePropertyEntry(int Number, string Name, string Formula)
{
    /// <summary>The label used in solutions: W1…W12.</summary>
    // Etykieta W1…W12.
    public string Label => $"W{Number}";
}
