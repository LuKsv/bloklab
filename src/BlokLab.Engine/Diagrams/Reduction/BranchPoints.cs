// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Helpers for the rules that move a branch of a pickoff node (docs/MATH.md §3.1, §3.2).</summary>
// Rozgałęzienia za elementem; klasa statyczna.
internal static class BranchPoints
{
    /// <summary>
    /// Returns the pickoff node that sits on the signal leaving <paramref name="source"/>: the node itself when the
    /// source is one, the node the signal already goes to, or a new node inserted on the wire.
    /// </summary>
    // Zwraca rozgałęzienie za źródłem (wstawia nowe, gdy brak).
    public static (Diagram Diagram, BranchElement Branch, bool IsNew) EnsureOn(Diagram diagram, Element source)
    {
        // Źródło to rozgałęzienie…
        if (source is BranchElement existing)
        {
            // …ono.
            return (diagram, existing, false);
        }

        // Przewód z wyjścia.
        Wire wire = diagram.Wires.Single(item => item.From == PortRef.Out(source.Id));
        // Idzie do rozgałęzienia…
        if (diagram.Elements.First(element => element.Id == wire.To.ElementId) is BranchElement next)
        {
            // …ono.
            return (diagram, next, false);
        }

        // Położenie nowego.
        GridPoint position = new(checked(source.Position.X + 1), source.Position.Y + 1);
        // Odłączamy i dodajemy rozgałęzienie.
        Diagram added = diagram.Disconnect(wire.Id).AddElement(new BranchElement(string.Empty, Naming.NextNodeName(diagram), position));
        // Dodane.
        BranchElement branch = (BranchElement)added.Elements[^1];
        // Łączymy przez nie.
        Diagram wired = added.Connect(PortRef.Out(source.Id), PortRef.In(branch.Id)).Connect(PortRef.Out(branch.Id), wire.To);
        // Wynik.
        return (wired, branch, true);
    }
}
