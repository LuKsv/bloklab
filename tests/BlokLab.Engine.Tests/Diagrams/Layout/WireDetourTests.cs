using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tests.Diagrams.Reduction;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

/// <summary>Wires do not go round the output: a short route under the diagram (with a crossing at a right angle) is better.</summary>
public class WireDetourTests
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    private static Diagram Load(string file) =>
        AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));

    /// <summary>The total length of the wires of the diagram, in grid units.</summary>
    internal static int TotalLength(Diagram diagram) =>
        WireRouter.RouteAll(diagram).Values.Sum(route => Enumerable.Range(0, route.Length - 1)
            .Sum(index => Math.Abs(route[index + 1].X - route[index].X) + Math.Abs(route[index + 1].Y - route[index].Y)));

    [Theory]
    [MemberData(nameof(Files))]
    public void NoWire_GoesRightOfTheOutput(string file)
    {
        Diagram diagram = Load(file);
        int output = diagram.Elements.OfType<OutputElement>().Max(element => new ElementGeometry(element).Bounds.X);
        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);

        Assert.All(diagram.Wires, wire => Assert.True(routes[wire.Id].All(point => point.X <= output), $"{file}: {wire.Id}"));
    }

    [Theory]
    [InlineData("11-dwie-petle-zazebione.blok", 148)]
    [InlineData("26-trzy-tory-rownolegle.blok", 88)]
    public void TheWires_AreShorterThanTheDetoursRoundTheOutput(string file, int before)
    {
        Assert.True(TotalLength(Load(file)) < before, $"{file}: {TotalLength(Load(file))}");
    }
}
