using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace.Theory;

/// <summary>The compendium of the Laplace transform (LTR-028): chapters as data, numbers consistent with the engine and docs/MATH.md §12.</summary>
public sealed class LaplaceTheoryTests
{
    private static string Text(MathNode node) => UnicodeFormatter.Format(node);

    // The last side of an equation, or the node itself.
    private static MathNode LastSide(MathNode node) => node switch
    {
        MathNode.Equation equation => equation.Sides[^1],
        MathNode.Row row => LastSide(row.Items[^1]),
        _ => node,
    };

    [Fact]
    public void TheProperties_AreTheTableOfTheDocument()
    {
        string math = File.ReadAllText(RepositoryFiles.PathOf("docs/MATH.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int start = math.IndexOf("### 12.3", StringComparison.Ordinal);
        int end = math.IndexOf("### 12.4", start, StringComparison.Ordinal);
        string[][] rows = [.. math[start..end].Split('\n')
            .Where(line => line.StartsWith("| W", StringComparison.Ordinal))
            .Select(line => line.Trim('|').Split(" | ").Select(cell => cell.Trim()).ToArray())];

        Assert.Equal(12, rows.Length);
        Assert.Equal(rows.Select(r => (r[0], r[1], r[2])), LaplaceProperties.Entries.Select(e => (e.Label, e.Name, e.Formula)));
    }

    [Fact]
    public void TheRulesOfTheEngine_HaveTheNumbersNamesAndFormulasOfTheProperties()
    {
        foreach (ILaplaceRule rule in PropertyTransform.Rules)
        {
            LaplacePropertyEntry entry = Assert.Single(LaplaceProperties.Entries, e => e.Label == rule.Label);
            Assert.Equal(entry.Name, rule.Name);
            Assert.Equal(entry.Formula, rule.Formula);
        }
    }

    [Fact]
    public void TheChapters_AreAllThere_InTheOrderOfReading()
    {
        Assert.Equal(
            ["definition", "original", "step-impulse", "table", "properties", "derivative", "value-theorems", "convolution", "residues",
                "partial-fractions", "completing-square", "operator-method"],
            LaplaceTheory.Sections.Select(section => section.Id));
    }

    [Fact]
    public void EveryChapter_HasATitleAnExplanationAndFormulas_ThatCanBeWritten()
    {
        foreach (TheorySection section in LaplaceTheory.Sections)
        {
            Assert.False(string.IsNullOrWhiteSpace(section.Title), section.Id);
            Assert.False(string.IsNullOrWhiteSpace(section.Explanation), section.Id);
            Assert.NotEmpty(section.Formulas);
            IEnumerable<MathNode> all = section.Formulas
                .Concat(section.Derivations.SelectMany(derivation => derivation.Lines))
                .Concat(section.Example?.Formulas ?? []);
            foreach (MathNode formula in all)
            {
                Assert.False(string.IsNullOrWhiteSpace(UnicodeFormatter.Format(formula)), section.Id);
                Assert.False(string.IsNullOrWhiteSpace(LatexFormatter.Format(formula)), section.Id);
                Assert.False(string.IsNullOrWhiteSpace(TextFormatter.Format(formula)), section.Id);
            }

            Assert.Same(section, LaplaceTheory.Section(section.Id));
        }
    }

    [Fact]
    public void TheTableChapter_HasT1ToT20_AsInTheEngine()
    {
        TheorySection table = LaplaceTheory.Section("table");

        Assert.Equal(
            LaplaceTable.Entries.Select(entry => $"{entry.Label}: ℒ[{entry.Original}] = {entry.Transform}"),
            table.Formulas.Select(Text));
    }

    [Fact]
    public void ThePropertiesChapter_HasW1ToW12_AsInTheEngine()
    {
        TheorySection properties = LaplaceTheory.Section("properties");

        Assert.Equal(
            LaplaceProperties.Entries.Select(entry => $"{entry.Label} ({entry.Name}): {entry.Formula}"),
            properties.Formulas.Select(Text));
    }

    [Fact]
    public void EveryDerivation_EndsWithTheFormulaOfTheTableOrOfTheProperty()
    {
        TheoryDerivation[] derivations = [.. LaplaceTheory.Sections.SelectMany(section => section.Derivations)];
        Assert.NotEmpty(derivations);
        foreach (TheorySection section in LaplaceTheory.Sections)
        {
            foreach (TheoryDerivation derivation in section.Derivations)
            {
                Assert.NotEmpty(derivation.Lines);
                Assert.Equal(derivation.Result, Text(LastSide(derivation.Lines[^1])));
                string reference = derivation.Reference[0] switch
                {
                    'T' => LaplaceTable.Entry(int.Parse(derivation.Reference[1..], System.Globalization.CultureInfo.InvariantCulture)).Transform,
                    'W' => LaplaceProperties.Entry(int.Parse(derivation.Reference[1..], System.Globalization.CultureInfo.InvariantCulture)).Formula,
                    _ => throw new InvalidOperationException(derivation.Reference),
                };
                bool inTheTable = reference.EndsWith(derivation.Result, StringComparison.Ordinal) || reference.Contains(derivation.Result, StringComparison.Ordinal);
                bool inTheChapter = section.Formulas.Any(formula => Text(LastSide(formula)) == derivation.Result);
                Assert.True(inTheTable || inTheChapter, $"{section.Id} {derivation.Reference}: {derivation.Result}");
            }
        }
    }

    [Theory]
    [InlineData("step-impulse", "T1")]
    [InlineData("step-impulse", "T2")]
    [InlineData("table", "T5")]
    [InlineData("table", "T9")]
    [InlineData("properties", "W2")]
    [InlineData("properties", "W6")]
    [InlineData("derivative", "W5")]
    public void TheMainFormulas_AreDerived(string id, string reference) =>
        Assert.Contains(LaplaceTheory.Section(id).Derivations, derivation => derivation.Reference == reference);

    [Fact]
    public void TheDerivativeChapter_DerivesTheFirstAndTheSecondDerivative()
    {
        TheorySection derivative = LaplaceTheory.Section("derivative");

        Assert.Equal(["sF(s) − f(0⁺)", "s²F(s) − s·f(0⁺) − f′(0⁺)"], derivative.Derivations.Select(d => d.Result));
        Assert.Contains("przez części", derivative.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResiduesChapter_HasTheSimpleAndTheMultiplePole_AndTask1()
    {
        TheorySection residues = LaplaceTheory.Section("residues");
        string[] formulas = [.. residues.Formulas.Select(Text)];

        Assert.Contains(formulas, f => f.Contains("lim_(s→sₖ) (s − sₖ)·F(s)·e^(st)", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.Contains("1/(n − 1)!", StringComparison.Ordinal));
        Assert.NotNull(residues.Example);
        Assert.Equal("6(⅓t − 1 + e^(−t/3))", Text(LastSide(residues.Example.Formulas[^1])));
    }

    [Fact]
    public void AnUnknownChapter_IsAnError() =>
        Assert.Throws<ArgumentException>(() => LaplaceTheory.Section("nie-ma"));
}
