// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>A row of elements: the whole equation, a numerator, a denominator or an exponent.</summary>
// Wiersz wzoru: lista węzłów (np. licznik ułamka).
public sealed class EquationRow
{
    // Węzły wiersza (prywatne: zmiana tylko przez metody).
    private readonly List<EquationNode> _items = [];

    /// <summary>A row inside <paramref name="owner"/> (null for the whole equation).</summary>
    // Konstruktor z właścicielem (null dla głównego wiersza).
    public EquationRow(EquationNode? owner) => Owner = owner;

    /// <summary>The element this row belongs to (a fraction or a power); null for the whole equation.</summary>
    // Węzeł-właściciel albo null.
    public EquationNode? Owner { get; }

    /// <summary>The elements in order.</summary>
    // Węzły tylko do odczytu.
    public IReadOnlyList<EquationNode> Items => _items;

    /// <summary>How deep the row is (0 for the whole equation, 1 in a fraction, …).</summary>
    // Głębokość zagnieżdżenia.
    public int Depth => Owner?.Parent is { } parent ? parent.Depth + 1 : 0;

    /// <summary>Puts <paramref name="node"/> at <paramref name="index"/>.</summary>
    // Wstawia węzeł.
    public void Insert(int index, EquationNode node)
    {
        // Węzeł nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Wstawiamy.
        _items.Insert(index, node);
        // Węzeł zna swój wiersz.
        node.Parent = this;
    }

    /// <summary>Takes out the element at <paramref name="index"/>.</summary>
    // Usuwa węzeł.
    public EquationNode RemoveAt(int index)
    {
        // Węzeł.
        EquationNode node = _items[index];
        // Usuwamy.
        _items.RemoveAt(index);
        // Węzeł nie ma już wiersza.
        node.Parent = null;
        // Zwracamy go.
        return node;
    }

    /// <summary>The position of <paramref name="node"/> in the row, −1 when it is not there.</summary>
    // Pozycja węzła.
    public int IndexOf(EquationNode node) => _items.IndexOf(node);

    /// <summary>Removes every element.</summary>
    // Czyści wiersz.
    public void Clear()
    {
        // Każdy węzeł…
        foreach (EquationNode node in _items)
        {
            // …traci wiersz.
            node.Parent = null;
        }

        // Czyścimy listę.
        _items.Clear();
    }

    // The place of every character of the text of the row (see EquationNode.MapText).
    internal void MapText(List<EquationCaret> map)
    {
        // Dla każdego węzła…
        for (int i = 0; i < _items.Count; i++)
        {
            // …jego mapa.
            _items[i].MapText(map, new EquationCaret(this, i));
        }
    }

    /// <summary>The row as on paper (see <see cref="EquationNode.WritePlain"/>).</summary>
    // Zwykły tekst wiersza.
    public string PlainText()
    {
        // Budowniczy.
        var text = new StringBuilder();
        // Każdy węzeł…
        foreach (EquationNode node in _items)
        {
            // …dopisuje swój tekst.
            node.WritePlain(text);
        }

        // Gotowy tekst.
        return text.ToString();
    }

    // A number, a single name or a number with a name and a power (2, s, 10, s^2): written without parentheses.
    internal static bool IsSimple(string text) =>
        text.Length > 0 && (text.All(c => char.IsAsciiDigit(c) || c == '.') || (text.Length == 1 && char.IsLetter(text[0])) || System.Text.RegularExpressions.Regex.IsMatch(text, @"^\p{L}\^\d+$"));

    /// <summary>The row in the notation of the parser.</summary>
    // Tekst dla parsera.
    public void WriteText(StringBuilder text)
    {
        // Każdy węzeł…
        foreach (EquationNode node in _items)
        {
            // …dopisuje swój tekst.
            node.WriteText(text);
        }
    }
}
