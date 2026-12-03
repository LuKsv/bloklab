namespace BlokLab.Web.Theming;

/// <summary>The colour theme chosen with the switch in the top bar (docs/UX.md §3, §9).</summary>
public enum ThemeMode
{
    /// <summary>Follow the operating system (<c>prefers-color-scheme</c>).</summary>
    System,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark,
}
