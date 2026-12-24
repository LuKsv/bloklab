// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>
/// The colours of one theme. Each property is the token of the same name in docs/UX.md §9.1 and
/// <c>src/BlokLab.Web/wwwroot/css/app.css</c> (<c>TextMuted</c> is <c>--bl-text-muted</c>); a test keeps them equal.
/// </summary>
// Rekord palety kolorów motywu.
public sealed record ThemePalette(
    bool IsDark,
    Color Bg,
    Color Surface,
    Color Text,
    Color TextMuted,
    Color Border,
    Color Accent,
    Color AccentText,
    Color Link,
    Color Focus,
    Color ErrorBg,
    Color ErrorText,
    Color HlNew,
    Color HlReplaced,
    Color HlAffected,
    Color HlPath)
{
    /// <summary>True for the palette of Windows high-contrast mode: system colours, frames instead of shadows.</summary>
    // Czy wysoki kontrast.
    public bool HighContrast { get; init; }
}
