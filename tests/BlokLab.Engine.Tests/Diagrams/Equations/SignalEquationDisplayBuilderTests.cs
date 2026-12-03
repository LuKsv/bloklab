using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class SignalEquationDisplayBuilderTests
{
    [Theory]
    [InlineData("01-*", new[] { "E₁ = U − H₁Y", "Y = G₁E₁" })]
    [InlineData("06-*", new[] { "E₁ = U − H₁Y", "E₂ = G₁E₁ + Z", "Y = G₂E₂" })]
    public void Build_Examples_FormatsNotebookEquations(string pattern, string[] expected)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        string[] actual = SignalEquations.Build(diagram).Equations
            .Select(equation => UnicodeFormatter.Format(SignalEquationDisplayBuilder.Build(equation)))
            .ToArray();

        Assert.Equal(expected, actual);
    }
}
