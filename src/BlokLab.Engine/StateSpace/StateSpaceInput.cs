using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.StateSpace;

/// <summary>
/// Reads state-space matrices typed as text: lines <c>A = [0 1; -2 -3]</c> (rows separated by <c>;</c>)
/// or <c>A = [[0, 1], [-2, -3]]</c>. Mistakes come back as Polish messages, never as exceptions.
/// </summary>
public static partial class StateSpaceInput
{
    /// <summary>
    /// The model typed as four matrices A, B, C and optionally D (a missing D is zero),
    /// or null with the message in <paramref name="error"/>.
    /// </summary>
    public static StateSpaceModel? ParseModel(string input, out string? error)
    {
        ArgumentNullException.ThrowIfNull(input);
        error = null;
        Dictionary<char, RationalMatrix> matrices = [];
        foreach (string rawLine in input.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            Match match = AssignmentPattern().Match(line);
            if (!match.Success)
            {
                error = $"Nie rozumiem wiersza „{line}”. Wpisz macierze w postaci A = [0 1; -2 -3] (wiersze oddziel średnikiem).";
                return null;
            }

            char name = char.ToUpperInvariant(match.Groups[1].Value[0]);
            if (matrices.ContainsKey(name))
            {
                error = $"Macierz {name} jest wpisana dwa razy. Zostaw jeden wiersz.";
                return null;
            }

            RationalMatrix? matrix = ParseMatrix(name, match.Groups[2].Value, out error);
            if (matrix is null)
            {
                return null;
            }

            matrices[name] = matrix;
        }

        foreach (char required in "ABC")
        {
            if (!matrices.ContainsKey(required))
            {
                error = $"Brakuje macierzy {required}. Wpisz ją w postaci {required} = [...].";
                return null;
            }
        }

        RationalMatrix a = matrices['A'], b = matrices['B'], c = matrices['C'];
        RationalMatrix d = matrices.TryGetValue('D', out RationalMatrix? given) ? given : RationalMatrix.Zero(c.RowCount, b.ColumnCount);
        try
        {
            return new StateSpaceModel(a, b, c, d);
        }
        catch (ArgumentException exception)
        {
            error = exception.Message;
            return null;
        }
    }

    /// <summary>True when the text has at least one line of the form <c>A = ...</c>.</summary>
    public static bool LooksLikeMatrices(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.Split('\n').Any(line => AssignmentPattern().IsMatch(line.Trim()));
    }

    private static RationalMatrix? ParseMatrix(char name, string text, out string? error)
    {
        error = null;
        // "[[0,1],[-2,-3]]" → "0,1;-2,-3"; "[0 1; -2 -3]" → "0 1; -2 -3".
        string flat = NestedRowBreak().Replace(text.Trim(), ";").Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal);
        List<List<RationalFunction>> rows = [];
        foreach (string rowText in flat.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string[] cells = rowText.Contains(',', StringComparison.Ordinal)
                ? rowText.Split(',', StringSplitOptions.TrimEntries)
                : rowText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            List<RationalFunction> row = [];
            foreach (string cell in cells)
            {
                try
                {
                    RationalFunction value = BlockValues.Parse(cell);
                    if (value.Variables.Contains(Symbol.S))
                    {
                        error = $"W macierzy {name} element „{cell}” zawiera zmienną s. Elementy macierzy to liczby (albo parametry, na przykład K).";
                        return null;
                    }

                    row.Add(value);
                }
                catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException or InvalidOperationException)
                {
                    error = $"W macierzy {name} nie rozumiem elementu „{cell}”: {exception.Message}";
                    return null;
                }
            }

            rows.Add(row);
        }

        if (rows.Count == 0)
        {
            error = $"Macierz {name} jest pusta. Wpisz jej elementy, na przykład {name} = [1 0].";
            return null;
        }

        if (rows.Any(row => row.Count != rows[0].Count))
        {
            error = $"Wiersze macierzy {name} mają różną liczbę elementów. Każdy wiersz musi mieć tyle samo.";
            return null;
        }

        return new RationalMatrix(rows);
    }

    [GeneratedRegex(@"^([ABCDabcd])\s*=\s*(.+)$")]
    private static partial Regex AssignmentPattern();

    [GeneratedRegex(@"\]\s*,\s*\[")]
    private static partial Regex NestedRowBreak();
}
