using System.Collections.Immutable;
using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Icons;

/// <summary>One shape of an <see cref="SvgIcon"/>, on the 24 × 24 grid of the icon.</summary>
public abstract record SvgShape(bool Filled)
{
    /// <summary>The outline as a path (drawn with the icon's stroke, filled when <see cref="Filled"/>).</summary>
    public abstract GraphicsPath ToPath();

    /// <summary>A rectangle with rounded corners of radius <paramref name="Radius"/>.</summary>
    public sealed record Rectangle(RectangleF Bounds, float Radius, bool Filled) : SvgShape(Filled)
    {
        /// <inheritdoc/>
        public override GraphicsPath ToPath() => Theming.RoundedRectangle.Path(Bounds, Radius);
    }

    /// <summary>A circle.</summary>
    public sealed record Circle(PointF Center, float Radius, bool Filled) : SvgShape(Filled)
    {
        /// <inheritdoc/>
        public override GraphicsPath ToPath()
        {
            var path = new GraphicsPath();
            path.AddEllipse(Center.X - Radius, Center.Y - Radius, 2 * Radius, 2 * Radius);
            return path;
        }
    }

    /// <summary>Open or closed polylines.</summary>
    public sealed record Lines(ImmutableArray<ImmutableArray<PointF>> Figures, bool Filled) : SvgShape(Filled)
    {
        /// <inheritdoc/>
        public override GraphicsPath ToPath()
        {
            var path = new GraphicsPath();
            foreach (ImmutableArray<PointF> figure in Figures)
            {
                path.StartFigure();
                path.AddLines([.. figure]);
            }

            return path;
        }
    }
}
