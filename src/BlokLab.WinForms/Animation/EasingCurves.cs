// Przestrzeń nazw animacji.
namespace BlokLab.WinForms.Animation;

/// <summary>The value of an <see cref="Easing"/> curve at a point of the animation.</summary>
// Krzywe animacji (klasa statyczna).
public static class EasingCurves
{
    /// <summary>The eased progress for <paramref name="t"/> (0 to 1; values outside are clamped): 0 at the start, 1 at the end.</summary>
    // Wartość krzywej.
    public static double Apply(Easing easing, double t)
    {
        // W granicach 0..1.
        double x = Math.Clamp(t, 0, 1);
        // Według krzywej.
        return easing switch
        {
            // Liniowa.
            Easing.Linear => x,
            // Sześcienna na końcu.
            Easing.EaseOut => 1 - Math.Pow(1 - x, 3),
            // Sześcienna z obu stron.
            Easing.EaseInOut => x < 0.5 ? 4 * x * x * x : 1 - (Math.Pow((-2 * x) + 2, 3) / 2),
            // Nieznana: błąd programu.
            _ => throw new ArgumentOutOfRangeException(nameof(easing), easing, "Nieznana krzywa."),
        };
    }
}
