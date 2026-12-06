using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams;

public sealed class RandomDiagramGeneratorTests
{
    [Fact]
    public void Generate_OneThousandSeededDiagrams_PassesValidation()
    {
        HashSet<Sign> feedbackSigns = [];
        for (int seed = 0; seed < 1000; seed++)
        {
            int blockCount = 1 + seed % 8;
            int loopCount = seed % (blockCount + 1);
            int interlockingLoopCount = loopCount == 0 ? 0 : seed % (loopCount + 1);
            RandomDiagramOptions options = new(blockCount, loopCount, interlockingLoopCount);
            Diagram diagram = new RandomDiagramGenerator(seed, options).Generate();
            Issue[] issues = [.. DiagramValidator.Validate(diagram)];

            Assert.True(issues.Length == 0, $"Seed {seed}, opcje {options}: {string.Join(" | ", issues.Select(issue => issue.Message))}");
            foreach (SumElement sum in diagram.Elements.OfType<SumElement>())
            {
                for (int inputIndex = 0; inputIndex < sum.Inputs.Length; inputIndex++)
                {
                    Wire? wire = diagram.IncomingWire(PortRef.In(sum.Id, inputIndex));
                    if (diagram.Elements.First(element => element.Id == wire!.From.ElementId) is BlockElement block
                        && block.Name.StartsWith("H", StringComparison.Ordinal))
                    {
                        feedbackSigns.Add(sum.Inputs[inputIndex].Sign);
                    }
                }
            }
        }

        Assert.Contains(Sign.Plus, feedbackSigns);
        Assert.Contains(Sign.Minus, feedbackSigns);
    }

    [Fact]
    public void Generate_SameSeedAndOptions_ProducesSameDiagram()
    {
        const int Seed = 20261206;
        RandomDiagramOptions options = new(7, 4, 3);

        Diagram first = new RandomDiagramGenerator(Seed, options).Generate();
        Diagram second = new RandomDiagramGenerator(Seed, options).Generate();

        Assert.Equal(DiagramJson.Serialize(first), DiagramJson.Serialize(second));
    }

    [Fact]
    public void Generate_InterlockingLoops_ShareDownstreamPathAndIncludeDisturbance()
    {
        RandomDiagramOptions options = new(5, 3, 3);
        Diagram diagram = new RandomDiagramGenerator(1234, options).Generate();
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, "U", "Y");
        SignalFlowLoop[] loops = [.. LoopFinder.Find(graph)];

        Assert.Equal(3, loops.Length);
        Assert.All(loops, loop => Assert.Contains(loop.Branches, branch =>
            branch.DiagramElement is BlockElement block && block.Name.StartsWith("H", StringComparison.Ordinal)));
        Assert.All(loops[1..], loop => Assert.NotEmpty(loops[0].NodeIds.Intersect(loop.NodeIds, StringComparer.Ordinal)));
        InputElement disturbance = Assert.IsType<InputElement>(diagram.FindByName("Z"));
        Assert.Contains(diagram.Wires, wire => wire.From.ElementId == disturbance.Id);
    }

    [Fact]
    public void Generate_SeededDiagrams_AgreeAcrossMasonCramerAndSubstitution()
    {
        const int Seed = 20261206;
        Random random = new(Seed);

        for (int index = 0; index < 50; index++)
        {
            int blockCount = 3 + random.Next(4);
            int loopCount = random.Next(1, Math.Min(blockCount, 4) + 1);
            int interlockingLoopCount = random.Next(loopCount + 1);
            RandomDiagramOptions options = new(blockCount, loopCount, interlockingLoopCount);
            Diagram diagram = new RandomDiagramGenerator(random.Next(), options).Generate();

            try
            {
                CrossCheck.Verify(diagram);
                foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
                {
                    Assert.Equal(mason.Result, CramerSolver.Solve(diagram, mason.InputName, mason.OutputName));
                    MathNode expected = mason.Result is null
                        ? new MathNode.Text("Układ osobliwy")
                        : DisplayBuilder.FromRational(mason.ValueSubstitutedResult!);
                    Assert.Equal(expected, SubstitutionSolver.Solve(diagram, mason.InputName, mason.OutputName).Result);
                }
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"Seed {Seed}, diagram {index}, opcje {options}.", exception);
            }
        }
    }

    [Fact]
    public void Generate_InvalidOptions_ThrowsPolishArgumentError()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RandomDiagramGenerator(1, new RandomDiagramOptions(0, 0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RandomDiagramGenerator(1, new RandomDiagramOptions(2, 3, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RandomDiagramGenerator(1, new RandomDiagramOptions(2, 1, 2)));
    }
}
