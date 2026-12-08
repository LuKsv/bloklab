using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.Services;

namespace BlokLab.Web.Tests.Services;

public sealed class ExampleLibraryTests
{
    private static readonly string ExamplesDirectory =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    [Fact]
    public void Examples_ContainEveryRepositoryExampleInOrder()
    {
        string[] files = [.. Directory.EnumerateFiles(ExamplesDirectory, "*.blok").Select(Path.GetFileName).Order(StringComparer.Ordinal)!];

        Assert.Equal(files, new ExampleLibrary().Examples.Select(example => example.FileName));
    }

    [Fact]
    public void Load_EveryExample_ParsesAndIsArrangedWithoutOverlaps()
    {
        ExampleLibrary library = new();
        foreach (ExampleInfo example in library.Examples)
        {
            Diagram diagram = library.Load(example.FileName);

            Assert.NotEmpty(diagram.Elements);
            Assert.Equal(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(ExamplesDirectory, example.FileName))).Wires, diagram.Wires);
            GridRectangle[] boxes = [.. diagram.Elements.Where(element => element is not BranchElement).Select(element => new ElementGeometry(element).Bounds)];
            for (int i = 0; i < boxes.Length; i++)
            {
                for (int j = i + 1; j < boxes.Length; j++)
                {
                    Assert.False(
                        boxes[i].X < boxes[j].Right && boxes[j].X < boxes[i].Right && boxes[i].Y < boxes[j].Bottom && boxes[j].Y < boxes[i].Bottom,
                        $"{example.FileName}: elementy nachodzą na siebie.");
                }
            }
        }
    }

    [Fact]
    public void Examples_HaveNumbersAndTitlesFromFiles()
    {
        ExampleInfo example = new ExampleLibrary().Examples.Single(item => item.Number == "07");

        Assert.Equal("07-ogata-zazebione.blok", example.FileName);
        Assert.Equal("Trzy zazębione pętle (Ogata)", example.Title);
    }

    [Fact]
    public void Source_UnknownExample_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ExampleLibrary().Source("99-nie-ma.blok"));
    }
}
