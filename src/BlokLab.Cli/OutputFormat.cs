namespace BlokLab.Cli;

/// <summary>How formulas are printed by <c>bloklab solve</c>.</summary>
public enum OutputFormat
{
    /// <summary>Readable Unicode (fraction bars as „/”, superscripts, „·”).</summary>
    Unicode,

    /// <summary>Plain ASCII text that the BlokLab expression parser reads back.</summary>
    Text,

    /// <summary>LaTeX source.</summary>
    Latex,
}
