using System.Collections.Immutable;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// A laid-out formula: width, ascent (above the baseline) and descent (below), in pixels, and what to draw
/// (<see cref="MathPrimitive"/>, relative to the left end of the baseline).
/// </summary>
public sealed record MathBox(float Width, float Ascent, float Descent, ImmutableArray<MathPrimitive> Items)
{
    /// <summary>An empty box.</summary>
    public static MathBox Empty { get; } = new(0, 0, 0, []);

    /// <summary>The total height: ascent plus descent.</summary>
    public float Height => Ascent + Descent;

    /// <summary>The primitives moved by (<paramref name="dx"/>, <paramref name="dy"/>).</summary>
    internal IEnumerable<MathPrimitive> ItemsAt(float dx, float dy) => Items.Select(i => i.Offset(dx, dy));
}
