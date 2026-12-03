using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class NamingTests
{
    [Fact]
    public void NextBlockName_NoBlocks_ReturnsG1()
    {
        Assert.Equal("G1", Naming.NextBlockName(Diagram.Empty));
    }

    [Fact]
    public void NextBlockName_UsesLargestExistingNumber()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right))
            .AddElement(new BlockElement("e2", "G3", default, null, Orientation.Right));

        Assert.Equal("G4", Naming.NextBlockName(diagram));
    }

    [Fact]
    public void NextBlockName_ReversedBlockUsesHNames()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "H1", default, null, Orientation.Left))
            .AddElement(new BlockElement("e2", "H3", default, null, Orientation.Left));

        Assert.Equal("H4", Naming.NextBlockName(diagram, Orientation.Left));
    }

    [Theory]
    [InlineData(Orientation.Right, "G1")]
    [InlineData(Orientation.Up, "G1")]
    [InlineData(Orientation.Down, "G1")]
    public void NextBlockName_OnlyLeftOrientationUsesReversedPrefix(Orientation orientation, string expected)
    {
        Assert.Equal(expected, Naming.NextBlockName(Diagram.Empty, orientation));
    }

    [Fact]
    public void NextBlockName_UnknownOrientationIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Naming.NextBlockName(Diagram.Empty, (Orientation)99));
    }

    [Fact]
    public void NextSubstituteBlockName_UsesLargestReplacementNumber()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G_z1", default, null, Orientation.Right))
            .AddElement(new BlockElement("e2", "G_z3", default, null, Orientation.Right));

        Assert.Equal("G_z4", Naming.NextSubstituteBlockName(diagram));
    }

    [Fact]
    public void NextSubstituteBlockName_SkipsAUserNameThatWouldCollide()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G_z1", default, null, Orientation.Right))
            .AddElement(new BlockElement("e2", "G_z3", default, null, Orientation.Right))
            .AddElement(new InputElement("e3", "G_z4", default));

        Assert.Equal("G_z5", Naming.NextSubstituteBlockName(diagram));
    }

    [Fact]
    public void NextSumName_UsesLargestExistingNumber()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new SumElement("e1", "S1", default, [], Orientation.Right))
            .AddElement(new SumElement("e2", "S4", default, [], Orientation.Right));

        Assert.Equal("S5", Naming.NextSumName(diagram));
    }

    [Fact]
    public void NextBranchName_UsesLargestExistingNumber()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BranchElement("e1", "P1", default))
            .AddElement(new BranchElement("e2", "P3", default));

        Assert.Equal("P4", Naming.NextBranchName(diagram));
    }

    [Fact]
    public void NextInputName_ReturnsUThenZThenNextNumber()
    {
        Diagram diagram = Diagram.Empty;

        Assert.Equal("U", Naming.NextInputName(diagram));
        diagram = diagram.AddElement(new InputElement("e1", "U", default));
        Assert.Equal("Z", Naming.NextInputName(diagram));
        diagram = diagram.AddElement(new InputElement("e2", "Z", default));
        diagram = diagram.AddElement(new InputElement("e3", "Z3", default));
        Assert.Equal("Z4", Naming.NextInputName(diagram));
    }

    [Fact]
    public void NextInputName_SkipsAnOccupiedPreferredName()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "U", default, null, Orientation.Right))
            .AddElement(new OutputElement("e2", "Z", default));

        Assert.Equal("Z2", Naming.NextInputName(diagram));
    }

    [Fact]
    public void NextOutputName_ReturnsYThenNextNumberAndSkipsCollisions()
    {
        Diagram diagram = Diagram.Empty;

        Assert.Equal("Y", Naming.NextOutputName(diagram));
        diagram = diagram.AddElement(new OutputElement("e1", "Y", default));
        diagram = diagram.AddElement(new BlockElement("e2", "Y2", default, null, Orientation.Right));
        Assert.Equal("Y3", Naming.NextOutputName(diagram));
    }

    [Fact]
    public void EveryGeneratedName_IsUniqueAcrossAllElementKinds()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "G1", default))
            .AddElement(new OutputElement("e2", "S1", default))
            .AddElement(new BranchElement("e3", "P1", default))
            .AddElement(new BlockElement("e4", "G_z1", default, null, Orientation.Right));

        string[] names =
        [
            Naming.NextBlockName(diagram),
            Naming.NextSubstituteBlockName(diagram),
            Naming.NextSumName(diagram),
            Naming.NextBranchName(diagram),
            Naming.NextInputName(diagram),
            Naming.NextOutputName(diagram),
        ];

        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(names, name => diagram.FindByName(name) is not null);
    }
}
