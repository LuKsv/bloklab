// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>The student asked to study the stability of a result: the characteristic polynomial (the denominator) as text for the stability task.</summary>
// Dane zdarzenia: prośba o badanie stabilności; dziedziczy po EventArgs.
public sealed class StabilityRequestedEventArgs(string polynomial) : EventArgs
{
    /// <summary>The polynomial in <c>s</c> (and a parameter, when one has no value), in the text format of the stability task.</summary>
    // Wielomian (nie może być null).
    public string Polynomial { get; } = polynomial ?? throw new ArgumentNullException(nameof(polynomial));
}
