using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using Orientation = BlokLab.Engine.Diagrams.Orientation;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>The solution panel (WIN-010): Wynik, Mason and Równania, highlights on the canvas, Polish messages.</summary>
public class SolutionPanelTests
{
    public static TheoryData<string> Examples()
    {
        var data = new TheoryData<string>();
        foreach (string file in ExampleFiles.FileNames)
        {
            data.Add(file);
        }

        return data;
    }

    private static MainForm Solved(string example)
    {
        var form = new MainForm(() => false);
        form.OpenExample(example);
        Assert.True(form.Solve(), example);
        return form;
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void EveryExample_ResultMatchesItsExpectedLines(string example)
    {
        using MainForm form = Solved(example);
        Diagram diagram = form.Editor.Diagram;
        Assert.NotEmpty(diagram.Expectations);

        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            TransferSolutions transfer = Assert.Single(form.Solutions.Transfers,
                t => t.InputName == expectation.InputName && t.OutputName == expectation.OutputName);
            MasonResult analysis = Assert.IsType<MasonResult>(transfer.Analysis);
            RationalFunction? actual = expectation.Mode == DiagramExpectationMode.Numeric
                ? analysis.ValueSubstitutedResult ?? analysis.Result
                : analysis.Result;
            Assert.Equal(BlockValues.Parse(expectation.Expression), actual);
        }

        Assert.Null(form.Solutions.Error);
        Assert.Contains(form.SolutionPanel.Content.Controls.Cast<Control>(), c => c is ResultCard { Node: not null } || c.Text == Ui.SolutionSingular);
    }

    [Fact]
    public void BeforeSolving_PanelInvitesToSolve()
    {
        using var form = new MainForm(() => false);

        Assert.Contains(Ui.EditorSolutionEmpty, form.SolutionPanel.Texts);
        Assert.Empty(form.SolutionPanel.TabButtons);
    }

    [Fact]
    public void ResultTab_ShowsTheEquationWithCopyButtons()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");

