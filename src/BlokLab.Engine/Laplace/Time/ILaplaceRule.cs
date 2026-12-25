// Kolekcje niezmienne, atrybuty null.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// A property of the transform used as a rule of the steps (docs/MATH.md §12.3, LTR-007): it writes a function through a simpler one
/// (<see cref="TryDecompose"/>) and turns the transform of the simpler one into the transform of the function (<see cref="Apply"/>).
/// </summary>
// Interfejs twierdzenia o transformacie (W2–W7); każda reguła to osobna klasa (polimorfizm).
public interface ILaplaceRule
{
    /// <summary>The number in the document: W2, W3, …</summary>
    // Symbol reguły, np. W3.
    string Label { get; }

    /// <summary>The name in the document, e.g. „przesunięcie w s (tłumienie)”.</summary>
    // Nazwa reguły.
    string Name { get; }

    /// <summary>The general formula as in the document, e.g. <c>ℒ[e^(at)·f(t)] = F(s − a)</c>.</summary>
    // Wzór ogólny.
    string Formula { get; }

    /// <summary>True when the program chooses the rule by itself for a term that is not in the table.</summary>
    // Czy stosowana sama.
    bool IsAutomatic { get; }

    /// <summary>The simpler function and the parameters of the rule, when the rule fits the function.</summary>
    // Rozkłada funkcję na prostszą część i parametry reguły.
    bool TryDecompose(TimeExpr function, [NotNullWhen(true)] out TimeExpr? inner, out ImmutableArray<TableParameter> parameters);

    /// <summary>The transform of the function from the transform of the simpler one.</summary>
    // Transformata funkcji z transformaty części.
    DelayedImage Apply(DelayedImage inner, ImmutableArray<TableParameter> parameters);
}
