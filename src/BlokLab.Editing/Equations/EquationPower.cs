using System.Text;

namespace BlokLab.Editing.Equations;

/// <summary>An exponent raised after the element before it: <c>t²</c>, <c>e^(−2t)</c>, <c>ω²</c>.</summary>
public sealed class EquationPower : EquationNode
{
    /// <summary>An empty exponent.</summary>
    public EquationPower() => Exponent = new EquationRow(this);

    /// <summary>The row of the exponent.</summary>
    public EquationRow Exponent { get; }

    /// <inheritdoc/>
    public override IReadOnlyList<EquationRow> Rows => [Exponent];

    // „^(” and „)” belong to the power, the rest to the exponent.
    internal override void MapText(List<EquationCaret> map, EquationCaret self)
    {
        map.Add(self);
        map.Add(self);
        Exponent.MapText(map);
        map.Add(self);
    }

    /// <inheritdoc/>
    public override void WritePlain(StringBuilder text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string exponent = Exponent.PlainText();
        text.Append('^').Append(EquationRow.IsSimple(exponent) ? exponent : "(" + exponent + ")");
    }

    /// <inheritdoc/>
    public override void WriteText(StringBuilder text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text.Append("^(");
        Exponent.WriteText(text);
        text.Append(')');
    }
}
