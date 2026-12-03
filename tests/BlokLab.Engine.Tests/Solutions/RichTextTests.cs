using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Solutions;

public class RichTextTests
{
    [Fact]
    public void Build_PreservesSegmentOrderAndContent()
    {
        MathNode formula = MathNode.FromSymbol(new Symbol("G1"));
        RichText richText = new RichTextBuilder()
            .AddText("Blok ")
            .AddReference("e1", "G₁")
            .AddText(" ma wartość ")
            .AddMath(formula)
            .AddText(".")
            .AddStrong(" Sprawdzone.")
            .Build();

        Assert.Collection(richText.Segments,
            segment => Assert.Equal("Blok ", Assert.IsType<RichText.TextSegment>(segment).Text),
            segment =>
            {
                RichText.ReferenceSegment reference = Assert.IsType<RichText.ReferenceSegment>(segment);
                Assert.Equal(["e1"], reference.ElementIds);
                Assert.Equal("G₁", reference.Label);
            },
            segment => Assert.Equal(" ma wartość ", Assert.IsType<RichText.TextSegment>(segment).Text),
            segment => Assert.Equal(new RichText.MathSegment(formula, MathDisplayMode.Inline), Assert.IsType<RichText.MathSegment>(segment)),
            segment => Assert.Equal(".", Assert.IsType<RichText.TextSegment>(segment).Text),
            segment => Assert.Equal(" Sprawdzone.", Assert.IsType<RichText.StrongSegment>(segment).Text));
    }

    [Fact]
    public void ToPlainText_FormatsMathAndReferencesAsUnicode()
    {
        MathNode formula = MathNode.FromSymbol(new Symbol("G1"));
        RichText richText = new RichTextBuilder()
            .AddText("Blok ")
            .AddReference(["e1", "e2"], "G_z1")
            .AddText(" ma wartość ")
            .AddMath(formula)
            .AddStrong(".")
            .Build();

        Assert.Equal("Blok G_z1 ma wartość G₁.", richText.ToPlainText());
    }

    [Fact]
    public void ToPlainText_PutsBlockMathOnSeparateLine()
    {
        RichText richText = new RichTextBuilder()
            .AddText("Wynik:")
            .AddMath(MathNode.FromSymbol(new Symbol("Y")), MathDisplayMode.Block)
            .AddText("Koniec")
            .Build();

        Assert.Equal("Wynik:\nY\nKoniec", richText.ToPlainText());
    }

    [Fact]
    public void AddReference_RejectsEmptyElementId()
    {
        Assert.Throws<ArgumentException>(() => new RichTextBuilder().AddReference("", "blok"));
    }
}
