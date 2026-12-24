// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Active interaction mode of the diagram editor.</summary>
// Wyliczenie: narzędzia edytora.
public enum EditorTool
{
    // Zaznaczanie.
    Select,
    // Przesuwanie widoku.
    Pan,
    // Dodawanie wejścia.
    AddInput,
    // Dodawanie wyjścia.
    AddOutput,
    // Dodawanie sumatora.
    AddSum,
    // Dodawanie rozgałęzienia.
    AddBranch,
    // Dodawanie bloku.
    AddBlock,
    // Łączenie przewodem.
    Connect,
}
