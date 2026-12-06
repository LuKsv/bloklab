using System.Collections.Concurrent;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

namespace BlokLab.Engine.Diagrams;

/// <summary>Parses and resolves block and parameter values in a diagram.</summary>
public static class BlockValues
{
    private static readonly ConcurrentDictionary<string, RationalFunction> Cache = new(StringComparer.Ordinal);

    /// <summary>Parses an expression exactly and reuses the result for identical text.</summary>
    /// <exception cref="FormatException">The expression is invalid.</exception>
    /// <exception cref="DivideByZeroException">The expression divides by zero.</exception>
    public static RationalFunction Parse(string expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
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
    public static IReadOnlyList<Symbol> SymbolsWithoutValues(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        HashSet<string> assigned = diagram.Values.Keys.ToHashSet(StringComparer.Ordinal);
        HashSet<Symbol> missing = [];
        foreach (string expression in diagram.Values.Values.Concat(
                     diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null).Select(block => block.Value!)))
        {
            foreach (Symbol symbol in Parse(expression).Variables)
            {
                if (symbol != Symbol.S && !assigned.Contains(symbol.Name))
                {
                    missing.Add(symbol);
                }
            }
        }

        return missing.Order(SymbolOrder.Comparer).ToArray();
    }

    /// <summary>Parses a block value and substitutes all diagram parameter values simultaneously.</summary>
    /// <exception cref="ArgumentException">The block has no value.</exception>
    public static RationalFunction Resolve(BlockElement block, Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(diagram);
        if (block.Value is null)
        {
            throw new ArgumentException($"Blok „{block.Name}” nie ma przypisanej wartości.", nameof(block));
        }

        return Parse(block.Value).SubstituteAll(ResolveParameters(diagram));
    }

    // Parameters may use other parameters (K = 2*T, T = 3): each one is substituted until only s and unassigned
    // symbols remain.
    private static Dictionary<Symbol, RationalFunction> ResolveParameters(Diagram diagram)
    {
        Dictionary<Symbol, string> expressions = [];
        foreach ((string name, string expression) in diagram.Values)
        {
            if (Symbol.TryCreate(name, out Symbol? symbol, out _))
            {
                expressions.Add(symbol, expression);
            }
        }

        Dictionary<Symbol, RationalFunction> resolved = [];
        List<Symbol> path = [];
        foreach (Symbol symbol in expressions.Keys.Order(SymbolOrder.Comparer))
        {
            _ = ResolveParameter(symbol);
        }

        return resolved;

        RationalFunction ResolveParameter(Symbol symbol)
        {
            if (resolved.TryGetValue(symbol, out RationalFunction? value))
            {
                return value;
            }

            int start = path.IndexOf(symbol);
            if (start >= 0)
            {
                string cycle = string.Join(" → ", path.Skip(start).Append(symbol).Select(item => item.Name));
                throw new FormatException($"Parametry zależą od siebie w kółko ({cycle}). Podaj wartość jednego z nich bez odwołania do pozostałych.");
            }

            path.Add(symbol);
            RationalFunction parsed = Parse(expressions[symbol]);
            Dictionary<Symbol, RationalFunction> inner = parsed.Variables
                .Where(expressions.ContainsKey)
                .ToDictionary(variable => variable, ResolveParameter);
            value = parsed.SubstituteAll(inner);
            path.RemoveAt(path.Count - 1);
            resolved.Add(symbol, value);
            return value;
        }
    }
}
