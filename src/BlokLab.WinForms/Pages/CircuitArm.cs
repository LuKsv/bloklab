// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>An arm of the voltage divider in the „Obwody” window.</summary>
// Wyliczenie: gałąź obwodu.
public enum CircuitArm
{
    /// <summary>The arm in series with the source (Z₁).</summary>
    // Szeregowa.
    Series,

    /// <summary>The arm across the output (Z₂).</summary>
    // Poprzeczna.
    Shunt,
}
