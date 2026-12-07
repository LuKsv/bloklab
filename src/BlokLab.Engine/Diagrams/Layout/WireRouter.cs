using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Creates orthogonal, grid-aligned routes for diagram wires.</summary>
public static class WireRouter
{
    /// <summary>Routes a wire between its element ports using straight, Z, or feedback U geometry.</summary>
    /// <param name="diagram">Diagram containing the wire's endpoint elements.</param>
    /// <param name="wire">Wire to route.</param>
    /// <returns>Ordered route points, including the source and destination port positions.</returns>
    /// <exception cref="ArgumentNullException">The diagram or wire is null.</exception>
    /// <exception cref="ArgumentException">An endpoint element or port is not part of the diagram.</exception>
    public static ImmutableArray<GridPoint> Route(Diagram diagram, Wire wire)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(wire);

        Element? source = diagram.Elements.FirstOrDefault(element => element.Id == wire.From.ElementId);
        Element? destination = diagram.Elements.FirstOrDefault(element => element.Id == wire.To.ElementId);
        if (source is null || destination is null)
        {
            throw new ArgumentException("Przewód musi łączyć elementy należące do schematu.", nameof(wire));
        }

        ElementGeometry sourceGeometry = new(source);
        ElementGeometry destinationGeometry = new(destination);
        GridPoint start = sourceGeometry.PortPosition(wire.From);
        GridPoint end = destinationGeometry.PortPosition(wire.To);
        Side sourceSide = sourceGeometry.Ports.Single(port => port.Reference == wire.From).Side;
        Side destinationSide = destinationGeometry.Ports.Single(port => port.Reference == wire.To).Side;

        if (start.Y == end.Y && IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            return [start, end];
        }

        if (start.X == end.X && IsVertical(sourceSide) && IsVertical(destinationSide))
        {
            return [start, end];
        }

        if (destination is SumElement && end.X <= start.X)
        {
            return RouteFeedback(start, end, sourceSide, destinationSide);
        }

        if (IsHorizontal(sourceSide) && IsHorizontal(destinationSide))
        {
            int middleX = (int)(((long)start.X + end.X) / 2);
            return [start, new GridPoint(middleX, start.Y), new GridPoint(middleX, end.Y), end];
        }

        if (IsVertical(sourceSide) && IsHorizontal(destinationSide))
        {
            return [start, new GridPoint(start.X, end.Y), end];
        }

        if (IsHorizontal(sourceSide) && IsVertical(destinationSide))
        {
            return [start, new GridPoint(end.X, start.Y), end];
        }

        int middleY = (int)(((long)start.Y + end.Y) / 2);
        return [start, new GridPoint(start.X, middleY), new GridPoint(end.X, middleY), end];
    }

    private static ImmutableArray<GridPoint> RouteFeedback(GridPoint start, GridPoint end, Side sourceSide, Side destinationSide)
    {
        int trackY = checked(Math.Max(start.Y, end.Y) + 2);
        if (sourceSide == Side.Left)
        {
            int leftX = checked(start.X - 2);
            int leftApproachX = destinationSide switch
            {
                Side.Left => checked(end.X - 2),
                Side.Right => checked(end.X + 2),
                Side.Top or Side.Bottom => end.X,
                _ => throw new ArgumentOutOfRangeException(nameof(destinationSide), destinationSide, "Strona portu jest nieobsługiwana."),
            };
            return [
                start,
                new GridPoint(leftX, start.Y),
                new GridPoint(leftX, trackY),
                new GridPoint(leftApproachX, trackY),
                new GridPoint(leftApproachX, end.Y),
                end,
            ];
        }

        int rightX = checked(start.X + 2);
        if (destinationSide is Side.Top or Side.Bottom)
        {
            return [start, new GridPoint(rightX, start.Y), new GridPoint(rightX, trackY), new GridPoint(end.X, trackY), end];
        }

        int approachX = destinationSide == Side.Left ? checked(end.X - 2) : checked(end.X + 2);
        return [
            start,
            new GridPoint(rightX, start.Y),
            new GridPoint(rightX, trackY),
            new GridPoint(approachX, trackY),
            new GridPoint(approachX, end.Y),
            end,
        ];
    }

    private static bool IsHorizontal(Side side) => side is Side.Left or Side.Right;

    private static bool IsVertical(Side side) => side is Side.Top or Side.Bottom;
}
