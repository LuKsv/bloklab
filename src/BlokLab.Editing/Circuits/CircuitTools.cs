// Biblioteka: kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The keys of the tools and the element each one places.</summary>
// Skróty narzędzi i elementy, które wstawiają.
public static class CircuitTools
{
    /// <summary>The tools of the bar in their order.</summary>
    // Narzędzia w kolejności paska.
    public static ImmutableArray<CircuitTool> All { get; } = [CircuitTool.Select, CircuitTool.Resistor, CircuitTool.Inductor, CircuitTool.Capacitor, CircuitTool.VoltageSource, CircuitTool.CurrentSource, CircuitTool.Ground, CircuitTool.Wire];

    /// <summary>The key of the tool (a letter, or „Esc” for selecting).</summary>
    // Klawisz narzędzia.
    public static string Key(CircuitTool tool) => tool switch
    {
        // Rezystor.
        CircuitTool.Resistor => "R",
        // Cewka.
        CircuitTool.Inductor => "L",
        // Kondensator.
        CircuitTool.Capacitor => "C",
        // Źródło napięcia.
        CircuitTool.VoltageSource => "E",
        // Źródło prądu.
        CircuitTool.CurrentSource => "J",
        // Masa.
        CircuitTool.Ground => "G",
        // Przewód.
        CircuitTool.Wire => "W",
        // Zaznaczanie.
        _ => "Esc",
    };

    /// <summary>The tool of a pressed letter, or null.</summary>
    // Narzędzie z litery.
    public static CircuitTool? OfKey(char key) => All.Where(tool => tool != CircuitTool.Select && Key(tool)[0] == char.ToUpperInvariant(key)).Select(tool => (CircuitTool?)tool).FirstOrDefault();

    /// <summary>The element the tool places, or null for selecting and wires.</summary>
    // Element wstawiany przez narzędzie.
    public static EditorPartKind? PartOf(CircuitTool tool) => tool switch
    {
        // Rezystor.
        CircuitTool.Resistor => EditorPartKind.Resistor,
        // Cewka.
        CircuitTool.Inductor => EditorPartKind.Inductor,
        // Kondensator.
        CircuitTool.Capacitor => EditorPartKind.Capacitor,
        // Źródło napięcia.
        CircuitTool.VoltageSource => EditorPartKind.VoltageSource,
        // Źródło prądu.
        CircuitTool.CurrentSource => EditorPartKind.CurrentSource,
        // Masa.
        CircuitTool.Ground => EditorPartKind.Ground,
        // Zaznaczanie i przewód nie wstawiają.
        _ => null,
    };
}
