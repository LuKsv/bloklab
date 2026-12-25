// Przestrzenie nazw algebry i przekształceń.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.Reduction;

// Przestrzeń nazw generatora zadań.
namespace BlokLab.Engine.Diagrams.Generator;

/// <summary>A generated task with its answer key: the diagram, the asked transfer function, and the whole reduction as the key to the steps.</summary>
/// <param name="Level">The difficulty level.</param>
/// <param name="Seed">The seed that gives the same task again.</param>
/// <param name="Diagram">The diagram after the automatic layout (blocks keep symbolic names such as G1, H1).</param>
/// <param name="InputName">Name of the input of the asked transfer function.</param>
/// <param name="OutputName">Name of the output of the asked transfer function.</param>
/// <param name="Answer">The transfer function, in the symbols of the blocks (checked against Mason's formula).</param>
/// <param name="Key">The reduction with every step; it never used Mason's formula as a fallback.</param>
// Wylosowane zadanie: poziom, ziarno, schemat, wejście, wyjście, odpowiedź, klucz.
public sealed record GeneratedProblem(
    ProblemLevel Level,
    int Seed,
    Diagram Diagram,
    string InputName,
    string OutputName,
    RationalFunction Answer,
    ReductionResult Key);
