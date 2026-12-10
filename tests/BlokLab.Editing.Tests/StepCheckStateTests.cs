using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing.Tests;

public class StepCheckStateTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static (EditorState Editor, StepCheckState Check) Start()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(BlokScriptParser.Parse(Loop), "Otwórz");
        return (editor, new StepCheckState(editor));
    }

    [Fact]
    public void Check_NeedsAnEarlierVersion()
    {
        (EditorState editor, StepCheckState check) = Start();

        Assert.False(check.CanCheck);
        check.Check();
        Assert.Null(check.Diagnosis);

        check.AddVersion();
        Assert.True(check.CanCheck);
        Assert.Equal(1, editor.ActiveVersion);
    }

    [Fact]
    public void UnchangedCopy_IsEquivalent()
    {
        (_, StepCheckState check) = Start();
        check.AddVersion();

        check.Check();

        Assert.True(check.Diagnosis!.IsCorrect);
        Assert.Null(check.Error);
    }

    [Fact]
    public void WrongSign_IsDiagnosedAndHighlighted_ThenForgottenAfterAnEdit()
    {
        (EditorState editor, StepCheckState check) = Start();
        check.AddVersion();
        SumElement sum = editor.Diagram.Elements.OfType<SumElement>().Single();
        editor.Apply(d => d.ReplaceElement(sum with { Inputs = sum.Inputs.SetItem(1, sum.Inputs[1] with { Sign = Sign.Plus }) }), "Znak");

        check.Check();

        Assert.Equal(MistakeKind.WrongSign, check.Diagnosis!.Kind);
        Assert.Contains(editor.Highlights, highlight => highlight.ElementIds.Contains(sum.Id));
        int notified = 0;
        check.Changed += (_, _) => notified++;

        editor.Apply(d => d.ReplaceElement(sum), "Cofnij ręcznie");

        Assert.Null(check.Diagnosis);
        Assert.Equal(1, notified);
    }

    [Fact]
    public void SelectingAVersion_ClearsTheVerdict()
    {
        (_, StepCheckState check) = Start();
        check.AddVersion();
        check.Check();

        Assert.True(check.SelectVersion(0));

        Assert.Null(check.Diagnosis);
        Assert.False(check.CanCheck);
    }

    [Fact]
    public void Hint_GrowsFromTheRuleToTheWholeStep_AndStopsAtThree()
    {
        (_, StepCheckState check) = Start();

        check.ShowHint();
        Assert.Equal(1, check.HintLevel);
        Assert.NotNull(check.HintStep);
        check.ShowHint();
        check.ShowHint();
        check.ShowHint();

        Assert.Equal(StepCheckState.MaxHintLevel, check.HintLevel);
    }

    [Fact]
    public void Hint_IsDroppedWhenTheDiagramChanges()
    {
        (EditorState editor, StepCheckState check) = Start();
        check.ShowHint();

        editor.Apply(d => d.RemoveElement(d.Elements.OfType<BlockElement>().First(b => b.Name == "H1").Id), "Usuń");

        Assert.Equal(0, check.HintLevel);
        Assert.Null(check.HintStep);
    }

    [Fact]
    public void Hint_OnAnEmptyDiagram_HasNoStep()
    {
        EditorState editor = new(TestTexts.Instance);
        StepCheckState check = new(editor);

        check.ShowHint();

        Assert.Equal(1, check.HintLevel);
        Assert.Null(check.HintStep);
    }
}
