using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public class BlokScriptPrinterTests
{
    [Fact]
    public void Print_AllExamples_ParseBackToSameDiagramStructure()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

        foreach (string path in Directory.EnumerateFiles(examples, "*.blok"))
        {
            Diagram original = BlokScriptParser.Parse(File.ReadAllText(path));
            string printed = BlokScriptPrinter.Print(original);
            Diagram reparsed = BlokScriptParser.Parse(printed);

            AssertDiagramStructure(original, reparsed);
            Assert.Equal(printed, BlokScriptPrinter.Print(reparsed));
        }
    }

    [Fact]
    public void Print_ShorterPathIntoLaterSumInput_KeepsSumInputOrder()
    {
        // The path through h2 is shorter, but h1 feeds the first input of S2.
        const string Script = "wejścia: Y\nwyjścia: X\nY -> S1 -> P1 -> h1 -> P2 -> S2 -> X\nP1 -> h2 -> -S2\nP2 -> -S1\n";
        Diagram original = BlokScriptParser.Parse(Script);

        string printed = BlokScriptPrinter.Print(original);
        Diagram reparsed = BlokScriptParser.Parse(printed);

        AssertDiagramStructure(original, reparsed);
    }

    [Fact]
    public void Print_SumWithUnconnectedFirstInput_StillPrintsRemainingWires()
    {
        Diagram complete = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n");
        SumElement sum = complete.Elements.OfType<SumElement>().Single();
        Wire firstInput = complete.Wires.Single(wire => wire.To.ElementId == sum.Id && wire.To.Index == 0);
        Diagram unfinished = complete.Disconnect(firstInput.Id);

        string printed = BlokScriptPrinter.Print(unfinished);

        Assert.Contains("-S1", printed);
        Assert.Contains("G1", printed);
    }

    [Fact]
    public void Print_IsDeterministicAndUsesStableParameterOrder()
    {
        Diagram diagram = Diagram.Empty.WithValue("K_p", "4").WithValue("T", "2")
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", default));

        string printed = BlokScriptPrinter.Print(diagram);

        Assert.Equal(printed, BlokScriptPrinter.Print(diagram));
        Assert.True(printed.IndexOf("K_p =", StringComparison.Ordinal) < printed.IndexOf("T =", StringComparison.Ordinal));
    }

    [Fact]
    public void Print_DslDocumentationExample_UsesForwardAndFeedbackChains()
    {
        const string Script = "tytuł: Pętla z zakłóceniem\nwejścia: U, Z\nwyjścia: Y\n\nU -> S1 -> G1 -> +S2 -> G2 -> P1 -> Y\nZ -> +S2\nP1 -> H1 -> -S1\n\nG1 = 10/(s+1)\nH1 = 0,5\n";
        Diagram diagram = BlokScriptParser.Parse(Script);

        string printed = BlokScriptPrinter.Print(diagram);

        Assert.True(printed.Contains("U -> +S1 -> G1 -> +S2 -> G2 -> P1 -> Y", StringComparison.Ordinal), printed);
        Assert.Contains("Z -> +S2", printed);
        Assert.Contains("P1 -> H1 -> -S1", printed);
    }

    [Fact]
    public void Print_FiveHundredGeneratedDiagrams_IsStableAndPreservesTransfers()
    {
        const int Seed = 20261208;
        Random random = new(Seed);
        for (int index = 0; index < 500; index++)
        {
            int blockCount = 1 + random.Next(8);
            int loopCount = random.Next(blockCount + 1);
            int interlockingLoopCount = random.Next(loopCount + 1);
            int diagramSeed = random.Next();
            RandomDiagramOptions options = new(blockCount, loopCount, interlockingLoopCount);
            Diagram diagram = new RandomDiagramGenerator(diagramSeed, options).Generate();
            string printed = BlokScriptPrinter.Print(diagram);

            try
            {
                Diagram reparsed = BlokScriptParser.Parse(printed);
                Assert.Equal(printed, BlokScriptPrinter.Print(reparsed));
                foreach (InputElement input in diagram.Elements.OfType<InputElement>())
                {
                    foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
                    {
                        Assert.Equal(
                            MasonSolver.Solve(diagram, input.Name, output.Name).Result,
                            MasonSolver.Solve(reparsed, input.Name, output.Name).Result);
                    }
                }
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Seed {Seed}, seed schematu {diagramSeed}, diagram {index}, opcje {options}:\n{printed}",
                    exception);
            }
        }
    }

    private static void AssertDiagramStructure(Diagram expected, Diagram actual)
    {
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Elements.Length, actual.Elements.Length);
        foreach (Element expectedElement in expected.Elements.OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            Element actualElement = Assert.Single(actual.Elements, element => element.Name == expectedElement.Name);
            Assert.Equal(expectedElement.GetType(), actualElement.GetType());
            if (expectedElement is BlockElement expectedBlock && actualElement is BlockElement actualBlock)
            {
                Assert.Equal(expectedBlock.Value, actualBlock.Value);
            }
            else if (expectedElement is SumElement expectedSum && actualElement is SumElement actualSum)
            {
                Assert.Equal(expectedSum.Inputs.Select(input => (input.Sign, input.Side)), actualSum.Inputs.Select(input => (input.Sign, input.Side)));
            }
        }

        Assert.Equal(expected.Values, actual.Values);
        Assert.Equal(expected.Expectations, actual.Expectations);
        Assert.Equal(Wires(expected), Wires(actual));
    }

    private static IEnumerable<(string Source, string Target, Sign? Sign)> Wires(Diagram diagram) =>
        diagram.Wires.Select(wire =>
        {
            string source = diagram.Elements.Single(element => element.Id == wire.From.ElementId).Name;
            Element target = diagram.Elements.Single(element => element.Id == wire.To.ElementId);
            Sign? sign = target is SumElement sum ? sum.Inputs[wire.To.Index].Sign : null;
            return (Source: source, Target: target.Name, Sign: sign);
        })
        .OrderBy(wire => wire.Source, StringComparer.Ordinal)
        .ThenBy(wire => wire.Target, StringComparer.Ordinal)
        .ThenBy(wire => wire.Sign);
}
