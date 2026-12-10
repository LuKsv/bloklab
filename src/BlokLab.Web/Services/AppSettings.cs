using BlokLab.Web.Theming;

namespace BlokLab.Web.Services;

/// <summary>How a summing junction is drawn (docs/UX.md; the filled style comes with EDI-032).</summary>
public enum SumStyle
{
    /// <summary>A circle with Σ and a ± sign at every input.</summary>
    Signs,

    /// <summary>A circle divided into quarters with a filled quarter at a negative input (Polish textbooks).</summary>
    FilledField,
}

/// <summary>The decimal separator of numbers shown in the solution.</summary>
public enum DecimalSeparator
{
    /// <summary>0,5</summary>
    Comma,

    /// <summary>0.5</summary>
    Dot,
}

/// <summary>User settings kept in the browser (WEB-017); the defaults are what a new visitor gets.</summary>
/// <param name="Theme">Colour theme.</param>
/// <param name="SumStyle">Drawing style of summing junctions.</param>
/// <param name="Separator">Decimal separator.</param>
/// <param name="Decimals">Whether numbers are decimals (true) or fractions (false).</param>
/// <param name="ShowGrid">Whether the canvas shows the grid.</param>
public sealed record AppSettings(
    ThemeMode Theme = ThemeMode.System,
    SumStyle SumStyle = SumStyle.Signs,
    DecimalSeparator Separator = DecimalSeparator.Comma,
    bool Decimals = false,
    bool ShowGrid = true)
{
    /// <summary>The separator as a character.</summary>
    public char SeparatorChar => Separator == DecimalSeparator.Dot ? '.' : ',';
}
