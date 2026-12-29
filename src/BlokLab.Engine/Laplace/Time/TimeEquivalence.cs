// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// Two functions of time are the same for t &gt; 0 when their difference is zero or its Laplace transform is zero, so an
/// answer in another, equivalent form (folded, expanded, with a shifted step) is recognised exactly.
/// </summary>
// Równoważność funkcji czasu przez transformatę różnicy.
public static class TimeEquivalence
{
    /// <summary>True when <paramref name="left"/> and <paramref name="right"/> are the same function for t &gt; 0.</summary>
    // Czy obie funkcje są takie same.
    public static bool Same(TimeExpr left, TimeExpr right)
    {
        // Argumenty nie mogą być null.
        ArgumentNullException.ThrowIfNull(left);
        // Drugi też.
        ArgumentNullException.ThrowIfNull(right);
        // Różnica.
        TimeExpr difference = left - right;
        // Zero od razu albo transformata każdej części równa zero.
        return difference.IsZero || (ForwardTransform.TryMatch(difference, out var matches, out _) && ForwardTransform.Sum(matches).All(image => image.Function.IsZero));
    }
}
