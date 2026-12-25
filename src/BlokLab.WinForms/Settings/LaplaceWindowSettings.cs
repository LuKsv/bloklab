// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>
/// What the window „Transformata Laplace’a” remembers between runs: position and size of the normal window, whether it
/// was maximised, and the share of the left part (the task) in thousandths of the width of both parts.
/// </summary>
// Rekord ustawień okna Laplace’a: położenie, rozmiar, udział lewej części.
public sealed record LaplaceWindowSettings(int Left, int Top, int Width, int Height, bool Maximized, int LeftShare);
