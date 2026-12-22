using System.Text;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>Writes a solution as Markdown: a heading per step, formulas as <c>$…$</c> and <c>$$…$$</c> (LaTeX inside).</summary>
public static class SolutionMarkdownWriter
{
    /// <summary>Formats the title, method, numbered steps with formulas, the result and the notes.</summary>
    public static string Write(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);
        StringBuilder text = new();
        text.Append("# ").AppendLine(solution.Title).AppendLine();
        text.Append("**Metoda:** ").AppendLine(solution.Method);
        foreach (SolutionStep step in solution.Steps)
        {
            text.AppendLine().Append("## ").AppendLine(SolutionBlocks.Heading(step)).AppendLine();
            string body = Body(step.Body);
            if (body.Length > 0)
            {
                text.AppendLine(body).AppendLine();
            }

            foreach (MathNode formula in SolutionBlocks.Shown(step))
            {
                AppendBlock(text, formula);
            }

            if (step.Verdict is { } verdict)
            {
                text.Append('*').Append(verdict).AppendLine("*").AppendLine();
            }
        }

        if (!solution.Steps.Any(step => step.Kind == StepKind.Result))
        {
            text.AppendLine().AppendLine("## Wynik").AppendLine();
            AppendBlock(text, solution.Result);
        }

        if (!solution.Warnings.IsEmpty)
        {
            text.AppendLine().AppendLine("## Uwagi").AppendLine();
            foreach (string warning in solution.Warnings)
            {
                text.Append("- ").AppendLine(warning);
            }
        }

        if (!solution.VerifiedBy.IsEmpty)
        {
            text.AppendLine().Append("**Sprawdzone metodami:** ").AppendLine(string.Join(", ", solution.VerifiedBy));
        }

        return CollapseBlankLines(text.ToString()).TrimEnd();
    }

    // Two blank lines in a row (after a formula, before a heading) become one.
    private static string CollapseBlankLines(string text) =>
        string.Join(Environment.NewLine, text.Split(Environment.NewLine).Aggregate(new List<string>(), (lines, line) =>
        {
            if (line.Length > 0 || lines.Count == 0 || lines[^1].Length > 0)
            {
                lines.Add(line);
            }

            return lines;
        }));

    private static void AppendBlock(StringBuilder text, MathNode formula) =>
        text.AppendLine("$$").AppendLine(LatexFormatter.Format(formula)).AppendLine("$$").AppendLine();

    // Text with inline formulas in $…$ and block formulas in $$…$$ on their own lines.
    private static string Body(RichText body)
    {
        StringBuilder text = new();
        foreach (RichText.Segment segment in body.Segments)
        {
            switch (segment)
            {
                case RichText.TextSegment plain:
                    text.Append(plain.Text);
                    break;
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    text.AppendLine().AppendLine().AppendLine("$$").AppendLine(LatexFormatter.Format(block.Node)).Append("$$");
                    text.AppendLine();
                    break;
                case RichText.MathSegment inline:
                    text.Append('$').Append(LatexFormatter.Format(inline.Node)).Append('$');
                    break;
                case RichText.ReferenceSegment reference:
                    text.Append(reference.Label);
                    break;
                case RichText.StrongSegment strong:
                    text.Append("**").Append(strong.Text).Append("**");
                    break;
                default:
                    throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}.");
            }
        }

        return text.ToString().Trim();
    }
}
