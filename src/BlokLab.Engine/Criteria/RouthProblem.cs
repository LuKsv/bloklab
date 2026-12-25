// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>Why the building of a Routh table stopped before the last row.</summary>
// Problem przy budowie tablicy Routha.
public enum RouthProblem
{
    /// <summary>The table is complete.</summary>
    // Brak problemu.
    None,

    /// <summary>The first element of a row is zero, but the row is not zero (the ε method, STB-003).</summary>
    // Zero w pierwszej kolumnie.
    ZeroInFirstColumn,

    /// <summary>A whole row is zero (an auxiliary polynomial is needed, STB-004).</summary>
    // Cały wiersz zerowy.
    ZeroRow,
}
