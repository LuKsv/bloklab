// Przestrzeń nazw animacji.
namespace BlokLab.WinForms.Animation;

/// <summary>The curves that shape how an animation moves from 0 to 1.</summary>
// Wyliczenie: krzywa animacji.
public enum Easing
{
    /// <summary>Constant speed.</summary>
    // Liniowa.
    Linear,

    /// <summary>Starts fast, ends slowly (things that appear).</summary>
    // Wolniej na końcu.
    EaseOut,

    /// <summary>Slow, fast, slow (things that move across the window).</summary>
    // Wolniej na początku i końcu.
    EaseInOut,
}
