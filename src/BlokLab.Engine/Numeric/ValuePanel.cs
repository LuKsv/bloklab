using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// Model of the value panel: every symbol that wants a value (blocks and parameters used in values), the text
/// typed for it, whether the text is valid, and which symbols stay symbols in the result (docs/MATH.md §11).
/// </summary>
public sealed class ValuePanel
{
    private ValuePanel(IReadOnlyList<ValueEntry> entries) => Entries = entries;

    /// <summary>Rows sorted blocks first, then parameters, each group by name.</summary>
    public IReadOnlyList<ValueEntry> Entries { get; }

    /// <summary>Symbols that will stay in the result because they have no valid value.</summary>
    public IReadOnlyList<ValueEntry> Remaining => [.. Entries.Where(entry => entry.StaysSymbolic)];

    /// <summary>The row of the symbol, or null.</summary>
    public ValueEntry? Find(string name) => Entries.FirstOrDefault(entry => entry.Name == name);

    /// <summary>Builds the panel of a diagram.</summary>
    public static ValuePanel Of(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        Dictionary<string, string> texts = new(StringComparer.Ordinal);
        HashSet<string> blocks = new(StringComparer.Ordinal);
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>())
        {
            blocks.Add(block.Name);
            if (block.Value is not null)
            {
                texts[block.Name] = block.Value;
            }
        }

        foreach ((string name, string text) in diagram.Values)
        {
            texts[name] = text;
        }

        HashSet<string> names = new(blocks, StringComparer.Ordinal);
        foreach (string name in texts.Keys)
        {
            names.Add(name);
        }

        foreach (string text in texts.Values)
        {
            foreach (Symbol symbol in ParseOrEmpty(text))
            {
                names.Add(symbol.Name);
            }
        }

        List<ValueEntry> entries = [];
        foreach (string name in names.OrderBy(n => blocks.Contains(n) ? 0 : 1).ThenBy(n => n, StringComparer.Ordinal))
        {
            string text = texts.GetValueOrDefault(name, string.Empty);
            entries.Add(new ValueEntry(name, blocks.Contains(name) ? ValueKind.Block : ValueKind.Parameter, text, Validate(diagram, name, text)));
        }

        return new ValuePanel(entries);
    }

    /// <summary>
    /// The diagram with the value of <paramref name="name"/> set to <paramref name="text"/>; empty text removes the value.
    /// Blocks keep their value on the block, a parameter (or a block already valued as a parameter) in the parameter list.
    /// </summary>
    public static Diagram SetText(Diagram diagram, string name, string text)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(text);
        string trimmed = text.Trim();
        string? value = trimmed.Length == 0 ? null : trimmed;
        bool isBlock = diagram.Elements.OfType<BlockElement>().Any(block => block.Name == name);
        if (!isBlock || diagram.Values.ContainsKey(name))
        {
            return value is null ? diagram.WithoutValue(name) : diagram.WithValue(name, value);
        }

        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Name == name))
        {
            diagram = diagram.ReplaceElement(block with { Value = value });
        }

        return diagram;
    }

    private static string? Validate(Diagram diagram, string name, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            RationalFunction value = BlockValues.Parse(text);
            if (value.Variables.Contains(new Symbol(name)))
            {
                return $"Wartość „{name}” odwołuje się do samej siebie. Wpisz liczbę albo wyrażenie bez „{name}”.";
            }

            BlockElement? block = diagram.Elements.OfType<BlockElement>().FirstOrDefault(b => b.Name == name);
            if (block is not null)
            {
                _ = BlockValues.Resolve(block with { Value = text }, diagram);
            }

            return null;
        }
        catch (FormatException exception)
        {
            return exception.Message;
        }
        catch (DivideByZeroException)
        {
            return "Wartość zawiera dzielenie przez zero.";
        }
    }

    private static IEnumerable<Symbol> ParseOrEmpty(string text)
    {
        try
        {
            return BlockValues.Parse(text).Variables.Where(symbol => symbol != Symbol.S);
        }
        catch (Exception exception) when (exception is FormatException or DivideByZeroException)
        {
            return [];
        }
    }
}
