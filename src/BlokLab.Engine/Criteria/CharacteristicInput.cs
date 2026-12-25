// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>The outcome of reading a characteristic polynomial: the polynomial or a Polish message.</summary>
// Wynik odczytu wielomianu charakterystycznego: wielomian albo błąd.
public sealed record CharacteristicInput
{
    // Konstruktor prywatny.
    private CharacteristicInput(CharacteristicPolynomial? polynomial, string? error)
    {
        // Zapamiętujemy wielomian.
        Polynomial = polynomial;
        // Zapamiętujemy błąd.
        Error = error;
    }

    /// <summary>The polynomial, or null when the input was wrong.</summary>
    // Wielomian.
    public CharacteristicPolynomial? Polynomial { get; }

    /// <summary>What is wrong and how to fix it, or null.</summary>
    // Komunikat błędu.
    public string? Error { get; }

    /// <summary>Whether a polynomial was read.</summary>
    // Czy odczyt się udał.
    public bool IsValid => Polynomial is not null;

    // Wynik poprawny.
    internal static CharacteristicInput Ok(CharacteristicPolynomial polynomial) => new(polynomial, null);

    // Wynik z błędem.
    internal static CharacteristicInput Fail(string error) => new(null, error);
}
