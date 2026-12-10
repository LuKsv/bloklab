namespace BlokLab.Engine.Diagrams;

/// <summary>Produces the next available conventional name for a diagram element.</summary>
public static class Naming
{
    /// <summary>Returns the next G name for a normal block or H name for a reversed block.</summary>
    public static string NextBlockName(Diagram diagram, Orientation orientation = Orientation.Right)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        string prefix = orientation switch
        {
            Orientation.Left => "H",
            Orientation.Right or Orientation.Up or Orientation.Down => "G",
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
        };
        return NextNumberedName(diagram, prefix);
    }

    /// <summary>Returns the next available G_z name for a replacement block.</summary>
    public static string NextSubstituteBlockName(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return NextNumberedName(diagram, "G_z");
    }

    /// <summary>Returns the next available S name for a summing junction.</summary>
    public static string NextSumName(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return NextNumberedName(diagram, "S");
    }

    /// <summary>Returns the next available P name for a pickoff.</summary>
    public static string NextBranchName(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return NextNumberedName(diagram, "P");
    }

    /// <summary>
    /// Returns the next name <c>w1</c>, <c>w2</c>, … for a summing junction or pickoff of a reduction: one numbering for both
    /// kinds, so a step can say "węzeł 3" and the drawing shows the same number (see <see cref="NodeNumber"/>).
    /// </summary>
    public static string NextNodeName(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        int max = 0;
        foreach (Element element in diagram.Elements.Where(element => element is SumElement or BranchElement))
        {
            if (NodeNumber(element.Name) is int number)
            {
                max = Math.Max(max, number);
            }
        }

        return NextNumberedName(diagram, "w", max);
    }

    /// <summary>The number of a reduction node named <c>w3</c> (3), or null for any other name.</summary>
    public static int? NodeNumber(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Length > 1 && name[0] == 'w'
            && int.TryParse(name.AsSpan(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number)
            ? number
            : null;
    }

    /// <summary>Returns U, then Z, then the next available Z number for an input.</summary>
    public static string NextInputName(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (diagram.FindByName("U") is null)
        {
            return "U";
        }

        if (diagram.FindByName("Z") is null)
        {
            return "Z";
        }

        return NextNumberedName(diagram, "Z", minimumNumber: 1);
    }

    /// <summary>Returns Y, then the next available numbered Y name for an output.</summary>
    public static string NextOutputName(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        return diagram.FindByName("Y") is null ? "Y" : NextNumberedName(diagram, "Y", minimumNumber: 1);
    }

    private static string NextNumberedName(Diagram diagram, string prefix, int minimumNumber = 0)
    {
        int max = minimumNumber;
        foreach (Element element in diagram.Elements)
        {
            string name = element.Name;
            if (name.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(name.AsSpan(prefix.Length), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int number))
            {
                max = Math.Max(max, number);
            }
        }

        int candidate = checked(max + 1);
        string nextName = $"{prefix}{candidate}";
        while (diagram.FindByName(nextName) is not null)
        {
            candidate = checked(candidate + 1);
            nextName = $"{prefix}{candidate}";
        }

        return nextName;
    }
}
