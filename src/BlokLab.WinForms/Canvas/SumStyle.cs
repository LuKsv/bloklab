namespace BlokLab.WinForms.Canvas;

/// <summary>How a summing junction is drawn on the canvas (the same choice as on the website, EDI-032).</summary>
public enum SumStyle
{
    /// <summary>A circle with Σ and a + or − sign at every input.</summary>
    Signs,

    /// <summary>A circle divided into quarters with a filled quarter at a negative input (Polish textbooks).</summary>
    FilledField,
}
