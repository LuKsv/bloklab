using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class DiagramValidatorTests
{
    [Fact]
    public void EmptyDiagram_ReportsMissingInputAndOutput()
    {
        Issue[] issues = [.. DiagramValidator.Validate(Diagram.Empty)];

        Assert.Equal(["diagram.input.missing", "diagram.output.missing"], issues.Select(issue => issue.Code));
        Assert.All(issues, issue => Assert.Equal(IssueSeverity.Error, issue.Severity));
        Assert.All(issues, issue => Assert.Empty(issue.ElementIds));
        Assert.Contains("Dodaj", issues[0].Message);
    }

    [Fact]
    public void UnconnectedBlock_ReportsInputErrorAndUnusedOutputWarning()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", default))
            .AddElement(new BlockElement("e3", "G1", default, null, Orientation.Right));

        Issue[] issues = [.. DiagramValidator.Validate(diagram)];

        Issue input = Assert.Single(issues, issue => issue.Code == "element.input.unconnected" && issue.ElementIds.Contains("e3"));
        Issue output = Assert.Single(issues, issue => issue.Code == "block.output.unused");
        Assert.Equal(IssueSeverity.Error, input.Severity);
        Assert.Equal(["e3"], input.ElementIds);
        Assert.Contains("Blok G1 nie ma wejścia", input.Message);
        Assert.Equal(IssueSeverity.Warning, output.Severity);
        Assert.Contains("połącz go", output.Message);
    }

    [Fact]
    public void BranchWithoutOutgoingWire_IsAnError()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", default))
            .AddElement(new BranchElement("e3", "P1", default));

        Issue issue = Assert.Single(DiagramValidator.Validate(diagram), item => item.Code == "branch.output.unused");

        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Equal(["e3"], issue.ElementIds);
        Assert.Contains("Rozgałęzienie P1", issue.Message);
    }

    [Fact]
    public void DuplicateNames_ReportBothElements()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "U", default));

        Issue issue = Assert.Single(DiagramValidator.Validate(diagram), item => item.Code == "element.name.duplicate");

        Assert.Equal(["e1", "e2"], issue.ElementIds);
        Assert.Contains("Zmień nazwę", issue.Message);
    }

    [Theory]
    [InlineData("Gp")]
    [InlineData("s")]
    [InlineData("")]
    public void InvalidOrReservedName_IsReported(string name)
    {
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("e1", name, default));

        Issue issue = Assert.Single(DiagramValidator.Validate(diagram), item => item.Code == "element.name.invalid");

        Assert.Equal(["e1"], issue.ElementIds);
        Assert.Contains("Nazwa", issue.Message);
    }

    [Fact]
    public void InvalidBlockValue_ReportsOneBasedPosition()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("e1", "G1", default, "1/(s+", Orientation.Right));

        Issue issue = Assert.Single(DiagramValidator.Validate(diagram), item => item.Code == "block.value.invalid");

        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Contains("Wartość bloku G1", issue.Message);
        Assert.Contains("przy znaku", issue.Message);
        Assert.Contains("e1", issue.ElementIds);
    }

    [Fact]
    public void SumWithoutInputs_IsReported()
    {
        Diagram diagram = Diagram.Empty.AddElement(new SumElement("e1", "S1", default, [], Orientation.Right));

        Issue issue = Assert.Single(DiagramValidator.Validate(diagram), item => item.Code == "sum.inputs.missing");

        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Contains("Sumator S1 nie ma wejść", issue.Message);
    }

    [Theory]
    [MemberData(nameof(ValidExamples))]
    public void ValidExample_HasNoIssues(Diagram diagram)
    {
        Assert.Empty(DiagramValidator.Validate(diagram));
    }

    public static TheoryData<Diagram> ValidExamples =>
    [
        new DiagramBuilder()
            .Input("U").Sum("S1").Block("G1").Branch("P1").Output("Y")
            .Add(new BlockElement("", "H1", default, null, Orientation.Left))
            .Connect("P1", "H1")
            .Connect("H1", "S1", Sign.Minus)
            .Build(),
        new DiagramBuilder()
            .Input("U").Sum("S1").Block("G1").Sum("S2").Block("G2").Branch("P1")
            .Output("Y").Output("E")
            .Add(new InputElement("", "Z", default))
            .Add(new BlockElement("", "H1", default, null, Orientation.Left))
            .Connect("Z", "S2")
            .Connect("S1", "E")
            .Connect("P1", "H1")
            .Connect("H1", "S1", Sign.Minus)
            .Build(),
        new DiagramBuilder()
            .Input("U").Sum("S1").Sum("S2").Block("G1").Sum("S3").Block("G2")
            .Branch("P1").Block("G3").Branch("P2").Output("Y")
            .Add(new BlockElement("", "H1", default, null, Orientation.Left))
            .Add(new BlockElement("", "H2", default, null, Orientation.Left))
            .Connect("P1", "H1")
            .Connect("H1", "S2")
            .Connect("P2", "H2")
            .Connect("H2", "S3", Sign.Minus)
            .Connect("P2", "S1", Sign.Minus)
            .Build(),
    ];
}
