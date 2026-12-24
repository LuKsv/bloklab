// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>What is remembered between runs about the photo recognition: the consent and the API key of the user.</summary>
/// <param name="ConsentGiven">True when the user agreed to send photos to the recognition service.</param>
/// <param name="ApiKey">The key of the user for the service, or null when none is saved.</param>
// Rekord ustawień zdjęcia: zgoda i klucz.
public sealed record PhotoSettings(bool ConsentGiven, string? ApiKey);
