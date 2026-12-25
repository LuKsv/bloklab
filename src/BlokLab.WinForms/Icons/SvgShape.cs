// Biblioteki: kolekcje niezmienne, grafika.
using System.Collections.Immutable;
using System.Drawing.Drawing2D;

// Przestrzeń nazw ikon.
namespace BlokLab.WinForms.Icons;

/// <summary>One shape of an <see cref="SvgIcon"/>, on the 24 × 24 grid of the icon.</summary>
// Rekord abstrakcyjny kształtu SVG (dziedziczenie i polimorfizm).
public abstract record SvgShape(bool Filled)
{
    /// <summary>The outline as a path (drawn with the icon's stroke, filled when <see cref="Filled"/>).</summary>
    // Ścieżka kształtu (każdy kształt po swojemu).
    public abstract GraphicsPath ToPath();

    /// <summary>A rectangle with rounded corners of radius <paramref name="Radius"/>.</summary>
    // Prostokąt (zaokrąglony); dziedziczy po SvgShape.
    public sealed record Rectangle(RectangleF Bounds, float Radius, bool Filled) : SvgShape(Filled)
    {
        /// <inheritdoc/>
        // Ścieżka.
        public override GraphicsPath ToPath() => Theming.RoundedRectangle.Path(Bounds, Radius);
    }

    /// <summary>A circle.</summary>
    // Koło; dziedziczy po SvgShape.
    public sealed record Circle(PointF Center, float Radius, bool Filled) : SvgShape(Filled)
    {
        /// <inheritdoc/>
        // Ścieżka.
        public override GraphicsPath ToPath()
        {
            // Nowa.
            var path = new GraphicsPath();
            // Elipsa.
            path.AddEllipse(Center.X - Radius, Center.Y - Radius, 2 * Radius, 2 * Radius);
            // Ścieżka.
            return path;
        }
    }

    /// <summary>Open or closed polylines.</summary>
    // Łamane; dziedziczy po SvgShape.
    public sealed record Lines(ImmutableArray<ImmutableArray<PointF>> Figures, bool Filled) : SvgShape(Filled)
    {
        /// <inheritdoc/>
        // Ścieżka.
        public override GraphicsPath ToPath()
        {
            // Nowa.
            var path = new GraphicsPath();
            // Dla każdej figury…
            foreach (ImmutableArray<PointF> figure in Figures)
            {
                // …nowa figura…
                path.StartFigure();
                // …linie.
                path.AddLines([.. figure]);
            }

            // Ścieżka.
            return path;
        }
    }
}
