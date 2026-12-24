// Biblioteki: kolekcje niezmienne, wyrażenia regularne; potem rozwiązania.
using System.Collections.Immutable;
using System.Text.RegularExpressions;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Lays out <see cref="RichText"/> (prose, inline and block formulas, references, bold text) for a width, without a
/// window or a device, like the website's <c>RichTextView</c>: words wrap at spaces, a block formula takes its own
/// centred line, a reference is never split and records where it was placed (for highlighting on hover).
/// </summary>
// Układa tekst z wzorami w linie (klasa częściowa: wyrażenie regularne z generatora).
public sealed partial class RichTextLayout
{
    /// <summary>How far prose letters reach above the baseline, in em of the prose font.</summary>
    // Wysokość tekstu nad linią bazową (część rozmiaru).
    internal const float ProseAscentEm = 0.78F;

    /// <summary>How far prose letters reach below the baseline, in em of the prose font.</summary>
    // Wysokość tekstu pod linią bazową.
    internal const float ProseDescentEm = 0.22F;

    /// <summary>Extra space between lines, in em of the prose font (line height 1.5 on the website).</summary>
    // Odstęp między liniami.
    internal const float LeadingEm = 0.5F;

    // Czcionka zwykła.
    private readonly IMathFont _prose;
    // Czcionka pogrubiona.
    private readonly IMathFont _strong;
    // Układanie wzorów.
    private readonly MathLayout _math;

    /// <summary>A layout measuring prose with <paramref name="prose"/> (bold with <paramref name="strong"/>) and formulas with <paramref name="math"/>.</summary>
    // Konstruktor z czcionkami.
    public RichTextLayout(IMathFont prose, IMathFont strong, IMathFont math)
    {
        // Czcionka nie może być null.
        _prose = prose ?? throw new ArgumentNullException(nameof(prose));
        // Czcionka nie może być null.
        _strong = strong ?? throw new ArgumentNullException(nameof(strong));
        // Układanie wzorów (czcionka nie może być null).
        _math = new MathLayout(math ?? throw new ArgumentNullException(nameof(math)));
    }

    // Kawałek linii: słowo, spacja albo wzór.
    private sealed record Token(string Text, float Width, float TrimmedWidth, float Ascent, float Descent, RichTextStyle Style, int Reference, MathBox? Formula)
    {
        // Czy to spacja.
        public bool IsSpace => Formula is null && Text.Length > 0 && string.IsNullOrWhiteSpace(Text);
    }

