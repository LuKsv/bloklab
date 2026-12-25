// Biblioteki: funkcje wymierne i wartości bloków.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>Reads a function of <c>s</c> typed by the student, turning a mistake into a Polish message.</summary>
// Wspólne odczytywanie danych zadań.
internal static class TaskInput
{
    /// <summary>The function, or null with the message in <paramref name="error"/>.</summary>
    // Funkcja zmiennej s z tekstu (bez parametrów).
    public static RationalFunction? Function(string input, out string? error)
    {
        // Na start bez błędu.
        error = null;
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Pusty tekst.
        if (string.IsNullOrWhiteSpace(input))
        {
            // Komunikat z przykładem.
            error = "Wpisz funkcję zmiennej s, na przykład 1/(s*(s+1)).";
            // Brak funkcji.
            return null;
        }

        // Parsowanie może się nie udać.
        try
        {
            // Parsujemy.
            RationalFunction function = BlockValues.Parse(input.Trim());
            // Parametry nie są dozwolone.
            if (function.Variables.Any(symbol => symbol != Symbol.S))
            {
                // Komunikat.
                error = "W tym zadaniu wpisz funkcję samej zmiennej s, bez parametrów (liczby zamiast liter).";
                // Brak funkcji.
                return null;
            }

            // Funkcja.
            return function;
        }
        // Błąd zapisu.
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException or InvalidOperationException)
        {
            // Komunikat parsera.
            error = exception.Message;
            // Brak funkcji.
            return null;
        }
    }
}
