using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Solutions;

public class SolutionTests
{
    [Fact]
    public void Solution_CopiesStepsWarningsAndVerificationMethods()
    {
        List<SolutionStep> steps = [Step()];
        List<string> warnings = ["Przyjęto model liniowy."];
        List<string> methods = ["Równania"];

        Solution solution = new("Pętla", "Mason", steps, MathNode.FromSymbol(new BlokLab.Algebra.Symbol("Y")), warnings, methods);
        steps.Clear();
        warnings.Add("zmiana");
        methods.Clear();

        Assert.Single(solution.Steps);
        Assert.Equal(["Przyjęto model liniowy."], solution.Warnings);
        Assert.Equal(["Równania"], solution.VerifiedBy);
    }

    [Fact]
    public void SolutionStep_CapturesRuleBodyFormulasSnapshotAndHighlights()
    {
        Diagram snapshot = Diagram.Empty.AddElement(new InputElement("e1", "U", default));
        MathNode formula = MathNode.FromSymbol(new BlokLab.Algebra.Symbol("G1"));
        SolutionStep.ElementHighlights highlights = new(["e2"], ["e3"], ["e1"]);
        SolutionStep step = new(2, "Połączenie szeregowe", "series", new RichTextBuilder().AddText("Łączymy bloki.").Build(), [formula], snapshot, highlights);

        Assert.Equal(2, step.Number);
        Assert.Equal("series", step.RuleId);
        Assert.Single(step.Formulas);
        Assert.Same(snapshot, step.Snapshot);
        Assert.Equal(["e2"], step.Highlights.Added);
        Assert.Equal(["e3"], step.Highlights.Removed);
        Assert.Equal(["e1"], step.Highlights.Changed);
        Assert.Equal("Łączymy bloki.", step.Body.ToPlainText());
    }

    [Fact]
    public void SolutionStep_RejectsZeroNumber()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SolutionStep(0, "Krok", "rule", new RichTextBuilder().Build()));
    }

    private static SolutionStep Step() => new(1, "Start", "start", new RichTextBuilder().AddText("Dane.").Build());
}
