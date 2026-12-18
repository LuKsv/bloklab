using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Tests.Snapshots;
using BlokLab.WinForms.Theming;
using static BlokLab.WinForms.Formulas.MathPrimitive;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>Primes as in print: x″ and x‴ are one mark each, close to the letter and as large as it.</summary>
public class PrimeLayoutTests
{
    private const float Em = 20F;
    private static readonly MathLayout Layout = new(new FakeMathFont());

    [Theory]
    [InlineData(1, "′")]
    [InlineData(2, "″")]
    [InlineData(3, "‴")]
    public void APrime_InASolution_FollowsTheLetter_AtItsSize(int order, string marks)
    {
        MathBox box = Layout.Layout(new MathNode.Derivative(new MathNode.Symbol("x"), order), Em);

        TextRun letter = box.Items.OfType<TextRun>().First();
        TextRun prime = box.Items.OfType<TextRun>().Single(run => run.Text == marks);
        Assert.Equal(Em, prime.Size);
        Assert.Equal(letter.Baseline, prime.Baseline);
        Assert.Equal(letter.X + letter.Width, prime.X, 0.01F);
        Assert.Equal(prime.X + prime.Width, box.Width, 0.01F);
    }

    private static float Width(string text)
    {
        using var editor = new EquationEditor { Size = new Size(600, 60), Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);
        editor.Text = text;
        editor.Document.MoveEnd();
        return editor.CaretBounds.X;
    }

    [Fact]
    public void InTheField_TwoApostrophes_AreOneDoublePrime_NarrowerThanTwoSingleOnes()
    {
        float letter = Width("x");
        float one = Width("x'") - letter;
        float two = Width("x''") - letter;
        float three = Width("x'''") - letter;

        Assert.True(two < 2 * one, $"x″ takes {two}, two single primes {2 * one}.");
        Assert.True(three < 3 * one, $"x‴ takes {three}, three single primes {3 * one}.");
        using var editor = new EquationEditor { Text = "x''" };
        Assert.Equal("x''", editor.Text);
    }

    [Fact]
    public void ThePreview_OfAnEquationWithPrimes_LooksAsApproved()
    {
        Assert.True(OdeParser.TryParse("x''' + 2x'' + 4x' + 13x = 0", out OdeTask? task, out _));
        var renderer = new MathNodeRenderer();
        MathBox box = renderer.Measure(task.Equation.ToMathNode(), 28, block: true);
        const int Margin = 12;
        using var picture = new Bitmap((int)Math.Ceiling(box.Width) + (2 * Margin), (int)Math.Ceiling(box.Height) + (2 * Margin));
        using (Graphics g = Graphics.FromImage(picture))
        {
            g.Clear(Color.White);
            renderer.Draw(g, box, new PointF(Margin, Margin + box.Ascent), Color.Black);
        }

        SnapshotAssert.Matches("prime-preview", picture);
    }
}
