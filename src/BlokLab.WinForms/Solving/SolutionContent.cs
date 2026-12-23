using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// Fills a column with a <see cref="Solution"/> the way the website's <c>SolutionView.razor</c> shows it: title, method,
/// the agreeing methods, the numbered steps with their formulas, the result and the warnings. Used by the solution panel
/// and by the „Tekst” window.
/// </summary>
internal static class SolutionContent
{
    /// <summary>The title of the solution: the title of the type scale, the largest text.</summary>
    public static readonly float TitlePoints = ThemeLook.TypeScale[4];

    /// <summary>The heading of a step („1. Dane”): the heading of the type scale, larger than the text of the step.</summary>
    public static readonly float HeadingPoints = ThemeLook.TypeScale[3];

    // A step heading with some air above it, so the steps read as sections.
    private static WrapLabel Heading(string text) =>
        new(text) { Tag = "strong", Font = new Font(Theme.UiFontFamily, HeadingPoints, FontStyle.Bold), Margin = new Padding(0, 10, 0, 2) };

    /// <summary>
    /// Adds the controls of <paramref name="solution"/> to <paramref name="content"/>; <paramref name="hover"/> hears the
    /// references of the step texts. Without <paramref name="resultAtTheEnd"/> the result is not repeated after the steps
    /// (when a step already shows it framed and the window pins it above). With <paramref name="fitWidth"/> a formula wider than
    /// the column is drawn smaller to fit it (<see cref="MathView.FitWidth"/>).
    /// </summary>
    public static void Add(StackPanel content, Solution solution, Func<string, bool> copy, EventHandler<ReferenceHoverEventArgs>? hover, bool resultAtTheEnd = true, bool fitWidth = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentNullException.ThrowIfNull(copy);
        content.Controls.Add(new WrapLabel(solution.Title) { Tag = "strong", Font = new Font(Theme.UiFontFamily, TitlePoints, FontStyle.Bold) });
        content.Controls.Add(new WrapLabel(solution.Method) { Tag = "muted" });
        if (!solution.VerifiedBy.IsEmpty)
        {
            content.Controls.Add(new WrapLabel(VerifiedText.Line(solution.VerifiedBy)) { Tag = "muted" });
        }

        foreach (SolutionStep step in solution.Steps)
        {
            content.Controls.Add(Heading($"{step.Number}. {step.Title}"));
            var body = new RichTextView { Content = step.Body, AccessibleName = string.Concat(step.Body.Segments.Select(SegmentText)) };
            if (hover is not null)
            {
                body.ReferenceHover += hover;
            }

            content.Controls.Add(body);
            foreach (MathNode formula in step.Formulas)
            {
                content.Controls.Add(Formula(formula, copy, fitWidth));
            }
        }

        if (resultAtTheEnd)
        {
            content.Controls.Add(Heading(Ui.SolutionResultTitle));
            content.Controls.Add(Formula(solution.Result, copy, fitWidth));
        }

        if (!solution.Warnings.IsEmpty)
        {
            content.Controls.Add(Heading(Ui.SolutionWarningsTitle));
            foreach (string warning in solution.Warnings)
            {
                content.Controls.Add(new WrapLabel(warning));
            }
        }
    }

    /// <summary>The plain text of a segment of rich text.</summary>
    public static string SegmentText(RichText.Segment segment) => segment switch
    {
        RichText.TextSegment text => text.Text,
        RichText.StrongSegment strong => strong.Text,
        RichText.ReferenceSegment reference => reference.Label,
        RichText.MathSegment math => TextFormatter.Format(math.Node),
        _ => "",
    };

    private static MathView Formula(MathNode node, Func<string, bool> copy, bool fitWidth) =>
        new(copy) { Node = node, Block = true, FitWidth = fitWidth, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(node) };
}
