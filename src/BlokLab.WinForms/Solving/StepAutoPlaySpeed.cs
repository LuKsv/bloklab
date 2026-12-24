// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>How fast the steps are played one after another (UX-025).</summary>
// Wyliczenie: prędkość odtwarzania.
public enum StepAutoPlaySpeed
{
    /// <summary>A step every three seconds.</summary>
    // Wolno.
    Slow,

    /// <summary>A step every two seconds.</summary>
    // Zwykle.
    Normal,

    /// <summary>A step every second.</summary>
    // Szybko.
    Fast,
}
