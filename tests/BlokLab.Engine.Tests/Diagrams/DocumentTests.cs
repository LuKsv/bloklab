using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams;

public class DocumentTests
{
    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    private static readonly Diagram Task = Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
    private static readonly Diagram Step = Parse("wejścia: U\nwyjścia: Y\nU -> G2 -> Y\n");

    [Fact]
    public void Of_HasOneVersionCalledTask()
    {
        Document document = Document.Of(Task);

        Assert.Equal([Document.TaskName], document.Versions.Select(v => v.Name));
        Assert.Same(Task, document.Active.Diagram);
    }

    [Fact]
    public void WithVersion_AppendsAndActivates_StepNamesCount()
    {
        Document document = Document.Of(Task);

        Document next = document.WithVersion(document.NextStepName(), Step);
        Document third = next.WithVersion(next.NextStepName(), Task);

        Assert.Equal(["Zadanie", "Krok 1", "Krok 2"], third.Versions.Select(v => v.Name));
        Assert.Equal(2, third.ActiveIndex);
        Assert.Single(document.Versions);
    }

    [Fact]
    public void WithActive_AndWithActiveDiagram_ChangeOnlyTheActiveVersion()
    {
        Document document = Document.Of(Task).WithVersion("Krok 1", Step).WithActive(0);

        Document changed = document.WithActiveDiagram(Step);

        Assert.Same(Step, changed.Versions[0].Diagram);
        Assert.Same(Step, changed.Versions[1].Diagram);
        Assert.Same(Task, document.Versions[0].Diagram);
        Assert.Throws<ArgumentOutOfRangeException>(() => document.WithActive(5));
    }

    [Fact]
    public void NoVersions_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Document([]));
    }

    [Fact]
    public void Json_RoundTripsVersionsAndTheActiveOne()
    {
        Document document = Document.Of(Task).WithVersion("Krok 1", Step).WithVersion("Mój krok", Task).WithActive(1);

        Document read = DocumentJson.Deserialize(DocumentJson.Serialize(document));

        Assert.Equal(["Zadanie", "Krok 1", "Mój krok"], read.Versions.Select(v => v.Name));
        Assert.Equal(1, read.ActiveIndex);
        Assert.Equal(BlokScriptPrinter.Print(Step), BlokScriptPrinter.Print(read.Versions[1].Diagram));
    }

    [Fact]
    public void OneVersionDocument_WritesExactlyTheDiagramFormat()
    {
        Assert.Equal(DiagramJson.Serialize(Task), DocumentJson.Serialize(Document.Of(Task)));
    }

    [Fact]
    public void OldFile_LoadsAsOneVersion_AndDiagramJsonReadsTheTaskOfAFileWithVersions()
    {
        Document fromOld = DocumentJson.Deserialize(DiagramJson.Serialize(Task));
        Assert.Single(fromOld.Versions);

        string withVersions = DocumentJson.Serialize(Document.Of(Task).WithVersion("Krok 1", Step));
        Diagram taskOnly = DiagramJson.Deserialize(withVersions);

        Assert.Equal(BlokScriptPrinter.Print(Task), BlokScriptPrinter.Print(taskOnly));
    }

    [Fact]
    public void DamagedVersionList_IsRejectedWithAPolishMessage()
    {
        string json = DocumentJson.Serialize(Document.Of(Task).WithVersion("Krok 1", Step)).Replace("\"name\": \"Krok 1\"", "\"name\": \"\"", StringComparison.Ordinal);

        FormatException error = Assert.Throws<FormatException>(() => DocumentJson.Deserialize(json));

        Assert.Contains("wersji", error.Message, StringComparison.Ordinal);
    }
}
