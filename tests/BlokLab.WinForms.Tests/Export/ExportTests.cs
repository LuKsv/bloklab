using System.Xml.Linq;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Export;

namespace BlokLab.WinForms.Tests.Export;

/// <summary>Export of the picture to SVG and PNG and the solution as Markdown (WIN-017).</summary>
public class ExportTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-export-" + Guid.NewGuid().ToString("N"));

    public ExportTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    public static TheoryData<string> Examples()
    {
        var data = new TheoryData<string>();
        foreach (string file in ExampleFiles.FileNames)
        {
            data.Add(file);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void Svg_OfEveryExample_IsWellFormed_AndHasEveryElementAndWire(string example)
    {
        Diagram diagram = ExampleFiles.Load(example);

        XDocument svg = XDocument.Parse(DiagramSvgWriter.Write(diagram));
        XNamespace ns = "http://www.w3.org/2000/svg";

        Assert.Equal(ns + "svg", svg.Root!.Name);
        Assert.Equal(diagram.Elements.OfType<BlockElement>().Count(), svg.Descendants(ns + "rect").Count(e => (string?)e.Attribute("class") == "block"));
        Assert.Equal(diagram.Elements.OfType<SumElement>().Count(), svg.Descendants(ns + "circle").Count(e => (string?)e.Attribute("class") == "sum"));
        Assert.Equal(diagram.Elements.OfType<BranchElement>().Count(), svg.Descendants(ns + "circle").Count(e => (string?)e.Attribute("class") == "branch"));
        Assert.Equal(diagram.Wires.Length, svg.Descendants(ns + "polyline").Count());
        string text = string.Concat(svg.Descendants(ns + "text").Select(e => e.Value));
        foreach (Element element in diagram.Elements.Where(e => e is InputElement or OutputElement))
        {
            Assert.Contains(element.Name, text);
        }
    }

    [Fact]
    public void Svg_IsTheSameEveryTime_AndTheDarkOneHasADarkBackground()
    {
        Diagram diagram = ExampleFiles.Load(ExampleFiles.FileNames[0]);

        Assert.Equal(DiagramSvgWriter.Write(diagram), DiagramSvgWriter.Write(diagram));
        Assert.Contains("#ffffff", DiagramSvgWriter.Write(diagram));
        Assert.Contains("#1b1e24", DiagramSvgWriter.Write(diagram, dark: true));
    }

    [Fact]
    public void Svg_OfAnEmptyDiagram_IsStillAValidPicture()
    {
        XDocument svg = XDocument.Parse(DiagramSvgWriter.Write(Diagram.Empty));

        Assert.Equal("svg", svg.Root!.Name.LocalName);
    }

    [Fact]
    public void Svg_EscapesSpecialCharactersOfNames()
    {
        Diagram diagram = BlokScriptTitled();

        Assert.DoesNotContain("<&>", DiagramSvgWriter.Write(diagram));
        XDocument.Parse(DiagramSvgWriter.Write(diagram));
    }

    private static Diagram BlokScriptTitled() => ExampleFiles.Load(ExampleFiles.FileNames[0]).WithTitle("A <&> B");

    [Fact]
    public void ExportPicture_WritesAPngAndAnSvgFile_AndSaysSoWhenThereIsNothing()
    {
        using var form = new MainForm(() => false);
        Assert.False(form.CopyPicture());
        Assert.Equal(Ui.ExportNothing, form.ExportPicture(Path.Combine(_directory, "pusty.png")));
        Assert.False(File.Exists(Path.Combine(_directory, "pusty.png")));

        form.OpenExample(ExampleFiles.FileNames[0]);
        string png = Path.Combine(_directory, "a.png");
        string svg = Path.Combine(_directory, "a.svg");

        Assert.Null(form.ExportPicture(png));
        Assert.Null(form.ExportPicture(svg));

        byte[] header = File.ReadAllBytes(png).Take(8).ToArray();
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], header);
        Assert.StartsWith("<svg", File.ReadAllText(svg));
    }

    [Fact]
    public void Png_IsFittedAndNotBlank()
    {
        using Bitmap picture = DiagramImage.Render(ExampleFiles.Load(ExampleFiles.FileNames[0]), BlokLab.WinForms.Theming.Theme.Light, 800);

        Assert.InRange(Math.Max(picture.Width, picture.Height), 700, 800);
        int different = 0;
        for (int x = 0; x < picture.Width; x += 4)
        {
            for (int y = 0; y < picture.Height; y += 4)
            {
                if (picture.GetPixel(x, y).ToArgb() != BlokLab.WinForms.Theming.Theme.Light.Surface.ToArgb())
                {
                    different++;
                }
            }
        }

        Assert.True(different > 50, "The picture is empty.");
    }

    [Fact]
    public void SolutionAsMarkdown_IsNullBeforeSolving_AndHasStepsAfter()
    {
        using var form = new MainForm(() => false);
        Assert.Null(form.SolutionAsMarkdown());
        Assert.False(form.CopySolution());

        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());

        string markdown = form.SolutionAsMarkdown()!;
        Assert.StartsWith("# ", markdown);
        Assert.Contains("$$", markdown);
    }
}
