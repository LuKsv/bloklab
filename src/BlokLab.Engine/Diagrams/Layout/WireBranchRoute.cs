// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Describes a branch point and the two route portions on either side of it.</summary>
/// <param name="Position">Grid point where the branch dot is placed.</param>
/// <param name="SharedPath">Route from the original source to the branch point.</param>
/// <param name="RemainingPath">Route from the branch point to the original destination.</param>
// Miejsce rozgałęzienia na przewodzie: punkt, część wspólna i reszta trasy.
public sealed record WireBranchRoute(
    GridPoint Position,
    ImmutableArray<GridPoint> SharedPath,
    ImmutableArray<GridPoint> RemainingPath);
