// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary>How formulas are printed by <c>bloklab solve</c>.</summary>
// Format wypisywania wzorów.
public enum OutputFormat
{
    /// <summary>Readable Unicode (fraction bars as „/”, superscripts, „·”).</summary>
    // Znaki Unicode.
    Unicode,

    /// <summary>Plain ASCII text that the BlokLab expression parser reads back.</summary>
    // Zwykły tekst (do wczytania z powrotem).
    Text,

    /// <summary>LaTeX source.</summary>
    // LaTeX.
    Latex,
}
