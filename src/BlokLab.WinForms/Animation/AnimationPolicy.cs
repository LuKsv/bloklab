namespace BlokLab.WinForms.Animation;

/// <summary>Whether the program animates: both the Windows setting „pokaż animacje” and the setting of the program must be on.</summary>
public static class AnimationPolicy
{
    /// <summary>The setting of the program (Ustawienia → Animacje); on by default.</summary>
    public static bool ProgramEnabled { get; set; } = true;

    /// <summary>The setting of Windows (Settings → Accessibility → Visual effects → Animation effects).</summary>
    public static bool SystemEnabled => SystemInformation.UIEffectsEnabled;

    /// <summary>True when animations may run.</summary>
    public static bool Enabled => ProgramEnabled && SystemEnabled;
}
