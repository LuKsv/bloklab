using BlokLab.Algebra.Display;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Tasks;

public class NewTaskTypesTests
{
    private static string AllText(TaskResult result) => string.Join("\n", result.Solutions.SelectMany(solution => solution.Steps.SelectMany(step => step.Formulas).Append(solution.Result)).Select(TextFormatter.Format));

    [Fact]
    public void Registry_ListsAllTypesWithUniqueIds()
    {
        Assert.Equal(["schemat", "stabilnosc", "uchyb", "odpowiedz", "ulamki", "czestotliwosc", "stan", "obwody", "elektryczne"], TaskTypeRegistry.Default.Types.Select(type => type.Id));
        Assert.All(TaskTypeRegistry.Default.Types, type => Assert.False(string.IsNullOrWhiteSpace(type.Description)));
    }

    [Fact]
    public void EveryTypesExample_Solves() =>
        Assert.All(TaskTypeRegistry.Default.Types, type => Assert.True(type.Solve(type.Example).Succeeded, type.Id));

    [Fact]
    public void Stability_WithAParameter_GivesTheCondition()
    {
        TaskResult result = new StabilityTaskType().Solve(new StabilityTaskType().Example);

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.Solutions.Length);
        Assert.Contains("0 < K < 6", AllText(result));
    }

    [Fact]
    public void Stability_Numeric_IsConfirmedByBothCriteria()
    {
        TaskResult result = new StabilityTaskType().Solve("s^3 + 2*s^2 + 3*s + 1");

        Assert.Contains("kryterium Hurwitza", result.Solutions[^1].VerifiedBy);
    }

    [Fact]
    public void Stability_BadInput_IsAPolishMessage()
    {
        TaskResult result = new StabilityTaskType().Solve("   ");

        Assert.False(result.Succeeded);
        Assert.Contains("Wpisz", result.Errors[0]);
    }

    [Fact]
    public void SteadyState_ExampleHasTypeOneAndRampError()
    {
        TaskResult result = new SteadyStateTaskType().Solve(new SteadyStateTaskType().Example);

        Assert.True(result.Succeeded);
        Assert.Contains("typ 1", AllText(result));
        Assert.Contains("1/2", AllText(result));
        Assert.Contains("stałe uchybowe", result.Solutions[1].VerifiedBy);
    }

    [Fact]
    public void SteadyState_UnstableLoop_WarnsInPolish()
    {
        TaskResult result = new SteadyStateTaskType().Solve("4/(s*(s+1)*(s-3))");

        Assert.Contains(result.Solutions[1].Warnings, warning => warning.Contains("nie jest stabilny", StringComparison.Ordinal));
    }

    [Fact]
    public void SteadyState_ParameterIsRejected()
    {
        Assert.False(new SteadyStateTaskType().Solve("K/(s+1)").Succeeded);
    }

    [Fact]
    public void Response_GivesStepImpulseAndRamp()
    {
        TaskResult result = new ResponseTaskType().Solve(new ResponseTaskType().Example);

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.Solutions.Length);
        Assert.All(result.Solutions, solution => Assert.Contains("transformata wyniku", solution.VerifiedBy));
    }

    [Fact]
    public void Response_IrrationalPoles_AreAMessage()
    {
        TaskResult result = new ResponseTaskType().Solve("1/(s^2+2*s+3)");

        Assert.False(result.Succeeded);
        Assert.Contains("niewymierne", result.Errors[0]);
    }

    [Fact]
    public void Fractions_ExampleIsVerified()
    {
        TaskResult result = new PartialFractionsTaskType().Solve(new PartialFractionsTaskType().Example);

        Assert.True(result.Succeeded);
        Assert.Contains("sumowanie ułamków", result.Solutions[0].VerifiedBy);
    }

    [Theory]
    [InlineData("(")]
    [InlineData("1/")]
    [InlineData("")]
    public void Fractions_BadInput_NeverThrows(string input) =>
        Assert.False(new PartialFractionsTaskType().Solve(input).Succeeded);
}
