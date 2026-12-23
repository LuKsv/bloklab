// Przestrzeń nazw silnika algebry.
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
// Klasa statyczna z porządkiem wyświetlania symboli (G przed H, potem reszta, s zawsze na końcu).
public static class SymbolOrder
{
    /// <summary>Compares symbols in display order.</summary>
    // Gotowy obiekt porównujący, używany przy sortowaniu symboli.
    public static IComparer<Symbol> Comparer { get; } = new SymbolComparer();

    // Prywatna klasa zagnieżdżona, która implementuje interfejs IComparer (polimorfizm: sortowanie woła jej metodę Compare).
    private sealed class SymbolComparer : IComparer<Symbol>
    {
        // Porównuje dwa symbole: wynik ujemny, zero albo dodatni.
        public int Compare(Symbol? x, Symbol? y)
        {
            // Ten sam obiekt (albo oba null)…
            if (ReferenceEquals(x, y))
            {
                // …jest równy.
                return 0;
            }

            // Null jest przed każdym symbolem.
            if (x is null)
            {
                // Zwracamy −1.
                return -1;
            }

            // Każdy symbol jest po null.
            if (y is null)
            {
                // Zwracamy 1.
                return 1;
            }

            // Najpierw: s idzie na koniec (false < true).
            int result = IsLaplace(x).CompareTo(IsLaplace(y));
            // Różnica rozstrzyga…
            if (result != 0)
            {
                // …zwracamy ją.
                return result;
            }

            // Potem ranga litery: G, H, reszta alfabetu, litery greckie.
            result = LetterRank(x.Letter).CompareTo(LetterRank(y.Letter));
            // Różnica rozstrzyga…
            if (result != 0)
            {
                // …zwracamy ją.
                return result;
            }

            // Capital before small for the same letter.
            // Ta sama litera: wielka przed małą.
            result = char.IsLower(x.Letter).CompareTo(char.IsLower(y.Letter));
            // Różnica rozstrzyga…
            if (result != 0)
            {
                // …zwracamy ją.
                return result;
            }

            // Nazwy bez indeksu przed nazwami z indeksem (K < K_p).
            result = (x.Subscript is not null).CompareTo(y.Subscript is not null);
            // Różnica rozstrzyga…
            if (result != 0)
            {
                // …zwracamy ją.
                return result;
            }

            // Numery jak liczby, brak numeru najpierw (K < K2 < K10).
            result = (x.Number ?? -1).CompareTo(y.Number ?? -1);
            // Różnica rozstrzyga…
            if (result != 0)
            {
                // …zwracamy ją.
                return result;
            }

            // Indeksy w porządku „naturalnym” (z2 < z10).
            result = CompareNatural(x.Subscript ?? "", y.Subscript ?? "");
            // Na końcu porównanie nazw znak po znaku, żeby porządek był pełny.
            return result != 0 ? result : string.CompareOrdinal(x.Name, y.Name);
        }

        // Czy to zmienna Laplace’a s.
        private static bool IsLaplace(Symbol symbol) => symbol.Name == "s";

        // G = 0, H = 1, other Latin letters by alphabet, then Greek letters by alphabet.
        // Ranga litery: G = 0, H = 1, inne łacińskie według alfabetu, potem greckie.
        private static int LetterRank(char letter)
        {
            // Mała litera (wielkość nie wpływa na rangę).
            char lower = char.ToLowerInvariant(letter);
            // Wybór rangi wyrażeniem switch.
            return lower switch
            {
                // g → 0.
                'g' => 0,
                // h → 1.
                'h' => 1,
                // Inne litery łacińskie: 2 + pozycja w alfabecie.
                >= 'a' and <= 'z' => 2 + (lower - 'a'),
                // Litery greckie: 100 + pozycja w alfabecie greckim.
                _ => 100 + (lower - 'α'),
            };
        }

        // Runs of digits compare as numbers, other characters as (case-insensitive, then ordinal) text.
        // Porównanie „naturalne”: ciągi cyfr jak liczby, inne znaki jak tekst.
        private static int CompareNatural(string x, string y)
        {
            // Pozycja w pierwszym tekście.
            int i = 0;
            // Pozycja w drugim tekście.
            int j = 0;
            // Dopóki oba teksty mają znaki.
            while (i < x.Length && j < y.Length)
            {
                // W obu miejscach zaczynają się cyfry…
                if (char.IsAsciiDigit(x[i]) && char.IsAsciiDigit(y[j]))
                {
                    // …zapamiętujemy początek liczby w pierwszym…
                    int startX = i;
                    // …i w drugim.
                    int startY = j;
                    // Przechodzimy cyfry pierwszej liczby.
                    while (i < x.Length && char.IsAsciiDigit(x[i]))
                    {
                        // Następny znak.
                        i++;
                    }

                    // Przechodzimy cyfry drugiej liczby.
                    while (j < y.Length && char.IsAsciiDigit(y[j]))
                    {
                        // Następny znak.
                        j++;
                    }

                    // Porównujemy liczby jako wartości.
                    int result = CompareDigitRuns(x.AsSpan(startX, i - startX), y.AsSpan(startY, j - startY));
                    // Różne liczby rozstrzygają…
                    if (result != 0)
                    {
                        // …zwracamy wynik.
                        return result;
                    }
                }
                // W pozostałych przypadkach porównujemy pojedyncze znaki.
                else
                {
                    // Najpierw ranga litery.
                    int result = LetterRank(x[i]).CompareTo(LetterRank(y[j]));
                    // Ta sama ranga…
                    if (result == 0)
                    {
                        // …porównujemy kody znaków.
                        result = x[i].CompareTo(y[j]);
                    }

                    // Różnica rozstrzyga…
                    if (result != 0)
                    {
                        // …zwracamy ją.
                        return result;
                    }

                    // Następny znak pierwszego tekstu.
                    i++;
                    // Następny znak drugiego tekstu.
                    j++;
                }
            }

            // Wspólny początek równy: krótszy tekst jest pierwszy.
            return (x.Length - i).CompareTo(y.Length - j);
        }

        // Porównuje ciągi cyfr jako liczby dowolnej długości (bez zamiany na int).
        private static int CompareDigitRuns(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
        {
            // Usuwamy zera wiodące z pierwszego.
            x = x.TrimStart('0');
            // Usuwamy zera wiodące z drugiego.
            y = y.TrimStart('0');
            // Krótsza liczba jest mniejsza.
            int result = x.Length.CompareTo(y.Length);
            // Przy tej samej długości porównujemy cyfry od lewej.
            return result != 0 ? result : x.SequenceCompareTo(y);
        }
    }
}
