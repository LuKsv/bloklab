// Przestrzeń nazw kont.
namespace BlokLab.WinForms.Accounts;

/// <summary>The outcome of creating an account or logging in: success with the account's login, or a Polish message.</summary>
/// <param name="Login">The login as written when the account was created; null on failure.</param>
/// <param name="Error">What is wrong and how to fix it; null on success.</param>
// Rekord wyniku: login albo błąd.
public sealed record AccountResult(string? Login, string? Error)
{
    /// <summary>True when the operation succeeded.</summary>
    // Czy się udało.
    public bool Succeeded => Error is null;

    /// <summary>A success for <paramref name="login"/>.</summary>
    // Sukces.
    public static AccountResult Success(string login) => new(login, null);

    /// <summary>A failure with a message for the user.</summary>
    // Porażka.
    public static AccountResult Failure(string error) => new(null, error);
}
