using System.Collections.Immutable;
using System.Globalization;
using System.Xml.Linq;
using BlokLab.Algebra.Display;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Lays out a <see cref="MathNode"/> as boxes, without a window or a device (docs/UX.md §9.2: formulas as on the website).
/// The input is the same MathML the website shows (<see cref="MathMLFormatter.ToElement"/>), so parentheses, signs,
/// multiplication dots and the decimal comma are identical by construction; this class only places them, following
/// MathML Core: fractions on the math axis, smaller scripts, operator spacing from the operator dictionary,
/// parentheses stretched to their content, single letters in math italic.
/// </summary>
public sealed class MathLayout(IMathFont font)
{
    // Font metrics in em, close to Cambria Math (OpenType MATH table) and the browsers' defaults.
    internal const float AscentEm = 0.75F;
    internal const float DescentEm = 0.25F;
    internal const float AxisEm = 0.25F;
    internal const float RuleEm = 0.066F;
    internal const float ScriptScale = 0.73F;
    internal const float ScriptScriptScale = 0.60F;
    internal const float MinimumSize = 6F;
    private const float FractionGapDisplayEm = 0.2F;
    private const float FractionGapEm = 0.12F;
    private const float FractionPaddingEm = 0.1F;
    private const float SubShiftEm = 0.22F;
    private const float SupShiftEm = 0.38F;
    private const float SupDropEm = 0.28F;
    private const float ScriptGapEm = 0.05F;
    private const float FenceWidthEm = 0.38F;
    private const float FenceStrokeEm = 0.07F;

    private readonly IMathFont _font = font ?? throw new ArgumentNullException(nameof(font));

    // Display (block formula, fraction parts at full size) or compact, and the script level (0 normal, 1 script, 2+ script-script).
    private readonly record struct Style(float BaseSize, bool Display, int Level)
    {
        public float Size => Math.Max(MinimumSize, BaseSize * (Level switch { 0 => 1F, 1 => ScriptScale, _ => ScriptScriptScale }));

        public Style Script => this with { Display = false, Level = Level + 1 };

        // MathML Core: in a display fraction the parts keep their size; in a compact one they become scripts.
        public Style FractionPart => Display ? this with { Display = false } : Script;
    }

