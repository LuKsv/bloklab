using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.SteadyState;

namespace BlokLab.Engine.Tests.SteadyState;

public class DisturbanceErrorTests
{
    private static Diagram Parse(string text) => BlokScriptParser.Parse(text);

    // The plant 1/(s+1) with the disturbance at its input; Y is the output.
    private const string Plant = "wejścia: R, D\nwyjścia: Y\n\nR -> S1 -> G1 -> S2 -> G2 -> P1 -> Y\nD -> +S2\nP1 -> -S1\n";

    [Fact]
    public void Example14_GivesTheSymbolicErrorTransfer()
    {
        Diagram diagram = ExampleDiagram("14-zaklocenie-i-uchyb.blok");

        DisturbanceError error = DisturbanceError.Of(diagram, "Z", "E");

        Assert.Equal(BlockValues.Parse("-H1/(1 + G1*G2*H1)"), error.Transfer);
        Assert.Null(error.Stable);
        Assert.Equal(SteadyStateKind.Finite, error.Value.Kind);
    }

    private static Diagram ExampleDiagram(string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", name);
        return BlokScriptParser.Parse(File.ReadAllText(path));
    }

    [Fact]
    public void Example14WithValues_GivesTheFinalValueOfTheDisturbance()
    {
        // G1 = 2/(s+1), G2 = 3/(s+2), H1 = 1: E/Z = −1/(1 + 6/((s+1)(s+2))) , E/Z at 0 = −1/(1 + 3) = −1/4.
        string script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", "14-zaklocenie-i-uchyb.blok"));
        script = string.Join('\n', script.Split('\n').Where(line => !line.StartsWith("oczekiwane", StringComparison.Ordinal))) + "\nG1 = 2/(s+1)\nG2 = 3/(s+2)\nH1 = 1\n";

        DisturbanceError error = DisturbanceError.Of(BlokScriptParser.Parse(script), "Z", "E");

        Assert.True(error.Stable);
        Assert.Equal(BlockValues.Parse("-1/4"), error.Value.Value);
        Assert.False(error.Cancelled);
    }

    [Fact]
    public void ProportionalController_LeavesAnErrorFromADisturbanceAtThePlantInput()
    {
        // C = 4, P = 1/(s+1): Y/D = P/(1 + C·P) = 1/(s + 5), at 0: 1/5.
        DisturbanceError error = DisturbanceError.Of(Parse(Plant + "G1 = 4\nG2 = 1/(s+1)\n"), "D", "Y");

        Assert.True(error.Stable);
        Assert.Equal(BlockValues.Parse("1/5"), error.Value.Value);
        Assert.False(error.Cancelled);
    }

    [Fact]
    public void AnIntegratorInTheController_RemovesTheDisturbanceCompletely()
    {
        // C = 4/s: Y/D = P/(1 + C·P) = s/(s^2 + s + 4), zero at the origin.
        DisturbanceError error = DisturbanceError.Of(Parse(Plant + "G1 = 4/s\nG2 = 1/(s+1)\n"), "D", "Y");

        Assert.True(error.Stable);
        Assert.Equal(BlockValues.Parse("0"), error.Value.Value);
        Assert.True(error.Cancelled);
    }

    [Fact]
    public void AnIntegratorAfterTheDisturbancePoint_DoesNotHelp()
    {
        // C = 4, P = 1/(s(s+1)) (the integrator is in the plant, after the disturbance enters): Y/D = 1/(s^2 + s + 4), at 0: 1/4.
        DisturbanceError error = DisturbanceError.Of(Parse(Plant + "G1 = 4\nG2 = 1/(s*(s+1))\n"), "D", "Y");

        Assert.True(error.Stable);
        Assert.Equal(BlockValues.Parse("1/4"), error.Value.Value);
        Assert.False(error.Cancelled);
    }

    [Fact]
    public void AnUnstableLoop_HasNoSteadyState()
    {
        DisturbanceError error = DisturbanceError.Of(Parse(Plant + "G1 = 4/s\nG2 = 1/(s*(s+1))\n"), "D", "Y");

        Assert.False(error.Stable);
        Assert.Equal(SteadyStateKind.None, error.Value.Kind);
    }

    [Fact]
    public void ANonExistingPair_IsRejectedInPolish()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => DisturbanceError.Of(Parse(Plant + "G1 = 4\nG2 = 1\n"), "Q", "Y"));

        Assert.Contains("nie ma pary", exception.Message);
    }
}
