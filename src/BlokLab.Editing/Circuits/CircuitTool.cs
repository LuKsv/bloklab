// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The tools of the bar of the circuit canvas: selecting, drawing a wire and placing an element.</summary>
// Narzędzia paska płótna obwodu.
public enum CircuitTool
{
    /// <summary>Selecting and dragging (Esc).</summary>
    // Zaznaczanie i przeciąganie.
    Select,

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

    /// <summary>A wire from a terminal to a terminal (W).</summary>
    // Przewód.
    Wire,
}
