// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The kinds of the tool bar of the circuit editor.</summary>
// Rodzaje elementów paska edytora obwodu.
public enum EditorPartKind
{
    /// <summary>A resistor (R).</summary>
    // Rezystor.
    Resistor,

    /// <summary>An inductor (L).</summary>
    // Cewka.
    Inductor,

    /// <summary>A capacitor (C).</summary>
    // Kondensator.
    Capacitor,

    /// <summary>A voltage source (E).</summary>
    // Źródło napięcia.
    VoltageSource,

    /// <summary>A current source (J).</summary>
    // Źródło prądu.
    CurrentSource,

    /// <summary>The ground (G).</summary>
    // Masa.
    Ground,
}
