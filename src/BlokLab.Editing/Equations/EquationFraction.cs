// Biblioteki: StringBuilder.
using System.Text;
using System.Text.RegularExpressions;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>A fraction with the bar: the numerator on top, the denominator below.</summary>
// Węzeł ułamka (licznik i mianownik); dziedziczy po EquationNode (polimorfizm: własne WriteText).
public sealed partial class EquationFraction : EquationNode
{
    /// <summary>An empty fraction.</summary>
    // Konstruktor: dwa puste wiersze.
    public EquationFraction()
    {
        // Licznik.
        Numerator = new EquationRow(this);
        // Mianownik.
        Denominator = new EquationRow(this);
    }

    /// <summary>The row above the bar.</summary>
    // Licznik.
    public EquationRow Numerator { get; }

    /// <summary>The row below the bar.</summary>
    // Mianownik.
    public EquationRow Denominator { get; }

    /// <inheritdoc/>
    // Wiersze: licznik i mianownik.
    public override IReadOnlyList<EquationRow> Rows => [Numerator, Denominator];

    /// <summary>Writes <c>(a)/(b)</c>; a derivative in the Leibniz notation stays <c>dx/dt</c>, <c>d^(2)x/dt^(2)</c>, <c>d/dt</c>.</summary>
    // Tekst dla parsera: (licznik)/(mianownik), pochodna Leibniza bez nawiasów.
    public override void WriteText(StringBuilder text)
    {
        // Budowniczy nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Tekst licznika.
        var top = new StringBuilder();
        // Piszemy licznik.
        Numerator.WriteText(top);
        // Tekst mianownika.
        var bottom = new StringBuilder();
        // Piszemy mianownik.
        Denominator.WriteText(bottom);
        // Licznik bez spacji.
        string numerator = top.ToString().Trim();
        // Mianownik bez spacji.
        string denominator = bottom.ToString().Trim();
        // Zapis pochodnej d/dt…
        if (LeibnizTop().IsMatch(numerator) && LeibnizBottom().IsMatch(denominator))
        {
            // …bez nawiasów…
            text.Append(numerator).Append('/').Append(denominator);
            // …koniec.
            return;
        }

        // Zwykły ułamek w nawiasach.
        text.Append('(').Append(top).Append(")/(").Append(bottom).Append(')');
    }

    /// <inheritdoc/>
    // Zwykły tekst (do schowka).
    public override void WritePlain(StringBuilder text)
    {
        // Budowniczy nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Tekst dla parsera.
        var written = new StringBuilder();
        // Piszemy.
        WriteText(written);
        // Pochodna (bez nawiasu na początku)…
        if (written.Length > 0 && written[0] != '(')
        {
            // dx/dt stays as it is.
            text.Append(written);
            // …koniec.
            return;
        }

        // Licznik.
        string numerator = Numerator.PlainText().Trim();
        // Mianownik.
        string denominator = Denominator.PlainText().Trim();
        // Nawiasy tylko przy złożonych częściach.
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
        // Tekst ułamka.
        var text = new StringBuilder();
        // Piszemy.
        WriteText(text);
        // Bez nawiasu…
        if (text.Length == 0 || text[0] != '(')
        {
            // …każdy znak wskazuje cały ułamek…
            map.AddRange(Enumerable.Repeat(self, text.Length));
            // …koniec.
            return;
        }

        // Nawias „(”.
        map.Add(self);
        // Licznik.
        Numerator.MapText(map);
        // Znaki „)/(”.
        map.AddRange([self, self, self]);
        // Mianownik.
        Denominator.MapText(map);
        // Nawias „)”.
        map.Add(self);
    }

    // Wyrażenie regularne: licznik pochodnej (d, dⁿx).
    [GeneratedRegex(@"^d(\^\(\d+\)|\^\d+|\d+)?\p{L}?$")]
    private static partial Regex LeibnizTop();

    // Wyrażenie regularne: mianownik pochodnej (dt, dtⁿ).
    [GeneratedRegex(@"^dt(\^\(\d+\)|\^\d+|\d+)?$")]
    private static partial Regex LeibnizBottom();
}
