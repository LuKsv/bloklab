namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Helpers for the rules that move a branch of a pickoff node (docs/MATH.md §3.1, §3.2).</summary>
internal static class BranchPoints
{
    /// <summary>
    /// Returns the pickoff node that sits on the signal leaving <paramref name="source"/>: the node itself when the
    /// source is one, the node the signal already goes to, or a new node inserted on the wire.
    /// </summary>
    public static (Diagram Diagram, BranchElement Branch, bool IsNew) EnsureOn(Diagram diagram, Element source)
    {
        if (source is BranchElement existing)
        {
            return (diagram, existing, false);
        }

        Wire wire = diagram.Wires.Single(item => item.From == PortRef.Out(source.Id));
        if (diagram.Elements.First(element => element.Id == wire.To.ElementId) is BranchElement next)
        {
            return (diagram, next, false);
        }

        GridPoint position = new(checked(source.Position.X + 1), source.Position.Y + 1);
        Diagram added = diagram.Disconnect(wire.Id).AddElement(new BranchElement(string.Empty, Naming.NextBranchName(diagram), position));
        BranchElement branch = (BranchElement)added.Elements[^1];
        Diagram wired = added.Connect(PortRef.Out(source.Id), PortRef.In(branch.Id)).Connect(PortRef.Out(branch.Id), wire.To);
        return (wired, branch, true);
    }
}
