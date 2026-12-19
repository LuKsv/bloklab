using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Draws the diagrams of the steps of a reduction around one fixed main path (the line from the input to the output):
/// the main path is one straight row, as in class (<see cref="AutoLayout"/>), and it stays in place from step to step.
/// Every element of it has one column for the whole solution (the widest any step needs), a new block takes the column of
/// the first element it replaces, and the input and the output do not move, so a step only changes what it transforms
/// and the line it is built on is always the same.
/// </summary>
public static class StepSpineLayout
{
    private const int MaximumRounds = 24;

    /// <summary>
    /// The diagrams of the steps, in order (the task first, then the diagram after each step), drawn on one main path:
    /// from the element <paramref name="inputId"/> to <paramref name="outputId"/> when given.
    /// </summary>
    /// <param name="sequence">The diagrams before the first step and after every step.</param>
    /// <param name="inputId">Id of the input of the transfer function, or null.</param>
    /// <param name="outputId">Id of the output of the transfer function, or null.</param>
    public static ImmutableArray<Diagram> Arrange(IReadOnlyList<Diagram> sequence, string? inputId = null, string? outputId = null)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        if (sequence.Count == 0)
        {
            return [];
        }

        HashSet<string> ends = new(new[] { inputId, outputId }.OfType<string>(), StringComparer.Ordinal);
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        Diagram[] drawn = new Diagram[sequence.Count];
        for (int round = 0; round < MaximumRounds; round++)
        {
            bool widened = false;
            HashSet<string> kept = ends;
            var sides = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < sequence.Count; i++)
            {
                Diagram diagram = sequence[i];
                var wanted = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (Element element in diagram.Elements)
                {
                    if (columns.TryGetValue(element.Id, out int column))
                    {
                        wanted[element.Id] = column;
                    }
                }

                if (i > 0)
                {
                    foreach ((string id, int column) in ReplacedColumns(drawn[i - 1], diagram))
                    {
                        wanted[id] = Math.Max(column, wanted.GetValueOrDefault(id));
                    }
                }

                drawn[i] = AutoLayout.Arrange(diagram, wanted, kept, clearVerticals: true, preferredSides: sides);
                foreach (Element element in drawn[i].Elements.Where(element => !OnMainRow(element)))
                {
                    sides[element.Id] = Math.Sign(CenterY(element));
                }

                kept = new HashSet<string>(drawn[i].Elements.Where(OnMainRow).Select(element => element.Id), StringComparer.Ordinal);
                kept.UnionWith(ends);
                foreach (Element element in drawn[i].Elements.Where(OnMainRow))
                {
                    if (!columns.TryGetValue(element.Id, out int column) || element.Position.X > column)
                    {
                        columns[element.Id] = element.Position.X;
                        widened = true;
                    }
                }
            }

            if (!widened)
            {
                break;
            }
        }

        return [.. drawn];
    }

    /// <summary>
    /// For every element of <paramref name="next"/> that is not in <paramref name="previous"/>: the leftmost column of the
    /// elements of the main row of <paramref name="previous"/> that the step removed (a new block stands where they stood).
    /// </summary>
    /// <param name="previous">The diagram before the step, as drawn.</param>
    /// <param name="next">The diagram after the step.</param>
    public static IReadOnlyDictionary<string, int> ReplacedColumns(Diagram previous, Diagram next)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(next);
        HashSet<string> stays = new(next.Elements.Select(element => element.Id), StringComparer.Ordinal);
        HashSet<string> before = new(previous.Elements.Select(element => element.Id), StringComparer.Ordinal);
        int[] removed = [.. previous.Elements.Where(element => OnMainRow(element) && !stays.Contains(element.Id)).Select(element => element.Position.X)];
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        if (removed.Length > 0)
        {
            foreach (Element element in next.Elements.Where(element => !before.Contains(element.Id)))
            {
                columns[element.Id] = removed.Min();
            }
        }

        return columns;
    }

    private static int CenterY(Element element) => element.Position.Y + (new ElementGeometry(element).Bounds.Height / 2);

    /// <summary>True for an element on the main row of a diagram drawn by <see cref="AutoLayout"/> (centred on y = 0).</summary>
    /// <param name="element">An element of an arranged diagram.</param>
    public static bool OnMainRow(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        GridRectangle bounds = new ElementGeometry(element).Bounds;
        return element.Position.Y == -(bounds.Height / 2);
    }
}