    /// <summary>
    /// Lays out <paramref name="text"/> to at most <paramref name="maxWidth"/> pixels: prose at <paramref name="proseSize"/>,
    /// inline formulas at <paramref name="inlineMathSize"/> and block formulas at <paramref name="blockMathSize"/> pixels per em.
    /// </summary>
    // Układa tekst w podanej szerokości.
    public LaidOutRichText Layout(RichText text, float maxWidth, float proseSize, float inlineMathSize, float blockMathSize)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Szerokość dodatnia.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxWidth);
        // Rozmiar dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(proseSize);
        // Rozmiar dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inlineMathSize);
        // Rozmiar dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(blockMathSize);

        // Elementy wyniku.
        var items = ImmutableArray.CreateBuilder<RichTextItem>();
        // Odwołania.
        var references = new List<(ImmutableArray<string> Ids, string Label, List<RectangleF> Areas)>();
        // Bieżąca linia.
        var line = new List<Token>();
        // Góra linii.
        float y = 0;
        // Szerokość.
        float width = 0;
        // Wysokość nad linią bazową.
        float proseAscent = ProseAscentEm * proseSize;
        // Wysokość pod linią bazową.
        float proseDescent = ProseDescentEm * proseSize;
        // Odstęp.
        float leading = LeadingEm * proseSize;

        // Dla każdego kawałka tekstu…
        foreach (RichText.Segment segment in text.Segments)
        {
            // …według rodzaju…
            switch (segment)
            {
                // …zwykły…
                case RichText.TextSegment plain:
                    // …dodajemy…
                    AddProse(plain.Text, RichTextStyle.Prose);
                    // …koniec.
                    break;
                // Pogrubiony…
                case RichText.StrongSegment strong:
                    // …dodajemy…
                    AddProse(strong.Text, RichTextStyle.Strong);
                    // …koniec.
                    break;
                // Odwołanie…
                case RichText.ReferenceSegment reference:
                    // …zapamiętujemy…
                    references.Add((reference.ElementIds, reference.Label, []));
                    // …dodajemy słowo…
                    Add(Word(reference.Label, RichTextStyle.Reference, references.Count - 1));
                    // …koniec.
                    break;
                // Wzór wyświetlany…
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    // …kończymy linię…
                    FinishLine();
                    // …układamy wzór…
                    MathBox box = _math.Layout(block.Node, blockMathSize, block: true);
                    // …na środku…
                    float x = Math.Max(0, (maxWidth - box.Width) / 2);
                    // …linia bazowa…
                    float baseline = y + (leading / 2) + box.Ascent;
                    // …dodajemy…
                    items.Add(new RichTextItem.Formula(box, x, baseline, Block: true));
                    // …pod wzorem…
                    y = baseline + box.Descent + (leading / 2);
                    // …szerokość…
                    width = Math.Max(width, x + box.Width);
                    // …koniec.
                    break;
                // Wzór w linii…
                case RichText.MathSegment inline:
                    // …układamy…
                    MathBox formula = _math.Layout(inline.Node, inlineMathSize);
                    // …dodajemy jako kawałek…
                    Add(new Token("", formula.Width, formula.Width, formula.Ascent, formula.Descent, RichTextStyle.Prose, -1, formula));
                    // …koniec.
                    break;
                // Nieznany…
                default:
                    // …błąd programu.
                    throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}.");
            }
        }

        // Kończymy ostatnią linię.
        FinishLine();
        // Wynik.
        return new LaidOutRichText(
            width,
            y,
            items.ToImmutable(),
            [.. references.Select(r => new RichTextReference(r.Ids, r.Label, [.. r.Areas]))]);

        // Dodaje zwykły tekst.
        void AddProse(string prose, RichTextStyle style)
        {
            // Linie.
            string[] lines = prose.Split('\n');
            // Dla każdej linii…
            for (int i = 0; i < lines.Length; i++)
            {
                // …następna…
                if (i > 0)
                {
                    // …nowa linia…
                    FinishLine(force: true);
                }

                // …dla każdego słowa…
                foreach (Match piece in Pieces().Matches(lines[i]))
                {
                    // …dodajemy.
                    Add(Word(piece.Value, style, -1));
                }
            }
        }

        // Mierzy słowo.
        Token Word(string word, RichTextStyle style, int reference)
        {
            // Czcionka.
            IMathFont font = style == RichTextStyle.Strong ? _strong : _prose;
            // Pełna szerokość.
            float full = font.Width(word, proseSize);
            // Bez spacji na końcu.
            string trimmed = word.TrimEnd();
            // Widoczna szerokość.
            float visible = trimmed.Length == word.Length ? full : font.Width(trimmed, proseSize);
            // Kawałek.
            return new Token(word, full, visible, proseAscent, proseDescent, style, reference, null);
        }

        // Dodaje kawałek do linii.
        void Add(Token token)
        {
            // Spacja na początku linii…
            if (token.IsSpace && line.Count == 0)
            {
                return; // no spaces at the start of a line
            }

            // Szerokość linii.
            float x = line.Sum(t => t.Width);
            // Słowo się nie mieści…
            if (line.Count > 0 && !token.IsSpace && x + token.TrimmedWidth > maxWidth)
            {
                // …nowa linia.
                FinishLine();
            }

            // Dodajemy.
            line.Add(token);
        }

        // Kończy linię.
        void FinishLine(bool force = false)
        {
            // Pusta linia…
            if (line.Count == 0)
            {
                // …wymuszona…
                if (force)
                {
                    y += proseAscent + proseDescent + leading; // an empty line from "\n\n"
                }

                // …koniec.
                return;
            }

            // Wysokość nad linią bazową.
            float ascent = Math.Max(proseAscent, line.Max(t => t.Ascent));
            // Wysokość pod linią bazową.
            float descent = Math.Max(proseDescent, line.Max(t => t.Descent));
            // Linia bazowa.
            float baseline = y + (leading / 2) + ascent;
            // X.
            float x = 0;
            // Dla każdego kawałka…
            foreach (Token token in line)
            {
                // …wzór…
                if (token.Formula is { } box)
                {
                    // …dodajemy wzór…
                    items.Add(new RichTextItem.Formula(box, x, baseline, Block: false));
                }
                // …inaczej…
                else
                {
                    // …dodajemy słowa…
                    items.Add(new RichTextItem.Words(token.Text, x, baseline, proseSize, token.Width, token.Style, token.Reference));
                    // …odwołanie…
                    if (token.Reference >= 0)
                    {
                        // …zapamiętujemy obszar.
                        references[token.Reference].Areas.Add(new RectangleF(x, baseline - token.Ascent, token.TrimmedWidth, token.Ascent + token.Descent));
                    }
                }

                // Następny X.
                x += token.Width;
            }

            // The trailing space of the last word does not count towards the width.
            width = Math.Max(width, x - line[^1].Width + line[^1].TrimmedWidth);
            // Następna linia.
            y = baseline + descent + (leading / 2);
            // Czyścimy linię.
            line.Clear();
        }
    }

    // A word with the spaces after it, or spaces alone (at the start of a segment).
    // Atrybut: wyrażenie regularne z generatora (słowo ze spacjami albo same spacje).
    [GeneratedRegex(@"\S+\s*|\s+")]
    private static partial Regex Pieces();
}
