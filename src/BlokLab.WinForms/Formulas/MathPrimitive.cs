namespace BlokLab.WinForms.Formulas;

/// <summary>
/// One thing to draw in a laid-out formula. Coordinates are pixels relative to the formula origin:
/// x to the right of the left edge, y downwards from the baseline (negative y is above the baseline).
/// </summary>
public abstract record MathPrimitive
{
    // Only the nested records derive from MathPrimitive.
    private MathPrimitive()
    {
    }

    /// <summary>
    /// Text with its baseline at (<paramref name="X"/>, <paramref name="Baseline"/>), the font size <paramref name="Size"/>,
    /// and how far its letters reach above (<paramref name="Ascent"/>) and below (<paramref name="Descent"/>) the baseline, in pixels.
    /// </summary>
    public sealed record TextRun(string Text, float X, float Baseline, float Size, float Width, float Ascent, float Descent) : MathPrimitive
    {
        /// <summary>The top of the letters.</summary>
        public float Top => Baseline - Ascent;

        /// <summary>The bottom of the letters.</summary>
        public float Bottom => Baseline + Descent;
    }

    /// <summary>A filled rectangle: the bar of a fraction.</summary>
    public sealed record Bar(float X, float Top, float Width, float Thickness) : MathPrimitive;

    /// <summary>A parenthesis drawn as a curve, stretched to <paramref name="Top"/>…<paramref name="Bottom"/> (taller than the font glyph).</summary>
    public sealed record Fence(bool Opening, float X, float Top, float Width, float Bottom, float Stroke) : MathPrimitive;

    /// <summary>A square bracket (around a matrix) from <paramref name="Top"/> to <paramref name="Bottom"/>: a vertical stroke with serifs.</summary>
    public sealed record SquareBracket(bool Opening, float X, float Top, float Width, float Bottom, float Stroke) : MathPrimitive;

    /// <summary>A tinted rectangle behind part of a formula (an emphasised column or row of a table); <paramref name="Strong"/> is the darker tint.</summary>
    public sealed record Tint(float X, float Top, float Width, float Height, bool Strong) : MathPrimitive;

    /// <summary>This primitive moved by (<paramref name="dx"/>, <paramref name="dy"/>).</summary>
    public MathPrimitive Offset(float dx, float dy) => this switch
    {
        TextRun t => t with { X = t.X + dx, Baseline = t.Baseline + dy },
        Bar b => b with { X = b.X + dx, Top = b.Top + dy },
        Fence f => f with { X = f.X + dx, Top = f.Top + dy, Bottom = f.Bottom + dy },
        Tint t => t with { X = t.X + dx, Top = t.Top + dy },
        SquareBracket b => b with { X = b.X + dx, Top = b.Top + dy, Bottom = b.Bottom + dy },
        _ => throw new InvalidOperationException($"Unknown primitive {GetType().Name}."),
    };
}
