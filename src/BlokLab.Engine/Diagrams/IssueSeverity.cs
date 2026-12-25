// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Severity of a diagram validation issue.</summary>
// Wyliczenie: waga problemu.
public enum IssueSeverity
{
    /// <summary>The diagram cannot be solved until the issue is fixed.</summary>
    // Błąd.
    Error,

    /// <summary>The diagram can be solved, but may not match the user's intent.</summary>
    // Ostrzeżenie.
    Warning,
}
