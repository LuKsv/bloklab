// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A port of an element: which element, input or output, and which one (counted from 0).</summary>
/// <param name="ElementId">The stable id of the element (e.g. <c>e7</c>), not its name.</param>
/// <param name="Direction">Input or output.</param>
/// <param name="Index">The number of the port among the element's ports of that direction, from 0.</param>
// Odwołanie do portu: element, kierunek, numer; struktura niezmienna.
public readonly record struct PortRef(string ElementId, PortDirection Direction, int Index)
{
    /// <summary>The element id (never empty).</summary>
    // Id elementu nie może być puste.
    public string ElementId { get; init; } = !string.IsNullOrEmpty(ElementId) ? ElementId : throw new ArgumentException("A port needs an element id.", nameof(ElementId));

    /// <summary>The port number (never negative).</summary>
    // Numer portu nie może być ujemny.
    public int Index { get; init; } = Index >= 0 ? Index : throw new ArgumentOutOfRangeException(nameof(Index), Index, "Port numbers start at 0.");

    /// <summary>Input port <paramref name="index"/> of <paramref name="elementId"/>.</summary>
    // Port wejściowy elementu.
    public static PortRef In(string elementId, int index = 0) => new(elementId, PortDirection.Input, index);

    /// <summary>Output port <paramref name="index"/> of <paramref name="elementId"/>.</summary>
    // Port wyjściowy elementu.
    public static PortRef Out(string elementId, int index = 0) => new(elementId, PortDirection.Output, index);

    /// <inheritdoc/>
    // Zapis tekstowy, np. „b1.in0”.
    public override string ToString() => $"{ElementId}.{(Direction == PortDirection.Input ? "in" : "out")}{Index}";
}
