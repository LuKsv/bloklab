// Przestrzeń nazw powiadomień.
namespace BlokLab.WinForms.Toasts;

/// <summary>One short message of the program (UX-023), optionally with one action such as „Cofnij”.</summary>
/// <param name="Text">What happened; shown and read by screen readers.</param>
/// <param name="ActionText">The label of the action button, or null for a message without an action.</param>
/// <param name="Action">What the action does; used only together with <paramref name="ActionText"/>.</param>
/// <param name="DurationMs">How long the message stays before it disappears.</param>
// Rekord powiadomienia: tekst, akcja, czas.
public sealed record Toast(string Text, string? ActionText = null, Action? Action = null, int DurationMs = ToastQueue.DefaultDurationMs);
