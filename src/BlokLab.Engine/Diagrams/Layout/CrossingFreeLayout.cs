// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>
/// Chooses the more readable of two layouts of one diagram: the one in which fewer wires cross
/// (the drawing rule: wires must not cross if it can be avoided).
/// </summary>
// Wybór układu z mniejszą liczbą skrzyżowań przewodów (D22); klasa statyczna.
public static class CrossingFreeLayout
{
    /// <summary>The number of places where a wire of one signal crosses a wire of another.</summary>
    /// <param name="diagram">Diagram with positions.</param>
    // Liczy skrzyżowania przewodów.
    public static int CountCrossings(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Trasy wszystkich przewodów.
        System.Collections.Immutable.ImmutableDictionary<string, System.Collections.Immutable.ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        // Licznik.
        int count = 0;
        // Dla każdej pary przewodów…
        for (int i = 0; i < diagram.Wires.Length; i++)
        {
            // …(każda para raz)…
            for (int j = i + 1; j < diagram.Wires.Length; j++)
            {
                // …pierwszy…
                Wire a = diagram.Wires[i];
                // …drugi…
                Wire b = diagram.Wires[j];
                // …z różnych wyjść…
                if (a.From != b.From)
                {
                    // …liczymy skrzyżowania.
                    count += RouteGeometry.CrossingCount(routes[a.Id], routes[b.Id]);
                }
            }
        }

        // Liczba skrzyżowań.
        return count;
    }

    /// <summary>The diagram itself, or its automatic arrangement when that has fewer crossings.</summary>
    /// <param name="diagram">Diagram to improve.</param>
    // Zwraca schemat albo jego nowy układ, jeśli ma mniej skrzyżowań.
    public static Diagram Choose(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Obecna liczba.
        int current = CountCrossings(diagram);
        // Bez skrzyżowań…
        if (current == 0)
        {
            // …zostaje.
            return diagram;
        }

        // Nowy układ.
        Diagram arranged = AutoLayout.Arrange(diagram);
        // Lepszy z dwóch.
        return CountCrossings(arranged) < current ? arranged : diagram;
    }
}
