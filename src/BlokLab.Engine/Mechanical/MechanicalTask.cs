// Biblioteki: funkcje czasu.
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>A task: the system, the given input in time (or none) and what to compute; the initial values are zero.</summary>
// Zadanie z układem mechanicznym.
public sealed record MechanicalTask(MechanicalSystem System, TimeExpr? Forcing, MechanicalQuestion Questions);
