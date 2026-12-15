using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Tests.Snapshots;
using static BlokLab.WinForms.Formulas.MathPrimitive;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>Boxes and drawing of the nodes of the Laplace section (LAL-008): root, derivative, value at a point, highlight, crossing out, limit, frame, chain.</summary>
public sealed class MathLayoutFunctionNodesTests : IDisposable
{
    private const float Em = 20F;
    private const float Tolerance = 0.01F;
    private static readonly MathLayout Layout = new(new FakeMathFont());
    private readonly MathNodeRenderer _renderer = new();

    public void Dispose() => _renderer.Dispose();

    private static MathNode N(long value) => new MathNode.Number(new BigRational(value));

    private static MathNode Sym(string letter, string? subscript = null) => new MathNode.Symbol(letter, subscript);

    private static MathNode Sum(MathNode left, MathNode right) => MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right));

    private static MathBox Of(MathNode node) => Layout.Layout(node, Em, block: true);

    public static TheoryData<string, MathNode> Nodes() => new()
    {
        { "root", new MathNode.Root(Sum(Sym("x"), N(1))) },
        { "cube root", new MathNode.Root(Sym("x"), N(3)) },
        { "sine", new MathNode.Function("sin", MathNode.ProductOf(N(3), Sym("t"))) },
        { "transform", new MathNode.Function("ℒ", MathNode.RowOf(Sym("f"), new MathNode.Group(Sym("t"))), FunctionBrackets.Curly) },
        { "inverse transform", new MathNode.Function("ℒ⁻¹", MathNode.RowOf(Sym("F"), new MathNode.Group(Sym("s"))), FunctionBrackets.Curly) },
        { "primes", new MathNode.Derivative(Sym("x"), 2) },
        { "Leibniz", new MathNode.Derivative(Sym("v"), 2, DerivativeNotation.Leibniz) },
        { "initial value", new MathNode.Evaluated(new MathNode.Derivative(Sym("x")), new MathNode.OneSided(N(0))) },
        { "value with a bar", new MathNode.Evaluated(MathNode.RowOf(Sym("F"), new MathNode.Group(Sym("s"))), MathNode.Negate(N(2)), Sym("s")) },
        { "step", new MathNode.Step(MathNode.SumOf(MathNode.Plus(Sym("t")), MathNode.Minus(Sym("τ")))) },
        { "delta", new MathNode.Delta(Sym("t")) },
        { "highlight", new MathNode.Highlight(Sym("x"), HighlightKind.New) },
        { "cancel", new MathNode.Cancel(new MathNode.Group(Sum(Sym("s"), N(2)))) },
        { "limit", new MathNode.Limit(MathNode.RowOf(Sym("F"), new MathNode.Group(Sym("s"))), Sym("s"), Sym("s", "k")) },
        { "boxed", new MathNode.Boxed(Sym("x")) },
        { "chain", DisplayBuilder.ChainOf(Sym("y", "wy"), N(1), Sum(Sym("a"), Sym("b"))) },
    };

    [Theory]
    [MemberData(nameof(Nodes))]
    public void EveryNode_HasABoxWithItems(string name, MathNode node)
    {
        MathBox box = Of(node);

        Assert.True(box.Width > 0 && box.Height > 0, name);
        Assert.NotEmpty(box.Items);
    }

    [Fact]
    public void Root_HasASignOverTheWholeRadicand()
    {
        MathBox inner = Of(Sum(Sym("x"), N(1)));
        MathBox box = Of(new MathNode.Root(Sum(Sym("x"), N(1))));

        Radical sign = Assert.Single(box.Items.OfType<Radical>());
        Assert.True(box.Width > inner.Width + (0.5F * Em));
        Assert.True(box.Ascent > inner.Ascent);
        // The bar reaches over all of the radicand.
        Assert.True(sign.X + sign.Width + sign.BarWidth >= box.Width - (0.11F * Em));
        TextRun x = box.Items.OfType<TextRun>().First();
        Assert.True(x.X >= sign.X + sign.Width - Tolerance);
        Assert.Equal(box.Descent, sign.Bottom, Tolerance);
    }

    [Fact]
    public void RootIndex_SitsInTheCrookOfTheSign()
    {
        MathBox box = Of(new MathNode.Root(Sym("x"), N(3)));

        TextRun index = box.Items.OfType<TextRun>().Single(t => t.Text == "3");
        Radical sign = Assert.Single(box.Items.OfType<Radical>());
        Assert.True(index.Size < Em);
        Assert.True(index.X < sign.X + sign.Width);
        Assert.True(index.Baseline < sign.Bottom);
    }

    [Fact]
    public void LeibnizDerivative_IsAFraction_WithTheOrderRaised()
    {
        MathBox box = Of(new MathNode.Derivative(Sym("v"), 2, DerivativeNotation.Leibniz));

        Assert.Single(box.Items.OfType<Bar>());
        TextRun upper = box.Items.OfType<TextRun>().First(t => t.Text == "𝑣");
        TextRun lower = box.Items.OfType<TextRun>().First(t => t.Text == "𝑡");
        Assert.True(upper.Baseline < lower.Baseline);
        Assert.Equal(2, box.Items.OfType<TextRun>().Count(t => t.Text == "2"));
    }

    [Fact]
    public void ValueWithABar_LowersTheVariable()
    {
        MathBox box = Of(new MathNode.Evaluated(Sym("F"), N(2), Sym("s")));

        TextRun f = box.Items.OfType<TextRun>().First(t => t.Text == "𝐹");
        TextRun s = box.Items.OfType<TextRun>().First(t => t.Text == "𝑠");
        Assert.True(s.Baseline > f.Baseline + (0.15F * Em));
        Assert.True(s.Size < f.Size);
        Assert.True(s.X > f.X + f.Width);
    }

    [Fact]
    public void OneSidedZero_HasARaisedSmallPlus()
    {
        MathBox box = Of(new MathNode.OneSided(N(0)));

        TextRun zero = box.Items.OfType<TextRun>().First(t => t.Text == "0");
        TextRun plus = box.Items.OfType<TextRun>().First(t => t.Text == "+");
        Assert.True(plus.Baseline < zero.Baseline);
        Assert.True(plus.Size < zero.Size);
    }

    [Theory]
    [InlineData(HighlightKind.New)]
    [InlineData(HighlightKind.Replaced)]
    [InlineData(HighlightKind.Note)]
    public void Highlight_PutsAMarkBehindTheContent_OfItsKind(HighlightKind kind)
    {
        MathBox plain = Of(Sym("x"));
        MathBox box = Of(new MathNode.Highlight(Sym("x"), kind));

        Mark mark = Assert.Single(box.Items.OfType<Mark>());
        Assert.Equal(kind, mark.Kind);
        Assert.True(mark.Width >= plain.Width);
        Assert.True(mark.Top <= -plain.Ascent);
        Assert.True(mark.Top + mark.Height >= plain.Descent);
    }

    [Fact]
    public void Cancel_StrikesFromTheLowerLeftToTheUpperRight_WithoutChangingTheSize()
    {
        MathBox plain = Of(Sym("s"));
        MathBox box = Of(new MathNode.Cancel(Sym("s")));

        Strike strike = Assert.Single(box.Items.OfType<Strike>());
        Assert.Equal((plain.Width, plain.Ascent, plain.Descent), (box.Width, box.Ascent, box.Descent));
        Assert.Equal(0F, strike.X);
        Assert.Equal(box.Descent, strike.Y, Tolerance);
        Assert.Equal(box.Width, strike.Dx, Tolerance);
        Assert.Equal(-box.Height, strike.Dy, Tolerance);
    }

    [Fact]
    public void Limit_PutsTheVariableUnderTheWord()
    {
        MathBox box = Of(new MathNode.Limit(Sym("F"), Sym("s"), N(0)));

        TextRun word = box.Items.OfType<TextRun>().Single(t => t.Text == "lim");
        TextRun variable = box.Items.OfType<TextRun>().First(t => t.Text == "𝑠");
        Assert.True(variable.Baseline > word.Baseline + (0.2F * Em));
        Assert.True(variable.Size < word.Size);
    }

    [Fact]
    public void Boxed_DrawsAFrameAroundTheContent()
    {
        MathBox plain = Of(Sym("x"));
        MathBox box = Of(new MathNode.Boxed(Sym("x")));

        Frame frame = Assert.Single(box.Items.OfType<Frame>());
        Assert.True(frame.Width > plain.Width + Em * 0.4F);
        Assert.True(frame.Height > plain.Height + Em * 0.4F);
        Assert.Equal(box.Width, frame.Width, Tolerance);
    }

    [Fact]
    public void Chain_AlignsTheEqualsSigns_InOneColumn()
    {
        MathBox box = Of(DisplayBuilder.ChainOf(Sym("y", "wy"), N(1), N(2)));

        TextRun[] equals = [.. box.Items.OfType<TextRun>().Where(t => t.Text == "=")];
        Assert.Equal(2, equals.Length);
        Assert.Equal(equals[0].X, equals[1].X, Tolerance);
        Assert.True(equals[1].Baseline > equals[0].Baseline + (0.5F * Em));
        // The right sides start at the same distance after the sign.
        TextRun one = box.Items.OfType<TextRun>().Single(t => t.Text == "1");
        TextRun two = box.Items.OfType<TextRun>().Single(t => t.Text == "2");
        Assert.Equal(one.X, two.X, Tolerance);
    }

    [Fact]
    public void FunctionApplication_AddsNoVisibleOperator()
    {
        MathBox box = Of(new MathNode.Function("sin", Sym("t")));

        Assert.DoesNotContain(box.Items.OfType<TextRun>(), t => t.Text.Contains('⁡', StringComparison.Ordinal));
        Assert.Contains(box.Items.OfType<TextRun>(), t => t.Text == "sin");
    }

    [Fact]
    public void RealFont_InkOfEveryNode_StaysInsideTheBox()
    {
        foreach (MathNode node in Nodes().Select(row => row.Data.Item2))
        {
            const float Size = 36;
            MathBox box = _renderer.Measure(node, Size, block: true);
            const int Margin = 40;
            using var image = new Bitmap((int)box.Width + (2 * Margin), (int)box.Height + (2 * Margin));
            using (Graphics g = Graphics.FromImage(image))
            {
                g.Clear(Color.White);
                _renderer.Draw(g, box, new PointF(Margin, Margin + box.Ascent), Color.Black);
            }

            Rectangle ink = Ink(image);
            float slack = 0.15F * Size;
            Assert.True(ink.Width > 0, "nothing drawn");
            Assert.True(ink.Left >= Margin - slack && ink.Right <= Margin + box.Width + slack, $"{node.GetType().Name}: ink {ink} outside the box width {box.Width}.");
            Assert.True(ink.Top >= Margin - slack && ink.Bottom <= Margin + box.Height + slack, $"{node.GetType().Name}: ink {ink} outside the box height {box.Height}.");
        }
    }

    [Fact]
    public void Snapshot_OfEveryNode()
    {
        const float Size = 30;
        MathBox[] boxes = [.. Nodes().Select(row => _renderer.Measure(row.Data.Item2, Size, block: true))];
        const int Margin = 12;
        int columns = 2;
        int rows = (boxes.Length + columns - 1) / columns;
        float cellWidth = boxes.Max(b => b.Width) + (2 * Margin);
        float cellHeight = boxes.Max(b => b.Height) + (2 * Margin);
        using var picture = new Bitmap((int)Math.Ceiling(cellWidth * columns), (int)Math.Ceiling(cellHeight * rows));
        using (Graphics g = Graphics.FromImage(picture))
        {
            g.Clear(Color.White);
            for (int i = 0; i < boxes.Length; i++)
            {
                float x = ((i % columns) * cellWidth) + Margin;
                float y = ((i / columns) * cellHeight) + Margin + boxes[i].Ascent;
                _renderer.Draw(g, boxes[i], new PointF(x, y), Color.Black);
            }
        }

        SnapshotAssert.Matches("formula-nodes", picture);
    }

    private static Rectangle Ink(Bitmap image)
    {
        int left = image.Width, top = image.Height, right = -1, bottom = -1;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                Color c = image.GetPixel(x, y);
                if (c.R < 200 || c.G < 200 || c.B < 200)
                {
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }
        }

        return right < 0 ? Rectangle.Empty : Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }
}
