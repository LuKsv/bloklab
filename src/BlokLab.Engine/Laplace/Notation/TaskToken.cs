// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>One token of a Laplace task with its position in the text.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Position">Index of the first character (0-based).</param>
/// <param name="Text">The characters as typed.</param>
/// <param name="Number">The value of a <see cref="TaskTokenKind.Number"/>; zero otherwise.</param>
/// <param name="Name">Canonical name of a <see cref="TaskTokenKind.Name"/>, <see cref="TaskTokenKind.Function"/>, <see cref="TaskTokenKind.Variable"/> or <see cref="TaskTokenKind.Derivative"/> (empty for <c>d/dt</c>).</param>
/// <param name="Order">Derivative order of a <see cref="TaskTokenKind.Prime"/> or <see cref="TaskTokenKind.Derivative"/>; zero otherwise.</param>
// Token tekstu zadania: rodzaj, pozycja, tekst i dane.
public sealed record TaskToken(TaskTokenKind Kind, int Position, string Text, BigRational Number = default, string Name = "", int Order = 0)
{
    /// <summary>Short form for tests, e.g. <c>Number(1/2)</c>, <c>Name(x)</c>, <c>Prime(2)</c>.</summary>
    // Opis do testów…
    public override string ToString() => Kind switch
    {
        // …liczba…
        TaskTokenKind.Number => $"Number({Number})",
        // …nazwa…
        TaskTokenKind.Variable or TaskTokenKind.Name or TaskTokenKind.Function => $"{Kind}({Name})",
        // …prim…
        TaskTokenKind.Prime => $"Prime({Order})",
        // …pochodna…
        TaskTokenKind.Derivative => $"Derivative({Name},{Order})",
        // …inne.
        _ => Kind.ToString(),
    };
}
