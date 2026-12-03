using BlokLab.Algebra.Display;
using BlokLab.WinForms.State;

namespace BlokLab.WinForms.Tests.State;

/// <summary>The same cases as the website's ExpressionPreviewTests: both versions must answer alike.</summary>
public class ExpressionPreviewTests
{
    private static string Show(MathNode? node) => UnicodeFormatter.Format(node!);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Empty_IsNeitherResultNorError(string? text)
    {
        ExpressionPreview preview = ExpressionPreview.Of(text);

        Assert.True(preview.IsEmpty);
        Assert.Null(preview.Error);
    }

    [Fact]
    public void SumOfFractions_SimplifiedToOneFraction()
    {
        ExpressionPreview preview = ExpressionPreview.Of("1/(s+1) + 1/(s+2)");

        Assert.Equal("1/(s + 1) + 1/(s + 2)", Show(preview.Typed));
        Assert.Equal("(2s + 3)/(s² + 3s + 2)", Show(preview.Simplified));
        Assert.Null(preview.Error);
    }

    [Fact]
    public void FirstOrderLag_TypedKeepsShape_SimplifiedInCanonicalOrder()
    {
        ExpressionPreview preview = ExpressionPreview.Of("K/(Ts+1)");

        Assert.Equal("K/(Ts + 1)", Show(preview.Typed));
        Assert.Equal("K/(Ts + 1)", Show(preview.Simplified));
    }

    [Fact]
    public void Feedback_Cancels()
    {
        ExpressionPreview preview = ExpressionPreview.Of("(G1/(1+G1H1))/(G1)");

        Assert.Equal("1/(1 + G₁H₁)", Show(preview.Simplified));
    }

    [Fact]
    public void UnfinishedFormula_ErrorAtTheEnd()
    {
        ExpressionPreview preview = ExpressionPreview.Of("1/(s+");

        Assert.Null(preview.Typed);
        Assert.Equal(5, preview.ErrorPosition);
        Assert.Contains("urywa się", preview.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void UnexpectedCharacter_ErrorAtThatCharacter()
    {
        ExpressionPreview preview = ExpressionPreview.Of("1/(s+1))");

        Assert.Equal(7, preview.ErrorPosition);
        Assert.Contains("„)”", preview.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("1/(s-s)")]
    [InlineData("0^-1")]
    public void DivisionByZero_TypedShown_ErrorWithoutPosition(string text)
    {
        ExpressionPreview preview = ExpressionPreview.Of(text);

        Assert.NotNull(preview.Typed);
        Assert.Null(preview.Simplified);
        Assert.Equal(Ui.ExpressionDivideByZero, preview.Error);
        Assert.Null(preview.ErrorPosition);
    }
}
