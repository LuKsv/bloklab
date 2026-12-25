// Słownik bezpieczny dla wątków; potem przestrzenie nazw algebry.
using System.Collections.Concurrent;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Parses and resolves block and parameter values in a diagram.</summary>
// Wartości bloków: czytanie wzorów i podstawianie parametrów; klasa statyczna.
public static class BlockValues
{
    // Pamięć przeczytanych wzorów.
    private static readonly ConcurrentDictionary<string, RationalFunction> Cache = new(StringComparer.Ordinal);

    /// <summary>Parses an expression exactly and reuses the result for identical text.</summary>
    /// <exception cref="FormatException">The expression is invalid.</exception>
    /// <exception cref="DivideByZeroException">The expression divides by zero.</exception>
    // Czyta wzór bloku (z pamięci, gdy był już czytany).
    public static RationalFunction Parse(string expression)
    {
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(expression);
        // Czytamy i zapamiętujemy: błąd składni albo dzielenie przez zero daje FormatException.
        return Cache.GetOrAdd(expression, static text =>
        {
            ParseResult result = ExprParser.Parse(text);
            if (!result.IsSuccess)
            {
                throw new FormatException(string.Join(" ", result.Errors.Select(error => error.Message)));
            }

            try
            {
                return result.Value.ToRationalFunction();
            }
            catch (DivideByZeroException exception)
            {
                throw new FormatException("Wartość zawiera dzielenie przez zero.", exception);
            }
        });
    }

    /// <summary>Returns symbols referenced by block or parameter expressions that have no assigned value.</summary>
    // Symbole bez przypisanej wartości (poza s).
    public static IReadOnlyList<Symbol> SymbolsWithoutValues(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Nazwy z wartościami.
        HashSet<string> assigned = diagram.Values.Keys.ToHashSet(StringComparer.Ordinal);
        // Brakujące.
        HashSet<Symbol> missing = [];
        // Dla każdego wzoru (parametry i bloki)…
        foreach (string expression in diagram.Values.Values.Concat(
                     diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null).Select(block => block.Value!)))
        {
            // …dla każdego symbolu…
            foreach (Symbol symbol in Parse(expression).Variables)
            {
                // …nie s i bez wartości…
                if (symbol != Symbol.S && !assigned.Contains(symbol.Name))
                {
                    // …brakuje.
                    missing.Add(symbol);
                }
            }
        }

        // Posortowane.
        return missing.Order(SymbolOrder.Comparer).ToArray();
    }

    /// <summary>Parses a block value and substitutes all diagram parameter values simultaneously.</summary>
    /// <exception cref="ArgumentException">The block has no value.</exception>
    // Transmitancja bloku po podstawieniu parametrów.
    public static RationalFunction Resolve(BlockElement block, Diagram diagram)
    {
        // Blok nie może być null.
        ArgumentNullException.ThrowIfNull(block);
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Blok bez wartości…
        if (block.Value is null)
        {
            // …błąd z komunikatem.
            throw new ArgumentException($"Blok „{block.Name}” nie ma przypisanej wartości.", nameof(block));
        }

        // Wzór z podstawionymi parametrami.
        return Parse(block.Value).SubstituteAll(ResolveParameters(diagram));
    }

    // Parameters may use other parameters (K = 2*T, T = 3): each one is substituted until only s and unassigned
    // symbols remain.
    private static Dictionary<Symbol, RationalFunction> ResolveParameters(Diagram diagram)
    {
        // Wzory parametrów.
        Dictionary<Symbol, string> expressions = [];
        // Dla każdej wartości…
        foreach ((string name, string expression) in diagram.Values)
        {
            // …poprawna nazwa symbolu…
            if (Symbol.TryCreate(name, out Symbol? symbol, out _))
            {
                // …zapamiętujemy.
                expressions.Add(symbol, expression);
            }
        }

        // Gotowe wartości.
        Dictionary<Symbol, RationalFunction> resolved = [];
        // Ścieżka (do wykrywania cykli).
        List<Symbol> path = [];
        // Dla każdego parametru w stałej kolejności…
        foreach (Symbol symbol in expressions.Keys.Order(SymbolOrder.Comparer))
        {
            // …obliczamy.
            _ = ResolveParameter(symbol);
        }

        // Wynik.
        return resolved;

        // Funkcja lokalna: wartość jednego parametru (rekurencyjnie).
        RationalFunction ResolveParameter(Symbol symbol)
        {
            // Już obliczony…
            if (resolved.TryGetValue(symbol, out RationalFunction? value))
            {
                // …zwracamy.
                return value;
            }

            // Czy jest już na ścieżce.
            int start = path.IndexOf(symbol);
            // Jest: cykl…
            if (start >= 0)
            {
                // …opis cyklu…
                string cycle = string.Join(" → ", path.Skip(start).Append(symbol).Select(item => item.Name));
                // …błąd z komunikatem.
                throw new FormatException($"Parametry zależą od siebie w kółko ({cycle}). Podaj wartość jednego z nich bez odwołania do pozostałych.");
            }

            // Na ścieżkę.
            path.Add(symbol);
            // Wzór.
            RationalFunction parsed = Parse(expressions[symbol]);
            // Wartości parametrów użytych we wzorze.
            Dictionary<Symbol, RationalFunction> inner = parsed.Variables
                .Where(expressions.ContainsKey)
                .ToDictionary(variable => variable, ResolveParameter);
            // Podstawiamy.
            value = parsed.SubstituteAll(inner);
            // Ze ścieżki.
            path.RemoveAt(path.Count - 1);
            // Zapamiętujemy.
            resolved.Add(symbol, value);
            // Wynik.
            return value;
        }
    }
}
