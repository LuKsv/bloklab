// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>The properties W1…W12 of docs/MATH.md §12.3 (the only source of their numbers, like <see cref="LaplaceTable"/> for T1…T20).</summary>
// Własności transformaty W1…W12 z dokumentu.
public static class LaplaceProperties
{
    /// <summary>The properties W1…W12 in order, with the texts of the document.</summary>
    // Lista własności w kolejności numerów (teksty jak w docs/MATH.md §12.3).
    public static ImmutableArray<LaplacePropertyEntry> Entries { get; } =
    [
        // W1.
        new(1, "liniowość", "ℒ[αf + βg] = αF(s) + βG(s)"),
        // W2.
        new(2, "przesunięcie w s (tłumienie)", "ℒ[e^(at)·f(t)] = F(s − a)"),
        // W3.
        new(3, "przesunięcie w czasie", "ℒ[f(t − τ)·1(t − τ)] = e^(−τs)·F(s), τ ≥ 0"),
        // W4.
        new(4, "zmiana skali", "ℒ[f(at)] = (1/a)·F(s/a), a > 0"),
        // W5.
        new(5, "pochodna oryginału", "ℒ[f′] = sF(s) − f(0⁺); ℒ[f⁽ⁿ⁾] = sⁿF(s) − sⁿ⁻¹f(0⁺) − sⁿ⁻²f′(0⁺) − … − f⁽ⁿ⁻¹⁾(0⁺)"),
        // W6.
        new(6, "całka oryginału", "ℒ[∫₀ᵗ f(u)du] = F(s)/s"),
        // W7.
        new(7, "mnożenie przez t", "ℒ[t·f(t)] = −F′(s); ℒ[tⁿ·f(t)] = (−1)ⁿ·F⁽ⁿ⁾(s)"),
        // W8.
        new(8, "dzielenie przez t", "ℒ[f(t)/t] = ∫ₛ^∞ F(u)du, gdy f(t)/t ma w 0⁺ granicę skończoną"),
        // W9.
        new(9, "splot", "ℒ[(f∗g)(t)] = F(s)·G(s), (f∗g)(t) = ∫₀ᵗ f(u)g(t − u)du"),
        // W10.
        new(10, "wartość początkowa", "f(0⁺) = lim_(s→∞) sF(s), gdy granica istnieje"),
        // W11.
        new(11, "wartość końcowa", "lim_(t→∞) f(t) = lim_(s→0) sF(s), gdy wszystkie bieguny sF(s) mają Re < 0"),
        // W12.
        new(12, "oryginał okresowy", "f(t + T) = f(t) ⇒ F(s) = (1/(1 − e^(−sT)))·∫₀ᵀ f(t)e^(−st) dt"),
    ];

    /// <summary>The property with the given number (1…12).</summary>
    // Własność o danym numerze.
    public static LaplacePropertyEntry Entry(int number)
    {
        // Numer spoza 1…12 to błąd wywołania.
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        // Górna granica numeru.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, Entries.Length);
        // Numery idą po kolei od 1.
        return Entries[number - 1];
    }
}
