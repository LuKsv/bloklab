using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Provides the bounds, center, and port positions for one diagram element.</summary>
public sealed class ElementGeometry
{
    private readonly ImmutableArray<ElementPort> _ports;

    /// <summary>Creates geometry for <paramref name="element"/> in grid units.</summary>
    /// <param name="element">Element whose geometry is calculated.</param>
    /// <exception cref="ArgumentNullException"><paramref name="element"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The element kind is not supported.</exception>
    public ElementGeometry(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        Element = element;
        (int width, int height) = SizeOf(element);
        Bounds = new GridRectangle(element.Position.X, element.Position.Y, width, height);
        Center = new GridPoint(checked(Bounds.X + (Bounds.Width / 2)), checked(Bounds.Y + (Bounds.Height / 2)));
        _ports = element.Ports();
    }

    /// <summary>The element whose geometry is represented.</summary>
    public Element Element { get; }

    /// <summary>The element's bounding rectangle in grid units.</summary>
    public GridRectangle Bounds { get; }

    /// <summary>
    /// Where the name of a block with a value (for example G1 above <c>1/(s + 1)</c>) is written: centred above the block,
    /// with the line just above the block inside, so a wire there crosses the name; null when no name is written.
    /// </summary>
    public GridRectangle? NameBounds
    {
        get
        {
            if (Element is not BlockElement { Value: not null } block)
            {
                return null;
            }

            int width = Math.Min(WireLabelPlacer.LabelWidth(block.Name), Bounds.Width);
            int left = checked(Bounds.X + ((Bounds.Width - width) / 2));
            return new GridRectangle(left, checked(Bounds.Y - 2), checked(width + ((Bounds.Width - width) % 2)), 2);
        }
    }

    /// <summary>The element's center in grid units.</summary>
    public GridPoint Center { get; }

    /// <summary>Ports in the element's stable index order.</summary>
    public ImmutableArray<ElementPort> Ports => _ports;

    /// <summary>Returns the position of a port on the element's bounds.</summary>
    /// <param name="port">Reference to one of this element's ports.</param>
    /// <exception cref="ArgumentException">The port does not belong to this element.</exception>
    public GridPoint PortPosition(PortRef port)
    {
        foreach (ElementPort elementPort in _ports)
        {
            if (elementPort.Reference == port)
            {
                return PositionOnSide(elementPort.Side);
            }
        }

        throw new ArgumentException("Port nie należy do tego elementu.", nameof(port));
    }

    private GridPoint PositionOnSide(Side side) => side switch
    {
        Side.Left => new(Bounds.X, checked(Bounds.Y + (Bounds.Height / 2))),
        Side.Top => new(checked(Bounds.X + (Bounds.Width / 2)), Bounds.Y),
        Side.Bottom => new(checked(Bounds.X + (Bounds.Width / 2)), Bounds.Bottom),
        Side.Right => new(Bounds.Right, checked(Bounds.Y + (Bounds.Height / 2))),
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Strona portu jest nieobsługiwana."),
    };

    // Length (along the signal when it runs sideways) and thickness of a block of the given size, in grid units.
    private static (int Length, int Thickness) BlockSides(BlockSize size) => size switch
    {
        BlockSize.Small => (4, 2),
        BlockSize.Normal => (6, 4),
        BlockSize.Large => (10, 6),
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Rozmiar bloku jest nieobsługiwany."),
    };

    private static (int Width, int Height) SizeOf(Element element) => element switch
    {
        InputElement or OutputElement => (3, 2),
        BlockElement { Orientation: Orientation.Up or Orientation.Down } block => (BlockSides(block.Size).Thickness, BlockSides(block.Size).Length),
        BlockElement block => BlockSides(block.Size),
        SumElement => (2, 2),
        BranchElement => (0, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(element), element, "Rodzaj elementu nie ma określonej geometrii."),
    };
}
