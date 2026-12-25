// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Produces the next available conventional name for a diagram element.</summary>
// Nazwy nowych elementów (G1, S2, P3…); klasa statyczna.
public static class Naming
{
    /// <summary>Returns the next G name for a normal block or H name for a reversed block.</summary>
    // Nazwa nowego bloku: H dla bloku w lewo (sprzężenie), inaczej G.
    public static string NextBlockName(Diagram diagram, Orientation orientation = Orientation.Right)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Przedrostek zależy od obrotu.
        string prefix = orientation switch
        {
            // W lewo: H.
            Orientation.Left => "H",
            // Pozostałe: G.
            Orientation.Right or Orientation.Up or Orientation.Down => "G",
            // Nieznany obrót: błąd programu.
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
        };
        // Następny wolny numer.
        return NextNumberedName(diagram, prefix);
    }

    /// <summary>Returns the next available G_z name for a replacement block.</summary>
    // Nazwa bloku zastępczego (G_z1, G_z2…).
    public static string NextSubstituteBlockName(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Następny wolny numer.
        return NextNumberedName(diagram, "G_z");
    }

    /// <summary>Returns the next available S name for a summing junction.</summary>
    // Nazwa nowego sumatora.
    public static string NextSumName(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Następny wolny numer.
        return NextNumberedName(diagram, "S");
    }

    /// <summary>Returns the next available P name for a pickoff.</summary>
    // Nazwa nowego rozgałęzienia.
    public static string NextBranchName(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Następny wolny numer.
        return NextNumberedName(diagram, "P");
    }

    /// <summary>
    /// Returns the next name <c>w1</c>, <c>w2</c>, … for a summing junction or pickoff of a reduction: one numbering for both
    /// kinds, so a step can say "węzeł 3" and the drawing shows the same number (see <see cref="NodeNumber"/>).
    /// </summary>
    // Nazwa nowego węzła (w1, w2…) dla sumatorów i rozgałęzień.
    public static string NextNodeName(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Największy numer węzła.
        int max = 0;
        // Dla każdego sumatora i rozgałęzienia…
        foreach (Element element in diagram.Elements.Where(element => element is SumElement or BranchElement))
        {
            // …nazwa węzła…
            if (NodeNumber(element.Name) is int number)
            {
                // …większy numer.
                max = Math.Max(max, number);
            }
        }

        // Następny wolny numer.
        return NextNumberedName(diagram, "w", max);
    }

    /// <summary>The number of a reduction node named <c>w3</c> (3), or null for any other name.</summary>
    // Numer węzła z nazwy „wN” (null, gdy to nie węzeł).
    public static int? NodeNumber(string name)
    {
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(name);
        // „w” i liczba: numer, inaczej null.
        return name.Length > 1 && name[0] == 'w'
            && int.TryParse(name.AsSpan(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number)
            ? number
            : null;
    }

    /// <summary>Returns U, then Z, then the next available Z number for an input.</summary>
    // Nazwa nowego wejścia: U, potem Z, potem Z1, Z2…
    public static string NextInputName(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Brak U…
        if (diagram.FindByName("U") is null)
        {
            // …U.
            return "U";
        }

        // Brak Z…
        if (diagram.FindByName("Z") is null)
        {
            // …Z.
            return "Z";
        }

        // Następny Z z numerem.
        return NextNumberedName(diagram, "Z", minimumNumber: 1);
    }

    /// <summary>Returns Y, then the next available numbered Y name for an output.</summary>
    // Nazwa nowego wyjścia: Y, potem Y1, Y2…
    public static string NextOutputName(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Y albo następny z numerem.
        return diagram.FindByName("Y") is null ? "Y" : NextNumberedName(diagram, "Y", minimumNumber: 1);
    }

    // Następna nazwa z przedrostkiem i numerem.
    private static string NextNumberedName(Diagram diagram, string prefix, int minimumNumber = 0)
    {
        // Największy numer.
        int max = minimumNumber;
        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …nazwa…
            string name = element.Name;
            // …przedrostek i liczba…
            if (name.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(name.AsSpan(prefix.Length), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int number))
            {
                // …większy numer.
                max = Math.Max(max, number);
            }
        }

        // Kandydat.
        int candidate = checked(max + 1);
        // Nazwa.
        string nextName = $"{prefix}{candidate}";
        // Dopóki zajęta…
        while (diagram.FindByName(nextName) is not null)
        {
            // …następny numer…
            candidate = checked(candidate + 1);
            // …nazwa.
            nextName = $"{prefix}{candidate}";
        }

        // Wolna nazwa.
        return nextName;
    }
}
