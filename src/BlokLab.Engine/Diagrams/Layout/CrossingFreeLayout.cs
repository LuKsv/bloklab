namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Chooses the more readable of two layouts of one diagram: the one in which fewer wires cross
/// (the drawing rule: wires must not cross if it can be avoided).
/// </summary>
public static class CrossingFreeLayout
{
    /// <summary>The number of places where a wire of one signal crosses a wire of another.</summary>
    /// <param name="diagram">Diagram with positions.</param>
    public static int CountCrossings(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        System.Collections.Immutable.ImmutableDictionary<string, System.Collections.Immutable.ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        int count = 0;
        for (int i = 0; i < diagram.Wires.Length; i++)
        {
            for (int j = i + 1; j < diagram.Wires.Length; j++)
            {
                Wire a = diagram.Wires[i];
                Wire b = diagram.Wires[j];
                if (a.From != b.From)
                {
                    count += RouteGeometry.CrossingCount(routes[a.Id], routes[b.Id]);
                }
            }
        }

        return count;
    }

    /// <summary>The diagram itself, or its automatic arrangement when that has fewer crossings.</summary>
    /// <param name="diagram">Diagram to improve.</param>
    public static Diagram Choose(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        int current = CountCrossings(diagram);
        if (current == 0)
        {
            return diagram;
        }

        Diagram arranged = AutoLayout.Arrange(diagram);
        return CountCrossings(arranged) < current ? arranged : diagram;
    }
}
