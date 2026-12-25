// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Draws the diagrams of the steps of a reduction around one fixed main path (the line from the input to the output):
/// the main path is one straight row, as in class (<see cref="AutoLayout"/>), and it stays in place from step to step.
/// Every element of it has one column for the whole solution (the widest any step needs), a new block takes the column of
/// the first element it replaces, and the input and the output do not move, so a step only changes what it transforms
/// and the line it is built on is always the same.
/// </summary>
// Układ kroków: tor główny w tych samych kolumnach na kolejnych rysunkach; klasa statyczna.
public static class StepSpineLayout
{
    // Limit rund.
    private const int MaximumRounds = 24;

    /// <summary>
    /// The diagrams of the steps, in order (the task first, then the diagram after each step), drawn on one main path:
    /// from the element <paramref name="inputId"/> to <paramref name="outputId"/> when given.
    /// </summary>
    /// <param name="sequence">The diagrams before the first step and after every step.</param>
    /// <param name="inputId">Id of the input of the transfer function, or null.</param>
    /// <param name="outputId">Id of the output of the transfer function, or null.</param>
    // Układa ciąg schematów kroków.
    public static ImmutableArray<Diagram> Arrange(IReadOnlyList<Diagram> sequence, string? inputId = null, string? outputId = null)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(sequence);
        // Pusta…
        if (sequence.Count == 0)
        {
            // …pusty wynik.
            return [];
        }

        // Wejście i wyjście zostają na miejscu.
        HashSet<string> ends = new(new[] { inputId, outputId }.OfType<string>(), StringComparer.Ordinal);
        // Kolumny elementów toru głównego.
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        // Ułożone schematy.
        Diagram[] drawn = new Diagram[sequence.Count];
        // Rundy…
        for (int round = 0; round < MaximumRounds; round++)
        {
            // …czy coś się poszerzyło…
            bool widened = false;
            // …zostające elementy…
            HashSet<string> kept = ends;
            // …strony (nad/pod torem)…
            var sides = new Dictionary<string, int>(StringComparer.Ordinal);
            // …dla każdego schematu…
            for (int i = 0; i < sequence.Count; i++)
            {
                // …schemat…
                Diagram diagram = sequence[i];
                // …chciane kolumny…
                var wanted = new Dictionary<string, int>(StringComparer.Ordinal);
                // …dla każdego elementu…
                foreach (Element element in diagram.Elements)
                {
                    // …znana kolumna…
                    if (columns.TryGetValue(element.Id, out int column))
                    {
                        // …chcemy jej.
                        wanted[element.Id] = column;
                    }
                }

                // …nie pierwszy…
                if (i > 0)
                {
                    // …nowe elementy w miejscu usuniętych…
                    foreach ((string id, int column) in ReplacedColumns(drawn[i - 1], diagram))
                    {
                        // …dalsza kolumna.
                        wanted[id] = Math.Max(column, wanted.GetValueOrDefault(id));
                    }
                }

                // …układamy…
                drawn[i] = AutoLayout.Arrange(diagram, wanted, kept, clearVerticals: true, preferredSides: sides);
                // …elementy poza torem głównym…
                foreach (Element element in drawn[i].Elements.Where(element => !OnMainRow(element)))
                {
                    // …zapamiętujemy stronę.
                    sides[element.Id] = Math.Sign(CenterY(element));
                }

                // …zostaje tor główny…
                kept = new HashSet<string>(drawn[i].Elements.Where(OnMainRow).Select(element => element.Id), StringComparer.Ordinal);
                // …i końce…
                kept.UnionWith(ends);
                // …dla każdego na torze głównym…
                foreach (Element element in drawn[i].Elements.Where(OnMainRow))
                {
                    // …nowa albo dalsza kolumna…
                    if (!columns.TryGetValue(element.Id, out int column) || element.Position.X > column)
                    {
                        // …zapamiętujemy…
                        columns[element.Id] = element.Position.X;
                        // …poszerzone.
                        widened = true;
                    }
                }
            }

            // Nic się nie zmieniło…
            if (!widened)
            {
                // …koniec.
                break;
            }
        }

        // Ułożone schematy.
        return [.. drawn];
    }

    /// <summary>
    /// For every element of <paramref name="next"/> that is not in <paramref name="previous"/>: the leftmost column of the
    /// elements of the main row of <paramref name="previous"/> that the step removed (a new block stands where they stood).
    /// </summary>
    /// <param name="previous">The diagram before the step, as drawn.</param>
    /// <param name="next">The diagram after the step.</param>
    // Kolumny nowych elementów: tam, gdzie były usunięte z toru głównego.
    public static IReadOnlyDictionary<string, int> ReplacedColumns(Diagram previous, Diagram next)
    {
        // Poprzedni nie może być null.
        ArgumentNullException.ThrowIfNull(previous);
        // Następny nie może być null.
        ArgumentNullException.ThrowIfNull(next);
        // Id w następnym.
        HashSet<string> stays = new(next.Elements.Select(element => element.Id), StringComparer.Ordinal);
        // Id w poprzednim.
        HashSet<string> before = new(previous.Elements.Select(element => element.Id), StringComparer.Ordinal);
        // Kolumny usuniętych z toru głównego.
        int[] removed = [.. previous.Elements.Where(element => OnMainRow(element) && !stays.Contains(element.Id)).Select(element => element.Position.X)];
        // Wynik.
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        // Coś usunięto…
        if (removed.Length > 0)
        {
            // …dla każdego nowego…
            foreach (Element element in next.Elements.Where(element => !before.Contains(element.Id)))
            {
                // …najmniejsza kolumna.
                columns[element.Id] = removed.Min();
            }
        }

        // Wynik.
        return columns;
    }

    // Środek elementu w pionie.
    private static int CenterY(Element element) => element.Position.Y + (new ElementGeometry(element).Bounds.Height / 2);

    /// <summary>True for an element on the main row of a diagram drawn by <see cref="AutoLayout"/> (centred on y = 0).</summary>
    /// <param name="element">An element of an arranged diagram.</param>
    // Czy element leży na torze głównym (środek w wierszu 0).
    public static bool OnMainRow(Element element)
    {
        // Element nie może być null.
        ArgumentNullException.ThrowIfNull(element);
        // Prostokąt.
        GridRectangle bounds = new ElementGeometry(element).Bounds;
        // Środek w wierszu 0.
        return element.Position.Y == -(bounds.Height / 2);
    }
}
