// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>A new element placed on the circuit canvas (the window asks for its value).</summary>
// Dane zdarzenia wstawienia elementu.
public sealed class PartPlacedEventArgs(string element) : EventArgs
{
    /// <summary>The name of the new element.</summary>
    // Nazwa nowego elementu.
    public string Element { get; } = element;
}
