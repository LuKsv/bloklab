// Biblioteki: kolekcje niezmienne, kultura, XML; potem wzory.
using System.Collections.Immutable;
using System.Globalization;
using System.Xml.Linq;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Lays out a <see cref="MathNode"/> as boxes, without a window or a device (docs/UX.md §9.2: formulas as on the website).
/// The input is the same MathML the website shows (<see cref="MathMLFormatter.ToElement"/>), so parentheses, signs,
/// multiplication dots and the decimal comma are identical by construction; this class only places them, following
/// MathML Core: fractions on the math axis, smaller scripts, operator spacing from the operator dictionary,
/// parentheses stretched to their content, single letters in math italic.
/// </summary>
// Układa wzór (MathML) w prostokąty i elementy rysunku, jak przeglądarka.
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
    private const float BracketWidthEm = 0.3F;
    private const float ColumnSpacingEm = 0.8F;
    private const float RowSpacingEm = 0.35F;

    // The invisible "apply function" operator MathML puts between a function name and its argument.
    private static readonly string ApplyFunction = char.ConvertFromUtf32(0x2061);

    // Czcionka (nie może być null).
    private readonly IMathFont _font = font ?? throw new ArgumentNullException(nameof(font));

    // Display (block formula, fraction parts at full size) or compact, and the script level (0 normal, 1 script, 2+ script-script).
    private readonly record struct Style(float BaseSize, bool Display, int Level)
    {
        // Rozmiar według poziomu: zwykły, indeks, indeks indeksu.
        public float Size => Math.Max(MinimumSize, BaseSize * (Level switch { 0 => 1F, 1 => ScriptScale, _ => ScriptScriptScale }));

        // Styl indeksu.
        public Style Script => this with { Display = false, Level = Level + 1 };

        // MathML Core: in a display fraction the parts keep their size; in a compact one they become scripts.
        public Style FractionPart => Display ? this with { Display = false } : Script;
    }

    /// <summary>
    /// The boxes of <paramref name="node"/> at <paramref name="size"/> pixels per em; <paramref name="block"/> for a formula
    /// on its own line (fractions at full size), otherwise inline.
    /// </summary>
    // Układa wzór w danym rozmiarze.
    public MathBox Layout(MathNode node, float size, bool block = false)
    {
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Rozmiar dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        // Wzór jako MathML.
        XElement math = MathMLFormatter.ToElement(node, block);
        // Układamy wiersz.
        return Row(math.Elements(), new Style(size, block, 0));
    }

    /// <summary>
    /// The boxes of <paramref name="node"/> at the largest size not above <paramref name="size"/> that fits into
    /// <paramref name="area"/> (formulas inside blocks on the canvas); never below <paramref name="minimumSize"/>,
    /// so a formula that cannot fit comes out at the minimum size and the caller clips it. <paramref name="display"/>: fractions
    /// with their parts at full size (a formula in a block, which has the room for them).
    /// </summary>
    // Układa wzór zmniejszony tak, żeby zmieścił się w obszarze.
    public MathBox LayoutToFit(MathNode node, SizeF area, float size, float minimumSize = MinimumSize, bool display = false)
    {
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Rozmiar dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        // Najmniejszy rozmiar dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumSize);
        // Bieżący rozmiar.
        float current = size;
        // Pierwsze ułożenie.
        MathBox box = Layout(node, current, display);
        // Widths and heights grow almost linearly with the size: shrink by the ratio, then in small steps for rounding.
        for (int attempt = 0; attempt < 12 && !Fits(box, area) && current > minimumSize; attempt++)
        {
            // Proporcja zmniejszenia.
            float ratio = MathF.Min(area.Width / MathF.Max(box.Width, 0.001F), area.Height / MathF.Max(box.Height, 0.001F));
            // Nowy rozmiar.
            current = MathF.Max(minimumSize, MathF.Min(current * 0.95F, current * ratio));
            // Układamy na nowo.
            box = Layout(node, current, display);
        }

        // Wzór.
        return box;
    }

    // Czy mieści się w obszarze.
    private static bool Fits(MathBox box, SizeF area) => box.Width <= area.Width + 0.01F && box.Height <= area.Height + 0.01F;

    // Układa element MathML według nazwy.
    private MathBox Element(XElement e, Style style) => e.Name.LocalName switch
    {
        // Wiersz ze znacznikiem.
        "mrow" when e.Attribute("class") is { } mark => Marked(e, mark.Value, style),
        // Wiersz.
        "mrow" => Row(e.Elements(), style),
        // Zmienna (kursywa).
        "mi" => Text(MathItalic(e.Value), style, shape: e.Value),
        // Liczba albo tekst.
        "mn" or "mtext" => Text(e.Value, style),
        // Operator.
        "mo" => Operator(e.Value, OperatorForm.Infix, style),
        // Ułamek.
        "mfrac" => Fraction(Child(e, 0), Child(e, 1), style),
        // Indeks dolny.
        "msub" => Scripts(Child(e, 0), Child(e, 1), null, style),
        // Prim.
        "msup" when Child(e, 1) is { Name.LocalName: "mo", Value: "′" or "″" or "‴" } prime => Primed(Child(e, 0), prime.Value, style),
        // Indeks górny.
        "msup" => Scripts(Child(e, 0), null, Child(e, 1), style),
        // Oba indeksy.
        "msubsup" => Scripts(Child(e, 0), Child(e, 1), Child(e, 2), style),
        // Pierwiastek kwadratowy.
        "msqrt" => Radical(Row(e.Elements(), style), null, style),
        // Pierwiastek stopnia n.
        "mroot" => Radical(Element(Child(e, 0), style), Element(Child(e, 1), style.Script.Script), style),
        // Coś pod spodem (lim).
        "munder" => Under(Element(Child(e, 0), style), Element(Child(e, 1), style.Script), style),
        // Macierz.
        "mtable" => Table(e, style),
        // Komórka.
        "mtd" => Row(e.Elements(), style),
        // Nieznany: błąd programu.
        _ => throw new InvalidOperationException($"Unsupported MathML element <{e.Name.LocalName}>."),
    };

    // A mark drawn by the stylesheet on the website: highlight (tint and underline), crossing out, frame.
    private MathBox Marked(XElement e, string kind, Style style)
    {
        // Treść.
        MathBox inner = Row(e.Elements(), style);
        // Rozmiar.
        float size = style.Size;
        // Grubość linii.
        float rule = Math.Max(1F, RuleEm * size);
        // Według rodzaju znacznika…
        switch (kind)
        {
            // …wyróżnienie…
            case "bl-new" or "bl-replaced" or "bl-note":
                // …margines…
                float pad = 0.06F * size;
                // …rodzaj wyróżnienia…
                HighlightKind highlight = kind switch { "bl-new" => HighlightKind.New, "bl-replaced" => HighlightKind.Replaced, _ => HighlightKind.Note };
                // …elementy…
                var marked = ImmutableArray.CreateBuilder<MathPrimitive>();
                // …znacznik…
                marked.Add(new MathPrimitive.Mark(0, -inner.Ascent - pad, inner.Width + (2 * pad), inner.Height + (2 * pad), highlight));
                // …treść…
                marked.AddRange(inner.ItemsAt(pad, 0));
                // …wynik…
                return new MathBox(inner.Width + (2 * pad), inner.Ascent + pad, inner.Descent + pad, marked.ToImmutable());
            // …przekreślenie…
            case "bl-cancel":
                // …treść z ukośną kreską…
                return new MathBox(inner.Width, inner.Ascent, inner.Descent, inner.Items.Add(new MathPrimitive.Strike(0, inner.Descent, inner.Width, -inner.Height, rule)));
            // …ramka…
            case "bl-boxed":
                // …margines…
                float room = 0.25F * size;
                // …elementy…
                var boxed = ImmutableArray.CreateBuilder<MathPrimitive>();
                // …ramka…
                boxed.Add(new MathPrimitive.Frame(0, -inner.Ascent - room, inner.Width + (2 * room), inner.Height + (2 * room), rule));
                // …treść…
                boxed.AddRange(inner.ItemsAt(room, 0));
                // …wynik…
                return new MathBox(inner.Width + (2 * room), inner.Ascent + room, inner.Descent + room, boxed.ToImmutable());
            // …inne…
            default:
                // …sama treść.
                return inner;
        }
    }

    // A root: the sign (tick, stroke up, bar) over the whole radicand; the index tucked into the crook of the sign.
    private MathBox Radical(MathBox radicand, MathBox? index, Style style)
    {
        // Rozmiar.
        float size = style.Size;
        // Grubość linii.
        float rule = Math.Max(1F, RuleEm * size);
        // Szerokość znaku.
        float sign = 0.55F * size;
        // Odstęp.
        float gap = 0.12F * size;
        // Miejsce na stopień.
        float lead = index is null ? 0 : MathF.Max(0, index.Width - (0.35F * sign));
        // Góra.
        float top = -radicand.Ascent - gap - rule;
        // Dół.
        float bottom = radicand.Descent;
        // Margines.
        float pad = 0.1F * size;
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Znak pierwiastka.
        items.Add(new MathPrimitive.Radical(lead, top, sign, bottom, radicand.Width + pad, rule));
        // Treść.
        items.AddRange(radicand.ItemsAt(lead + sign, 0));
        // Jest stopień…
        if (index is not null)
        {
            // …w zgięciu znaku.
            items.AddRange(index.ItemsAt(0, top + (0.5F * (bottom - top))));
        }

        // Wynik.
        return new MathBox(lead + sign + radicand.Width + pad, -top, bottom, items.ToImmutable());
    }

    // A base with a script below it, both centred (lim with the variable under it).
    private static MathBox Under(MathBox body, MathBox below, Style style)
    {
        // Odstęp.
        float gap = 0.05F * style.Size;
        // Szerokość.
        float width = MathF.Max(body.Width, below.Width);
        // Linia bazowa dołu.
        float belowBaseline = body.Descent + gap + below.Ascent;
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Góra na środku.
        items.AddRange(body.ItemsAt((width - body.Width) / 2, 0));
        // Dół na środku.
        items.AddRange(below.ItemsAt((width - below.Width) / 2, belowBaseline));
        // Wynik.
        return new MathBox(width, body.Ascent, belowBaseline + below.Descent, items.ToImmutable());
    }

    // A lone operator as a script (the + of 0⁺) has no spaces around it.
    // x′, x″, x‴ as in print: the prime glyph already stands high, so it keeps the size of the letter and follows it closely.
    private MathBox Primed(XElement baseElement, string marks, Style style)
    {
        // Podstawa.
        MathBox body = Element(baseElement, style);
        // Prim.
        MathBox prime = Text(marks, style);
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Podstawa.
        items.AddRange(body.Items);
        // Prim za nią.
        items.AddRange(prime.ItemsAt(body.Width, 0));
        // Wynik.
        return new MathBox(body.Width + prime.Width, Math.Max(body.Ascent, prime.Ascent), Math.Max(body.Descent, prime.Descent), items.ToImmutable());
    }

    // Indeks: sam operator bez odstępów.
    private MathBox ScriptElement(XElement e, Style style) => e.Name.LocalName == "mo" ? Text(e.Value, style) : Element(e, style);

    // Dziecko o indeksie.
    private static XElement Child(XElement e, int index) => e.Elements().ElementAt(index);

    // Rodzaje operatora.
    private enum OperatorForm
    {
        // Przed (−a).
        Prefix,
        // Między.
        Infix,
        // Za.
        Postfix,
    }

    // A row: children side by side on one baseline. Parentheses that enclose the rest of the row stretch to it.
    private MathBox Row(IEnumerable<XElement> elements, Style style)
    {
        // Dzieci.
        List<XElement> children = [.. elements];
        // Nawiasy okrągłe wokół reszty…
        if (children.Count >= 3 && IsMo(children[0], "(") && IsMo(children[^1], ")"))
        {
            // …treść…
            MathBox inner = Row(children.Skip(1).SkipLast(1), style);
            // …w nawiasach.
            return Fenced(inner, style);
        }

        // Nawiasy kwadratowe wokół reszty…
        if (children.Count >= 3 && IsMo(children[0], "[") && IsMo(children[^1], "]"))
        {
            // …treść…
            MathBox inner = Row(children.Skip(1).SkipLast(1), style);
            // …w nawiasach.
            return Bracketed(inner, style);
        }

        // Prostokąty.
        var boxes = new List<MathBox>(children.Count);
        // Dla każdego dziecka…
        for (int i = 0; i < children.Count; i++)
        {
            // …dziecko…
            XElement child = children[i];
            // …operator…
            if (child.Name.LocalName == "mo")
            {
                // MathML Core: the first operator of a longer row is prefix (−a), the last postfix, the rest infix.
                OperatorForm form = children.Count > 1 && i == 0 ? OperatorForm.Prefix
                    : children.Count > 1 && i == children.Count - 1 ? OperatorForm.Postfix
                    : OperatorForm.Infix;
                // …dodajemy…
                boxes.Add(Operator(child.Value, form, style));
            }
            // …inne…
            else
            {
                // …dodajemy.
                boxes.Add(Element(child, style));
            }
        }

        // Obok siebie.
        return Horizontal(boxes);
    }

    // Czy to dany operator.
    private static bool IsMo(XElement e, string text) => e.Name.LocalName == "mo" && e.Value == text;

    // Układa obok siebie.
    private static MathBox Horizontal(IEnumerable<MathBox> boxes)
    {
        // X.
        float x = 0;
        // Wysokość nad linią.
        float ascent = 0;
        // Wysokość pod linią.
        float descent = 0;
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Dla każdego prostokąta…
        foreach (MathBox box in boxes)
        {
            // …przesunięty…
            items.AddRange(box.ItemsAt(x, 0));
            // …następny X…
            x += box.Width;
            // …wysokość nad…
            ascent = Math.Max(ascent, box.Ascent);
            // …wysokość pod.
            descent = Math.Max(descent, box.Descent);
        }

        // Wynik.
        return new MathBox(x, ascent, descent, items.ToImmutable());
    }

    // Układa tekst.
    private MathBox Text(string text, Style style, string? shape = null)
    {
        // Rozmiar.
        float size = style.Size;
        // Szerokość.
        float width = _font.Width(text, size);
        // Wysokość według znaków.
        (float ascent, float descent) = Extent(shape ?? text);
        // Wynik.
        return new MathBox(width, ascent * size, descent * size, [new MathPrimitive.TextRun(text, 0, 0, size, width, ascent * size, descent * size)]);
    }

    /// <summary>
    /// How far the letters of <paramref name="text"/> reach above and below the baseline, in em (close to Cambria Math):
    /// browsers lay out formulas by the ink of the letters, so a subscript n sits higher than a subscript g.
    /// </summary>
    // Wysokość tekstu nad i pod linią (część rozmiaru).
    internal static (float Ascent, float Descent) Extent(string text)
    {
        // Nad.
        float ascent = 0;
        // Pod.
        float descent = 0;
        // Dla każdego znaku…
        foreach (char c in text)
        {
            // …według znaku…
            (float a, float d) = c switch
            {
                // …spacja: nic…
                ' ' or '⁢' => (0F, 0F),
                // …cyfry…
                >= '0' and <= '9' => (0.68F, 0F),
                // …wielkie litery…
                >= 'A' and <= 'Z' or >= 'Α' and <= 'Ω' => (0.68F, 0F),
                // …litery z laseczką w górę i w dół…
                'f' or 'j' or 'β' or 'ζ' or 'ξ' or 'φ' or 'ψ' => (0.70F, 0.21F),
                // …litery z laseczką w górę…
                'b' or 'd' or 'h' or 'k' or 'l' or 't' or 'i' or 'δ' or 'θ' or 'λ' => (0.70F, 0F),
                // …litery z ogonkiem w dół…
                'g' or 'p' or 'q' or 'y' or 'γ' or 'η' or 'μ' or 'ρ' or 'χ' => (0.45F, 0.21F),
                // …małe litery…
                >= 'a' and <= 'z' or >= 'α' and <= 'ω' => (0.45F, 0F),
                // …plus…
                '+' => (0.58F, 0.08F),
                // …minus i kropka…
                '−' or '-' or '·' => (0.30F, 0F),
                // …równa się…
                '=' => (0.38F, 0F),
                // …przecinek…
                ',' => (0.10F, 0.20F),
                // …kropka…
                '.' => (0.10F, 0F),
                // …nawiasy…
                '(' or ')' => (AscentEm, DescentEm),
                // …inne…
                _ => (0.70F, 0.21F),
            };
            // …nad…
            ascent = Math.Max(ascent, a);
            // …pod.
            descent = Math.Max(descent, d);
        }

        // Wynik.
        return (ascent, descent);
    }

    // Spacing in eighteenths of an em, from the MathML operator dictionary.
    private MathBox Operator(string text, OperatorForm form, Style style)
    {
        // Niewidoczne mnożenie albo funkcja…
        if (text == "⁢" || text == ApplyFunction)
        {
            return MathBox.Empty; // invisible times
        }

        // Odstępy po bokach.
        (int left, int right) = (text, form) switch
        {
            // Równa się.
            ("=", _) => (5, 5),
            // Plus, minus, kropka między.
            ("+" or "−" or "·", OperatorForm.Infix) => (4, 4),
            // Przecinek.
            (",", _) => (0, 3),
            _ => (0, 0), // prefix and postfix signs, parentheses
        };
        // Rozmiar.
        float size = style.Size;
        // Znak.
        MathBox glyph = Text(text, style);
        // Odstęp z lewej.
        float lspace = left * size / 18F;
        // Odstęp z prawej.
        float rspace = right * size / 18F;
        // Wynik.
        return new MathBox(lspace + glyph.Width + rspace, glyph.Ascent, glyph.Descent, [.. glyph.ItemsAt(lspace, 0)]);
    }

    // Układa ułamek.
    private MathBox Fraction(XElement numeratorElement, XElement denominatorElement, Style style)
    {
        // Rozmiar.
        float size = style.Size;
        // Licznik.
        MathBox numerator = Element(numeratorElement, style.FractionPart);
        // Mianownik.
        MathBox denominator = Element(denominatorElement, style.FractionPart);
        // Grubość kreski.
        float rule = Math.Max(1F, RuleEm * size);
        // Odstęp.
        float gap = (style.Display ? FractionGapDisplayEm : FractionGapEm) * size;
        // Margines.
        float padding = FractionPaddingEm * size;
        // Szerokość.
        float width = Math.Max(numerator.Width, denominator.Width) + (2 * padding);

        // Góra kreski (na osi wzoru).
        float barTop = -(AxisEm * size) - (rule / 2);
        // Dół kreski.
        float barBottom = barTop + rule;
        // Linia bazowa licznika.
        float numeratorBaseline = barTop - gap - numerator.Descent;
        // Linia bazowa mianownika.
        float denominatorBaseline = barBottom + gap + denominator.Ascent;

        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Licznik na środku.
        items.AddRange(numerator.ItemsAt((width - numerator.Width) / 2, numeratorBaseline));
        // Kreska.
        items.Add(new MathPrimitive.Bar(0, barTop, width, rule));
        // Mianownik na środku.
        items.AddRange(denominator.ItemsAt((width - denominator.Width) / 2, denominatorBaseline));
        // Wynik.
        return new MathBox(width, numerator.Ascent - numeratorBaseline, denominatorBaseline + denominator.Descent, items.ToImmutable());
    }

    // Układa indeksy.
    private MathBox Scripts(XElement baseElement, XElement? subElement, XElement? supElement, Style style)
    {
        // Rozmiar.
        float size = style.Size;
        // Podstawa.
        MathBox body = Element(baseElement, style);
        // Indeks dolny.
        MathBox? sub = subElement is null ? null : ScriptElement(subElement, style.Script);
        // Indeks górny.
        MathBox? sup = supElement is null ? null : ScriptElement(supElement, style.Script);

        // A plain letter or number keeps the standard shifts; a taller base (parentheses, fraction) pushes the scripts out.
        bool simple = body.Ascent <= (AscentEm * size) + 0.01F && body.Descent <= (DescentEm * size) + 0.01F;
        // Przesunięcie dolnego.
        float subShift = simple ? SubShiftEm * size : Math.Max(SubShiftEm * size, body.Descent - (SupDropEm * size / 2));
        // Przesunięcie górnego.
        float supShift = simple ? SupShiftEm * size : Math.Max(SupShiftEm * size, body.Ascent - (SupDropEm * size));
        // Oba indeksy…
        if (sub is not null && sup is not null)
        {
            // Keep a gap of four rule thicknesses between the subscript and the superscript.
            float gap = (supShift - sup.Descent) - (sub.Ascent - subShift);
            // …najmniejszy odstęp…
            float minimum = 4 * RuleEm * size;
            // …za mały…
            if (gap < minimum)
            {
                // …obniżamy dolny.
                subShift += minimum - gap;
            }
        }

        // X indeksów.
        float x = body.Width;
        // Szerokość indeksów.
        float scriptsWidth = Math.Max(sub?.Width ?? 0, sup?.Width ?? 0);
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Podstawa.
        items.AddRange(body.Items);
        // Wysokość nad.
        float ascent = body.Ascent;
        // Wysokość pod.
        float descent = body.Descent;
        // Jest dolny…
        if (sub is not null)
        {
            // …dodajemy…
            items.AddRange(sub.ItemsAt(x, subShift));
            // …pod…
            descent = Math.Max(descent, subShift + sub.Descent);
            // …nad.
            ascent = Math.Max(ascent, sub.Ascent - subShift);
        }

        // Jest górny…
        if (sup is not null)
        {
            // …dodajemy…
            items.AddRange(sup.ItemsAt(x, -supShift));
            // …nad…
            ascent = Math.Max(ascent, supShift + sup.Ascent);
            // …pod.
            descent = Math.Max(descent, sup.Descent - supShift);
        }

        // Wynik.
        return new MathBox(x + scriptsWidth + (ScriptGapEm * size), ascent, descent, items.ToImmutable());
    }

    // Parentheses around content: the font glyphs when the content is not taller than a line, otherwise curves
    // stretched symmetrically about the math axis to cover the content (as browsers do).
    private MathBox Fenced(MathBox inner, Style style)
    {
        // Rozmiar.
        float size = style.Size;
        // Oś wzoru.
        float axis = AxisEm * size;
        // Czy treść wyższa niż linia.
        bool tall = inner.Ascent > (AscentEm * size) + 0.01F || inner.Descent > (DescentEm * size) + 0.01F;
        // Niewysoka…
        if (!tall)
        {
            // …zwykłe nawiasy z czcionki.
            return Horizontal([Text("(", style), inner, Text(")", style)]);
        }

        // Połowa wysokości.
        float half = Math.Max(inner.Ascent - axis, inner.Descent + axis) + (0.08F * size);
        // Góra.
        float top = -axis - half;
        // Dół.
        float bottom = -axis + half;
        // Szerokość.
        float width = FenceWidthEm * size * MathF.Min(1.6F, MathF.Sqrt((bottom - top) / size));
        // Grubość.
        float stroke = Math.Max(1F, FenceStrokeEm * size);
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Nawias otwierający.
        items.Add(new MathPrimitive.Fence(Opening: true, 0, top, width, bottom, stroke));
        // Treść.
        items.AddRange(inner.ItemsAt(width, 0));
        // Nawias zamykający.
        items.Add(new MathPrimitive.Fence(Opening: false, width + inner.Width, top, width, bottom, stroke));
        // Wynik.
        return new MathBox((2 * width) + inner.Width, -top, bottom, items.ToImmutable());
    }

    // A table (a matrix): cells centred in their columns, rows on their own baselines, the whole centred on the math axis.
    // MathML Core: a table is not in display style; spacing 0.8 em between columns, a little air between rows.
    private MathBox Table(XElement table, Style style)
    {
        // Styl komórek.
        Style cellStyle = style with { Display = false };
        // Wiersze komórek.
        List<List<MathBox>> rows = [.. table.Elements().Select(row => row.Elements().Select(cell => Element(cell, cellStyle)).ToList())];
        // Liczba kolumn.
        int columns = rows.Count == 0 ? 0 : rows.Max(row => row.Count);
        // Brak…
        if (columns == 0)
        {
            // …pusty.
            return MathBox.Empty;
        }

        // Rozmiar.
        float size = style.Size;
        // Szerokości kolumn.
        float[] widths = new float[columns];
        // Dla każdego wiersza…
        foreach (List<MathBox> row in rows)
        {
            // …dla każdej komórki…
            for (int c = 0; c < row.Count; c++)
            {
                // …największa szerokość.
                widths[c] = Math.Max(widths[c], row[c].Width);
            }
        }

        // columnalign="right left" (an aligned chain): the columns sit close together and each is aligned as asked.
        string[] align = (table.Attribute("columnalign")?.Value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // Odstęp kolumn.
        float columnGap = align.Length > 0 ? 0 : ColumnSpacingEm * size;
        // Odstęp wierszy.
        float rowGap = RowSpacingEm * size;
        // Szerokość.
        float width = widths.Sum() + (columnGap * (columns - 1));
        // Wysokość linii nad.
        float lineAscent = AscentEm * size;
        // Wysokość linii pod.
        float lineDescent = DescentEm * size;
        // Linie bazowe wierszy.
        var baselines = new float[rows.Count];
        // Wysokości nad.
        var ascents = new float[rows.Count];
        // Wysokości pod.
        var descents = new float[rows.Count];
        // Y.
        float y = 0;
        // Dla każdego wiersza…
        for (int r = 0; r < rows.Count; r++)
        {
            // Every row is at least one line tall, so matrices of single letters keep even rows.
            float ascent = Math.Max(lineAscent, rows[r].Max(box => box.Ascent));
            // …pod…
            float descent = Math.Max(lineDescent, rows[r].Max(box => box.Descent));
            // …linia bazowa…
            baselines[r] = y + ascent;
            // …nad…
            ascents[r] = ascent;
            // …pod…
            descents[r] = descent;
            // …następny.
            y += ascent + descent + (r < rows.Count - 1 ? rowGap : 0);
        }

        // Centre the table on the math axis.
        float shift = -(AxisEm * size) - (y / 2);
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Tła wyróżnień.
        AddTints(items, table, widths, columnGap, baselines, ascents, descents, shift, width);
        // Dla każdego wiersza…
        for (int r = 0; r < rows.Count; r++)
        {
            // …X…
            float x = 0;
            // …dla każdej kolumny…
            for (int c = 0; c < columns; c++)
            {
                // …jest komórka…
                if (c < rows[r].Count)
                {
                    // …komórka…
                    MathBox cell = rows[r][c];
                    // …wolne miejsce…
                    float free = widths[c] - cell.Width;
                    // …wyrównanie…
                    float inset = c < align.Length ? (align[c] == "right" ? free : align[c] == "left" ? 0 : free / 2) : free / 2;
                    // …dodajemy…
                    items.AddRange(cell.ItemsAt(x + inset, shift + baselines[r]));
                }

                // …następna kolumna.
                x += widths[c] + columnGap;
            }
        }

        // Wynik.
        return new MathBox(width, -shift, y + shift, items.ToImmutable());
    }

    // The tint behind an emphasised column and behind the emphasised rows (the data attributes written by the MathML formatter).
    private static void AddTints(ImmutableArray<MathPrimitive>.Builder items, XElement table, float[] widths, float columnGap, float[] baselines, float[] ascents, float[] descents, float shift, float width)
    {
        // Wyróżniona kolumna…
        if (int.TryParse(table.Attribute("data-emphasis-column")?.Value, out int column) && column >= 0 && column < widths.Length)
        {
            // …lewa krawędź…
            float left = widths.Take(column).Sum() + (columnGap * column);
            // …tło.
            items.Add(new MathPrimitive.Tint(left - (columnGap / 2), shift, widths[column] + columnGap, baselines[^1] + descents[^1], Strong: false));
        }

        // Dla każdego wyróżnionego wiersza…
        foreach (string text in (table.Attribute("data-emphasis-rows")?.Value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            // …poprawny…
            if (int.TryParse(text, out int row) && row >= 0 && row < baselines.Length)
            {
                // …tło.
                items.Add(new MathPrimitive.Tint(-(columnGap / 2), shift + baselines[row] - ascents[row], width + columnGap, ascents[row] + descents[row], Strong: true));
            }
        }
    }

    // Square brackets around content (a matrix): straight strokes with short serifs, stretched like parentheses.
    private MathBox Bracketed(MathBox inner, Style style)
    {
        // Rozmiar.
        float size = style.Size;
        // Oś.
        float axis = AxisEm * size;
        // Połowa wysokości.
        float half = Math.Max(Math.Max(inner.Ascent - axis, inner.Descent + axis), (AscentEm * size) - axis) + (0.08F * size);
        // Góra.
        float top = -axis - half;
        // Dół.
        float bottom = -axis + half;
        // Szerokość.
        float width = BracketWidthEm * size;
        // Grubość.
        float stroke = Math.Max(1F, FenceStrokeEm * size);
        // Odstęp.
        float gap = 0.1F * size;
        // Elementy.
        var items = ImmutableArray.CreateBuilder<MathPrimitive>();
        // Nawias otwierający.
        items.Add(new MathPrimitive.SquareBracket(Opening: true, 0, top, width, bottom, stroke));
        // Treść.
        items.AddRange(inner.ItemsAt(width + gap, 0));
        // Nawias zamykający.
        items.Add(new MathPrimitive.SquareBracket(Opening: false, width + gap + inner.Width + gap, top, width, bottom, stroke));
        // Wynik.
        return new MathBox((2 * (width + gap)) + inner.Width, -top, bottom, items.ToImmutable());
    }

    /// <summary>
    /// A single Latin or Greek letter as its Unicode mathematical italic character (as MathML <c>mi</c> in browsers and
    /// Word do: 𝐺, 𝑠, ℎ, 𝜔); anything else unchanged.
    /// </summary>
    // Litera kursywą matematyczną (Unicode).
    public static string MathItalic(string text)
    {
        // Nie jedna litera…
        if (new StringInfo(text).LengthInTextElements != 1 || text.Length != 1)
        {
            // …bez zmian.
            return text;
        }

        // Znak.
        char c = text[0];
        // Kod kursywy.
        int codePoint = c switch
        {
            // h ma osobny kod.
            'h' => 0x210E,
            // Wielkie litery.
            >= 'A' and <= 'Z' => 0x1D434 + (c - 'A'),
            // Małe litery.
            >= 'a' and <= 'z' => 0x1D44E + (c - 'a'),
            // Wielkie greckie.
            >= 'Α' and <= 'Ω' and not '΢' => 0x1D6E2 + (c - 'Α'),
            // Małe greckie.
            >= 'α' and <= 'ω' => 0x1D6FC + (c - 'α'),
            // Inne bez zmian.
            _ => c,
        };
        // Znak kursywy.
        return char.ConvertFromUtf32(codePoint);
    }
}