    /// <summary>
    /// The boxes of <paramref name="node"/> at <paramref name="size"/> pixels per em; <paramref name="block"/> for a formula
    /// on its own line (fractions at full size), otherwise inline.
    /// </summary>
    public MathBox Layout(MathNode node, float size, bool block = false)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        XElement math = MathMLFormatter.ToElement(node, block);
        return Row(math.Elements(), new Style(size, block, 0));
    }

    private MathBox Element(XElement e, Style style) => e.Name.LocalName switch
    {
        "mrow" => Row(e.Elements(), style),
        "mi" => Text(MathItalic(e.Value), style, shape: e.Value),
        "mn" or "mtext" => Text(e.Value, style),
        "mo" => Operator(e.Value, OperatorForm.Infix, style),
        "mfrac" => Fraction(Child(e, 0), Child(e, 1), style),
        "msub" => Scripts(Child(e, 0), Child(e, 1), null, style),
        "msup" => Scripts(Child(e, 0), null, Child(e, 1), style),
        "msubsup" => Scripts(Child(e, 0), Child(e, 1), Child(e, 2), style),
        _ => throw new InvalidOperationException($"Unsupported MathML element <{e.Name.LocalName}>."),
    };

    private static XElement Child(XElement e, int index) => e.Elements().ElementAt(index);

    private enum OperatorForm
    {
        Prefix,
        Infix,
        Postfix,
    }

    // A row: children side by side on one baseline. Parentheses that enclose the rest of the row stretch to it.
    private MathBox Row(IEnumerable<XElement> elements, Style style)
    {
        List<XElement> children = [.. elements];
        if (children.Count >= 3 && IsMo(children[0], "(") && IsMo(children[^1], ")"))
        {
            MathBox inner = Row(children.Skip(1).SkipLast(1), style);
            return Fenced(inner, style);
        }

        var boxes = new List<MathBox>(children.Count);
        for (int i = 0; i < children.Count; i++)
        {
            XElement child = children[i];
            if (child.Name.LocalName == "mo")
            {
                // MathML Core: the first operator of a longer row is prefix (−a), the last postfix, the rest infix.
                OperatorForm form = children.Count > 1 && i == 0 ? OperatorForm.Prefix
                    : children.Count > 1 && i == children.Count - 1 ? OperatorForm.Postfix
                    : OperatorForm.Infix;
                boxes.Add(Operator(child.Value, form, style));
            }
            else
            {
                boxes.Add(Element(child, style));
            }
        }

        return Horizontal(boxes);
    }

    private static bool IsMo(XElement e, string text) => e.Name.LocalName == "mo" && e.Value == text;

    private static MathBox Horizontal(IEnumerable<MathBox> boxes)
    {
        float x = 0;
        float ascent = 0;
        float descent = 0;
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        foreach (MathBox box in boxes)
        {
            items.AddRange(box.ItemsAt(x, 0));
            x += box.Width;
            ascent = Math.Max(ascent, box.Ascent);
            descent = Math.Max(descent, box.Descent);
        }

        return new MathBox(x, ascent, descent, items.ToImmutable());
    }

    private MathBox Text(string text, Style style, string? shape = null)
    {
        float size = style.Size;
        float width = _font.Width(text, size);
        (float ascent, float descent) = Extent(shape ?? text);
        return new MathBox(width, ascent * size, descent * size, [new MathPrimitive.TextRun(text, 0, 0, size, width, ascent * size, descent * size)]);
    }

    /// <summary>
    /// How far the letters of <paramref name="text"/> reach above and below the baseline, in em (close to Cambria Math):
    /// browsers lay out formulas by the ink of the letters, so a subscript n sits higher than a subscript g.
    /// </summary>
    internal static (float Ascent, float Descent) Extent(string text)
    {
        float ascent = 0;
        float descent = 0;
        foreach (char c in text)
        {
            (float a, float d) = c switch
            {
                ' ' or '⁢' => (0F, 0F),
                >= '0' and <= '9' => (0.68F, 0F),
                >= 'A' and <= 'Z' or >= 'Α' and <= 'Ω' => (0.68F, 0F),
                'f' or 'j' or 'β' or 'ζ' or 'ξ' or 'φ' or 'ψ' => (0.70F, 0.21F),
                'b' or 'd' or 'h' or 'k' or 'l' or 't' or 'i' or 'δ' or 'θ' or 'λ' => (0.70F, 0F),
                'g' or 'p' or 'q' or 'y' or 'γ' or 'η' or 'μ' or 'ρ' or 'χ' => (0.45F, 0.21F),
                >= 'a' and <= 'z' or >= 'α' and <= 'ω' => (0.45F, 0F),
                '+' => (0.58F, 0.08F),
                '−' or '-' or '·' => (0.30F, 0F),
                '=' => (0.38F, 0F),
                ',' => (0.10F, 0.20F),
                '.' => (0.10F, 0F),
                '(' or ')' => (AscentEm, DescentEm),
                _ => (0.70F, 0.21F),
            };
            ascent = Math.Max(ascent, a);
            descent = Math.Max(descent, d);
        }

        return (ascent, descent);
    }

    // Spacing in eighteenths of an em, from the MathML operator dictionary.
    private MathBox Operator(string text, OperatorForm form, Style style)
    {
        if (text == "⁢")
        {
            return MathBox.Empty; // invisible times
        }

        (int left, int right) = (text, form) switch
        {
            ("=", _) => (5, 5),
            ("+" or "−" or "·", OperatorForm.Infix) => (4, 4),
            (",", _) => (0, 3),
            _ => (0, 0), // prefix and postfix signs, parentheses
        };
        float size = style.Size;
        MathBox glyph = Text(text, style);
        float lspace = left * size / 18F;
        float rspace = right * size / 18F;
        return new MathBox(lspace + glyph.Width + rspace, glyph.Ascent, glyph.Descent, [.. glyph.ItemsAt(lspace, 0)]);
    }

    private MathBox Fraction(XElement numeratorElement, XElement denominatorElement, Style style)
    {
        float size = style.Size;
        MathBox numerator = Element(numeratorElement, style.FractionPart);
        MathBox denominator = Element(denominatorElement, style.FractionPart);
        float rule = Math.Max(1F, RuleEm * size);
        float gap = (style.Display ? FractionGapDisplayEm : FractionGapEm) * size;
        float padding = FractionPaddingEm * size;
        float width = Math.Max(numerator.Width, denominator.Width) + (2 * padding);

        float barTop = -(AxisEm * size) - (rule / 2);
        float barBottom = barTop + rule;
        float numeratorBaseline = barTop - gap - numerator.Descent;
        float denominatorBaseline = barBottom + gap + denominator.Ascent;

        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        items.AddRange(numerator.ItemsAt((width - numerator.Width) / 2, numeratorBaseline));
        items.Add(new MathPrimitive.Bar(0, barTop, width, rule));
        items.AddRange(denominator.ItemsAt((width - denominator.Width) / 2, denominatorBaseline));
        return new MathBox(width, numerator.Ascent - numeratorBaseline, denominatorBaseline + denominator.Descent, items.ToImmutable());
    }

    private MathBox Scripts(XElement baseElement, XElement? subElement, XElement? supElement, Style style)
    {
        float size = style.Size;
        MathBox body = Element(baseElement, style);
        MathBox? sub = subElement is null ? null : Element(subElement, style.Script);
        MathBox? sup = supElement is null ? null : Element(supElement, style.Script);

        // A plain letter or number keeps the standard shifts; a taller base (parentheses, fraction) pushes the scripts out.
        bool simple = body.Ascent <= (AscentEm * size) + 0.01F && body.Descent <= (DescentEm * size) + 0.01F;
        float subShift = simple ? SubShiftEm * size : Math.Max(SubShiftEm * size, body.Descent - (SupDropEm * size / 2));
        float supShift = simple ? SupShiftEm * size : Math.Max(SupShiftEm * size, body.Ascent - (SupDropEm * size));
        if (sub is not null && sup is not null)
        {
            // Keep a gap of four rule thicknesses between the subscript and the superscript.
            float gap = (supShift - sup.Descent) - (sub.Ascent - subShift);
            float minimum = 4 * RuleEm * size;
            if (gap < minimum)
            {
                subShift += minimum - gap;
            }
        }

        float x = body.Width;
        float scriptsWidth = Math.Max(sub?.Width ?? 0, sup?.Width ?? 0);
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        items.AddRange(body.Items);
        float ascent = body.Ascent;
        float descent = body.Descent;
        if (sub is not null)
        {
            items.AddRange(sub.ItemsAt(x, subShift));
            descent = Math.Max(descent, subShift + sub.Descent);
            ascent = Math.Max(ascent, sub.Ascent - subShift);
        }

        if (sup is not null)
        {
            items.AddRange(sup.ItemsAt(x, -supShift));
            ascent = Math.Max(ascent, supShift + sup.Ascent);
            descent = Math.Max(descent, sup.Descent - supShift);
        }

        return new MathBox(x + scriptsWidth + (ScriptGapEm * size), ascent, descent, items.ToImmutable());
    }

    // Parentheses around content: the font glyphs when the content is not taller than a line, otherwise curves
    // stretched symmetrically about the math axis to cover the content (as browsers do).
    private MathBox Fenced(MathBox inner, Style style)
    {
        float size = style.Size;
        float axis = AxisEm * size;
        bool tall = inner.Ascent > (AscentEm * size) + 0.01F || inner.Descent > (DescentEm * size) + 0.01F;
        if (!tall)
        {
            return Horizontal([Text("(", style), inner, Text(")", style)]);
        }

        float half = Math.Max(inner.Ascent - axis, inner.Descent + axis) + (0.08F * size);
        float top = -axis - half;
        float bottom = -axis + half;
        float width = FenceWidthEm * size * MathF.Min(1.6F, MathF.Sqrt((bottom - top) / size));
        float stroke = Math.Max(1F, FenceStrokeEm * size);
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        items.Add(new MathPrimitive.Fence(Opening: true, 0, top, width, bottom, stroke));
        items.AddRange(inner.ItemsAt(width, 0));
        items.Add(new MathPrimitive.Fence(Opening: false, width + inner.Width, top, width, bottom, stroke));
        return new MathBox((2 * width) + inner.Width, -top, bottom, items.ToImmutable());
    }

    /// <summary>
    /// A single Latin or Greek letter as its Unicode mathematical italic character (as MathML <c>mi</c> in browsers and
    /// Word do: 𝐺, 𝑠, ℎ, 𝜔); anything else unchanged.
    /// </summary>
    public static string MathItalic(string text)
    {
        if (new StringInfo(text).LengthInTextElements != 1 || text.Length != 1)
        {
            return text;
        }

        char c = text[0];
        int codePoint = c switch
        {
            'h' => 0x210E,
            >= 'A' and <= 'Z' => 0x1D434 + (c - 'A'),
            >= 'a' and <= 'z' => 0x1D44E + (c - 'a'),
            >= 'Α' and <= 'Ω' and not '΢' => 0x1D6E2 + (c - 'Α'),
            >= 'α' and <= 'ω' => 0x1D6FC + (c - 'α'),
            _ => c,
        };
        return char.ConvertFromUtf32(codePoint);
    }
}
