namespace BlokLab.WinForms.Solving;

/// <summary>How fast the steps are played one after another (UX-025).</summary>
public enum StepAutoPlaySpeed
{
    /// <summary>A step every three seconds.</summary>
    Slow,

    /// <summary>A step every two seconds.</summary>
    Normal,

    /// <summary>A step every second.</summary>
    Fast,
}
