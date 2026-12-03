using BlokLab.Engine.Diagrams;
using System.Text.RegularExpressions;

namespace BlokLab.Engine.Tests.Diagrams;

public class DiagramJsonTests
{
    [Fact]
    public void Serialize_MatchesApprovedVersionOneFile()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(1, 2)))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(3, 2)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));

        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Approved", "diagram-v1.json"))
            .Replace("\r\n", "\n", StringComparison.Ordinal).Trim();

        Assert.Equal(expected, DiagramJson.Serialize(diagram).Replace("\r\n", "\n", StringComparison.Ordinal).Trim());
    }

    [Fact]
    public void SerializeAndDeserialize_RoundTripsEveryDiagramField()
    {
        Diagram diagram = Diagram.Empty.WithTitle("Example")
            .AddElement(new InputElement("e1", "U", new GridPoint(1, 2)))
            .AddElement(new SumElement("e2", "S1", new GridPoint(2, 2), [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Top)], Orientation.Down))
            .AddElement(new BlockElement("e3", "G1", new GridPoint(3, 2), "K/(s+1)", Orientation.Up))
            .AddElement(new BranchElement("e4", "P1", new GridPoint(4, 2)))
            .AddElement(new OutputElement("e5", "Y", new GridPoint(5, 2)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2", 0))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"))
            .Connect(PortRef.Out("e3"), PortRef.In("e4"))
            .Connect(PortRef.Out("e4"), PortRef.In("e5"))
            .WithValue("K", "4")
            .WithExpectations([new DiagramExpectation("Y", "U", "4/(s+1)", DiagramExpectationMode.Numeric)]);

        Diagram actual = DiagramJson.Deserialize(DiagramJson.Serialize(diagram));
        Assert.Equal(diagram.Title, actual.Title);
        Assert.Equal(diagram.Elements.Length, actual.Elements.Length);
        for (int index = 0; index < diagram.Elements.Length; index++)
        {
            Element expected = diagram.Elements[index];
            Element found = actual.Elements[index];
            Assert.Equal(expected.GetType(), found.GetType());
            Assert.Equal(expected.Id, found.Id);
            Assert.Equal(expected.Name, found.Name);
            Assert.Equal(expected.Position, found.Position);
            if (expected is SumElement expectedSum && found is SumElement foundSum)
            {
                Assert.Equal(expectedSum.Orientation, foundSum.Orientation);
                Assert.Equal(expectedSum.Inputs, foundSum.Inputs);
            }
            else if (expected is BlockElement expectedBlock && found is BlockElement foundBlock)
            {
                Assert.Equal(expectedBlock.Value, foundBlock.Value);
                Assert.Equal(expectedBlock.Orientation, foundBlock.Orientation);
            }
        }

        Assert.Equal(diagram.Wires.Length, actual.Wires.Length);
        for (int index = 0; index < diagram.Wires.Length; index++)
        {
            Assert.Equal(diagram.Wires[index].Id, actual.Wires[index].Id);
            Assert.Equal(diagram.Wires[index].From, actual.Wires[index].From);
            Assert.Equal(diagram.Wires[index].To, actual.Wires[index].To);
            Assert.Equal(diagram.Wires[index].Waypoints.AsEnumerable(), actual.Wires[index].Waypoints.AsEnumerable());
            Assert.Equal(diagram.Wires[index].Label, actual.Wires[index].Label);
        }
        Assert.Equal(diagram.Values, actual.Values);
        Assert.Equal(diagram.Expectations.AsEnumerable(), actual.Expectations.AsEnumerable());
    }

    [Theory]
    [InlineData("{\"format\":\"other\",\"version\":1}", "format")]
    [InlineData("{\"format\":\"bloklab-diagram\",\"version\":2}", "Wersja")]
    public void Deserialize_UnsupportedFormatOrVersion_ExplainsProblem(string json, string expectedMessage)
    {
        FormatException exception = Assert.Throws<FormatException>(() => DiagramJson.Deserialize(json));

        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public void Deserialize_InvalidJson_ExplainsHowToFix()
    {
        FormatException exception = Assert.Throws<FormatException>(() => DiagramJson.Deserialize("{"));

        Assert.Contains("poprawny JSON", exception.Message);
    }

    [Fact]
    public void FormatDocument_Example_IsReadable()
    {
        string documentation = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "FORMAT.md"));
        Match example = Regex.Match(documentation, "```json\\s*(.*?)\\s*```", RegexOptions.Singleline);
        Assert.True(example.Success, "docs/FORMAT.md must contain a JSON example.");

        Diagram diagram = DiagramJson.Deserialize(example.Groups[1].Value);

        Assert.Equal(["U", "Y"], diagram.Elements.Select(element => element.Name));
        Assert.Single(diagram.Wires);
    }
}
