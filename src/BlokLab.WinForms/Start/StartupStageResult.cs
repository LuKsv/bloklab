// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>How one stage of the start went.</summary>
/// <param name="Name">The name of the stage.</param>
/// <param name="Elapsed">How long it took.</param>
/// <param name="Failed">True when the work threw; the start goes on anyway.</param>
// Rekord wyniku etapu: nazwa, czas, błąd.
public sealed record StartupStageResult(string Name, TimeSpan Elapsed, bool Failed);
