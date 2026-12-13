using BlokLab.Algebra.Display;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Tasks;

/// <summary>Eight worked "frequency characteristics" tasks; the margins and the verdict were found by hand (see StabilityMarginsTests).</summary>
public class FrequencyWorkedTasksTests
{
    private static string AllText(TaskResult result) =>
        string.Join("\n", result.Solutions.SelectMany(solution => solution.Steps.SelectMany(step => step.Formulas).Append(solution.Result)).Select(TextFormatter.Format));

    private static string Verdict(TaskResult result) => result.Solutions[1].Steps[^1].Body.ToPlainText();

    // open loop, text that must appear in the margins, closed loop verdict
    [Theory]
    [InlineData("1/(s*(s+1)*(s+2))", "ωπ = 1,414 rad/s,  GM = 6 = 15,563 dB", "stabilny")]
    [InlineData("1/(s*(s+1))", "PM = 51,827°", "stabilny")]
    [InlineData("1/(s+1)^3", "GM = 8 = 18,062 dB", "stabilny")]
    [InlineData("10/(s*(s+1)*(s+2))", "GM = 0,6 = −4,437 dB", "niestabilny")]
    [InlineData("1000/(s+1)", "PM = 90,057°", "stabilny")]
    [InlineData("1/s^2", "PM = 0°", "granicy stabilności")]   // s² + 1: the curve is the negative real axis and passes through -1
    [InlineData("2/(s-1)", "PM = 60°", "stabilny")]
    [InlineData("6/(s*(s+1)*(s+2))", "GM = 1 = 0 dB", "granicy stabilności")]
    public void WorkedTask_GivesTheHandMarginsAndVerdict(string openLoop, string margin, string verdict)
    {
        TaskResult result = new FrequencyTaskType().Solve(openLoop);

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        Assert.Equal(2, result.Solutions.Length);
        Assert.Contains(margin, AllText(result), StringComparison.Ordinal);
        Assert.Contains(verdict, Verdict(result), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1/(s*(s+1)*(s+2))")]
    [InlineData("10/(s*(s+1)*(s+2))")]
    [InlineData("2/(s-1)")]
    [InlineData("1/(s+1)^3")]
    public void TheNyquistCount_IsConfirmedByTheRouthTableOfTheClosedLoop(string openLoop) =>
        Assert.Contains("kryterium Routha dla układu zamkniętego", new FrequencyTaskType().Solve(openLoop).Solutions[1].VerifiedBy);

    [Fact]
    public void TheAsymptotesComeFirst_WithTheirOwnVerification()
    {
        TaskResult result = new FrequencyTaskType().Solve("10*(s+1)/(s*(s+10))");

        Assert.Equal("Wykres Bodego, asymptoty", result.Solutions[0].Method);
        Assert.Contains("porównanie z dokładnym modułem |G(jω)|", result.Solutions[0].VerifiedBy);
    }

    [Fact]
    public void AnImproperTransfer_StillGivesMarginsButSaysNyquistCannotBeUsed()
    {
        TaskResult result = new FrequencyTaskType().Solve("(s+1)^2/(s+2)");

        Assert.True(result.Succeeded);
        Assert.Contains("niewłaściwa", Verdict(result), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("K/(s+1)")]
    [InlineData("(")]
    public void BadInput_IsAPolishMessage_NotAnException(string input)
    {
        TaskResult result = new FrequencyTaskType().Solve(input);

        Assert.False(result.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(result.Errors[0]));
    }

    [Fact]
    public void TheExample_IsRegistered_AndSolves()
    {
        ITaskType type = TaskTypeRegistry.Default.Find("czestotliwosc")!;

        Assert.True(type.Solve(type.Example).Succeeded);
    }
}
