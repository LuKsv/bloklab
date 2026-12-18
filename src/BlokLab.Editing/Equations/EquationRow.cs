using System.Text;

namespace BlokLab.Editing.Equations;

/// <summary>A row of elements: the whole equation, a numerator, a denominator or an exponent.</summary>
public sealed class EquationRow
{
    private readonly List<EquationNode> _items = [];

    /// <summary>A row inside <paramref name="owner"/> (null for the whole equation).</summary>
    public EquationRow(EquationNode? owner) => Owner = owner;

    /// <summary>The element this row belongs to (a fraction or a power); null for the whole equation.</summary>
    public EquationNode? Owner { get; }

    /// <summary>The elements in order.</summary>
    public IReadOnlyList<EquationNode> Items => _items;

    /// <summary>How deep the row is (0 for the whole equation, 1 in a fraction, …).</summary>
    public int Depth => Owner?.Parent is { } parent ? parent.Depth + 1 : 0;

    /// <summary>Puts <paramref name="node"/> at <paramref name="index"/>.</summary>
    public void Insert(int index, EquationNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        _items.Insert(index, node);
        node.Parent = this;
    }

    /// <summary>Takes out the element at <paramref name="index"/>.</summary>
    public EquationNode RemoveAt(int index)
    {
        EquationNode node = _items[index];
        _items.RemoveAt(index);
        node.Parent = null;
        return node;
    }

    /// <summary>The position of <paramref name="node"/> in the row, −1 when it is not there.</summary>
    public int IndexOf(EquationNode node) => _items.IndexOf(node);

    /// <summary>Removes every element.</summary>
    public void Clear()
    {
        foreach (EquationNode node in _items)
        {
            node.Parent = null;
        }

        _items.Clear();
    }

    // The place of every character of the text of the row (see EquationNode.MapText).
    internal void MapText(List<EquationCaret> map)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            _items[i].MapText(map, new EquationCaret(this, i));
        }
    }

    /// <summary>The row as on paper (see <see cref="EquationNode.WritePlain"/>).</summary>
    public string PlainText()
    {
        var text = new StringBuilder();
        foreach (EquationNode node in _items)
        {
            node.WritePlain(text);
        }

        return text.ToString();
    }

    // A number, a single name or a number with a name and a power (2, s, 10, s^2): written without parentheses.
    internal static bool IsSimple(string text) =>
        text.Length > 0 && (text.All(c => char.IsAsciiDigit(c) || c == '.') || (text.Length == 1 && char.IsLetter(text[0])) || System.Text.RegularExpressions.Regex.IsMatch(text, @"^\p{L}\^\d+$"));

    /// <summary>The row in the notation of the parser.</summary>
    public void WriteText(StringBuilder text)
    {
        foreach (EquationNode node in _items)
        {
            node.WriteText(text);
        }
    }
}
