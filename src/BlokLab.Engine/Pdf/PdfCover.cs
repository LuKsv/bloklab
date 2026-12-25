// Biblioteki: wzory i schemat.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>What the title page of a PDF shows: the document title, the task, the diagram, the results, the date and the program version.</summary>
/// <param name="Title">The big title, e.g. „Rozwiązanie zadania”.</param>
/// <param name="Task">The name of the task (the title of the diagram), or empty.</param>
/// <param name="Diagram">The diagram of the task, or null.</param>
/// <param name="ResultHeading">The words above the results, e.g. „Wynik”.</param>
/// <param name="Results">The result formulas (one per transfer function), may be empty.</param>
/// <param name="Footer">The line at the bottom: the date and the program version.</param>
// Strona tytułowa: tytuł, zadanie, schemat, wyniki i stopka.
public sealed record PdfCover(string Title, string Task, Diagram? Diagram, string ResultHeading, IReadOnlyList<MathNode> Results, string Footer);
