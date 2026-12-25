// Przestrzeń nazw generatora zadań.
namespace BlokLab.Engine.Diagrams.Generator;

/// <summary>How hard a generated block-diagram task is.</summary>
// Wyliczenie: poziom zadania.
public enum ProblemLevel
{
    /// <summary>Two or three blocks and one feedback loop: series, parallel and one feedback rule are enough.</summary>
    // Łatwy.
    Easy,

    /// <summary>Three or four blocks and two separate or nested loops, still without moving any node.</summary>
    // Średni.
    Medium,

    /// <summary>Four or five blocks and interlocking loops: a branch point or a summing junction has to be moved first.</summary>
    // Trudny.
    Hard,
}
