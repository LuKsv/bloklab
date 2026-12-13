using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Circuits;

/// <summary>
/// Reads a voltage divider from text: <c>szeregowo: R1 + L1</c>, <c>poprzecznie: R2 || C1</c> and the values <c>R1 = 2</c>.
/// The first letter of a name gives the kind (R, L or C); <c>||</c> binds stronger than <c>+</c>; a name without a value stays a symbol.
/// Mistakes come back as Polish messages.
/// </summary>
public static partial class CircuitParser
{
    /// <summary>The divider, or null with the message in <paramref name="error"/>.</summary>
    public static DividerCircuit? Parse(string input, out string? error)
    {
        ArgumentNullException.ThrowIfNull(input);
        error = null;
        string? seriesText = null;
        string? shuntText = null;
        Dictionary<string, RationalFunction> values = new(StringComparer.Ordinal);
        foreach (string rawLine in input.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            Match arm = ArmPattern().Match(line);
            if (arm.Success)
            {
                bool isSeries = arm.Groups[1].Value.StartsWith("szer", StringComparison.OrdinalIgnoreCase);
                if (isSeries ? seriesText is not null : shuntText is not null)
                {
                    error = $"Ramię „{arm.Groups[1].Value.ToLowerInvariant()}” jest wpisane dwa razy. Zostaw jeden wiersz.";
                    return null;
                }

                if (isSeries)
                {
                    seriesText = arm.Groups[2].Value;
                }
                else
                {
                    shuntText = arm.Groups[2].Value;
                }

                continue;
            }

            Match value = ValuePattern().Match(line);
            if (value.Success)
            {
                string name = value.Groups[1].Value;
                try
                {
                    RationalFunction number = BlockValues.Parse(value.Groups[2].Value);
                    if (number.Variables.Count > 0)
                    {
                        error = $"Wartość elementu „{name}” ma być liczbą (na przykład 2 albo 1/2), bez liter.";
                        return null;
                    }

                    values[name] = number;
                }
                catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException or InvalidOperationException)
                {
                    error = $"Nie rozumiem wartości „{value.Groups[2].Value}” elementu „{name}”: {exception.Message}";
                    return null;
                }

                continue;
            }

            error = $"Nie rozumiem wiersza „{line}”. Wpisz na przykład „szeregowo: R1 + L1”, „poprzecznie: C1” albo „R1 = 2”.";
            return null;
        }

        if (seriesText is null || shuntText is null)
        {
            error = seriesText is null && shuntText is null
                ? "Wpisz oba ramiona dzielnika, na przykład „szeregowo: R1” i „poprzecznie: C1”."
                : $"Brakuje ramienia „{(seriesText is null ? "szeregowo" : "poprzecznie")}”. Dopisz wiersz „{(seriesText is null ? "szeregowo" : "poprzecznie")}: …”.";
            return null;
        }

        try
        {
            Reader series = new(seriesText, values);
            CircuitElement first = series.ReadAll();
            Reader shunt = new(shuntText, values);
            CircuitElement second = shunt.ReadAll();
            string? unused = values.Keys.FirstOrDefault(name => !series.Used.Contains(name) && !shunt.Used.Contains(name));
            if (unused is not null)
            {
                error = $"Wartość „{unused}” jest wpisana, ale takiego elementu nie ma w obwodzie. Sprawdź nazwę.";
                return null;
            }

            return new DividerCircuit(first, second);
        }
        catch (ArgumentException exception)
        {
            error = exception.Message;
            return null;
        }
    }

    [GeneratedRegex(@"^(szeregowo|szereg|poprzecznie|poprzecz)\s*:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ArmPattern();

    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_]*)\s*=\s*(.+)$")]
    private static partial Regex ValuePattern();

    // Grammar: sum = product { "+" product }; product = factor { "||" factor }; factor = name | "(" sum ")".
    private sealed class Reader(string text, Dictionary<string, RationalFunction> values)
    {
        private int _position;

        public HashSet<string> Used { get; } = new(StringComparer.Ordinal);

        public CircuitElement ReadAll()
        {
            CircuitElement element = Sum();
            SkipSpaces();
            return _position < text.Length ? throw new ArgumentException($"Nie rozumiem znaku „{text[_position]}” w „{text}”. Użyj nazw elementów, + (szeregowo), || (równolegle) i nawiasów.") : element;
        }

        private CircuitElement Sum()
        {
            CircuitElement left = Product();
            while (Take("+"))
            {
                left = new SeriesConnection(left, Product());
            }

            return left;
        }

        private CircuitElement Product()
        {
            CircuitElement left = Factor();
            while (Take("||"))
            {
                left = new ParallelConnection(left, Factor());
            }

            return left;
        }

        private CircuitElement Factor()
        {
            SkipSpaces();
            if (Take("("))
            {
                CircuitElement inner = Sum();
                return Take(")") ? inner : throw new ArgumentException($"Brakuje nawiasu zamykającego w „{text}”.");
            }

            int start = _position;
            while (_position < text.Length && (char.IsLetterOrDigit(text[_position]) || text[_position] == '_'))
            {
                _position++;
            }

            if (start == _position)
            {
                throw new ArgumentException($"W „{text}” brakuje nazwy elementu (na przykład R1, L1 albo C1).");
            }

            string name = text[start.._position];
            Used.Add(name);
            RationalFunction? value = values.TryGetValue(name, out RationalFunction? found) ? found : null;
            return char.ToUpperInvariant(name[0]) switch
            {
                'R' => new Resistor(name, value),
                'L' => new Inductor(name, value),
                'C' => new Capacitor(name, value),
                _ => throw new ArgumentException($"Nazwa „{name}” musi zaczynać się od R (rezystor), L (cewka) albo C (kondensator)."),
            };
        }

        private bool Take(string token)
        {
            SkipSpaces();
            if (string.CompareOrdinal(text, _position, token, 0, token.Length) != 0)
            {
                return false;
            }

            _position += token.Length;
            return true;
        }

        private void SkipSpaces()
        {
            while (_position < text.Length && char.IsWhiteSpace(text[_position]))
            {
                _position++;
            }
        }
    }
}
