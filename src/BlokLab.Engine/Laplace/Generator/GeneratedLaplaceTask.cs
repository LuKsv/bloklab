// Funkcje czasu.
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>A task of <see cref="LaplaceTaskGenerator"/>: its seed, level and kind, the text as a student types it, and the answer it was built from.</summary>
/// <param name="Seed">The seed that gives this task again.</param>
/// <param name="Level">The level.</param>
/// <param name="Kind">An original or an equation.</param>
/// <param name="Text">The task as typed in the window, e.g. <c>F(s) = (2s + 3)/((s + 1)(s + 2))</c> or <c>x'' + 3x' + 2x = 2, x(0+) = 1, x'(0+) = 0</c>.</param>
/// <param name="Answer">f(t) or x(t) the task was built from (exact).</param>
// Zadanie z generatora: ziarno, poziom, rodzaj, tekst i odpowiedź.
public sealed record GeneratedLaplaceTask(int Seed, LaplaceTaskLevel Level, GeneratedTaskKind Kind, string Text, TimeExpr Answer);
