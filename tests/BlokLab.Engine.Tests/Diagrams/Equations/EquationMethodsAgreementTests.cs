using System.Text;
using System.Text.Json.Nodes;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class EquationMethodsAgreementTests
{
    [Fact]
    public void CrossCheck_DeliberateMismatch_ThrowsWithBothResults()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y");

        InternalConsistencyException exception = Assert.Throws<InternalConsistencyException>(() =>
            CrossCheck.Verify(diagram, MasonSolver.Solve, (_, _, _) => RationalFunction.Zero));

        Assert.Equal("U", exception.InputName);
        Assert.Equal("Y", exception.OutputName);
        Assert.Equal(RationalFunction.Of(new Symbol("G1")), exception.MasonResult);
        Assert.Equal(RationalFunction.Zero, exception.CramerResult);
        Assert.Contains("Mason", exception.Message);
        Assert.Contains("Cramer", exception.Message);
    }

    [Theory]
    [InlineData("wejścia: U\nwyjścia: Y, W\nU -> G1 -> P1 -> Y\nP1 -> W")]
    [InlineData("wejścia: U\nwyjścia: Y, W\nU -> S1 -> P1 -> Y\nP1 -> W\nP1 -> H1 -> -S1")]
    [InlineData("wejścia: U\nwyjścia: Y, W\nU -> S1 -> G1 -> P1 -> Y\nP1 -> P2 -> W\nP2 -> H1 -> -S1")]
    public void Solve_OutputsReadingOneSignal_AgreeWithMason(string script)
    {
        Diagram diagram = BlokScriptParser.Parse(script);

        AssertAllMethodsAgree(diagram);
        Assert.Contains(SignalEquations.Build(diagram).Equations, equation =>
            equation.Name == "W" && equation.Terms is [{ SourceName: "Y", Gain.IsOne: true }]);
    }

    [Theory]
    [InlineData("S1", "X")]
    [InlineData("G1", "X")]
    [InlineData("U", "R")]
    [InlineData("S1", "G2")]
    [InlineData("S1", "Y")]
    public void Solve_LabelledWire_AgreesWithMason(string source, string label)
    {
        Diagram diagram = WithLabel(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> G2 -> P1 -> Y\nP1 -> H1 -> -S1"), source, label);

        AssertAllMethodsAgree(diagram);
    }

    [Fact]
    public void Solve_TwoSumsWithTheSameLabel_KeepsSignalsApart()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> G2 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> H2 -> -S2");
        diagram = WithLabel(WithLabel(diagram, "S1", "X"), "S2", "X");

        Assert.Equal(["X", "E1", "Y"], SignalEquations.Build(diagram).Equations.Select(equation => equation.Name));
        AssertAllMethodsAgree(diagram);
    }

    [Fact]
    public void Solve_RandomDiagramsWithTwoOutputs_CramerSubstitutionAndMasonAgree()
    {
        const int Seed = 20261206;
        Random random = new(Seed);
        for (int index = 0; index < 500; index++)
        {
            string script = RandomScript(random);
            Diagram diagram;
            try
            {
                diagram = BlokScriptParser.Parse(script);
            }
            catch (FormatException)
            {
                continue;
            }

            try
            {
                AssertAllMethodsAgree(diagram);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"Seed {Seed}, diagram {index}:\n{script}", exception);
            }
        }
    }

    [Fact]
    public void Solve_FiveHundredGeneratedDiagrams_MasonMatchesCramerForEveryTransfer()
    {
        const int Seed = 20261207;
        Random random = new(Seed);
        for (int index = 0; index < 500; index++)
        {
            int blockCount = 1 + random.Next(8);
            int loopCount = random.Next(blockCount + 1);
            int interlockingLoopCount = random.Next(loopCount + 1);
            int diagramSeed = random.Next();
            RandomDiagramOptions options = new(blockCount, loopCount, interlockingLoopCount);
            Diagram diagram = new RandomDiagramGenerator(diagramSeed, options).Generate();

            try
            {
                foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
                {
                    Assert.Equal(mason.Result, CramerSolver.Solve(diagram, mason.InputName, mason.OutputName));
                }
            }
            catch (Exception exception)
            {
                string script = BlokScriptPrinter.Print(diagram);
                throw new InvalidOperationException(
                    $"Seed {Seed}, seed schematu {diagramSeed}, diagram {index}, opcje {options}:\n{script}",
                    exception);
            }
        }
    }

    private static void AssertAllMethodsAgree(Diagram diagram)
    {
        CrossCheck.Verify(diagram);
        foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
        {
            Assert.Equal(mason.Result, CramerSolver.Solve(diagram, mason.InputName, mason.OutputName));
            Assert.Equal(
                MasonExplainer.Explain(diagram, mason).Result,
                SubstitutionSolver.Solve(diagram, mason.InputName, mason.OutputName).Result);
        }
    }

    // Small diagrams where any signal may feed any sum, block or output, so outputs often share a signal.
    private static string RandomScript(Random random)
    {
        int sums = random.Next(1, 5);
        int blocks = random.Next(1, 7);
        List<string> sources = ["U", "Z"];
        sources.AddRange(Enumerable.Range(1, sums).Select(number => $"S{number}"));
        sources.AddRange(Enumerable.Range(1, blocks).Select(number => $"G{number}"));
        StringBuilder script = new("wejścia: U, Z\nwyjścia: Y, E\n");
        string Pick() => sources[random.Next(sources.Count)];
        for (int number = 1; number <= sums; number++)
        {
            script.Append($"{Pick()} -> S{number}\n{Pick()} -> {(random.Next(2) == 0 ? "-" : "+")}S{number}\n");
        }

        for (int number = 1; number <= blocks; number++)
        {
            // A block reads an input, a sum or an earlier block, so blocks alone never close a loop.
            script.Append($"{sources[random.Next(sources.Count - blocks + number - 1)]} -> G{number}\n");
        }

        return script.Append($"{Pick()} -> Y\n{Pick()} -> E\n").ToString();
    }

    private static Diagram WithLabel(Diagram diagram, string sourceName, string label)
    {
        string sourceId = diagram.FindByName(sourceName)!.Id;
        JsonObject json = JsonNode.Parse(DiagramJson.Serialize(diagram))!.AsObject();
        json["wires"]!.AsArray().Select(node => node!.AsObject())
            .First(wire => wire["fromElementId"]!.GetValue<string>() == sourceId)["label"] = label;
        return DiagramJson.Deserialize(json.ToJsonString());
    }
}
