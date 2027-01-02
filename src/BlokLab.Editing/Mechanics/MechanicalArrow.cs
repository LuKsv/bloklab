// Biblioteki: punkty rysunku.
using BlokLab.Editing.Circuits;

// Przestrzeń nazw rysunku układów mechanicznych.
namespace BlokLab.Editing.Mechanics;

/// <summary>An arrow with a label: the displacement of a point (h₂) or the force of the input (F).</summary>
// Strzałka z podpisem: przemieszczenie albo siła.
public sealed record MechanicalArrow(LayoutPoint From, LayoutPoint To, string Label, bool IsInput);
