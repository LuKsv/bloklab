// Przestrzeń nazw układu schematu.
namespace BlokLab.Engine.Diagrams.Layout;

/// <summary>A rectangle whose coordinates and dimensions use diagram grid units.</summary>
// Prostokąt na siatce; struktura niezmienna.
public readonly record struct GridRectangle
{
    /// <summary>Creates a grid rectangle with non-negative dimensions.</summary>
    /// <param name="x">Left coordinate.</param>
    /// <param name="y">Top coordinate.</param>
    /// <param name="width">Non-negative width.</param>
    /// <param name="height">Non-negative height.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative.</exception>
    // Konstruktor: lewy górny róg, szerokość, wysokość.
    public GridRectangle(int x, int y, int width, int height)
    {
        // Ujemna szerokość…
        if (width < 0)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(width), "Szerokość prostokąta nie może być ujemna.");
        }

        // Ujemna wysokość…
        if (height < 0)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(height), "Wysokość prostokąta nie może być ujemna.");
        }

        // Kolumna lewej krawędzi.
        X = x;
        // Wiersz górnej krawędzi.
        Y = y;
        // Szerokość.
        Width = width;
        // Wysokość.
        Height = height;
    }

    /// <summary>Left coordinate.</summary>
    // Lewa krawędź.
    public int X { get; }

    /// <summary>Top coordinate.</summary>
    // Górna krawędź.
    public int Y { get; }

    /// <summary>Non-negative width.</summary>
    // Szerokość.
    public int Width { get; }

    /// <summary>Non-negative height.</summary>
    // Wysokość.
    public int Height { get; }

    /// <summary>Right coordinate, exclusive of the rectangle's interior.</summary>
    // Prawa krawędź.
    public int Right => checked(X + Width);

    /// <summary>Bottom coordinate, exclusive of the rectangle's interior.</summary>
    // Dolna krawędź.
    public int Bottom => checked(Y + Height);
}
