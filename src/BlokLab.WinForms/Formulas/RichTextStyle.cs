namespace BlokLab.WinForms.Formulas;

/// <summary>How a run of prose in rich text looks (on the website: plain text, <c>strong</c>, a reference).</summary>
public enum RichTextStyle
{
    /// <summary>Plain prose.</summary>
    Prose,

    /// <summary>Bold emphasis.</summary>
    Strong,

    /// <summary>A reference to diagram elements: link colour with a dotted underline.</summary>
    Reference,
}
