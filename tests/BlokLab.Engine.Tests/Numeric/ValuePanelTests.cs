using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class ValuePanelTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static Diagram Example(string number) => BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, $"{number}-*.blok").Single()));

    [Fact]
    public void Example09_ListsBothBlocksWithTheirValues_AndNothingStaysSymbolic()
    {
        ValuePanel panel = ValuePanel.Of(Example("09"));

        Assert.Equal(["G1", "G2"], panel.Entries.Select(e => e.Name));
        Assert.All(panel.Entries, entry => Assert.Equal(ValueKind.Block, entry.Kind));
        Assert.Equal("1/(s+1)", panel.Find("G1")!.Text);
        Assert.Equal("2/s", panel.Find("G2")!.Text);
        Assert.Empty(panel.Remaining);
    }

    [Fact]
    public void Example12_ParameterBlockKeepsItsValue_AndSymbolsAreSorted()
    {
        ValuePanel panel = ValuePanel.Of(Example("12"));

        Assert.Equal(["G1", "K_p"], panel.Entries.Select(e => e.Name));
        Assert.Equal("4", panel.Find("K_p")!.Text);
        Assert.Empty(panel.Remaining);
    }

    [Fact]
    public void ClearingAValue_MakesTheSymbolStayInTheResult()
    {
        Diagram diagram = ValuePanel.SetText(Example("12"), "K_p", "  ");

        ValuePanel panel = ValuePanel.Of(diagram);

        Assert.Equal(["K_p"], panel.Remaining.Select(e => e.Name));
        Assert.Equal(string.Empty, panel.Find("K_p")!.Text);
        Assert.Null(panel.Find("K_p")!.Error);
    }

    [Fact]
    public void ParameterUsedInAValue_GetsItsOwnRow_WithoutValue()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("", "G1", default, "K/(s+T)", Orientation.Right));

        ValuePanel panel = ValuePanel.Of(diagram);

        Assert.Equal(["G1", "K", "T"], panel.Entries.Select(e => e.Name));
        Assert.Equal([ValueKind.Block, ValueKind.Parameter, ValueKind.Parameter], panel.Entries.Select(e => e.Kind));
        Assert.Equal(["K", "T"], panel.Remaining.Select(e => e.Name));
        Assert.True(panel.Find("G1")!.HasValue);
    }

    [Fact]
    public void SettingAParameter_RemovesItFromTheRemainingSymbols()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("", "G1", default, "K/(s+T)", Orientation.Right));

        ValuePanel panel = ValuePanel.Of(ValuePanel.SetText(diagram, "K", "5"));

        Assert.Equal(["T"], panel.Remaining.Select(e => e.Name));
        Assert.Equal("5", panel.Find("K")!.Text);
    }

    [Fact]
    public void InvalidText_IsReportedInPolish_AndTheSymbolStaysSymbolic()
    {
        Diagram diagram = ValuePanel.SetText(Example("09"), "G1", "1/(s+");

        ValueEntry entry = ValuePanel.Of(diagram).Find("G1")!;

        Assert.False(string.IsNullOrWhiteSpace(entry.Error));
        Assert.False(entry.HasValue);
        Assert.True(entry.StaysSymbolic);
    }

    [Fact]
    public void DivisionByZero_AndSelfReference_AreErrors()
    {
        Diagram zero = ValuePanel.SetText(Example("09"), "G2", "1/0");
        Diagram self = ValuePanel.SetText(Example("09"), "G2", "2*G2");

        Assert.Contains("zero", ValuePanel.Of(zero).Find("G2")!.Error, StringComparison.Ordinal);
        Assert.Contains("samej siebie", ValuePanel.Of(self).Find("G2")!.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParametersDependingOnEachOtherInACircle_AreAnErrorOnTheBlock()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("", "G1", default, "K/(s+1)", Orientation.Right));
        diagram = ValuePanel.SetText(ValuePanel.SetText(diagram, "K", "2*T"), "T", "K");

        Assert.Contains("w kółko", ValuePanel.Of(diagram).Find("G1")!.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void SetText_ChangesTheBlockValue_AndKeepsTheOtherBlocks()
    {
        Diagram changed = ValuePanel.SetText(Example("09"), "G1", "3/(s+2)");

        ValuePanel panel = ValuePanel.Of(changed);

        Assert.Equal("3/(s+2)", panel.Find("G1")!.Text);
        Assert.Equal("2/s", panel.Find("G2")!.Text);
    }
}
