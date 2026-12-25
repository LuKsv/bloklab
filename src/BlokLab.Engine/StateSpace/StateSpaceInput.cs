// Biblioteki: wyrażenia regularne, algebra i wartości bloków.
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>
/// Reads state-space matrices typed as text: lines <c>A = [0 1; -2 -3]</c> (rows separated by <c>;</c>)
/// or <c>A = [[0, 1], [-2, -3]]</c>. Mistakes come back as Polish messages, never as exceptions.
/// </summary>
// Odczyt macierzy A, B, C, D z tekstu.
public static partial class StateSpaceInput
{
    /// <summary>
    /// The model typed as four matrices A, B, C and optionally D (a missing D is zero),
    /// or null with the message in <paramref name="error"/>.
    /// </summary>
    // Model z tekstu albo null z błędem.
    public static StateSpaceModel? ParseModel(string input, out string? error)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Na start bez błędu.
        error = null;
        // Macierze.
        Dictionary<char, RationalMatrix> matrices = [];
        // Każdy wiersz.
        foreach (string rawLine in input.Split('\n'))
        {
            // Wiersz bez spacji.
            string line = rawLine.Trim();
            // Pusty.
            if (line.Length == 0)
            {
                // Pomijamy.
                continue;
            }

            // Postać X = [...].
            Match match = AssignmentPattern().Match(line);
            // Inna postać.
            if (!match.Success)
            {
                // Błąd.
                error = $"Nie rozumiem wiersza „{line}”. Wpisz macierze w postaci A = [0 1; -2 -3] (wiersze oddziel średnikiem).";
                // Brak wyniku.
                return null;
            }

            // Nazwa macierzy.
            char name = char.ToUpperInvariant(match.Groups[1].Value[0]);
            // Dwa razy.
            if (matrices.ContainsKey(name))
            {
                // Błąd.
                error = $"Macierz {name} jest wpisana dwa razy. Zostaw jeden wiersz.";
                // Brak wyniku.
                return null;
            }

            // Macierz.
            RationalMatrix? matrix = ParseMatrix(name, match.Groups[2].Value, out error);
            // Błąd.
            if (matrix is null)
            {
                // Brak wyniku.
                return null;
            }

            // Zapamiętujemy.
            matrices[name] = matrix;
        }

        // Wymagane A, B, C.
        foreach (char required in "ABC")
        {
            // Brak.
            if (!matrices.ContainsKey(required))
            {
                // Błąd.
                error = $"Brakuje macierzy {required}. Wpisz ją w postaci {required} = [...].";
                // Brak wyniku.
                return null;
            }
        }

        // Macierze A, B, C.
        RationalMatrix a = matrices['A'], b = matrices['B'], c = matrices['C'];
        // D albo zero.
        RationalMatrix d = matrices.TryGetValue('D', out RationalMatrix? given) ? given : RationalMatrix.Zero(c.RowCount, b.ColumnCount);
        // Model może się nie udać.
        try
        {
            // Model.
            return new StateSpaceModel(a, b, c, d);
        }
        // Złe rozmiary.
        catch (ArgumentException exception)
        {
            // Błąd.
            error = exception.Message;
            // Brak wyniku.
            return null;
        }
    }

    /// <summary>True when the text has at least one line of the form <c>A = ...</c>.</summary>
    // Czy tekst wygląda na macierze.
    public static bool LooksLikeMatrices(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Czy jakiś wiersz to X = [...].
        return input.Split('\n').Any(line => AssignmentPattern().IsMatch(line.Trim()));
    }

    // Odczyt jednej macierzy.
    private static RationalMatrix? ParseMatrix(char name, string text, out string? error)
    {
        // Na start bez błędu.
        error = null;
        // "[[0,1],[-2,-3]]" → "0,1;-2,-3"; "[0 1; -2 -3]" → "0 1; -2 -3".
        string flat = NestedRowBreak().Replace(text.Trim(), ";").Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal);
        // Wiersze.
        List<List<RationalFunction>> rows = [];
        // Każdy wiersz.
        foreach (string rowText in flat.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            // Elementy po przecinkach albo spacjach.
            string[] cells = rowText.Contains(',', StringComparison.Ordinal)
                ? rowText.Split(',', StringSplitOptions.TrimEntries)
                : rowText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            // Wiersz.
            List<RationalFunction> row = [];
            // Każdy element.
            foreach (string cell in cells)
            {
                // Odczyt może się nie udać.
                try
                {
                    // Wartość.
                    RationalFunction value = BlockValues.Parse(cell);
                    // Elementy bez s.
                    if (value.Variables.Contains(Symbol.S))
                    {
                        // Błąd.
                        error = $"W macierzy {name} element „{cell}” zawiera zmienną s. Elementy macierzy to liczby (albo parametry, na przykład K).";
                        // Brak wyniku.
                        return null;
                    }

                    // Dodajemy.
                    row.Add(value);
                }
                // Zły element.
                catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException or InvalidOperationException)
                {
                    // Błąd.
                    error = $"W macierzy {name} nie rozumiem elementu „{cell}”: {exception.Message}";
                    // Brak wyniku.
                    return null;
                }
            }

            // Dodajemy wiersz.
            rows.Add(row);
        }

        // Pusta.
        if (rows.Count == 0)
        {
            // Błąd.
            error = $"Macierz {name} jest pusta. Wpisz jej elementy, na przykład {name} = [1 0].";
            // Brak wyniku.
            return null;
        }

        // Różne długości wierszy.
        if (rows.Any(row => row.Count != rows[0].Count))
        {
            // Błąd.
            error = $"Wiersze macierzy {name} mają różną liczbę elementów. Każdy wiersz musi mieć tyle samo.";
            // Brak wyniku.
            return null;
        }

        // Macierz.
        return new RationalMatrix(rows);
    }

    // Wzór X = ....
    [GeneratedRegex(@"^([ABCDabcd])\s*=\s*(.+)$")]
    private static partial Regex AssignmentPattern();

    // Granica wierszy [..],[..].
    [GeneratedRegex(@"\]\s*,\s*\[")]
    private static partial Regex NestedRowBreak();
}
