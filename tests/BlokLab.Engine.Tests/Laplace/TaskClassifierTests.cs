using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The kind of a typed task (LWE-008): the six tasks of the set, other notations, headings and ambiguous texts.</summary>
public sealed class TaskClassifierTests
{
    [Theory]
    [InlineData("F(s) = 2/(s^2(3s+1))", LaplaceTaskKind.Inverse)]
    [InlineData("Y(s) = 2/((s+2)(s-3)^2)", LaplaceTaskKind.Inverse)]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", LaplaceTaskKind.DifferentialEquation)]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", LaplaceTaskKind.DifferentialEquation)]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", LaplaceTaskKind.DifferentialEquation)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", LaplaceTaskKind.DifferentialEquation)]
    public void TheTasksOfTheSet_AreRecognized(string text, LaplaceTaskKind kind)
    {
        TaskClassification result = TaskClassifier.Classify(text);

        Assert.Equal(kind, result.Kind);
        Assert.False(result.IsAmbiguous);
    }

    [Theory]
    [InlineData("1/(s+1)", LaplaceTaskKind.Inverse)]
    [InlineData("e^(-2s)/s", LaplaceTaskKind.Inverse)]
    [InlineData("f(t) = 3te^(-2t)", LaplaceTaskKind.Forward)]
    [InlineData("t^2 e^(-t)", LaplaceTaskKind.Forward)]
    [InlineData("sin(3t)", LaplaceTaskKind.Forward)]
    [InlineData("2*t", LaplaceTaskKind.Forward)]
    [InlineData("d^2x/dt^2 + x = 1(t)", LaplaceTaskKind.DifferentialEquation)]
    [InlineData("x' = -x + y\ny' = -y, x(0) = 1, y(0) = 0", LaplaceTaskKind.EquationSystem)]
    [InlineData("x' = y; y' = -x; x(0) = 1; y(0) = 0", LaplaceTaskKind.EquationSystem)]
    [InlineData("e^(-t) ∗ sin(t)", LaplaceTaskKind.Convolution)]
    [InlineData("splot e^(-t) i 1(t)", LaplaceTaskKind.Convolution)]
    public void OtherNotations_AreRecognized(string text, LaplaceTaskKind kind) =>
        Assert.Equal(kind, TaskClassifier.Classify(text).Kind);

    [Theory]
    [InlineData("5")]
    [InlineData("1/2")]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("2,5")]
    [InlineData("e^(-t)*sin(t)")]
    [InlineData("t*e^(-2t)")]
    [InlineData("sin(t) * cos(2t)")]
    [InlineData("1(t)*e^(-t)")]
    [InlineData("f(t) = t*t")]
    public void AmbiguousTexts_ReturnTheCandidates(string text)
    {
        TaskClassification result = TaskClassifier.Classify(text);

        Assert.True(result.IsAmbiguous, text);
        Assert.Null(result.Kind);
        Assert.Equal(2, result.Candidates.Count);
    }

    [Fact]
    public void AConstant_IsAnOriginalOrATransform()
    {
        Assert.Equal([LaplaceTaskKind.Inverse, LaplaceTaskKind.Forward], TaskClassifier.Classify("5").Candidates);
    }

    [Fact]
    public void AProductOfTimeFunctions_IsATransformOrAConvolution()
    {
        Assert.Equal([LaplaceTaskKind.Forward, LaplaceTaskKind.Convolution], TaskClassifier.Classify("e^(-t)*sin(t)").Candidates);
    }

    [Theory]
    [InlineData("5", "Znaleźć oryginał", LaplaceTaskKind.Inverse)]
    [InlineData("5", "Wyznaczyć transformatę Laplace’a", LaplaceTaskKind.Forward)]
    [InlineData("e^(-t)*sin(t)", "Obliczyć splot funkcji", LaplaceTaskKind.Convolution)]
    [InlineData("e^(-t)*sin(t)", "Znaleźć transformatę", LaplaceTaskKind.Forward)]
    [InlineData("F(s) = 1/(s(s+1))", "Wyznaczyć wartość początkową i końcową", LaplaceTaskKind.LimitValues)]
    [InlineData("F(s) = 1/(s(s+1))", "ZNALEZC ORYGINAL", LaplaceTaskKind.Inverse)]
    public void TheHeading_PicksAmongTheKindsTheTextAllows(string text, string heading, LaplaceTaskKind kind) =>
        Assert.Equal(kind, TaskClassifier.Classify(text, heading).Kind);

    [Theory]
    [InlineData("F(s) = 1/(s+1)", "Rozwiązać równania różniczkowe", LaplaceTaskKind.Inverse)]
    [InlineData("v'' + v = 0", "Znaleźć oryginał", LaplaceTaskKind.DifferentialEquation)]
    [InlineData("x' = y; y' = -x", "Rozwiązać równania", LaplaceTaskKind.EquationSystem)]
    public void AHeadingTheTextDoesNotAllow_IsIgnored(string text, string heading, LaplaceTaskKind kind) =>
        Assert.Equal(kind, TaskClassifier.Classify(text, heading).Kind);

    [Theory]
    [InlineData("Rozwiązać układ równań", LaplaceTaskKind.EquationSystem)]
    [InlineData("Obliczyć splot", LaplaceTaskKind.Convolution)]
    [InlineData("Znaleźć transformatę odwrotną", LaplaceTaskKind.Inverse)]
    [InlineData("Twierdzenia o wartościach granicznych", LaplaceTaskKind.LimitValues)]
    public void TheWordsOfAHeading_PointAtKinds(string heading, LaplaceTaskKind kind) =>
        Assert.Contains(kind, TaskClassifier.FromHeading(heading));

    [Fact]
    public void AHeadingWithoutKnownWords_PointsAtNothing() =>
        Assert.Empty(TaskClassifier.FromHeading("Zestaw 1"));

    [Theory]
    [InlineData("x'' + 4x' + = 0")]
    [InlineData("1/(s+")]
    [InlineData("sin(")]
    [InlineData("")]
    public void ATextThatIsNoTask_GetsAPolishMessage(string text)
    {
        TaskClassification result = TaskClassifier.Classify(text);

        Assert.False(result.IsRecognized);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
        Assert.DoesNotContain("exception", result.Message, StringComparison.OrdinalIgnoreCase);
    }
}
