// Biblioteka kolekcji niezmiennych; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw wydruku.
namespace BlokLab.WinForms.Printing;

/// <summary>One piece of the printed solution, in the order of the page: a heading, prose, a formula or a picture of a diagram.</summary>
// Rekord abstrakcyjny pozycji wydruku (dziedziczenie: każdy rodzaj to podklasa).
public abstract record PrintItem
{
    // Only the nested records derive from PrintItem.
    private PrintItem()
    {
    }

    /// <summary>A heading; <paramref name="Level"/> 1 is the title, 2 a section, 3 a method, 4 a step.</summary>
    // Nagłówek.
    public sealed record Heading(string Text, int Level) : PrintItem;

    /// <summary>Prose with inline formulas and references (a step description).</summary>
    // Tekst ze wzorami.
    public sealed record Prose(RichText Content) : PrintItem;

    /// <summary>A plain line of text; <paramref name="Muted"/> text is grey (the name of a method, "Sprawdzone metodami").</summary>
    // Wiersz tekstu.
    public sealed record Line(string Text, bool Muted = false) : PrintItem;

    /// <summary>A formula on its own line.</summary>
    // Wzór.
    public sealed record Formula(MathNode Node) : PrintItem;

    /// <summary>A picture of a diagram; the new and changed elements of a step are marked.</summary>
    // Rysunek schematu (z nowymi i zmienionymi elementami).
    public sealed record Picture(Diagram Diagram, ImmutableArray<string> Added, ImmutableArray<string> Changed) : PrintItem;

    /// <summary>The next item starts on a new page (the answer key after the tasks of a worksheet).</summary>
    // Nowa strona.
    public sealed record PageBreak : PrintItem;
}
