using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Checking;

/// <summary>Twenty-plus scenarios of good and bad student steps on the examples 03, 07 and 11 (CHK-008).</summary>
public class StepScenarioTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static Diagram Example(string number) => BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, $"{number}-*.blok").Single()));

    private static Diagram SetValue(Diagram diagram, string block, string value) =>
        diagram.ReplaceElement(((BlockElement)diagram.Elements.First(e => e.Name == block)) with { Value = value });

    private static Diagram FlipFirstSign(Diagram diagram, string sumName, int inputIndex)
    {
        SumElement sum = (SumElement)diagram.Elements.First(e => e.Name == sumName);
        SumInput input = sum.Inputs[inputIndex];
        SumInput flipped = input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus };
        return diagram.ReplaceElement(sum with { Inputs = sum.Inputs.SetItem(inputIndex, flipped) });
    }

    // The diagram as a student would write it: every replacement block carries its expression as the value.
    private static Diagram WithValues(ReductionState state)
    {
        Diagram diagram = state.Diagram;
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(b => b.Name.Contains("_z", StringComparison.Ordinal)))
        {
            diagram = diagram.ReplaceElement(block with { Value = TextFormatter.Format(DisplayBuilder.FromRational(state.TransferOf(block.Id))) });
        }

        return diagram;
    }

    // Good steps: every step of the engine's own reduction is a correct step.
    [Theory]
    [InlineData("03")]
    [InlineData("07")]
    [InlineData("11")]
    public void EveryStepOfTheReduction_IsConfirmedAsCorrect(string number)
    {
        Diagram diagram = Example(number);
        var pair = diagram.Expectations[0];

        ReductionResult result = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ExactCheck = true, MasonFallback = false });

        Assert.NotEmpty(result.Steps);
        foreach (ReductionStep step in result.Steps)
        {
            StepDiagnosis diagnosis = StepDiagnoser.Diagnose(WithValues(step.Before), WithValues(step.After));
            Assert.True(diagnosis.IsCorrect, $"Przykład {number}, reguła {step.RuleId}: {diagnosis.Message}");
        }
    }

    // Good steps: a block written with its own name as the value changes nothing.
    [Theory]
    [InlineData("03", "G1")]
    [InlineData("03", "H1")]
    [InlineData("07", "G2")]
    [InlineData("11", "H2")]
    public void BlockWithItsOwnNameAsValue_IsCorrect(string number, string block)
    {
        Diagram before = Example(number);

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, SetValue(before, block, block));

        Assert.True(diagnosis.IsCorrect);
    }

    // Bad steps: one junction sign flipped.
    [Theory]
    [InlineData("03", "S1", 1)]
    [InlineData("03", "S2", 1)]
    [InlineData("07", "S1", 1)]
    [InlineData("07", "S2", 1)]
    [InlineData("07", "S3", 1)]
    [InlineData("11", "S1", 1)]
    [InlineData("11", "S2", 1)]
    public void FlippedSign_IsReportedAsWrongSignAtThatJunction(string number, string sum, int inputIndex)
    {
        Diagram before = Example(number);
        Diagram after = FlipFirstSign(before, sum, inputIndex);

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, after);

        Assert.Equal(MistakeKind.WrongSign, diagnosis.Kind);
        Assert.Equal(after.Elements.First(e => e.Name == sum).Id, diagnosis.ElementId);
        Assert.Contains(sum, diagnosis.Hint, StringComparison.Ordinal);
    }

    // Bad steps: a block replaced by its inverse.
    [Theory]
    [InlineData("03")]
    [InlineData("07")]
    [InlineData("11")]
    public void BlockReplacedByItsInverse_IsReportedAsWrongCompensation(string number)
    {
        Diagram before = Example(number);
        Diagram after = SetValue(before, "G2", "1/G2");

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, after);

        Assert.Equal(MistakeKind.WrongCompensation, diagnosis.Kind);
        Assert.Equal("G2", diagnosis.FixValue);
        Assert.Equal(after.Elements.First(e => e.Name == "G2").Id, diagnosis.ElementId);
    }

    // Bad steps: a feedback block replaced by a different block, with no known repair.
    [Theory]
    [InlineData("03")]
    [InlineData("07")]
    [InlineData("11")]
    public void FeedbackBlockReplacedByAnotherBlock_IsNotEquivalentAndHasNoKnownRepair(string number)
    {
        Diagram before = Example(number);

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, SetValue(before, "H1", "H2"));

        Assert.Equal(MistakeKind.Unknown, diagnosis.Kind);
        Assert.False(diagnosis.IsCorrect);
        Assert.NotNull(diagnosis.FirstChanged);
    }
}
