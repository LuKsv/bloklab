// Biblioteki: wyrażenia regularne, funkcje wymierne i wartości bloków.
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>
/// Reads a voltage divider from text: <c>szeregowo: R1 + L1</c>, <c>poprzecznie: R2 || C1</c> and the values <c>R1 = 2</c>.
/// The first letter of a name gives the kind (R, L or C); <c>||</c> binds stronger than <c>+</c>; a name without a value stays a symbol.
/// Mistakes come back as Polish messages.
/// </summary>
// Odczyt obwodu z tekstu: ramiona dzielnika i wartości elementów.
public static partial class CircuitParser
{
    /// <summary>The divider, or null with the message in <paramref name="error"/>.</summary>
    // Parsuje obwód; przy błędzie zwraca brak i komunikat.
    public static DividerCircuit? Parse(string input, out string? error)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Na start bez błędu.
        error = null;
        // Ramię szeregowe.
        string? seriesText = null;
        // Ramię poprzeczne.
        string? shuntText = null;
        // Wartości elementów.
        Dictionary<string, RationalFunction> values = new(StringComparer.Ordinal);
        // Każdy wiersz.
        foreach (string rawLine in input.Split('\n'))
        {
            // Wiersz bez spacji.
            string line = rawLine.Trim();
            // Pusty wiersz pomijamy.
            if (line.Length == 0)
            {
                // Dalej.
                continue;
            }

            // Czy to ramię.
            Match arm = ArmPattern().Match(line);
            // Ramię.
            if (arm.Success)
            {
                // Szeregowe czy poprzeczne.
                bool isSeries = arm.Groups[1].Value.StartsWith("szer", StringComparison.OrdinalIgnoreCase);
                // Ramię wpisane drugi raz.
                if (isSeries ? seriesText is not null : shuntText is not null)
                {
                    // Komunikat.
                    error = $"Ramię „{arm.Groups[1].Value.ToLowerInvariant()}” jest wpisane dwa razy. Zostaw jeden wiersz.";
                    // Błąd.
                    return null;
                }

                // Szeregowe.
                if (isSeries)
                {
                    // Zapamiętujemy.
                    seriesText = arm.Groups[2].Value;
                }
                // Poprzeczne.
                else
                {
                    // Zapamiętujemy.
                    shuntText = arm.Groups[2].Value;
                }

                // Dalej.
                continue;
            }

            // Czy to wartość.
            Match value = ValuePattern().Match(line);
            // Wartość.
            if (value.Success)
            {
                // Nazwa elementu.
                string name = value.Groups[1].Value;
                // Parsowanie może się nie udać.
                try
                {
                    // Parsujemy liczbę.
                    RationalFunction number = BlockValues.Parse(value.Groups[2].Value);
                    // Wartość z literami.
                    if (number.Variables.Count > 0)
                    {
                        // Komunikat.
                        error = $"Wartość elementu „{name}” ma być liczbą (na przykład 2 albo 1/2), bez liter.";
                        // Błąd.
                        return null;
                    }

                    // Zapamiętujemy wartość.
                    values[name] = number;
                }
                // Błędny zapis.
                catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException or InvalidOperationException)
                {
                    // Komunikat.
                    error = $"Nie rozumiem wartości „{value.Groups[2].Value}” elementu „{name}”: {exception.Message}";
                    // Błąd.
                    return null;
                }

                // Dalej.
                continue;
            }

