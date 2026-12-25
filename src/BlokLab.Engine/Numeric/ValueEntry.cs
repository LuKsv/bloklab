// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>One row of the value panel: a symbol, the value typed for it and whether that text is valid.</summary>
/// <param name="Name">The symbol name (<c>G1</c>, <c>K_p</c>).</param>
/// <param name="Kind">Block or parameter.</param>
/// <param name="Text">The value as typed; empty when none is given.</param>
/// <param name="Error">A Polish message saying what is wrong with <paramref name="Text"/>, or null.</param>
// Wpis panelu wartości: nazwa, rodzaj, tekst i błąd.
public sealed record ValueEntry(string Name, ValueKind Kind, string Text, string? Error)
{
    /// <summary>True when a valid value is given.</summary>
    // Czy wpis ma poprawną wartość.
    public bool HasValue => !string.IsNullOrWhiteSpace(Text) && Error is null;

    /// <summary>True when the symbol stays a symbol in the result (no valid value).</summary>
    // Czy symbol zostaje w wyniku jako litera.
    public bool StaysSymbolic => !HasValue;
}
