using System.Security.Cryptography;

namespace BlokLab.WinForms.Accounts;

/// <summary>Salted PBKDF2-SHA256 hashing of passwords; comparison in constant time.</summary>
public static class PasswordHasher
{
    /// <summary>Iterations used for new accounts.</summary>
    public const int DefaultIterations = 100_000;

    private const int SaltSize = 16;
    private const int HashSize = 32;

    /// <summary>A new random salt.</summary>
    public static byte[] NewSalt() => RandomNumberGenerator.GetBytes(SaltSize);

    /// <summary>The hash of <paramref name="password"/> with the given salt.</summary>
    public static byte[] Hash(string password, byte[] salt, int iterations)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(salt);
        return Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashSize);
    }

    /// <summary>Whether <paramref name="password"/> hashes to <paramref name="expected"/>.</summary>
    public static bool Verify(string password, byte[] salt, int iterations, byte[] expected) =>
        CryptographicOperations.FixedTimeEquals(Hash(password, salt, iterations), expected);
}
