using System.Collections.Immutable;
using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class AutoLayoutTests
{
    private static readonly string ExamplesDirectory =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static readonly string ApprovedDirectory =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Approved"));

    public static TheoryData<string> Examples
    {
        get
        {
            TheoryData<string> data = new();
            foreach (string path in Directory.EnumerateFiles(ExamplesDirectory, "*.blok").Order(StringComparer.Ordinal))
            {
                data.Add(Path.GetFileName(path));
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void Arrange_Example_NoOverlappingElementsNoWireThroughElementsNoSharedSegments(string fileName)
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(ExamplesDirectory, fileName))));
        (Element Element, GridRectangle Bounds)[] boxes = [.. diagram.Elements
            .Where(element => element is not BranchElement)
            .Select(element => (element, new ElementGeometry(element).Bounds))];

        for (int i = 0; i < boxes.Length; i++)
        {
            for (int j = i + 1; j < boxes.Length; j++)
            {
                GridRectangle a = boxes[i].Bounds;
                GridRectangle b = boxes[j].Bounds;
                Assert.False(
                    a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom,
                    $"{fileName}: {boxes[i].Element.Name} nachodzi na {boxes[j].Element.Name}.");
            }
        }

        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        foreach (Wire wire in diagram.Wires)
        {
            ImmutableArray<GridPoint> route = routes[wire.Id];
            foreach ((Element element, GridRectangle bounds) in boxes)
            {
                Assert.All(route.Zip(route.Skip(1)), segment => Assert.False(
                    RouteGeometry.SegmentCrossesInterior(segment.First, segment.Second, bounds),
                    $"{fileName}: przewód {Name(diagram, wire.From.ElementId)} → {Name(diagram, wire.To.ElementId)} przechodzi przez {element.Name}."));
            }

            foreach (Wire other in diagram.Wires.Where(other => other.From != wire.From && string.CompareOrdinal(other.Id, wire.Id) > 0))
            {
                Assert.False(
                    RouteGeometry.Overlap(route, routes[other.Id]),
                    $"{fileName}: przewody {Name(diagram, wire.From.ElementId)} → {Name(diagram, wire.To.ElementId)} i {Name(diagram, other.From.ElementId)} → {Name(diagram, other.To.ElementId)} leżą na sobie.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void Arrange_Example_KeepsStructureAndTransfers(string fileName)
    {
        Diagram original = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(ExamplesDirectory, fileName)));

        Diagram arranged = AutoLayout.Arrange(original);

        Assert.Equal(original.Wires, arranged.Wires);
        Assert.Equal(original.Elements.Select(element => (element.Id, element.Name, element.GetType())), arranged.Elements.Select(element => (element.Id, element.Name, element.GetType())));
        foreach (MasonResult result in MasonSolver.SolveAll(original))
        {
            Assert.Equal(result.Result, MasonSolver.Solve(arranged, result.InputName, result.OutputName).Result);
        }
    }

    [Theory]
    [InlineData("01")]
    [InlineData("07")]
    [InlineData("15")]
    public void Arrange_IsDeterministicAndIdempotent(string number)
    {
        string source = File.ReadAllText(Directory.EnumerateFiles(ExamplesDirectory, $"{number}-*.blok").Single());

        Diagram first = AutoLayout.Arrange(BlokScriptParser.Parse(source));
        Diagram second = AutoLayout.Arrange(BlokScriptParser.Parse(source));

        Assert.Equal(Describe(first), Describe(second));
        Assert.Equal(Describe(first), Describe(AutoLayout.Arrange(first)));
    }

    [Fact]
    public void Arrange_MainPathInOneRowFeedbackBelowReversedParallelAbove()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(ExamplesDirectory, "15-*.blok").Single())));
        int Row(string name) => new ElementGeometry(diagram.FindByName(name)!).Center.Y;

        string[] mainPath = ["U", "S1", "G1", "S2", "G2", "G3", "S3", "Y"];
        Assert.All(mainPath, name => Assert.Equal(Row("U"), Row(name)));
        Assert.True(Row("H1") > Row("U") && Row("H2") > Row("U"), "Sprzężenia powinny być pod torem głównym.");
        Assert.Equal(Orientation.Left, ((BlockElement)diagram.FindByName("H1")!).Orientation);
        Assert.True(Row("G4") < Row("U"), "Ścieżka równoległa powinna być nad torem głównym.");
        Assert.True(Row("H2") > Row("H1"), "Pętla zewnętrzna (H2) powinna być dalej od toru głównego niż wewnętrzna (H1).");

        SumElement s1 = (SumElement)diagram.FindByName("S1")!;
        Assert.Equal([Side.Left, Side.Bottom], s1.Inputs.Select(input => input.Side));
    }

    [Fact]
    public void Arrange_DisturbanceAndSecondOutput_AreAboveTheMainPath()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(ExamplesDirectory, "14-*.blok").Single())));
        int Row(string name) => new ElementGeometry(diagram.FindByName(name)!).Center.Y;

        Assert.True(Row("Z") < Row("U"));
        Assert.True(Row("E") < Row("U"));
        Assert.Equal(Row("U"), Row("Y"));
    }

    [Theory]
    [InlineData("03")]
    [InlineData("07")]
    public void Arrange_Example_MatchesApprovedLayout(string number)
    {
        string path = Directory.EnumerateFiles(ExamplesDirectory, $"{number}-*.blok").Single();
        string actual = Describe(AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(path))));
        string approvedPath = Path.Combine(ApprovedDirectory, $"layout-{number}.txt");
        string receivedPath = Path.Combine(ApprovedDirectory, $"layout-{number}.received.txt");

        string approved = File.Exists(approvedPath) ? File.ReadAllText(approvedPath).ReplaceLineEndings("\n") : "";
        if (approved != actual)
        {
            File.WriteAllText(receivedPath, actual, new UTF8Encoding(false));
        }
        else if (File.Exists(receivedPath))
        {
            File.Delete(receivedPath);
        }

        Assert.True(approved == actual, $"Układ różni się od {approvedPath}; nowy zapisano w {receivedPath}.");
    }

    // Readable description used by the approved files: one line per element, sorted by name.
    private static string Describe(Diagram diagram)
    {
        StringBuilder text = new();
        foreach (Element element in diagram.Elements.OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            text.Append(element.Name).Append(' ').Append(element.Position.X).Append(',').Append(element.Position.Y);
            switch (element)
            {
                case BlockElement block:
                    text.Append(block.Orientation == Orientation.Left ? " odwrócony" : "");
                    break;
                case SumElement sum:
                    text.Append(sum.Orientation == Orientation.Left ? " odwrócony" : "")
                        .Append(" wejścia: ")
                        .Append(string.Join(", ", sum.Inputs.Select(input => $"{(input.Sign == Sign.Minus ? "−" : "+")} {SideName(input.Side)}")));
                    break;
            }

            text.Append('\n');
        }

        return text.ToString();
    }

    private static string SideName(Side side) => side switch
    {
        Side.Left => "z lewej",
        Side.Right => "z prawej",
        Side.Top => "od góry",
        _ => "od dołu",
    };

    private static string Name(Diagram diagram, string id) => diagram.Elements.Single(element => element.Id == id).Name;
}
