using System.Collections.Immutable;
using BlokLab.Engine.Diagrams.Generator;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Printing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Printing;

/// <summary>The worksheet to print with a separate answer key (GEN-003).</summary>
public class WorksheetTests
{
    private static ImmutableArray<GeneratedProblem> Problems(int count = 4) => WorksheetPrintModel.Draw(ProblemLevel.Easy, count, 7);

    [Fact]
    public void Build_HasEveryTaskWithItsPicture_ThenAPageBreak_ThenTheKey()
    {
        ImmutableArray<PrintItem> items = WorksheetPrintModel.Build(Problems());

        int pageBreak = items.IndexOf(new PrintItem.PageBreak());
        Assert.True(pageBreak > 0);
        Assert.Equal(4, items.Take(pageBreak).OfType<PrintItem.Picture>().Count());
        Assert.Empty(items.Skip(pageBreak).OfType<PrintItem.Picture>());
        Assert.Equal(4, items.Skip(pageBreak).OfType<PrintItem.Formula>().Count());
        Assert.Contains(items.Skip(pageBreak).OfType<PrintItem.Heading>(), heading => heading.Text == Ui.WorksheetKeyTitle);
    }

    [Fact]
    public void TheTasksPart_DoesNotGiveTheAnswers()
    {
        ImmutableArray<PrintItem> items = WorksheetPrintModel.Build(Problems());

        Assert.Empty(items.TakeWhile(item => item is not PrintItem.PageBreak).OfType<PrintItem.Formula>());
    }

    [Fact]
    public void TheKey_StartsOnItsOwnPage()
    {
        ImmutableArray<PrintItem> items = WorksheetPrintModel.Build(Problems(2));
        using var layout = new PrintLayout(700, 900);

        ImmutableArray<PrintedPage> pages = layout.Layout(items);

        PrintedPage keyPage = Assert.Single(pages, page => page.Items.Any(placed => placed.Item is PrintItem.Heading { Text: Ui.WorksheetKeyTitle }));
        Assert.IsType<PrintItem.Heading>(keyPage.Items[0].Item);
        Assert.Equal(Ui.WorksheetKeyTitle, ((PrintItem.Heading)keyPage.Items[0].Item).Text);
        Assert.DoesNotContain(keyPage.Items, placed => placed.Item is PrintItem.Picture);
    }

    [Fact]
    public void Draw_IsRepeatable_AndChecksTheCount()
    {
        Assert.Equal(Problems().Select(p => p.Answer), Problems().Select(p => p.Answer));
        Assert.Throws<ArgumentOutOfRangeException>(() => WorksheetPrintModel.Draw(ProblemLevel.Easy, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => WorksheetPrintModel.Draw(ProblemLevel.Easy, WorksheetPrintModel.MaximumTasks + 1, 1));
    }

    [Fact]
    public void ThePracticeWindow_GivesANewWorksheetEachTime()
    {
        using var form = new PracticeForm(Theme.Light);

        using SolutionPrintDocument first = form.Worksheet();
        using SolutionPrintDocument second = form.Worksheet();

        Assert.Equal(Ui.WorksheetDocumentName, first.DocumentName);
        Assert.Equal(Ui.WorksheetTasks, first.Items.OfType<PrintItem.Picture>().Count());
        Assert.NotEqual(first.Items, second.Items);
        Assert.Equal(Ui.PracticeWorksheet, form.WorksheetButton.AccessibleName);
    }
}
