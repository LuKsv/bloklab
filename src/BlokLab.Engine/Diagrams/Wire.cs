// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A directed connection from an output port to an input port.</summary>
/// <param name="Id">Stable wire identifier.</param>
/// <param name="From">Source output port.</param>
/// <param name="To">Destination input port.</param>
/// <param name="Waypoints">Optional intermediate points, in grid units.</param>
/// <param name="Label">Optional signal label.</param>
// Przewód: skąd, dokąd, punkty załamania, podpis.
public sealed record Wire(
    string Id,
    PortRef From,
    PortRef To,
    ImmutableArray<GridPoint> Waypoints,
    string? Label);
