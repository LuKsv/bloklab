using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>
/// The signal test (docs/MATH.md §3): for the elements that exist in both versions of a diagram (same Id) it compares the
/// transfer from every input to the signal leaving the element. A correct transformation changes none of them for the
/// elements it did not touch; the first changed signal along the flow shows where the mistake is.
/// </summary>
public static class SignalTest
{
    private const string ProbeName = "Z9001";

    /// <summary>Lists the common signals whose transfer from a common input differs between the two versions.</summary>
    /// <param name="before">The earlier version.</param>
    /// <param name="after">The version the student made.</param>
    public static SignalTestResult Run(Diagram before, Diagram after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        string[] inputs = [.. before.Elements.OfType<InputElement>().Select(e => e.Name).Intersect(after.Elements.OfType<InputElement>().Select(e => e.Name), StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        Dictionary<string, int> depth = Depths(before);
        List<(int Depth, int Order, SignalChange Change)> changes = [];
        int order = 0;
        foreach (Element element in before.Elements.Where(HasOutput))
        {
            order++;
            if (after.Elements.FirstOrDefault(e => e.Id == element.Id) is not Element counterpart || counterpart.GetType() != element.GetType())
            {
                continue;
            }

            Diagram? beforeProbe = Probe(before, element.Id);
            Diagram? afterProbe = Probe(after, element.Id);
            if (beforeProbe is null || afterProbe is null)
            {
                continue;
            }

            foreach (string input in inputs)
            {
                (bool okBefore, RationalFunction? transferBefore) = Transfer(beforeProbe, input);
                (bool okAfter, RationalFunction? transferAfter) = Transfer(afterProbe, input);
                if (okBefore && okAfter && !Equals(transferBefore, transferAfter))
                {
                    changes.Add((depth.GetValueOrDefault(element.Id, int.MaxValue), order, new SignalChange(element.Id, element.Name, input, transferBefore, transferAfter)));
                }
            }
        }

        return new SignalTestResult([.. changes.OrderBy(c => c.Depth).ThenBy(c => c.Order).Select(c => c.Change)]);
    }

    private static bool HasOutput(Element element) => element is InputElement or BlockElement or SumElement or BranchElement;

    // The diagram with an extra output attached to the signal leaving the element; null when that signal goes nowhere.
    private static Diagram? Probe(Diagram diagram, string elementId)
    {
        Element element = diagram.Elements.First(e => e.Id == elementId);
        if (element is not BranchElement && diagram.OutgoingWires(PortRef.Out(elementId)).Length != 1)
        {
            return null;
        }

        (Diagram withBranch, BranchElement branch, _) = BranchPoints.EnsureOn(diagram, element);
        Diagram withOutput = withBranch.AddElement(new OutputElement(string.Empty, ProbeName, new GridPoint(0, 0)));
        return withOutput.Connect(PortRef.Out(branch.Id), PortRef.In(withOutput.Elements[^1].Id));
    }

    private static (bool Ok, RationalFunction? Transfer) Transfer(Diagram probe, string input)
    {
        try
        {
            return (true, MasonSolver.Solve(probe, input, ProbeName).ValueSubstitutedResult);
        }
        catch (DiagramException)
        {
            return (false, null);
        }
    }

    // Number of wires from the nearest input; elements not reached keep no entry.
    private static Dictionary<string, int> Depths(Diagram diagram)
    {
        Dictionary<string, int> depth = [];
        Queue<string> queue = new();
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            depth[input.Id] = 0;
            queue.Enqueue(input.Id);
        }

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            foreach (Wire wire in diagram.Wires.Where(w => w.From.ElementId == current))
            {
                if (depth.TryAdd(wire.To.ElementId, depth[current] + 1))
                {
                    queue.Enqueue(wire.To.ElementId);
                }
            }
        }

        return depth;
    }
}
