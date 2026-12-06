namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>A rectangle whose coordinates and dimensions use diagram grid units.</summary>
public readonly record struct GridRectangle
{
    /// <summary>Creates a grid rectangle with non-negative dimensions.</summary>
    /// <param name="x">Left coordinate.</param>
    /// <param name="y">Top coordinate.</param>
    /// <param name="width">Non-negative width.</param>
    /// <param name="height">Non-negative height.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative.</exception>
    public GridRectangle(int x, int y, int width, int height)
    {
        if (width < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Szerokość prostokąta nie może być ujemna.");
        }

        if (height < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "Wysokość prostokąta nie może być ujemna.");
        }

        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>Left coordinate.</summary>
    public int X { get; }

    /// <summary>Top coordinate.</summary>
    public int Y { get; }

    /// <summary>Non-negative width.</summary>
    public int Width { get; }

    /// <summary>Non-negative height.</summary>
    public int Height { get; }

    /// <summary>Right coordinate, exclusive of the rectangle's interior.</summary>
    public int Right => checked(X + Width);

    /// <summary>Bottom coordinate, exclusive of the rectangle's interior.</summary>
    public int Bottom => checked(Y + Height);
}
