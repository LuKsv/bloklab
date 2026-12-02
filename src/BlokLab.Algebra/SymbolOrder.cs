namespace BlokLab.Algebra;

/// <summary>
/// Display order of symbols (docs/MATH.md §7):
/// <list type="number">
/// <item>the Laplace variable <c>s</c> is always last;</item>
/// <item>by letter: <c>G</c>, then <c>H</c>, then the other letters alphabetically, Latin before Greek
/// (case-insensitive; capital before small for the same letter);</item>
/// <item>for the same letter: names without a subscript before names with one (<c>K &lt; K1 &lt; K_p</c>);</item>
/// <item>numbers ascending as numbers, no number first (<c>K &lt; K2 &lt; K10</c>);</item>
/// <item>subscripts in natural order (<c>G_z2 &lt; G_z10</c>);</item>
/// <item>finally by name (ordinal), so the order is total and deterministic.</item>
/// </list>
/// </summary>
public static class SymbolOrder
{
    /// <summary>Compares symbols in display order.</summary>
    public static IComparer<Symbol> Comparer { get; } = new SymbolComparer();

    private sealed class SymbolComparer : IComparer<Symbol>
    {
        public int Compare(Symbol? x, Symbol? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return -1;
            }

            if (y is null)
            {
                return 1;
            }

            int result = IsLaplace(x).CompareTo(IsLaplace(y));
            if (result != 0)
            {
                return result;
            }

            result = LetterRank(x.Letter).CompareTo(LetterRank(y.Letter));
            if (result != 0)
            {
                return result;
            }

            // Capital before small for the same letter.
            result = char.IsLower(x.Letter).CompareTo(char.IsLower(y.Letter));
            if (result != 0)
            {
                return result;
            }

            result = (x.Subscript is not null).CompareTo(y.Subscript is not null);
            if (result != 0)
            {
                return result;
            }

            result = (x.Number ?? -1).CompareTo(y.Number ?? -1);
            if (result != 0)
            {
                return result;
            }

            result = CompareNatural(x.Subscript ?? "", y.Subscript ?? "");
            return result != 0 ? result : string.CompareOrdinal(x.Name, y.Name);
        }

        private static bool IsLaplace(Symbol symbol) => symbol.Name == "s";

        // G = 0, H = 1, other Latin letters by alphabet, then Greek letters by alphabet.
        private static int LetterRank(char letter)
        {
            char lower = char.ToLowerInvariant(letter);
            return lower switch
            {
                'g' => 0,
                'h' => 1,
                >= 'a' and <= 'z' => 2 + (lower - 'a'),
                _ => 100 + (lower - 'α'),
            };
        }

        // Runs of digits compare as numbers, other characters as (case-insensitive, then ordinal) text.
        private static int CompareNatural(string x, string y)
        {
            int i = 0;
            int j = 0;
            while (i < x.Length && j < y.Length)
            {
                if (char.IsAsciiDigit(x[i]) && char.IsAsciiDigit(y[j]))
                {
                    int startX = i;
                    int startY = j;
                    while (i < x.Length && char.IsAsciiDigit(x[i]))
                    {
                        i++;
                    }

                    while (j < y.Length && char.IsAsciiDigit(y[j]))
                    {
                        j++;
                    }

                    int result = CompareDigitRuns(x.AsSpan(startX, i - startX), y.AsSpan(startY, j - startY));
                    if (result != 0)
                    {
                        return result;
                    }
                }
                else
                {
                    int result = LetterRank(x[i]).CompareTo(LetterRank(y[j]));
                    if (result == 0)
                    {
                        result = x[i].CompareTo(y[j]);
                    }

                    if (result != 0)
                    {
                        return result;
                    }

                    i++;
                    j++;
                }
            }

            return (x.Length - i).CompareTo(y.Length - j);
        }

        private static int CompareDigitRuns(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
        {
            x = x.TrimStart('0');
            y = y.TrimStart('0');
            int result = x.Length.CompareTo(y.Length);
            return result != 0 ? result : x.SequenceCompareTo(y);
        }
    }
}