        Assert.Equal([Ui.SolutionTabResult, Ui.SolutionTabSteps, Ui.SolutionTabMason, Ui.SolutionTabEquations, Ui.SolutionTabNumeric], form.SolutionPanel.TabButtons.Select(b => b.Text));
        ResultCard card = Assert.Single(form.SolutionPanel.Content.Controls.OfType<ResultCard>(), c => c.Title == Ui.SolutionResultSymbolic);
        Assert.Equal(TextFormatter.Format(form.Solutions.SelectedPair!.Equation!), TextFormatter.Format(card.Node!));
        Assert.NotNull(card.CopyTextButton);
        Assert.Contains(form.SolutionPanel.Texts, t => t == Ui.SolutionResultVerified || t == Ui.SolutionResultVerifiedThree);
    }

    [Fact]
    public void MasonTab_ListsPathsAndLoops_AndHoverHighlightsThemOnTheCanvas()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");

        form.Solutions.Show(SolutionTab.Mason);

        Assert.Equal(SolutionTab.Mason, form.Solutions.Tab);
        string[] texts = [.. form.SolutionPanel.Texts];
        Assert.Contains(Ui.MasonPathsTitle, texts);
        Assert.Contains(Ui.MasonLoopsTitle, texts);
        StackPanel item = form.SolutionPanel.Content.Controls.OfType<StackPanel>().First(panel => panel != form.SolutionPanel.ResultBanner);
        item.GetType().GetMethod("OnMouseEnter", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(item, [EventArgs.Empty]);
        DiagramHighlight highlight = Assert.Single(form.Editor.Highlights);
        Assert.Equal(HighlightStyle.Path, highlight.Style);
        Assert.NotEmpty(highlight.ElementIds);
        Assert.Same(item, form.SolutionPanel.Content.Controls.OfType<StackPanel>().First(panel => panel != form.SolutionPanel.ResultBanner)); // hovering does not rebuild the panel

        item.GetType().GetMethod("OnMouseLeave", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(item, [EventArgs.Empty]);
        Assert.Empty(form.Editor.Highlights);
    }

    [Fact]
    public void EquationsTab_ShowsSubstitutionAndCramer()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");

        form.Solutions.Show(SolutionTab.Equations);

        string[] texts = [.. form.SolutionPanel.Texts];
        Assert.Contains(Ui.SolutionCramerSummary, texts);
        Assert.Contains(form.Solutions.Transfers[0].Equations.Title, texts);
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void StepsTab_ShowsACardWithAThumbnailForEveryStep(string example)
    {
        using MainForm form = Solved(example);

        form.Solutions.Show(SolutionTab.Steps);

        SolutionStep[] steps = [.. form.Solutions.Transfers.SelectMany(t => t.Reduction?.Steps ?? [])];
        StepCard[] cards = [.. form.SolutionPanel.Content.Controls.OfType<StepCard>()];
        Assert.Equal(steps.Select(s => s.Number), cards.Select(c => c.Step.Number));
        Assert.All(cards, card =>
        {
            Assert.Contains(string.Format(Ui.SolutionStepCardTitle, card.Step.Number, card.Step.Title), form.SolutionPanel.Texts);
            DiagramCanvas thumbnail = Assert.IsType<DiagramCanvas>(card.Thumbnail);
            Assert.True(thumbnail.ReadOnly);
            Assert.Same(card.Step.Snapshot, thumbnail.Editor.Diagram);
        });
    }

    [Fact]
    public void StepCard_MarksNewAndChangedElements_AndFollowsTheSumStyle()
    {
        using MainForm form = Solved("07-ogata-zazebione.blok");
        form.SumStyle = SumStyle.FilledField;

        form.Solutions.Show(SolutionTab.Steps);

        StepCard card = form.SolutionPanel.Content.Controls.OfType<StepCard>().Skip(1).First();
        Assert.Equal([HighlightStyle.New, HighlightStyle.Affected], card.Thumbnail!.FixedHighlights.Select(h => h.Style));
        Assert.Equal(SumStyle.FilledField, card.Thumbnail.SumStyle);
        form.SumStyle = SumStyle.Signs;
        Assert.Equal(SumStyle.Signs, card.Thumbnail.SumStyle);
    }

    [Fact]
    public void Thumbnail_IgnoresTheMouse()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");
        form.Solutions.Show(SolutionTab.Steps);
        DiagramCanvas thumbnail = form.SolutionPanel.Content.Controls.OfType<StepCard>().First().Thumbnail!;
        thumbnail.Size = new Size(400, 200);
        Element block = thumbnail.Editor.Diagram.Elements.First(e => e is BlockElement);
        PointF at = thumbnail.GridToScreen(block.Position.X + 1, block.Position.Y + 1);

        thumbnail.PointerDown(Point.Round(at), shift: false);

        Assert.Empty(thumbnail.Editor.Selection);
        Assert.False(thumbnail.DoubleClickAt(Point.Round(at)));
        Assert.False(thumbnail.TabStop);
    }

    [Fact]
    public void EditAfterSolving_MarksTheResultOutdated()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");
        Element g1 = form.Editor.Diagram.Elements.Single(e => e.Name == "G1");

        form.Editor.SetSelection([g1.Id]);
        form.Editor.MoveSelectionBy(new GridPoint(1, 0));

        Assert.Contains(Ui.EditorSolutionOutdated, form.SolutionPanel.Texts);
    }

    [Fact]
    public void BrokenDiagram_ListsProblemsInPolish_AndDoesNotSolve()
    {
        using var form = new MainForm(() => false);
        form.Editor.Apply(d => d.AddElement(new InputElement("u", "U", default)).AddElement(new BlockElement("g", "G1", new GridPoint(6, 0), null, Orientation.Right)), "test");

        Assert.False(form.Solve());

        string[] texts = [.. form.SolutionPanel.Texts];
        Assert.Contains(Ui.SolutionIssuesTitle, texts);
        Assert.DoesNotContain(texts, t => t.Contains("exception", StringComparison.OrdinalIgnoreCase) || t.Contains("null", StringComparison.Ordinal));
        LinkLabel issue = form.SolutionPanel.Content.Controls.OfType<LinkLabel>().First();
        Assert.False(string.IsNullOrWhiteSpace(issue.Text));
    }

    // PerformClick does nothing on a control whose window was never shown.
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    private static MainForm Playing(string example, int stepIndex = 0)
    {
        MainForm form = Solved(example);
        form.Solutions.Show(SolutionTab.Steps);
        StepCard card = form.SolutionPanel.Content.Controls.OfType<StepCard>().Skip(stepIndex).First();
        Click(card.ShowLargeButton!);
        return form;
    }

    [Fact]
    public void ShowLarge_StartsThePlaybackAtThatStep_AndTheCanvasIsCovered()
    {
        using MainForm form = Playing("01-pojedyncza-petla.blok");

        Assert.True(form.Playback.Active);
        Assert.False(form.StepPlayer.PreviousButton.Enabled);
        Assert.Equal(string.Format(Ui.StepPlayerPositionTitle, 1, form.Playback.Count, form.Playback.Step!.Title), form.StepPlayer.PositionText);
        Assert.Same(form.Playback.Diagram, form.StepPlayer.Picture.Editor.Diagram);
        Assert.True(form.StepPlayer.Picture.ReadOnly);
    }

    [Fact]
    public void Buttons_MoveBetweenStepsAndSwitchBefore()
    {
        using MainForm form = Playing("01-pojedyncza-petla.blok");
        Assert.True(form.Playback.CanGoForward);

        Click(form.StepPlayer.NextButton);

        Assert.Equal(1, form.Playback.Position);
        Assert.True(form.StepPlayer.PreviousButton.Enabled);
        form.StepPlayer.BeforeButton.Checked = true;
        Assert.True(form.Playback.ShowBefore);
        Assert.Empty(form.StepPlayer.Picture.FixedHighlights);
        Click(form.StepPlayer.PreviousButton);
        Assert.Equal(0, form.Playback.Position);
        Assert.False(form.StepPlayer.BeforeButton.Checked);
    }

    [Fact]
    public void Keys_ArrowsMoveAndEscapeReturnsToEditing_ButNotWhileTyping()
    {
        using MainForm form = Playing("01-pojedyncza-petla.blok");

        Assert.True(form.HandlePlaybackKey(Keys.Right, isTextInput: false));
        Assert.Equal(1, form.Playback.Position);
        Assert.False(form.HandlePlaybackKey(Keys.Left, isTextInput: true));
        Assert.Equal(1, form.Playback.Position);
        Assert.True(form.HandlePlaybackKey(Keys.Left, isTextInput: false));
        Assert.True(form.HandlePlaybackKey(Keys.Escape, isTextInput: false));
        Assert.False(form.Playback.Active);
        Assert.False(form.HandlePlaybackKey(Keys.Right, isTextInput: false));
    }

    [Fact]
    public void SolvingAgain_ClosesThePlayback()
    {
        using MainForm form = Playing("01-pojedyncza-petla.blok");

        Assert.True(form.Solve());

        Assert.False(form.Playback.Active);
    }

    [Fact]
    public void Learning_HidesTheResultAndStepsUntilRevealed()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");
        form.Solutions.Show(SolutionTab.Steps);
        int all = form.SolutionPanel.Content.Controls.OfType<StepCard>().Count();
        Assert.Null(form.SolutionPanel.RevealButton);

        form.Learning.Toggle();

        Assert.True(form.Learning.Enabled);
        Assert.True(form.SolutionPanel.Content.Controls.OfType<StepCard>().Count() < all);
        Assert.DoesNotContain(form.SolutionPanel.Content.Controls.Cast<Control>(), c => c.Text == Ui.SolutionResultTitle);
        Assert.NotNull(form.SolutionPanel.RevealButton);

        for (int guard = 0; guard < 100 && form.SolutionPanel.RevealButton is { } next; guard++)
        {
            Click(next);
        }

        Assert.Equal(all, form.SolutionPanel.Content.Controls.OfType<StepCard>().Count());
        Assert.Contains(form.SolutionPanel.Content.Controls.Cast<Control>(), c => c.Text == Ui.SolutionResultTitle);

        form.Learning.Toggle();
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void EveryExample_ShowsTheVerifiedBadge(string example)
    {
        using MainForm form = Solved(example);
        form.Solutions.Show(SolutionTab.Result);
        string[] texts = [.. form.SolutionPanel.Texts];
        Assert.Contains(texts, t => t == Ui.SolutionResultVerified || t == Ui.SolutionResultVerifiedThree);
    }

    [Fact]
    public void AReductionThatFailedItsCheck_ShowsWhyThereAreNoSteps_AndKeepsTheResult()
    {
        var editor = new EditorState(Ui.EditorTexts);
        editor.Load(ExampleFiles.Load(ExampleFiles.FileNames.Single(file => file.StartsWith("01", StringComparison.Ordinal))), "01");
        var solutions = new SolutionState(editor, Ui.EditorTexts, diagram => [.. TransferSolutions.SolveAll(diagram).Select(t => t with { Reduction = null, ReductionFailed = true })]);
        Assert.True(solutions.Solve());
        solutions.Show(SolutionTab.Steps);
        using var panel = new SolutionPanel(editor, solutions, _ => true) { Size = new Size(400, 700) };

        Assert.Contains(Ui.SolutionStepsCheckFailed, panel.Texts);
        Assert.DoesNotContain(Ui.SolutionStepsSingular, panel.Texts);
    }
}
