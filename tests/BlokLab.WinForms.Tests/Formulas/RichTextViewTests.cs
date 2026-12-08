using System.Collections.Immutable;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

public class RichTextViewTests
{
    [Fact]
    public void HoverOverReference_RaisesItsElementIds_AndLeavingClearsThem()
    {
        using var view = new RichTextView { Size = new Size(600, 200) };
        view.Content = new RichTextBuilder().AddText("Ścieżka ").AddReference(["e1", "e2"], "P1").Build();
        List<ImmutableArray<string>> events = [];
        view.ReferenceHover += (_, e) => events.Add(e.ElementIds);
        RectangleF area = view.LayoutFor(600).References[0].Areas[0];

        view.HoverAt(new Point((int)(area.X + (area.Width / 2)), (int)(area.Y + (area.Height / 2))));
        view.HoverAt(new Point((int)(area.X + (area.Width / 2)) + 1, (int)(area.Y + (area.Height / 2))));
        view.HoverAt(new Point(0, 199));

        Assert.Equal(2, events.Count);
        Assert.Equal(["e1", "e2"], events[0]);
        Assert.Empty(events[1]);
        Assert.Equal(-1, view.HoveredReference);
    }

    [Fact]
    public void Theme_GivesReferencesTheLinkColour()
    {
        using var view = new RichTextView();

        Theme.Apply(view, Theme.Dark);

        Assert.Equal(Theme.Dark.Link, view.LinkColor);
    }

    [Fact]
    public void OgataCramerSteps_LayOutWithMatricesAndReferences()
    {
        IReadOnlyList<Engine.Solutions.SolutionStep> steps = FormulaPreviewForm.OgataSteps();
        using var view = new RichTextView();

        LaidOutRichText[] laidOut = [.. steps.Select(step => { view.Content = step.Body; return view.LayoutFor(680); })];

        Assert.NotEmpty(steps);
        Assert.All(laidOut, box => Assert.True(box.Width <= 680 || box.Items.OfType<RichTextItem.Formula>().Any(f => f.Block)));
        // The matrix of the system of equations is drawn with stretched square brackets.
        using var renderer = new MathNodeRenderer();
        Assert.Contains(
            steps.SelectMany(step => step.Formulas),
            formula => renderer.Measure(formula, 20F, block: true).Items.OfType<MathPrimitive.SquareBracket>().Any());
    }

    [Fact]
    public void AccessibleName_IsThePlainText()
    {
        using var view = new RichTextView();

        view.Content = new RichTextBuilder().AddText("Wynik ").AddStrong("G").Build();

        Assert.Equal("Wynik G", view.AccessibleName);
    }

    [Fact]
    public void PreferredHeight_GrowsWhenTheTextWraps()
    {
        using var view = new RichTextView();
        view.Content = new RichTextBuilder().AddText(string.Join(' ', Enumerable.Repeat("słowo", 40))).Build();

        Size wide = view.GetPreferredSize(new Size(2000, 0));
        Size narrow = view.GetPreferredSize(new Size(200, 0));

        Assert.True(narrow.Height > wide.Height);
        Assert.True(narrow.Width <= 200);
    }
}
