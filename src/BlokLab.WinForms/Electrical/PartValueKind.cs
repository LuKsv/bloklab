// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>What the value window asks for.</summary>
// Rodzaj okna wartości elementu.
public enum PartValueKind
{
    /// <summary>The value of R, L or C (a number with a unit or a symbol).</summary>
    // Wartość elementu biernego.
    Value,

    /// <summary>The forcing e(t) or j(t) of a source.</summary>
    // Wymuszenie źródła.
    Forcing,

    /// <summary>The initial value u_C(0) or i_L(0).</summary>
    // Warunek początkowy.
    InitialValue,
}
