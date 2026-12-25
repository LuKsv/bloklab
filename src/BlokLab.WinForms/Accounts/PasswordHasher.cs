// Biblioteka kryptografii.
using System.Security.Cryptography;

// Przestrzeń nazw kont.
namespace BlokLab.WinForms.Accounts;

/// <summary>Salted PBKDF2-SHA256 hashing of passwords; comparison in constant time.</summary>
// Skrót hasła PBKDF2 (klasa statyczna).
public static class PasswordHasher
{
    /// <summary>Iterations used for new accounts.</summary>
    // Domyślna liczba powtórzeń.
    public const int DefaultIterations = 100_000;

    // Stałe: rozmiar soli i skrótu.
    private const int SaltSize = 16;
    private const int HashSize = 32;

    /// <summary>A new random salt.</summary>
    // Nowa losowa sól.
    public static byte[] NewSalt() => RandomNumberGenerator.GetBytes(SaltSize);

    /// <summary>The hash of <paramref name="password"/> with the given salt.</summary>
    // Skrót hasła.
    public static byte[] Hash(string password, byte[] salt, int iterations)
    {
        // Hasło nie może być null.
        ArgumentNullException.ThrowIfNull(password);
        // Sól nie może być null.
        ArgumentNullException.ThrowIfNull(salt);
        // PBKDF2 z SHA-256.
        return Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashSize);
    }

    /// <summary>Whether <paramref name="password"/> hashes to <paramref name="expected"/>.</summary>
    // Sprawdza hasło (porównanie w stałym czasie).
    public static bool Verify(string password, byte[] salt, int iterations, byte[] expected) =>
        CryptographicOperations.FixedTimeEquals(Hash(password, salt, iterations), expected);
}
