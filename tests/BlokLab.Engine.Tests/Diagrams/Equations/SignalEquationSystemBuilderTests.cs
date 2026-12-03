using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class SignalEquationSystemBuilderTests
{
    [Fact]
    public void Build_Example01_MatchesHandCalculatedMatrix()
    {
        Diagram diagram = ParseExample("01-*");

        SignalEquationSystem system = SignalEquationSystemBuilder.Build(SignalEquations.Build(diagram), "U");

        Assert.Equal(["E1", "Y"], system.Unknowns);
        Assert.Equal([Polynomial.One, Polynomial.Of(new Symbol("H1"))], system.Matrix[0]);
        Assert.Equal([-Polynomial.Of(new Symbol("G1")), Polynomial.One], system.Matrix[1]);
        Assert.Equal([Polynomial.One, Polynomial.Zero], system.InputVector);
        Assert.Equal("U", system.InputName);
    }

    [Theory]
    [InlineData("U", 0)]
    [InlineData("Z", 1)]
    public void Build_Example06_RetainsOnlySelectedInput(string inputName, int activeRow)
    {
        Diagram diagram = ParseExample("06-*");

        SignalEquationSystem system = SignalEquationSystemBuilder.Build(SignalEquations.Build(diagram), inputName);

        Assert.Equal(["E1", "E2", "Y"], system.Unknowns);
        Assert.Equal(3, system.Matrix.Length);
        Assert.All(system.Matrix, row => Assert.Equal(3, row.Length));
        for (int index = 0; index < system.InputVector.Length; index++)
        {
            Assert.Equal(index == activeRow ? Polynomial.One : Polynomial.Zero, system.InputVector[index]);
        }
    }

    private static Diagram ParseExample(string pattern)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        return BlokScriptParser.Parse(File.ReadAllText(example));
    }
}
