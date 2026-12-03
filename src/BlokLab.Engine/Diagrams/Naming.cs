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
