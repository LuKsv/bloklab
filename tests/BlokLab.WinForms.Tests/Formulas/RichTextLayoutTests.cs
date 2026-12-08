using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>Rich text laid out with <see cref="FakeMathFont"/> (every character half an em): wrapping, formulas, references.</summary>
public class RichTextLayoutTests
{
    private const float Prose = 10F;
    private const float Inline = 12F;
    private const float Block = 16F;
    private const float Char = FakeMathFont.CharWidthEm * Prose;
    private static readonly RichTextLayout Layout = new(new FakeMathFont(), new FakeMathFont(), new FakeMathFont());

    private static LaidOutRichText Of(RichText text, float width = 1000) => Layout.Layout(text, width, Prose, Inline, Block);

    private static RichTextItem.Words[] Words(LaidOutRichText box) => [.. box.Items.OfType<RichTextItem.Words>()];

    [Fact]
    public void ShortProse_IsOneLine()
    {
        LaidOutRichText box = Of(new RichTextBuilder().AddText("Pętla L1").Build());

        RichTextItem.Words[] words = Words(box);
        Assert.Equal(["Pętla ", "L1"], words.Select(w => w.Text));
        Assert.Equal([0F, 6 * Char], words.Select(w => w.X));
        Assert.Single(words.Select(w => w.Baseline).Distinct());
        Assert.Equal(8 * Char, box.Width);
    }

    [Fact]
    public void LongProse_WrapsAtSpaces_WithoutSpacesAtTheStartOfALine()
    {
        // "aaaa bbbb cccc": 14 characters, 7 px each at width 50 → 10 characters fit; "cccc" goes to the second line.
        LaidOutRichText box = Of(new RichTextBuilder().AddText("aaaa bbbb cccc").Build(), width: 10 * Char);

        RichTextItem.Words[] words = Words(box);
        Assert.Equal(["aaaa ", "bbbb ", "cccc"], words.Select(w => w.Text));
        Assert.Equal(words[0].Baseline, words[1].Baseline);
        Assert.True(words[2].Baseline > words[1].Baseline);
        Assert.Equal(0F, words[2].X);
        Assert.Equal(9 * Char, box.Width); // the trailing space of "bbbb " does not count
    }

    [Fact]
    public void InlineFormula_FlowsWithTheText()
    {
        MathNode g1 = new MathNode.Symbol("G", "1");
        LaidOutRichText box = Of(new RichTextBuilder().AddText("blok ").AddMath(g1).AddText(" ma").Build());

        RichTextItem.Formula formula = Assert.Single(box.Items.OfType<RichTextItem.Formula>());
        Assert.False(formula.Block);
        Assert.Equal(5 * Char, formula.X);
        Assert.Equal(Words(box)[0].Baseline, formula.Baseline);
        Assert.Equal(formula.X + formula.Box.Width, Words(box)[1].X);
        Assert.Equal(Inline, formula.Box.Items.OfType<MathPrimitive.TextRun>().First().Size);
    }

    [Fact]
    public void BlockFormula_TakesItsOwnCentredLine()
    {
        MathNode equation = MathNode.EquationOf(new MathNode.Symbol("Y"), new MathNode.Number(new BigRational(2)));
        LaidOutRichText box = Of(new RichTextBuilder().AddText("Mamy").AddMath(equation, MathDisplayMode.Block).AddText("koniec").Build(), width: 400);

        RichTextItem.Formula formula = Assert.Single(box.Items.OfType<RichTextItem.Formula>());
        RichTextItem.Words[] words = Words(box);
        Assert.True(formula.Block);
        Assert.Equal((400 - formula.Box.Width) / 2, formula.X, 0.01F);
        Assert.True(formula.Baseline - formula.Box.Ascent >= words[0].Baseline, "The formula is below the first line.");
        Assert.True(words[1].Baseline - (RichTextLayout.ProseAscentEm * Prose) >= formula.Baseline + formula.Box.Descent, "The text after it starts below it.");
        Assert.Equal(0F, words[1].X);
    }

    [Fact]
    public void Reference_IsOneUnit_WithItsAreaAndElementIds()
    {
        RichText text = new RichTextBuilder().AddText("Ścieżka ").AddReference(["e1", "e2"], "P1").AddText(" ma wzmocnienie").Build();

        LaidOutRichText box = Of(text);

        RichTextReference reference = Assert.Single(box.References);
        Assert.Equal(["e1", "e2"], reference.ElementIds);
        RichTextItem.Words label = Words(box).Single(w => w.Style == RichTextStyle.Reference);
        Assert.Equal(("P1", 0), (label.Text, label.Reference));
        RectangleF area = Assert.Single(reference.Areas);
        Assert.Equal(new RectangleF(8 * Char, label.Baseline - (RichTextLayout.ProseAscentEm * Prose), 2 * Char, Prose), area);
        Assert.Same(reference, box.ReferenceAt(new PointF(area.X + 1, area.Y + 1)));
        Assert.Null(box.ReferenceAt(new PointF(1, area.Y + 1)));
        Assert.All(Words(box).Where(w => w.Style != RichTextStyle.Reference), w => Assert.Equal(-1, w.Reference));
    }

    [Fact]
    public void Strong_IsMeasuredWithTheBoldFont()
    {
        var bold = new WideFont();
        var layout = new RichTextLayout(new FakeMathFont(), bold, new FakeMathFont());

        LaidOutRichText box = layout.Layout(new RichTextBuilder().AddStrong("Wynik").AddText(" x").Build(), 1000, Prose, Inline, Block);

        RichTextItem.Words strong = Words(box)[0];
        Assert.Equal(RichTextStyle.Strong, strong.Style);
        Assert.Equal(5 * Prose, strong.Width);
        Assert.Equal(5 * Prose, Words(box)[1].X);
    }

    [Fact]
    public void NewLine_StartsANewLine()
    {
        LaidOutRichText box = Of(new RichTextBuilder().AddText("a\nb").Build());

        RichTextItem.Words[] words = Words(box);
        Assert.Equal(0F, words[1].X);
        Assert.True(words[1].Baseline > words[0].Baseline);
    }

    [Fact]
    public void EmptyText_IsEmpty()
    {
        LaidOutRichText box = Of(new RichTextBuilder().Build());

        Assert.Equal((0F, 0F), (box.Width, box.Height));
        Assert.Empty(box.Items);
    }

    // Every character one em wide: a stand-in for a bold font.
    private sealed class WideFont : IMathFont
    {
        public float Width(string text, float size) => text.Length * size;
    }
}
