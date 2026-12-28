// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A named input signal of an equation, given in its own part of the task (<c>u = 1(t)</c>) and used with its derivatives
/// on the right side (<c>x″ + 3x′ + 2x = u′ + u</c>, LRR-014).
/// </summary>
/// <param name="Name">The name of the signal (<c>u</c>, <c>e</c>).</param>
/// <param name="Signal">The signal as a function of time for t &gt; 0.</param>
/// <param name="Order">The highest order of its derivative used in the equation (0 when only the signal itself).</param>
// Nazwany sygnał wejściowy z najwyższą użytą pochodną.
public sealed record OdeInput(string Name, ImmutableArray<ParamTimeTerm> Signal, int Order);
