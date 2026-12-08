using System.Collections.Immutable;
using System.Text.RegularExpressions;
using BlokLab.Engine.Solutions;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Lays out <see cref="RichText"/> (prose, inline and block formulas, references, bold text) for a width, without a
/// window or a device, like the website's <c>RichTextView</c>: words wrap at spaces, a block formula takes its own
/// centred line, a reference is never split and records where it was placed (for highlighting on hover).
/// </summary>
public sealed partial class RichTextLayout
{
    /// <summary>How far prose letters reach above the baseline, in em of the prose font.</summary>
    internal const float ProseAscentEm = 0.78F;

    /// <summary>How far prose letters reach below the baseline, in em of the prose font.</summary>
    internal const float ProseDescentEm = 0.22F;

    /// <summary>Extra space between lines, in em of the prose font (line height 1.5 on the website).</summary>
    internal const float LeadingEm = 0.5F;

    private readonly IMathFont _prose;
    private readonly IMathFont _strong;
    private readonly MathLayout _math;

    /// <summary>A layout measuring prose with <paramref name="prose"/> (bold with <paramref name="strong"/>) and formulas with <paramref name="math"/>.</summary>
    public RichTextLayout(IMathFont prose, IMathFont strong, IMathFont math)
    {
        _prose = prose ?? throw new ArgumentNullException(nameof(prose));
        _strong = strong ?? throw new ArgumentNullException(nameof(strong));
        _math = new MathLayout(math ?? throw new ArgumentNullException(nameof(math)));
    }

    private sealed record Token(string Text, float Width, float TrimmedWidth, float Ascent, float Descent, RichTextStyle Style, int Reference, MathBox? Formula)
    {
        public bool IsSpace => Formula is null && Text.Length > 0 && string.IsNullOrWhiteSpace(Text);
    }

    /// <summary>
    /// Lays out <paramref name="text"/> to at most <paramref name="maxWidth"/> pixels: prose at <paramref name="proseSize"/>,
    /// inline formulas at <paramref name="inlineMathSize"/> and block formulas at <paramref name="blockMathSize"/> pixels per em.
    /// </summary>
    public LaidOutRichText Layout(RichText text, float maxWidth, float proseSize, float inlineMathSize, float blockMathSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(proseSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inlineMathSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(blockMathSize);

        var items = ImmutableArray.CreateBuilder<RichTextItem>();
        var references = new List<(ImmutableArray<string> Ids, string Label, List<RectangleF> Areas)>();
        var line = new List<Token>();
        float y = 0;
        float width = 0;
        float proseAscent = ProseAscentEm * proseSize;
        float proseDescent = ProseDescentEm * proseSize;
        float leading = LeadingEm * proseSize;

        foreach (RichText.Segment segment in text.Segments)
        {
            switch (segment)
            {
                case RichText.TextSegment plain:
                    AddProse(plain.Text, RichTextStyle.Prose);
                    break;
                case RichText.StrongSegment strong:
                    AddProse(strong.Text, RichTextStyle.Strong);
                    break;
                case RichText.ReferenceSegment reference:
                    references.Add((reference.ElementIds, reference.Label, []));
                    Add(Word(reference.Label, RichTextStyle.Reference, references.Count - 1));
                    break;
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    FinishLine();
                    MathBox box = _math.Layout(block.Node, blockMathSize, block: true);
                    float x = Math.Max(0, (maxWidth - box.Width) / 2);
                    float baseline = y + (leading / 2) + box.Ascent;
                    items.Add(new RichTextItem.Formula(box, x, baseline, Block: true));
                    y = baseline + box.Descent + (leading / 2);
                    width = Math.Max(width, x + box.Width);
                    break;
                case RichText.MathSegment inline:
                    MathBox formula = _math.Layout(inline.Node, inlineMathSize);
                    Add(new Token("", formula.Width, formula.Width, formula.Ascent, formula.Descent, RichTextStyle.Prose, -1, formula));
                    break;
                default:
                    throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}.");
            }
        }

        FinishLine();
        return new LaidOutRichText(
            width,
            y,
            items.ToImmutable(),
            [.. references.Select(r => new RichTextReference(r.Ids, r.Label, [.. r.Areas]))]);

        void AddProse(string prose, RichTextStyle style)
        {
            string[] lines = prose.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    FinishLine(force: true);
                }

                foreach (Match piece in Pieces().Matches(lines[i]))
                {
                    Add(Word(piece.Value, style, -1));
                }
            }
        }

        Token Word(string word, RichTextStyle style, int reference)
        {
            IMathFont font = style == RichTextStyle.Strong ? _strong : _prose;
            float full = font.Width(word, proseSize);
            string trimmed = word.TrimEnd();
            float visible = trimmed.Length == word.Length ? full : font.Width(trimmed, proseSize);
            return new Token(word, full, visible, proseAscent, proseDescent, style, reference, null);
        }

        void Add(Token token)
        {
            if (token.IsSpace && line.Count == 0)
            {
                return; // no spaces at the start of a line
            }

            float x = line.Sum(t => t.Width);
            if (line.Count > 0 && !token.IsSpace && x + token.TrimmedWidth > maxWidth)
            {
                FinishLine();
            }

            line.Add(token);
        }

        void FinishLine(bool force = false)
        {
            if (line.Count == 0)
            {
                if (force)
                {
                    y += proseAscent + proseDescent + leading; // an empty line from "\n\n"
                }

                return;
            }

            float ascent = Math.Max(proseAscent, line.Max(t => t.Ascent));
            float descent = Math.Max(proseDescent, line.Max(t => t.Descent));
            float baseline = y + (leading / 2) + ascent;
            float x = 0;
            foreach (Token token in line)
            {
                if (token.Formula is { } box)
                {
                    items.Add(new RichTextItem.Formula(box, x, baseline, Block: false));
                }
                else
                {
                    items.Add(new RichTextItem.Words(token.Text, x, baseline, proseSize, token.Width, token.Style, token.Reference));
                    if (token.Reference >= 0)
                    {
                        references[token.Reference].Areas.Add(new RectangleF(x, baseline - token.Ascent, token.TrimmedWidth, token.Ascent + token.Descent));
                    }
                }

                x += token.Width;
            }

            // The trailing space of the last word does not count towards the width.
            width = Math.Max(width, x - line[^1].Width + line[^1].TrimmedWidth);
            y = baseline + descent + (leading / 2);
            line.Clear();
        }
    }

    // A word with the spaces after it, or spaces alone (at the start of a segment).
    [GeneratedRegex(@"\S+\s*|\s+")]
    private static partial Regex Pieces();
}