            // Nieznany wiersz: komunikat z przykładem.
            error = $"Nie rozumiem wiersza „{line}”. Wpisz na przykład „szeregowo: R1 + L1”, „poprzecznie: C1” albo „R1 = 2”.";
            // Błąd.
            return null;
        }

        // Brakuje ramienia.
        if (seriesText is null || shuntText is null)
        {
            // Komunikat: którego brakuje.
            error = seriesText is null && shuntText is null
                ? "Wpisz oba ramiona dzielnika, na przykład „szeregowo: R1” i „poprzecznie: C1”."
                : $"Brakuje ramienia „{(seriesText is null ? "szeregowo" : "poprzecznie")}”. Dopisz wiersz „{(seriesText is null ? "szeregowo" : "poprzecznie")}: …”.";
            // Błąd.
            return null;
        }

        // Odczyt ramion może się nie udać.
        try
        {
            // Czytnik ramienia szeregowego.
            Reader series = new(seriesText, values);
            // Element ramienia szeregowego.
            CircuitElement first = series.ReadAll();
            // Czytnik ramienia poprzecznego.
            Reader shunt = new(shuntText, values);
            // Element ramienia poprzecznego.
            CircuitElement second = shunt.ReadAll();
            // Wartość elementu, którego nie ma w obwodzie.
            string? unused = values.Keys.FirstOrDefault(name => !series.Used.Contains(name) && !shunt.Used.Contains(name));
            // Jest taka.
            if (unused is not null)
            {
                // Komunikat.
                error = $"Wartość „{unused}” jest wpisana, ale takiego elementu nie ma w obwodzie. Sprawdź nazwę.";
                // Błąd.
                return null;
            }

            // Gotowy obwód.
            return new DividerCircuit(first, second);
        }
        // Błąd ramienia.
        catch (ArgumentException exception)
        {
            // Komunikat.
            error = exception.Message;
            // Błąd.
            return null;
        }
    }

    // Wzorzec ramienia.
    [GeneratedRegex(@"^(szeregowo|szereg|poprzecznie|poprzecz)\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ArmPattern();

    // Wzorzec wartości.
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*=\s*(.+)$")]
    private static partial Regex ValuePattern();

    // Grammar: sum = product { "+" product }; product = factor { "||" factor }; factor = name | "(" sum ")".
    private sealed class Reader(string text, Dictionary<string, RationalFunction> values)
    {
        // Pozycja w tekście.
        private int _position;

        // Użyte nazwy.
        public HashSet<string> Used { get; } = new(StringComparer.Ordinal);

        // Czyta całe ramię.
        public CircuitElement ReadAll()
        {
            // Suma.
            CircuitElement element = Sum();
            // Spacje na końcu.
            SkipSpaces();
            // Nadmiarowy znak to błąd.
            return _position < text.Length ? throw new ArgumentException($"Nie rozumiem znaku „{text[_position]}” w „{text}”. Użyj nazw elementów, + (szeregowo), || (równolegle) i nawiasów.") : element;
        }

        // Połączenie szeregowe (+).
        private CircuitElement Sum()
        {
            // Pierwszy składnik.
            CircuitElement left = Product();
            // Kolejne po plusie.
            while (Take("+"))
            {
                // Łączymy szeregowo.
                left = new SeriesConnection(left, Product());
            }

            // Wynik.
            return left;
        }

        // Połączenie równoległe (||).
        private CircuitElement Product()
        {
            // Pierwszy czynnik.
            CircuitElement left = Factor();
            // Kolejne po ||.
            while (Take("||"))
            {
                // Łączymy równolegle.
                left = new ParallelConnection(left, Factor());
            }

            // Wynik.
            return left;
        }

        // Nawias albo nazwa elementu.
        private CircuitElement Factor()
        {
            // Pomijamy spacje.
            SkipSpaces();
            // Nawias.
            if (Take("("))
            {
                // Wnętrze.
                CircuitElement inner = Sum();
                // Zamknięcie albo błąd.
                return Take(")") ? inner : throw new ArgumentException($"Brakuje nawiasu zamykającego w „{text}”.");
            }

            // Początek nazwy.
            int start = _position;
            // Znaki nazwy.
            while (_position < text.Length && (char.IsLetterOrDigit(text[_position]) || text[_position] == '_'))
            {
                // Dalej.
                _position++;
            }

            // Pusta nazwa.
            if (start == _position)
            {
                // Błąd z przykładem.
                throw new ArgumentException($"W „{text}” brakuje nazwy elementu (na przykład R1, L1 albo C1).");
            }

            // Nazwa.
            string name = text[start.._position];
            // Zapamiętujemy użycie.
            Used.Add(name);
            // Wartość, gdy wpisana.
            RationalFunction? value = values.TryGetValue(name, out RationalFunction? found) ? found : null;
            // Rodzaj z pierwszej litery.
            return char.ToUpperInvariant(name[0]) switch
            {
                // Rezystor.
                'R' => new Resistor(name, value),
                // Cewka.
                'L' => new Inductor(name, value),
                // Kondensator.
                'C' => new Capacitor(name, value),
                // Inna litera to błąd.
                _ => throw new ArgumentException($"Nazwa „{name}” musi zaczynać się od R (rezystor), L (cewka) albo C (kondensator)."),
            };
        }

        // Zjada podany znacznik, gdy jest.
        private bool Take(string token)
        {
            // Pomijamy spacje.
            SkipSpaces();
            // Inny tekst.
            if (string.CompareOrdinal(text, _position, token, 0, token.Length) != 0)
            {
                // Nie ma.
                return false;
            }

            // Przesuwamy pozycję.
            _position += token.Length;
            // Jest.
            return true;
        }

        // Pomija spacje.
        private void SkipSpaces()
        {
            // Dopóki spacja.
            while (_position < text.Length && char.IsWhiteSpace(text[_position]))
            {
                // Dalej.
                _position++;
            }
        }
    }
}
