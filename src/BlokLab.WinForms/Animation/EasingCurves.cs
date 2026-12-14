namespace BlokLab.WinForms.Animation;

/// <summary>The value of an <see cref="Easing"/> curve at a point of the animation.</summary>
public static class EasingCurves
{
    /// <summary>The eased progress for <paramref name="t"/> (0 to 1; values outside are clamped): 0 at the start, 1 at the end.</summary>
    public static double Apply(Easing easing, double t)
    {
        double x = Math.Clamp(t, 0, 1);
        return easing switch
        {
            Easing.Linear => x,
            Easing.EaseOut => 1 - Math.Pow(1 - x, 3),
            Easing.EaseInOut => x < 0.5 ? 4 * x * x * x : 1 - (Math.Pow((-2 * x) + 2, 3) / 2),
            _ => throw new ArgumentOutOfRangeException(nameof(easing), easing, "Nieznana krzywa."),
        };
    }
}
