// Kolekcje niezmienne; potem przestrzenie nazw algebry, przekształceń i grafu sygnałów.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>
/// The signal test (docs/MATH.md §3): for the elements that exist in both versions of a diagram (same Id) it compares the
/// transfer from every input to the signal leaving the element. A correct transformation changes none of them for the
/// elements it did not touch; the first changed signal along the flow shows where the mistake is.
/// </summary>
// Test sygnałów: które sygnały zmieniły się po kroku; klasa statyczna.
public static class SignalTest
{
    // Nazwa wyjścia pomiarowego.
    private const string ProbeName = "Z9001";

    /// <summary>Lists the common signals whose transfer from a common input differs between the two versions.</summary>
    /// <param name="before">The earlier version.</param>
    /// <param name="after">The version the student made.</param>
    // Porównuje sygnały w elementach przed i po kroku.
    public static SignalTestResult Run(Diagram before, Diagram after)
    {
        // Przed nie może być null.
        ArgumentNullException.ThrowIfNull(before);
        // Po nie może być null.
        ArgumentNullException.ThrowIfNull(after);
        // Wspólne wejścia.
        string[] inputs = [.. before.Elements.OfType<InputElement>().Select(e => e.Name).Intersect(after.Elements.OfType<InputElement>().Select(e => e.Name), StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        // Odległości od wejść.
        Dictionary<string, int> depth = Depths(before);
        // Zmiany.
        List<(int Depth, int Order, SignalChange Change)> changes = [];
        // Kolejność.
        int order = 0;
        // Dla każdego elementu z wyjściem…
        foreach (Element element in before.Elements.Where(HasOutput))
        {
            // …numer…
            order++;
            // …brak odpowiednika…
            if (after.Elements.FirstOrDefault(e => e.Id == element.Id) is not Element counterpart || counterpart.GetType() != element.GetType())
            {
                // …dalej.
                continue;
            }

            // …pomiar przed…
            Diagram? beforeProbe = Probe(before, element.Id);
            // …pomiar po…
            Diagram? afterProbe = Probe(after, element.Id);
            // …nie da się zmierzyć…
            if (beforeProbe is null || afterProbe is null)
            {
                // …dalej.
                continue;
            }

            // …dla każdego wejścia…
            foreach (string input in inputs)
            {
                // …transmitancja przed…
                (bool okBefore, RationalFunction? transferBefore) = Transfer(beforeProbe, input);
                // …po…
                (bool okAfter, RationalFunction? transferAfter) = Transfer(afterProbe, input);
                // …różne…
                if (okBefore && okAfter && !Equals(transferBefore, transferAfter))
                {
                    // …zmiana.
                    changes.Add((depth.GetValueOrDefault(element.Id, int.MaxValue), order, new SignalChange(element.Id, element.Name, input, transferBefore, transferAfter)));
                }
            }
        }

        // Zmiany od najbliższych wejściu.
        return new SignalTestResult([.. changes.OrderBy(c => c.Depth).ThenBy(c => c.Order).Select(c => c.Change)]);
    }

    // Czy element ma wyjście.
    private static bool HasOutput(Element element) => element is InputElement or BlockElement or SumElement or BranchElement;

    // The diagram with an extra output attached to the signal leaving the element; null when that signal goes nowhere.
    private static Diagram? Probe(Diagram diagram, string elementId)
    {
        // Element.
        Element element = diagram.Elements.First(e => e.Id == elementId);
        // Wyjście nie idzie dokładnie jednym przewodem…
        if (element is not BranchElement && diagram.OutgoingWires(PortRef.Out(elementId)).Length != 1)
        {
            // …null.
            return null;
        }

        // Rozgałęzienie za elementem.
        (Diagram withBranch, BranchElement branch, _) = BranchPoints.EnsureOn(diagram, element);
        // Wyjście pomiarowe.
        Diagram withOutput = withBranch.AddElement(new OutputElement(string.Empty, ProbeName, new GridPoint(0, 0)));
        // Łączymy.
        return withOutput.Connect(PortRef.Out(branch.Id), PortRef.In(withOutput.Elements[^1].Id));
    }

    // Transmitancja do wyjścia pomiarowego.
    private static (bool Ok, RationalFunction? Transfer) Transfer(Diagram probe, string input)
    {
        // Próbujemy…
        try
        {
            // …Mason.
            return (true, MasonSolver.Solve(probe, input, ProbeName).ValueSubstitutedResult);
        }
        // Błędny schemat…
        catch (DiagramException)
        {
            // …nie.
            return (false, null);
        }
    }

    // Number of wires from the nearest input; elements not reached keep no entry.
    private static Dictionary<string, int> Depths(Diagram diagram)
    {
        // Odległości.
        Dictionary<string, int> depth = [];
        // Kolejka.
        Queue<string> queue = new();
        // Dla każdego wejścia…
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            // …zero…
            depth[input.Id] = 0;
            // …do kolejki.
            queue.Enqueue(input.Id);
        }

        // Dopóki kolejka niepusta…
        while (queue.Count > 0)
        {
            // …element…
            string current = queue.Dequeue();
            // …dla każdego przewodu z niego…
            foreach (Wire wire in diagram.Wires.Where(w => w.From.ElementId == current))
            {
                // …nowy element…
                if (depth.TryAdd(wire.To.ElementId, depth[current] + 1))
                {
                    // …do kolejki.
                    queue.Enqueue(wire.To.ElementId);
                }
            }
        }

        // Odległości.
        return depth;
    }
}
