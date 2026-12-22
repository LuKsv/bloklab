using System.Text;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>
/// Writes a solution as a LaTeX fragment to paste into a document (needs <c>amsmath</c>): a subsection per step,
/// formulas in <c>align*</c>, inline formulas in <c>$…$</c>. Plain text is escaped.
/// </summary>
public static class SolutionLatexWriter
{
    /// <summary>Formats the title, method, numbered steps with formulas, the result and the notes.</summary>
    public static string Write(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);
        StringBuilder text = new();
        text.AppendLine("% Wymaga pakietu amsmath.");
        text.Append(@"\section*{").Append(Escape(solution.Title)).AppendLine("}");
        text.Append(@"\textbf{Metoda:} ").AppendLine(Escape(solution.Method));
        foreach (SolutionStep step in solution.Steps)
        {
            text.AppendLine().Append(@"\subsection*{").Append(Escape(SolutionBlocks.Heading(step))).AppendLine("}");
            string body = Body(step.Body);
            if (body.Length > 0)
            {
                text.AppendLine(body);
            }

            AppendAlign(text, SolutionBlocks.Shown(step));
            if (step.Verdict is { } verdict)
            {
                text.Append(@"\textit{").Append(Escape(verdict)).AppendLine("}");
            }
        }

        if (!solution.Steps.Any(step => step.Kind == StepKind.Result))
        {
            text.AppendLine().AppendLine(@"\subsection*{Wynik}");
            AppendAlign(text, [solution.Result]);
        }

        if (!solution.Warnings.IsEmpty)
        {
            text.AppendLine().AppendLine(@"\subsection*{Uwagi}").AppendLine(@"\begin{itemize}");
            foreach (string warning in solution.Warnings)
            {
                text.Append(@"  \item ").AppendLine(Escape(warning));
            }

            text.AppendLine(@"\end{itemize}");
        }

        if (!solution.VerifiedBy.IsEmpty)
        {
            text.AppendLine().Append(@"\textbf{Sprawdzone metodami:} ").AppendLine(Escape(string.Join(", ", solution.VerifiedBy)));
        }

        return text.ToString().TrimEnd();
    }

    /// <summary>Escapes the characters that are special in LaTeX text.</summary>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder escaped = new(text.Length);
        foreach (char c in text)
        {
            escaped.Append(c switch
            {
                '\\' => @"\textbackslash{}",
                '&' => @"\&",
                '%' => @"\%",
                '$' => @"\$",
                '#' => @"\#",
                '_' => @"\_",
                '{' => @"\{",
                '}' => @"\}",
                '~' => @"\textasciitilde{}",
                '^' => @"\textasciicircum{}",
                _ => c.ToString(),
            });
        }

        return escaped.ToString();
    }

    private static void AppendAlign(StringBuilder text, IEnumerable<MathNode> formulas)
    {
        string[] lines = [.. formulas.Select(LatexFormatter.Format)];
        if (lines.Length == 0)
        {
            return;
        }

        text.AppendLine(@"\begin{align*}");
        for (int i = 0; i < lines.Length; i++)
        {
            text.Append("  ").Append(lines[i]).AppendLine(i < lines.Length - 1 ? @" \\" : string.Empty);
        }

        text.AppendLine(@"\end{align*}");
    }

    private static string Body(RichText body)
    {
        StringBuilder text = new();
        foreach (RichText.Segment segment in body.Segments)
        {
            switch (segment)
            {
                case RichText.TextSegment plain:
                    text.Append(Escape(plain.Text));
                    break;
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    text.AppendLine().AppendLine(@"\[").Append("  ").AppendLine(LatexFormatter.Format(block.Node)).AppendLine(@"\]");
                    break;
                case RichText.MathSegment inline:
                    text.Append('$').Append(LatexFormatter.Format(inline.Node)).Append('$');
                    break;
                case RichText.ReferenceSegment reference:
                    text.Append(Escape(reference.Label));
                    break;
                case RichText.StrongSegment strong:
                    text.Append(@"\textbf{").Append(Escape(strong.Text)).Append('}');
                    break;
                default:
                    throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}.");
            }
        }

        return text.ToString().Trim();
    }
}
