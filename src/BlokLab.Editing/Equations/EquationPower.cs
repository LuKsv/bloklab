// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>An exponent raised after the element before it: <c>t²</c>, <c>e^(−2t)</c>, <c>ω²</c>.</summary>
// Węzeł potęgi (wykładnik u góry); dziedziczy po EquationNode.
public sealed class EquationPower : EquationNode
{
    /// <summary>An empty exponent.</summary>
    // Konstruktor: pusty wykładnik.
    public EquationPower() => Exponent = new EquationRow(this);

    /// <summary>The row of the exponent.</summary>
    // Wykładnik.
    public EquationRow Exponent { get; }

    /// <inheritdoc/>
    // Jedyny wiersz: wykładnik.
    public override IReadOnlyList<EquationRow> Rows => [Exponent];

    // „^(” and „)” belong to the power, the rest to the exponent.
    internal override void MapText(List<EquationCaret> map, EquationCaret self)
    {
        // Daszek.
        map.Add(self);
        // Nawias.
        map.Add(self);
        // Wykładnik.
        Exponent.MapText(map);
        // Nawias zamykający.
        map.Add(self);
    }

    /// <inheritdoc/>
    // Zwykły tekst.
    public override void WritePlain(StringBuilder text)
    {
        // Budowniczy nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Tekst wykładnika.
        string exponent = Exponent.PlainText();
        // ^wykładnik, złożony w nawiasie.
        text.Append('^').Append(EquationRow.IsSimple(exponent) ? exponent : "(" + exponent + ")");
    }

    /// <inheritdoc/>
    // Tekst dla parsera.
    public override void WriteText(StringBuilder text)
    {
        // Budowniczy nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Zawsze „^(”.
        text.Append("^(");
        // Wykładnik.
        Exponent.WriteText(text);
        // Nawias zamykający.
        text.Append(')');
    }
}
