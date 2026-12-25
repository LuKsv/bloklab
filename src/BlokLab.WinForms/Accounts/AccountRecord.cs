// Przestrzeń nazw kont.
namespace BlokLab.WinForms.Accounts;

/// <summary>One saved account: never the password itself, only its salted hash.</summary>
/// <param name="Login">The login as typed when the account was created.</param>
/// <param name="Salt">Random salt, Base64.</param>
/// <param name="Hash">PBKDF2-SHA256 of the password, Base64.</param>
/// <param name="Iterations">PBKDF2 iterations used for <paramref name="Hash"/>.</param>
/// <param name="CreatedUtc">When the account was created (ISO 8601, UTC).</param>
// Rekord konta: login, sól, skrót hasła, liczba powtórzeń, data.
public sealed record AccountRecord(string Login, string Salt, string Hash, int Iterations, string CreatedUtc);
