// Przestrzeń nazw przykładów.
namespace BlokLab.WinForms.Examples;

/// <summary>The groups of the menu „Przykłady” of the Laplace window (LDZ-016).</summary>
// Rodzaje grup przykładów Laplace’a.
public enum LaplaceExampleKind
{
    /// <summary>„Znajdź oryginał” without a delay.</summary>
    // Oryginały bez opóźnienia.
    Originals,

    /// <summary>Differential equations of order 1.</summary>
    // Równania rzędu 1.
    FirstOrder,

    /// <summary>Differential equations of order 2 and higher.</summary>
    // Równania rzędu 2 i wyższych.
    SecondOrder,

    /// <summary>Systems of differential equations.</summary>
    // Układy równań.
    Systems,

    /// <summary>„Znajdź oryginał” with a delay e^(−τs).</summary>
    // Oryginały z opóźnieniem.
    Delays,
}
