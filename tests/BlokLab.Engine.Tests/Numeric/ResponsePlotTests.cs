using System.Collections.Immutable;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public sealed class ResponsePlotTests
{
    private const string Task2 = "e 1 0\nR 1 2\nC 2 0\ne(t) = u0*(1 - e^(-t/(R*C)))\nwyjście: uC\nuC(0) = 0\npolicz: odpowiedź";

    private static TimeExpr Response(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.Empty(errors);
        return CircuitResponse.Solve(task!).Output;
    }

    private static Dictionary<string, double> Ones(TimeExpr response) =>
        ResponsePlot.Parameters(response).ToDictionary(name => name, _ => 1.0, StringComparer.Ordinal);

    [Fact]
    public void Task2_NeedsRCAndU0()
    {
        Assert.Equal(["C", "R", "u0"], ResponsePlot.Parameters(Response(Task2)));
    }

    [Fact]
    public void Task2_ForOnes_IsOneMinusExpMinusTExp()
    {
        TimeExpr response = Response(Task2);

        IReadOnlyList<(double Time, double Value)> samples = ResponsePlot.Sample(response, Ones(response));

        Assert.Equal(ResponsePlot.SampleCount, samples.Count);
        Assert.Equal(5, samples[^1].Time, 9);
        Assert.All(samples, sample => Assert.Equal(1 - Math.Exp(-sample.Time) - (sample.Time * Math.Exp(-sample.Time)), sample.Value, 9));
    }

    [Fact]
    public void TheTimeAxis_FollowsTheSlowestTimeConstant()
    {
        TimeExpr response = Response(Task2);
        Dictionary<string, double> values = Ones(response);
        values["R"] = 4;

        Assert.Equal(20, ResponsePlot.EndTime(response, values), 9);
        Assert.Equal(10, ResponsePlot.EndTime(Response("e 1 0\nR 1 2\nC 2 0\ne(t) = 5\nwyjście: uR\npolicz: odpowiedź").Times(0), values), 9);
    }

    [Theory]
    [InlineData("2", 2)]
    [InlineData("0,5", 0.5)]
    [InlineData("1/4", 0.25)]
    [InlineData("-3", -3)]
    public void AValue_IsReadAsANumber(string text, double expected)
    {
        Assert.True(ResponsePlot.TryValue("R", text, out double value, out string? error), error);
        Assert.Equal(expected, value, 12);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc+")]
    [InlineData("R")]
    public void AWrongValue_GivesAPolishMessage(string text)
    {
        Assert.False(ResponsePlot.TryValue("R", text, out _, out string? error));
        Assert.StartsWith("Wpisz liczbę jako wartość R", error, StringComparison.Ordinal);
    }
}
