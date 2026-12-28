// Przestrzeń nazw typowych błędów.
namespace BlokLab.Engine.Laplace.Mistakes;

/// <summary>A recognised mistake: its kind and a Polish description of what went wrong and how to put it right.</summary>
// Rozpoznany błąd: rodzaj i opis po polsku.
public sealed record Mistake(MistakeKind Kind, string Description);
