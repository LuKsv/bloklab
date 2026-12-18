using System.Text;
using System.Text.RegularExpressions;

namespace BlokLab.Editing.Equations;

/// <summary>A fraction with the bar: the numerator on top, the denominator below.</summary>
public sealed partial class EquationFraction : EquationNode
{
    /// <summary>An empty fraction.</summary>
    public EquationFraction()
    {
        Numerator = new EquationRow(this);
        Denominator = new EquationRow(this);
    }

    /// <summary>The row above the bar.</summary>
    public EquationRow Numerator { get; }

    /// <summary>The row below the bar.</summary>
    public EquationRow Denominator { get; }

    /// <inheritdoc/>
    public override IReadOnlyList<EquationRow> Rows => [Numerator, Denominator];

    /// <summary>Writes <c>(a)/(b)</c>; a derivative in the Leibniz notation stays <c>dx/dt</c>, <c>d^(2)x/dt^(2)</c>, <c>d/dt</c>.</summary>
    public override void WriteText(StringBuilder text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var top = new StringBuilder();
        Numerator.WriteText(top);
        var bottom = new StringBuilder();
        Denominator.WriteText(bottom);
        string numerator = top.ToString().Trim();
        string denominator = bottom.ToString().Trim();
        if (LeibnizTop().IsMatch(numerator) && LeibnizBottom().IsMatch(denominator))
        {
            text.Append(numerator).Append('/').Append(denominator);
            return;
        }

        text.Append('(').Append(top).Append(")/(").Append(bottom).Append(')');
    }

    /// <inheritdoc/>
    public override void WritePlain(StringBuilder text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var written = new StringBuilder();
        WriteText(written);
        if (written.Length > 0 && written[0] != '(')
        {
            // dx/dt stays as it is.
            text.Append(written);
            return;
        }

        string numerator = Numerator.PlainText().Trim();
        string denominator = Denominator.PlainText().Trim();
        text.Append(SimpleNumerator().IsMatch(numerator) ? numerator : "(" + numerator + ")")
            .Append('/')
            .Append(EquationRow.IsSimple(denominator) ? denominator : "(" + denominator + ")");
    }

    // 2x, x', 3t^2: what can stand before „/” without parentheses (read back as the numerator).
    [GeneratedRegex(@"^[\p{L}\p{N}.'′^_]+$")]
    private static partial Regex SimpleNumerator();

    // „(”, „)/(” and „)” belong to the fraction; a Leibniz derivative (dx/dt) is one element as a whole.
    internal override void MapText(List<EquationCaret> map, EquationCaret self)
    {
        var text = new StringBuilder();
        WriteText(text);
        if (text.Length == 0 || text[0] != '(')
        {
            map.AddRange(Enumerable.Repeat(self, text.Length));
            return;
        }

        map.Add(self);
        Numerator.MapText(map);
        map.AddRange([self, self, self]);
        Denominator.MapText(map);
        map.Add(self);
    }

    [GeneratedRegex(@"^d(\^\(\d+\)|\^\d+|\d+)?\p{L}?$")]
    private static partial Regex LeibnizTop();

    [GeneratedRegex(@"^dt(\^\(\d+\)|\^\d+|\d+)?$")]
    private static partial Regex LeibnizBottom();
}
