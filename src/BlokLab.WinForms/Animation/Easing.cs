namespace BlokLab.WinForms.Animation;

/// <summary>The curves that shape how an animation moves from 0 to 1.</summary>
public enum Easing
{
    /// <summary>Constant speed.</summary>
    Linear,

    /// <summary>Starts fast, ends slowly (things that appear).</summary>
    EaseOut,

    /// <summary>Slow, fast, slow (things that move across the window).</summary>
    EaseInOut,
}
