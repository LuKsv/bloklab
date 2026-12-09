using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>Approved texts of the step-by-step solutions (docs/TESTING.md §4): a change writes *.received.txt and fails.</summary>
public class ApprovedStepsTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
    private static readonly string Approved = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Approved"));

    [Theory]
    [InlineData("03")]
    [InlineData("05")]
    [InlineData("07")]
    [InlineData("11")]
    [InlineData("15")]
    public void Steps_MatchTheApprovedText(string number)
    {
        string file = Directory.EnumerateFiles(Examples, $"{number}-*.blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(file));
        DiagramExpectation pair = diagram.Expectations[0];
        string actual = ReductionTextWriter.Write(ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ExactCheck = true }), pair.InputName, pair.OutputName).ReplaceLineEndings("\n");
        string approvedPath = Path.Combine(Approved, $"{number}.steps.txt");
        string receivedPath = Path.Combine(Approved, $"{number}.steps.received.txt");

        string approved = File.Exists(approvedPath) ? File.ReadAllText(approvedPath).ReplaceLineEndings("\n") : "";
        if (approved != actual)
        {
            File.WriteAllText(receivedPath, actual, new UTF8Encoding(false));
        }
        else if (File.Exists(receivedPath))
        {
            File.Delete(receivedPath);
        }

        Assert.True(approved == actual, $"Tekst kroków różni się od {approvedPath}; nowy zapisano w {receivedPath}.");
    }
}
