// Biblioteki: kolekcje niezmienne i wzory.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw teorii transformaty Laplace’a.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>One chapter of the compendium of the Laplace transform (LTR-028), as data.</summary>
/// <param name="Id">A stable key, e.g. <c>derivative</c>.</param>
/// <param name="Title">The title, e.g. „Transformata pochodnej”.</param>
/// <param name="Explanation">A short explanation in Polish.</param>
/// <param name="Formulas">The formulas of the chapter (at least one).</param>
/// <param name="Derivations">The derivations step by step (may be empty).</param>
/// <param name="Example">An example, or null.</param>
// Rozdział kompendium: klucz, tytuł, wyjaśnienie, wzory, wyprowadzenia i przykład.
public sealed record TheorySection(
    string Id,
    string Title,
    string Explanation,
    ImmutableArray<MathNode> Formulas,
    ImmutableArray<TheoryDerivation> Derivations,
    TheoryExample? Example);
