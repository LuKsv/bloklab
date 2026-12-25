// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// How a step text calls an element: summing junctions and pickoffs by their number ("węzeł 3", declined as the sentence needs),
/// the rest by name.
/// </summary>
// Nazwy węzłów w opisach (z odmianą); klasa statyczna.
internal static class NodeLabel
{
    /// <summary>The number of a node, or the name of any other element.</summary>
    // Numer węzła albo nazwa.
    public static string Number(Element element) =>
        element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is int number
            ? number.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : element.Name;

    /// <summary>"węzeł 3" (nominative and accusative).</summary>
    // Mianownik: „węzeł 3”.
    public static string Of(Element element) => Decline(element, "węzeł");

    /// <summary>"węzła 3" (after "z", "do").</summary>
    // Dopełniacz: „węzła 3”.
    public static string Genitive(Element element) => Decline(element, "węzła");

    /// <summary>"węźle 3" (after "w").</summary>
    // Miejscownik: „węźle 3”.
    public static string Locative(Element element) => Decline(element, "węźle");

    /// <summary>"węzłem 3" (after "za", "przed").</summary>
    // Narzędnik: „węzłem 3”.
    public static string Instrumental(Element element) => Decline(element, "węzłem");

    // Słowo z numerem albo sama nazwa.
    private static string Decline(Element element, string word) =>
        element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is not null ? $"{word} {Number(element)}" : element.Name;
}
