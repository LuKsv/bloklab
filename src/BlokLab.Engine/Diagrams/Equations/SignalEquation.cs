// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>A signal equation for a summing-junction output or a diagram output.</summary>
/// <param name="Name">Unknown signal name.</param>
/// <param name="ElementId">Diagram element that defines this signal.</param>
/// <param name="Terms">Signed input terms in stable port order.</param>
// Równanie sygnału: nazwa, element, składniki.
public sealed record SignalEquation(string Name, string ElementId, ImmutableArray<SignalTerm> Terms);
