// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>The right click on an element of the circuit canvas: the element and the place of the menu.</summary>
// Dane zdarzenia menu elementu.
public sealed class PartMenuEventArgs(string element, Point location) : EventArgs
{
    /// <summary>The name of the element.</summary>
    // Nazwa elementu.
    public string Element { get; } = element;

    /// <summary>The place of the click on the canvas.</summary>
    // Miejsce kliknięcia.
    public Point Location { get; } = location;
}
