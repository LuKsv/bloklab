using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>A result wider than its card shrinks to fit instead of losing its beginning (WIN-024).</summary>
public class MathViewFitTests
{
    private static MathNode Wide() => DisplayBuilder.FromExpr(ExprParser.Parse("G1*G2*G3/(1 + G1*G2*G3 - G1*G2*H1 + G2*G3*H2)").Value!);

    [Fact]
    public void FitWidth_WideFormula_IsShrunkToTheWidth()
    {
        using var view = new MathView { Node = Wide(), FitWidth = true };
        float natural = view.Box!.Width;
        int width = (int)(natural * 0.8F);

        MathBox fitted = view.BoxFor(width)!;

        Assert.True(fitted.Width <= width, $"{fitted.Width} > {width}");
        Assert.True(fitted.Width >= natural * 0.6F * 0.9F);
    }

    [Fact]
    public void WithoutFitWidth_TheFormulaKeepsItsSize()
    {
        using var view = new MathView { Node = Wide() };

        Assert.Equal(view.Box!.Width, view.BoxFor(50)!.Width);
    }

    [Fact]
    public void FitWidth_FormulaThatFits_IsNotChanged()
    {
        using var view = new MathView { Node = Wide(), FitWidth = true };

        Assert.Same(view.Box, view.BoxFor((int)view.Box!.Width + 10));
    }
}
