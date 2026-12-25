// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>Provides the bounds, center, and port positions for one diagram element.</summary>
// Geometria elementu: prostokąt, środek, położenie portów.
public sealed class ElementGeometry
{
    // Porty elementu.
    private readonly ImmutableArray<ElementPort> _ports;

    /// <summary>Creates geometry for <paramref name="element"/> in grid units.</summary>
    /// <param name="element">Element whose geometry is calculated.</param>
    /// <exception cref="ArgumentNullException"><paramref name="element"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The element kind is not supported.</exception>
    // Konstruktor: liczy geometrię elementu.
    public ElementGeometry(Element element)
    {
        // Element nie może być null.
        ArgumentNullException.ThrowIfNull(element);
        // Element.
        Element = element;
        // Rozmiar zależny od rodzaju.
        (int width, int height) = SizeOf(element);
        // Prostokąt.
        Bounds = new GridRectangle(element.Position.X, element.Position.Y, width, height);
        // Środek.
        Center = new GridPoint(checked(Bounds.X + (Bounds.Width / 2)), checked(Bounds.Y + (Bounds.Height / 2)));
        // Porty.
        _ports = element.Ports();
    }

    /// <summary>The element whose geometry is represented.</summary>
    // Element.
    public Element Element { get; }

    /// <summary>The element's bounding rectangle in grid units.</summary>
    // Prostokąt.
    public GridRectangle Bounds { get; }

    /// <summary>
    /// Where the name of a block with a value (for example G1 above <c>1/(s + 1)</c>) is written: centred above the block,
    /// with the line just above the block inside, so a wire there crosses the name; null when no name is written.
    /// </summary>
    // Prostokąt nazwy bloku (nad blokiem z wartością).
    public GridRectangle? NameBounds
    {
        // Odczyt.
        get
        {
            // Tylko blok z wartością…
            if (Element is not BlockElement { Value: not null } block)
            {
                // …inaczej null.
                return null;
            }

            // Szerokość nazwy.
            int width = Math.Min(WireLabelPlacer.LabelWidth(block.Name), Bounds.Width);
            // Lewa krawędź (na środku).
            int left = checked(Bounds.X + ((Bounds.Width - width) / 2));
            // Dwie kratki nad blokiem.
            return new GridRectangle(left, checked(Bounds.Y - 2), checked(width + ((Bounds.Width - width) % 2)), 2);
        }
    }

    /// <summary>The element's center in grid units.</summary>
    // Środek.
    public GridPoint Center { get; }

    /// <summary>Ports in the element's stable index order.</summary>
    // Porty.
    public ImmutableArray<ElementPort> Ports => _ports;

    /// <summary>Returns the position of a port on the element's bounds.</summary>
    /// <param name="port">Reference to one of this element's ports.</param>
    /// <exception cref="ArgumentException">The port does not belong to this element.</exception>
    // Położenie portu.
    public GridPoint PortPosition(PortRef port)
    {
        // Dla każdego portu…
        foreach (ElementPort elementPort in _ports)
        {
            // …ten…
            if (elementPort.Reference == port)
            {
                // …środek strony…
                GridPoint middle = PositionOnSide(elementPort.Side);
                // …przesunięcie wzdłuż strony…
                int shift = PortShift(port);
                // …przesunięty wzdłuż strony.
                return elementPort.Side is Side.Top or Side.Bottom ? middle with { X = checked(middle.X + shift) } : middle with { Y = checked(middle.Y + shift) };
            }
        }

        // Obcy port: błąd.
        throw new ArgumentException("Port nie należy do tego elementu.", nameof(port));
    }

    /// <summary>
    /// How far along its side a port stands from the middle, in grid units: a port that shares its side with earlier ports
    /// (a sum with more inputs than sides) stands at the corner, the second one towards the output, the third away from it,
    /// so the wires of different signals never meet in one point.
    /// </summary>
    /// <param name="port">Reference to one of this element's ports.</param>
    // Przesunięcie portu, gdy kilka wejść sumatora jest po tej samej stronie.
    public int PortShift(PortRef port)
    {
        // Port.
        ElementPort target = _ports.FirstOrDefault(candidate => candidate.Reference == port);
        // Obcy…
        if (target.Reference != port)
        {
            // …błąd.
            throw new ArgumentException("Port nie należy do tego elementu.", nameof(port));
        }

        // Ile wcześniejszych portów po tej stronie.
        int shared = _ports.TakeWhile(candidate => candidate.Reference != port).Count(candidate => candidate.Side == target.Side);
        // Pierwszy, nie sumator albo wyjście…
        if (shared == 0 || Element is not SumElement sum || port == PortRef.Out(sum.Id))
        {
            // …bez przesunięcia.
            return 0;
        }

        // Pół boku.
        int half = (target.Side is Side.Top or Side.Bottom ? Bounds.Width : Bounds.Height) / 2;
        // Towards the output: right (or down) for a sum whose output is on the right (or bottom).
        int towardsOutput = sum.Orientation is Orientation.Left or Orientation.Up ? -1 : 1;
        // Na zmianę w stronę wyjścia i od niego.
        return shared % 2 == 1 ? towardsOutput * half : -towardsOutput * half;
    }

    // Środek strony elementu.
    private GridPoint PositionOnSide(Side side) => side switch
    {
        // Lewa.
        Side.Left => new(Bounds.X, checked(Bounds.Y + (Bounds.Height / 2))),
        // Górna.
        Side.Top => new(checked(Bounds.X + (Bounds.Width / 2)), Bounds.Y),
        // Dolna.
        Side.Bottom => new(checked(Bounds.X + (Bounds.Width / 2)), Bounds.Bottom),
        // Prawa.
        Side.Right => new(Bounds.Right, checked(Bounds.Y + (Bounds.Height / 2))),
        // Nieznana: błąd.
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Strona portu jest nieobsługiwana."),
    };

    // Length (along the signal when it runs sideways) and thickness of a block of the given size, in grid units.
    private static (int Length, int Thickness) BlockSides(BlockSize size) => size switch
    {
        // Mały.
        BlockSize.Small => (4, 2),
        // Zwykły.
        BlockSize.Normal => (6, 4),
        // Duży.
        BlockSize.Large => (10, 6),
        // Nieznany: błąd.
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Rozmiar bloku jest nieobsługiwany."),
    };

    // Rozmiar elementu zależny od rodzaju.
    private static (int Width, int Height) SizeOf(Element element) => element switch
    {
        // Wejście i wyjście.
        InputElement or OutputElement => (3, 2),
        // Blok pionowy (obrócone wymiary).
        BlockElement { Orientation: Orientation.Up or Orientation.Down } block => (BlockSides(block.Size).Thickness, BlockSides(block.Size).Length),
        // Blok poziomy.
        BlockElement block => BlockSides(block.Size),
        // Sumator.
        SumElement => (2, 2),
        // Rozgałęzienie (punkt).
        BranchElement => (0, 0),
        // Nieznany: błąd.
        _ => throw new ArgumentOutOfRangeException(nameof(element), element, "Rodzaj elementu nie ma określonej geometrii."),
    };
}
