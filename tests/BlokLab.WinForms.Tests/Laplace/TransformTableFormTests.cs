using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The window „Tablica transformat” (LDZ-009): every entry of the engine has a row, a reference lights its row, search by name.</summary>
public sealed class TransformTableFormTests
{
    private static string[] Labels(TransformTableForm form) => [.. form.EntryList.Items.Cast<ListViewItem>().Select(item => item.Text)];

    [Fact]
    public void EveryEntryAndProperty_HasARow()
    {
        using var form = new TransformTableForm(Theme.Light);

        Assert.Equal([.. LaplaceTable.Entries.Select(e => e.Label), .. LaplaceProperties.Entries.Select(e => e.Label)], Labels(form));
        Assert.All(form.EntryList.Items.Cast<ListViewItem>().Take(LaplaceTable.Entries.Length), item => Assert.False(string.IsNullOrWhiteSpace(item.SubItems[1].Text)));
    }

    [Theory]
    [InlineData("T7")]
    [InlineData("W3")]
    [InlineData("T20")]
    public void AReference_LightsItsRow(string label)
    {
        using var form = new TransformTableForm(Theme.Light);
        form.Filter = "sinus";

        Assert.True(form.Light(label));

        ListViewItem row = form.EntryList.Items.Cast<ListViewItem>().Single(item => item.Selected);
        Assert.Equal(label, row.Text);
        Assert.Equal(label, form.Lit);
        Assert.Equal("", form.Filter);
    }

    [Theory]
    [InlineData("sinus", "T7")]
    [InlineData("opóźnienie", "T15")]
    [InlineData("splot", "W9")]
    public void SearchByName_NarrowsTheList(string text, string expected)
    {
        using var form = new TransformTableForm(Theme.Light);
        form.Filter = text;

        Assert.Contains(expected, Labels(form));
        Assert.True(Labels(form).Length < LaplaceTable.Entries.Length + LaplaceProperties.Entries.Length);
    }

    [Fact]
    public void TheBadgeOfAStep_OpensTheTableAtItsRow()
    {
        using LaplaceForm window = new(Theme.Light);
        Assert.True(TaskSFunctionParser.TryParse("(s+4)/(s^2+4*s+13)", out SFunctionTask? task, out _));
        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out _));
        using var card = new LaplaceStepCard(solution.Steps.Single(step => step.RuleId == "laplace.table.match"), _ => true);
        string? opened = null;
        card.ReferenceClicked += (_, label) => opened = window.ShowTable(label).Lit;

        card.OpenReference();

        Assert.Equal(card.Reference, opened);
        window.ShowTable(null).Close();
    }
}
