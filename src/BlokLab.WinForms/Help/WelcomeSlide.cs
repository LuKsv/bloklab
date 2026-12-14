namespace BlokLab.WinForms.Help;

/// <summary>The picture of a welcome slide.</summary>
public enum WelcomeArt
{
    /// <summary>The mark of the program.</summary>
    Mark,

    /// <summary>Blocks joined by wires.</summary>
    Blocks,

    /// <summary>A page with a folded corner (the PDF).</summary>
    Page,
}

/// <summary>One welcome slide: a picture, a title and two lines of text.</summary>
/// <param name="Art">The picture.</param>
/// <param name="Title">The title.</param>
/// <param name="Text">What it says.</param>
public sealed record WelcomeSlide(WelcomeArt Art, string Title, string Text)
{
    /// <summary>The three slides, in order.</summary>
    public static IReadOnlyList<WelcomeSlide> All { get; } =
    [
        new(WelcomeArt.Mark, Ui.WelcomeSlide1Title, Ui.WelcomeSlide1Text),
        new(WelcomeArt.Blocks, Ui.WelcomeSlide2Title, Ui.WelcomeSlide2Text),
        new(WelcomeArt.Page, Ui.WelcomeSlide3Title, Ui.WelcomeSlide3Text),
    ];
}
