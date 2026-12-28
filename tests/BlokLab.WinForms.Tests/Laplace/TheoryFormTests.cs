using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The window „Teoria transformaty Laplace’a” (LDZ-034): contents, search, and the links „dlaczego?” of the steps.</summary>
public sealed class TheoryFormTests
{
    private static string[] Titles(TheoryForm form) => [.. form.SectionList.Items.Cast<string>()];

    [Fact]
    public void TheContents_HaveEveryChapter_AndTheFirstIsOpen()
    {
        using var form = new TheoryForm(Theme.Light);

        Assert.Equal(LaplaceTheory.Sections.Select(section => section.Title), Titles(form));
        Assert.Equal(LaplaceTheory.Sections[0].Id, form.OpenSection);
        Assert.NotEmpty(form.Content.Controls.OfType<MathView>());
    }

    [Theory]
    [InlineData("residuum", "residues")]
    [InlineData("splot", "convolution")]
    [InlineData("pochodna", "derivative")]
    public void TheSearch_FindsTheChapter(string text, string expected)
    {
        using var form = new TheoryForm(Theme.Light);
        form.Filter = text;

        Assert.Contains(LaplaceTheory.Section(expected).Title, Titles(form));
        Assert.True(Titles(form).Length < LaplaceTheory.Sections.Length);
    }

    [Fact]
    public void OpeningAChapter_ShowsItsFormulasAndDerivations()
    {
        using var form = new TheoryForm(Theme.Light) { Filter = "splot" };

        Assert.True(form.Open("derivative"));

        TheorySection derivative = LaplaceTheory.Section("derivative");
        Assert.Equal("derivative", form.OpenSection);
        Assert.Equal("", form.Filter);
        Assert.Equal(derivative.Formulas.Length + derivative.Derivations.Sum(d => d.Lines.Length) + (derivative.Example?.Formulas.Length ?? 0), form.Content.Controls.OfType<MathView>().Count());
        Assert.False(form.Open("no-such-chapter"));
    }

    [Fact]
    public void TheButton_AsksForTheTable()
    {
        using var form = new TheoryForm(Theme.Light);
        bool asked = false;
        form.TableRequested += (_, _) => asked = true;

        form.RequestTable();

        Assert.True(asked);
    }

    [Fact]
    public void TheLinkOfADerivativeStep_OpensTheDerivativeChapter()
    {
        Assert.True(OdeParser.TryParse("½(z' + z) = e^(-t), z(0+) = 2", out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? error), error);
        using LaplaceForm window = new(Theme.Light);
        using var card = new LaplaceStepCard(solution.Solution.Steps.Single(step => step.RuleId == "W5"), _ => true);
        string? opened = null;
        card.TheoryClicked += (_, section) => opened = window.ShowTheory(section).OpenSection;

        card.OpenTheory();

        Assert.NotNull(card.WhyLink);
        Assert.Equal("derivative", opened);
        window.ShowTheory(null).Close();
    }

    [Fact]
    public void EveryCardOfTheOriginal_HasItsLink()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "F(s)=2/(s^2(3s+1))";
        Assert.True(form.Solve());

        LaplaceStepCard[] cards = [.. All(form).OfType<LaplaceStepCard>()];

        Assert.NotEmpty(cards);
        Assert.All(cards, card => Assert.NotNull(card.WhyLink));
    }

    private static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(All(child)));
}
