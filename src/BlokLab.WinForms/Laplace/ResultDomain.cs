// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>What the result says about the times before zero (LDZ-021).</summary>
// Dopisek o czasie w wyniku.
public enum ResultDomain
{
    /// <summary>Just x(t) = … (the default).</summary>
    // Bez dopisku.
    Plain,

    /// <summary>The whole right side times the unit step, x(t) = (…)·1(t).</summary>
    // Z 1(t).
    WithStep,

    /// <summary>The formula followed by „t ≥ 0”.</summary>
    // Dla t ≥ 0.
    ForPositiveTime,
}
