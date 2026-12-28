using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The window of the section „Transformata Laplace’a”: an equation in, the solution step by step out.</summary>
public class LaplaceFormTests
{
    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Descendants(child)));

    [Fact]
    public void TheLaplaceCard_OpensTheWindow()
    {
        SectionRegistry sections = SectionRegistry.Default(() => new Form(), () => new LaplaceForm(Theme.Light));

        using Form? window = sections.Open("laplace");

        Assert.IsType<LaplaceForm>(window);
        Assert.True(sections.Find(StartSection.Laplace)!.IsAvailable);
    }

    [Fact]
    public void OnTheStartScreen_Digit1_ChoosesTheLaplaceSection()
    {
        SectionRegistry sections = SectionRegistry.Default(() => new Form(), () => new LaplaceForm(Theme.Light));
        using StartForm start = new(Theme.Light, sections);
        start.Show();

        Assert.True(start.HandleKey(Keys.D1));

        Assert.Equal(StartSection.Laplace, start.Chosen);
    }

    [Fact]
    public void TheWindow_IsTheCommonFrame_WithTheMenusOfTheSection()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.IsAssignableFrom<SectionShell>(form);
        Assert.Equal(
            [Ui.MenuFile, Ui.MenuEdit, Ui.MenuView, Ui.LaplaceMenuExamples, Ui.LaplaceMenuTask, Ui.MenuHelpWindows],
            form.MenuBar.Items.Cast<ToolStripItem>().Select(item => item.Text));
        Assert.Same(form.EquationBox.Parent, form.ContentArea);
        Assert.Contains(Descendants(form.ContentArea), control => control.Text == Ui.LaplaceToolFraction);
        Assert.True(form.ToolSplit.Panel1Collapsed);
        Assert.Contains(Descendants(form.SidePanelHost), control => control.Text == Ui.LaplaceSolutionEmpty);
        Assert.Equal(Ui.LaplaceSolutionEmpty, form.SolutionPlaceholder);
    }

    [Fact]
    public void EveryControl_HasAnAccessibleName()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x'' + x = 1";

        Control[] unnamed = [.. Descendants(form).Where(control => string.IsNullOrWhiteSpace(control.AccessibleName))];

        Assert.True(unnamed.Length == 0, "Without AccessibleName: " + string.Join(", ", unnamed.Select(c => $"{c.GetType().Name} {c.Name}")));
        Assert.All(form.ToolBar.Items.OfType<ToolStripButton>(), button => Assert.False(string.IsNullOrWhiteSpace(button.AccessibleName)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheTheme_ColoursTheWholeWindow(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using LaplaceForm form = new(palette);
        form.EquationText = "x' + x = 1";

        Assert.Equal(palette.Bg, form.BackColor);
        Assert.Equal(palette.Surface, form.EquationBox.BackColor);
        Assert.Equal(palette.Text, form.EquationBox.ForeColor);
        Assert.Equal(palette.Surface, form.ConditionBoxes[0].BackColor);
    }

    [Fact]
    public void ChangeSection_ClosesTheWindow_AndAsksForTheChoice()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();
        Assert.Contains(form.MenuBar.Items.OfType<ToolStripMenuItem>().First().DropDownItems.OfType<ToolStripMenuItem>(), item => item.Text == Ui.MenuChangeSection);

        form.ChangeSection();

        Assert.True(form.ChangeSectionRequested);
    }

    [Fact]
    public void TheWindow_IsBuiltByTheDesigner()
    {
        using LaplaceForm form = new();

        string designer = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.WinForms/Laplace/LaplaceForm.Designer.cs"));
        Assert.Contains("private void InitializeComponent()", designer, StringComparison.Ordinal);
        Assert.Contains("#region Windows Form Designer generated code", designer, StringComparison.Ordinal);
        Assert.Equal(Ui.LaplaceWindowTitle, form.Text);
    }

    [Fact]
    public void TypingAnEquation_MakesOneConditionFieldPerOrder()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "x'' + 4x' + 13x = 0";
        Assert.Equal(["x(0⁺) =", "x′(0⁺) ="], form.ConditionBoxes.Select(box => box.AccessibleName));

        form.EquationText = "y''' + y = 0";
        Assert.Equal(["y(0⁺) =", "y′(0⁺) =", "y″(0⁺) ="], form.ConditionBoxes.Select(box => box.AccessibleName));

        form.EquationText = "";
        Assert.Empty(form.ConditionBoxes);
    }

    [Fact]
    public void ConditionsAfterCommas_FillTheFields()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";

        Assert.Equal(["2", "4"], form.ConditionBoxes.Select(box => box.Text));
    }

    [Fact]
    public void Solving_ShowsTheStepsAndTheResult()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "y'' + 4y' + 13y = 0";
        form.ConditionBoxes[0].Text = "1";
        form.ConditionBoxes[1].Text = "0";

        Assert.True(form.Solve());

        Assert.Equal("", form.Problem);
        Assert.Contains(form.SolutionTexts, text => text.Contains("Rozpiszemy każdy element po kolei", StringComparison.Ordinal));
        Assert.Contains(form.SolutionTexts, text => text == "y(t) = e^(-2*t)*(cos(3*t) + 2/3*sin(3*t))");
    }

    [Fact]
    public void EveryExample_IsSolved()
    {
        using LaplaceForm form = new(Theme.Light);

        foreach ((ToolStripMenuItem item, string task) in form.Examples)
        {
            Assert.True(form.ShowExample(task), $"{item.Text}: {form.Problem}");
            Assert.Empty(form.LastSolution!.Solution.Warnings);
        }
    }

    [Theory]
    [InlineData("x'' + 4x' = ", "prawej strony")]
    [InlineData("x' + y' = 0", "jedna niewiadoma")]
    [InlineData("x''' + x' + x = 0, x(0) = 1", "pierwiastki kwadratowe")]
    public void AMistake_IsShownInPolish(string equation, string fragment)
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = equation;

        Assert.False(form.Solve());

        Assert.Contains(fragment, form.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void ATypo_IsMarkedInTheField_AndTheMessageLeadsThere()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "x' + x == 0";

        Assert.Equal(new BlokLab.Editing.Equations.EquationCaret(form.EquationBox.Document.Root, 8), form.EquationBox.ErrorPlace);
        form.EquationBox.GoToError();
        Assert.Equal(new BlokLab.Editing.Equations.EquationCaret(form.EquationBox.Document.Root, 8), form.EquationBox.Document.Caret);

        form.EquationText = "x' + x = 0";
        Assert.Null(form.EquationBox.ErrorPlace);
    }

    [Fact]
    public void AWrongConditionValue_IsShownWithItsName()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0";
        form.ConditionBoxes[0].Text = "2 +";

        Assert.False(form.Solve());

        Assert.StartsWith("Warunek x(0⁺) =", form.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFractionButton_MakesABar_WithPlacesAboveAndBelow()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = ";
        Button fraction = form.Tools.Single(tool => tool.Button.Text == Ui.LaplaceToolFraction).Button;

        form.UseTool(fraction);
        form.EquationBox.Document.Type('1');
        form.EquationBox.Document.MoveDown();
        form.EquationBox.Document.Type('2');

        Assert.Equal("x' + x = (1)/(2)", form.EquationText);
        Assert.True(form.Solve(), form.Problem);
    }

    [Fact]
    public void TheFractionDOverDt_BeforeTheFunction_SolvesLikeAPrime()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "";
        form.UseTool(form.Tools.Single(tool => tool.Button.Text == Ui.LaplaceToolFraction).Button);
        form.EquationBox.Document.Type('d');
        form.EquationBox.Document.MoveDown();
        form.EquationBox.Document.Type('d');
        form.EquationBox.Document.Type('t');
        form.EquationBox.Document.MoveRight();
        foreach (char c in " x + x = 0, x(0) = 1")
        {
            form.EquationBox.Document.Type(c);
        }

        Assert.Equal("d/dt x + x = 0, x(0) = 1", form.EquationText);
        Assert.True(form.Solve(), form.Problem);
        Assert.Contains(form.SolutionTexts, text => text == "x(t) = e^(-t)");
    }

    [Theory]
    [InlineData("x'/2+x=1")]
    [InlineData("x' + x = t/2+1")]
    [InlineData("x' + x = e^-2t + 1")]
    [InlineData("x' + x = e^(-2t)+1")]
    [InlineData("x'' + 4x = sin(2t)/2, x(0) = 1")]
    [InlineData("x' + x = (t+1)/(2+3)")]
    public void TypedKeyByKey_TheEquationSolves_AsInWord(string keys)
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "";
        foreach (char key in keys)
        {
            form.EquationBox.Document.Type(key);
        }

        Assert.True(form.Solve(), $"{form.EquationText}: {form.Problem}");
    }

    [Fact]
    public void TheEditMenu_HasUndoAndRedo_WithTheirShortcuts_AndTheyWork()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();
        ToolStripMenuItem edit = form.MenuBar.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuEdit);
        ToolStripMenuItem undo = edit.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.ShortcutUndo);
        ToolStripMenuItem redo = edit.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.ShortcutRedo);
        Assert.Equal(Keys.Control | Keys.Z, undo.ShortcutKeys);
        Assert.Equal(Keys.Control | Keys.Y, redo.ShortcutKeys);
        form.EquationText = "";
        form.EquationBox.Focus();
        foreach (char key in "x' + x = 1")
        {
            form.EquationBox.Document.Type(key);
        }

        undo.PerformClick();
        Assert.Equal("x' + x = ", form.EquationText);
        redo.PerformClick();
        Assert.Equal("x' + x = 1", form.EquationText);
    }

    [Fact]
    public void TheExponentialButton_RaisesTheExponent()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = ";

        form.UseTool(form.Tools.Single(tool => tool.Button.Text == Ui.LaplaceToolExp).Button);
        form.EquationBox.Document.Type('-');
        form.EquationBox.Document.Type('t');

        Assert.Equal("x' + x = e^(-t)", form.EquationText);
    }

    [Fact]
    public void AConditionAtAnotherPoint_IsShownAsAProblem_AndNothingIsSolved()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0, x(1) = 2";

        Assert.False(form.Solve());
        Assert.Contains("t = 0", form.Problem, StringComparison.Ordinal);
        Assert.Null(form.LastSolution);
    }

    [Fact]
    public void AnEmptyConditionField_SaysZeroIsTheDefault_AndTheStepsSayItIsAssumed()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x'' + 3x' + 2x = 1, x(0) = 1";

        Assert.Equal(Ui.LaplaceConditionDefault, form.ConditionBoxes[1].Placeholder);
        Assert.True(form.Solve(), form.Problem);
        Assert.Contains("nie podano", BlokLab.Engine.Solutions.SolutionTextWriter.Write(form.LastSolution!.Solution), StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnfilledFraction_AsksToFillTheDottedPlaces()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = ";
        form.UseTool(form.Tools.Single(tool => tool.Button.Text == Ui.LaplaceToolFraction).Button);

        Assert.False(form.Solve());
        Assert.Equal(Ui.LaplaceEmptyPlace, form.Problem);
    }

    [Theory]
    [InlineData("dx/dt + 2x = 0, x(0) = 1")]
    [InlineData("i' + R/L i = E/L, i(0) = 0")]
    [InlineData("x' + x = e^(-2t)/2, x(0) = 0")]
    public void SlashesInAPastedEquation_BecomeFractions_AndItStillSolves(string text)
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = text;

        Assert.Contains(form.EquationBox.Document.Root.Items, node => node is BlokLab.Editing.Equations.EquationFraction);
        Assert.True(form.Solve(), form.Problem);
    }

    [Fact]
    public void TheDerivativeTools_UseTheUnknownOfTheEquation()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "y' + y = 1";

        string second = form.Tools.Single(tool => tool.Button.Text == Ui.LaplaceToolSecond).Template;

        Assert.Equal("y''", second);
        Assert.All(form.Tools, tool => Assert.False(string.IsNullOrEmpty(tool.Button.AccessibleDescription)));
    }

    [Fact]
    public void TheUnknownAndTheParameters_AreShownUnderThePreview()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "L i' + R i = E";

        Assert.Equal("Niewiadoma: i(t). Parametry (stałe): E, L, R.", form.Variables);
    }

    [Theory]
    [InlineData("x' + y = 0", "y traktuję jako stałą. Jeśli to funkcja, zapisz y(t) albo y′ (wtedy to układ równań).")]
    [InlineData("u' + R i = 0", "i traktuję jako stałą. Jeśli to funkcja, zapisz i(t) albo i′ (wtedy to układ równań).")]
    public void ASmallLetterOfAFunction_AsAParameter_IsWarnedAbout(string equation, string warning)
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = equation;

        Assert.EndsWith(warning, form.Variables, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("L i' + R i = E")]
    [InlineData("m x'' + k x = F")]
    [InlineData("x' + a x = x_0")]
    public void UsualParameters_GetNoWarning(string equation)
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = equation;

        Assert.DoesNotContain("traktuję jako stałą", form.Variables, StringComparison.Ordinal);
    }

    [Fact]
    public void AParameter_CanBeAnInitialValue()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0";
        form.ConditionBoxes[0].Text = "A";

        Assert.True(form.Solve(), form.Problem);

        Assert.Contains(form.SolutionTexts, text => text == "x(t) = A*e^(-t)");
    }
}
