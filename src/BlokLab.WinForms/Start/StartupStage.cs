// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>One stage of the start: what the status line says while it runs, and the work (it must not touch the user interface).</summary>
/// <param name="Name">The text of the status line, e.g. „Wczytuję silnik algebry…”.</param>
/// <param name="Work">The work of the stage; it runs on a background thread.</param>
// Rekord etapu: nazwa i praca.
public sealed record StartupStage(string Name, Action Work);
