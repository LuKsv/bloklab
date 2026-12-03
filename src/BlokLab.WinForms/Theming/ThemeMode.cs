namespace BlokLab.WinForms.Theming;

/// <summary>The colour theme chosen in the View menu (docs/UX.md §9.4); the same choices as the switch on the website.</summary>
public enum ThemeMode
{
    /// <summary>Follow the Windows setting (apps light or dark).</summary>
    System,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark,
}
