// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>
/// What the window „Transformata Laplace’a” remembers between runs: position and size of the normal window, whether it
/// was maximised, the share of the left part (the task) in thousandths of the width of both parts, and the level of detail
/// of the steps (LDZ-020; „Jak na zajęciach” when a file from before has none), the view „Zeszyt” (LDZ-037) and the
/// introduction „Wstęp teoretyczny” with its level (LDZ-033: 0 same wzory … 3 pełny).
/// </summary>
// Rekord ustawień okna Laplace’a: położenie, rozmiar, udział lewej części, szczegółowość kroków, zeszyt i wstęp.
public sealed record LaplaceWindowSettings(int Left, int Top, int Width, int Height, bool Maximized, int LeftShare, Engine.Solutions.DetailLevel Detail = Engine.Solutions.DetailLevel.Normal, bool Notebook = false, bool TheoryIntro = false, int TheoryLevel = 1);
