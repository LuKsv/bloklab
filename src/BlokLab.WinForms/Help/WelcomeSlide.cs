// Przestrzeń nazw pomocy.
namespace BlokLab.WinForms.Help;

/// <summary>The picture of a welcome slide.</summary>
// Wyliczenie: rysunek slajdu.
public enum WelcomeArt
{
    /// <summary>The mark of the program.</summary>
    // Znak programu.
    Mark,

    /// <summary>Blocks joined by wires.</summary>
    // Bloki.
    Blocks,

    /// <summary>A page with a folded corner (the PDF).</summary>
    // Kartka.
    Page,
}

/// <summary>One welcome slide: a picture, a title and two lines of text.</summary>
/// <param name="Art">The picture.</param>
/// <param name="Title">The title.</param>
/// <param name="Text">What it says.</param>
// Rekord slajdu: rysunek, tytuł, tekst.
public sealed record WelcomeSlide(WelcomeArt Art, string Title, string Text)
{
    /// <summary>The three slides, in order.</summary>
    // Wszystkie slajdy.
    public static IReadOnlyList<WelcomeSlide> All { get; } =
    [
        new(WelcomeArt.Mark, Ui.WelcomeSlide1Title, Ui.WelcomeSlide1Text),
        new(WelcomeArt.Blocks, Ui.WelcomeSlide2Title, Ui.WelcomeSlide2Text),
        new(WelcomeArt.Page, Ui.WelcomeSlide3Title, Ui.WelcomeSlide3Text),
    ];

    /// <summary>The slides of the section „Transformata Laplace’a” at its first opening (LDZ-026): typing, reading the steps, practice.</summary>
    // Slajdy działu Laplace’a.
    public static IReadOnlyList<WelcomeSlide> Laplace { get; } =
    [
        // Jak wpisać zadanie.
        new(WelcomeArt.Mark, Ui.LaplaceWelcome1Title, Ui.LaplaceWelcome1Text),
        // Jak czytać kroki.
        new(WelcomeArt.Page, Ui.LaplaceWelcome2Title, Ui.LaplaceWelcome2Text),
        // Ćwiczenia.
        new(WelcomeArt.Blocks, Ui.LaplaceWelcome3Title, Ui.LaplaceWelcome3Text),
    ];
}
