using System.Text.Json;

namespace BlokLab.WinForms.Accounts;

/// <summary>
/// Local accounts of the Windows Forms app (D15): kept in a JSON file on this computer, passwords only as salted PBKDF2
/// hashes, nothing sent over the network. A missing or damaged file means no accounts.
/// </summary>
public sealed class AccountStore(string path)
{
    /// <summary>The shortest login.</summary>
    public const int MinimumLoginLength = 3;

    /// <summary>The longest login.</summary>
    public const int MaximumLoginLength = 32;

    /// <summary>The shortest password.</summary>
    public const int MinimumPasswordLength = 6;

    private readonly int _iterations = PasswordHasher.DefaultIterations;

    /// <summary>The file with the accounts.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("An accounts file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\accounts.json</c>.</summary>
    public static AccountStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "accounts.json"));

    /// <summary>The login used last (offered again at the next start), or null.</summary>
    public string? LastLogin => Load() is { RememberLogin: true } file ? file.LastLogin : null;

    /// <summary>Whether the last login is remembered (the "Zapamiętaj login" box; on by default).</summary>
    public bool RememberLogin => Load().RememberLogin;

    /// <summary>The logins of all accounts, sorted.</summary>
    public IReadOnlyList<string> Logins => [.. Load().Accounts.Select(account => account.Login).Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Creates an account and remembers it as the last login.</summary>
    /// <param name="login">3–32 characters: letters, digits, <c>_</c> and <c>-</c>; unique regardless of letter case.</param>
    /// <param name="password">At least 6 characters.</param>
    public AccountResult Create(string login, string password) => Create(login, password, RememberLogin);

    /// <summary>Creates an account; <paramref name="remember"/> says whether its login is offered again at the next start.</summary>
    public AccountResult Create(string login, string password, bool remember)
    {
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(password);
        login = login.Trim();
        if (login.Length is < MinimumLoginLength or > MaximumLoginLength)
        {
            return AccountResult.Failure(Ui.AccountLoginLength);
        }

        if (!login.All(character => char.IsLetterOrDigit(character) || character is '_' or '-'))
        {
            return AccountResult.Failure(Ui.AccountLoginChars);
        }

        if (password.Length < MinimumPasswordLength)
        {
            return AccountResult.Failure(Ui.AccountPasswordShort);
        }

        AccountFile file = Load();
        if (file.Accounts.Any(account => string.Equals(account.Login, login, StringComparison.OrdinalIgnoreCase)))
        {
            return AccountResult.Failure(Ui.AccountExists);
        }

        byte[] salt = PasswordHasher.NewSalt();
        file.Accounts.Add(new AccountRecord(
            login,
            Convert.ToBase64String(salt),
            Convert.ToBase64String(PasswordHasher.Hash(password, salt, _iterations)),
            _iterations,
            DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture)));
        return Save(file with { LastLogin = remember ? login : null, RememberLogin = remember }) ? AccountResult.Success(login) : AccountResult.Failure(Ui.AccountSaveFailed);
    }

    /// <summary>Checks a login and a password; the message is the same for an unknown login and a wrong password.</summary>
    public AccountResult LogIn(string login, string password) => LogIn(login, password, RememberLogin);

    /// <summary>Checks a login and a password; <paramref name="remember"/> says whether the login is offered again at the next start.</summary>
    public AccountResult LogIn(string login, string password, bool remember)
    {
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(password);
        AccountFile file = Load();
        AccountRecord? account = file.Accounts.FirstOrDefault(item => string.Equals(item.Login, login.Trim(), StringComparison.OrdinalIgnoreCase));

        // An unknown login still costs one hash, so the time does not tell whether the login exists.
        byte[] salt = account is null ? new byte[16] : Convert.FromBase64String(account.Salt);
        byte[] expected = account is null ? new byte[32] : Convert.FromBase64String(account.Hash);
        bool correct = PasswordHasher.Verify(password, salt, account?.Iterations ?? _iterations, expected);
        if (account is null || !correct)
        {
            return AccountResult.Failure(Ui.AccountWrongCredentials);
        }

        Save(file with { LastLogin = remember ? account.Login : null, RememberLogin = remember });
        return AccountResult.Success(account.Login);
    }

    private AccountFile Load()
    {
        try
        {
            if (File.Exists(Path)
                && JsonSerializer.Deserialize(File.ReadAllText(Path), AccountJson.Default.AccountFile) is { Accounts: not null } file)
            {
                return file;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or FormatException)
        {
            // A damaged file: no accounts.
        }

        return new AccountFile([], null);
    }

    // Written to a temporary file first, so a failure halfway never leaves a half-written accounts file.
    private bool Save(AccountFile file)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            string temporary = Path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(file, AccountJson.Default.AccountFile));
            File.Move(temporary, Path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
