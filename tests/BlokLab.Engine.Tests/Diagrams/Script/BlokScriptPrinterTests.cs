using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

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
    public void Print_IsDeterministicAndUsesStableParameterOrder()
    {
        Diagram diagram = Diagram.Empty.WithValue("K_p", "4").WithValue("T", "2")
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", default));

        string printed = BlokScriptPrinter.Print(diagram);

        Assert.Equal(printed, BlokScriptPrinter.Print(diagram));
        Assert.True(printed.IndexOf("K_p =", StringComparison.Ordinal) < printed.IndexOf("T =", StringComparison.Ordinal));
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

    private static IEnumerable<(string Source, string Target, int TargetIndex, Sign? Sign)> Wires(Diagram diagram) =>
        diagram.Wires.Select(wire =>
        {
            string source = diagram.Elements.Single(element => element.Id == wire.From.ElementId).Name;
            Element target = diagram.Elements.Single(element => element.Id == wire.To.ElementId);
            Sign? sign = target is SumElement sum ? sum.Inputs[wire.To.Index].Sign : null;
            return (source, target.Name, wire.To.Index, sign);
        });
}
