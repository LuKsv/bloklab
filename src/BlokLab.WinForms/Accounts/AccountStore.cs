// Biblioteka JSON.
using System.Text.Json;

// Przestrzeń nazw kont.
namespace BlokLab.WinForms.Accounts;

/// <summary>
/// Local accounts of the Windows Forms app (D15): kept in a JSON file on this computer, passwords only as salted PBKDF2
/// hashes, nothing sent over the network. A missing or damaged file means no accounts.
/// </summary>
// Magazyn kont w pliku (hasła tylko jako skróty).
public sealed class AccountStore(string path)
{
    /// <summary>The shortest login.</summary>
    // Najkrótszy login.
    public const int MinimumLoginLength = 3;

    /// <summary>The longest login.</summary>
    // Najdłuższy login.
    public const int MaximumLoginLength = 32;

    /// <summary>The shortest password.</summary>
    // Najkrótsze hasło.
    public const int MinimumPasswordLength = 6;

    // Liczba powtórzeń skrótu.
    private readonly int _iterations = PasswordHasher.DefaultIterations;

    /// <summary>The file with the accounts.</summary>
    // Ścieżka pliku (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("An accounts file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\accounts.json</c>.</summary>
    // Plik w folderze użytkownika.
    public static AccountStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "accounts.json"));

    /// <summary>The login used last (offered again at the next start), or null.</summary>
    // Ostatni login (gdy pamiętany).
    public string? LastLogin => Load() is { RememberLogin: true } file ? file.LastLogin : null;

    /// <summary>Whether the last login is remembered (the "Zapamiętaj login" box; on by default).</summary>
    // Czy pamiętać login.
    public bool RememberLogin => Load().RememberLogin;

    /// <summary>The logins of all accounts, sorted.</summary>
    // Loginy w kolejności.
    public IReadOnlyList<string> Logins => [.. Load().Accounts.Select(account => account.Login).Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Creates an account and remembers it as the last login.</summary>
    /// <param name="login">3–32 characters: letters, digits, <c>_</c> and <c>-</c>; unique regardless of letter case.</param>
    /// <param name="password">At least 6 characters.</param>
    // Tworzy konto (pamiętanie jak dotąd).
    public AccountResult Create(string login, string password) => Create(login, password, RememberLogin);

    /// <summary>Creates an account; <paramref name="remember"/> says whether its login is offered again at the next start.</summary>
    // Tworzy konto.
    public AccountResult Create(string login, string password, bool remember)
    {
        // Login nie może być null.
        ArgumentNullException.ThrowIfNull(login);
        // Hasło nie może być null.
        ArgumentNullException.ThrowIfNull(password);
        // Bez spacji.
        login = login.Trim();
        // Zła długość…
        if (login.Length is < MinimumLoginLength or > MaximumLoginLength)
        {
            // …błąd.
            return AccountResult.Failure(Ui.AccountLoginLength);
        }

        // Złe znaki…
        if (!login.All(character => char.IsLetterOrDigit(character) || character is '_' or '-'))
        {
            // …błąd.
            return AccountResult.Failure(Ui.AccountLoginChars);
        }

        // Za krótkie hasło…
        if (password.Length < MinimumPasswordLength)
        {
            // …błąd.
            return AccountResult.Failure(Ui.AccountPasswordShort);
        }

        // Plik.
        AccountFile file = Load();
        // Login zajęty…
        if (file.Accounts.Any(account => string.Equals(account.Login, login, StringComparison.OrdinalIgnoreCase)))
        {
            // …błąd.
            return AccountResult.Failure(Ui.AccountExists);
        }

        // Nowa sól.
        byte[] salt = PasswordHasher.NewSalt();
        // Nowe konto ze skrótem hasła.
        file.Accounts.Add(new AccountRecord(
            login,
            Convert.ToBase64String(salt),
            Convert.ToBase64String(PasswordHasher.Hash(password, salt, _iterations)),
            _iterations,
            DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture)));
        // Zapis; sukces albo błąd.
        return Save(file with { LastLogin = remember ? login : null, RememberLogin = remember }) ? AccountResult.Success(login) : AccountResult.Failure(Ui.AccountSaveFailed);
    }

    /// <summary>Checks a login and a password; the message is the same for an unknown login and a wrong password.</summary>
    // Logowanie (pamiętanie jak dotąd).
    public AccountResult LogIn(string login, string password) => LogIn(login, password, RememberLogin);

    /// <summary>Checks a login and a password; <paramref name="remember"/> says whether the login is offered again at the next start.</summary>
    // Logowanie.
    public AccountResult LogIn(string login, string password, bool remember)
    {
        // Login nie może być null.
        ArgumentNullException.ThrowIfNull(login);
        // Hasło nie może być null.
        ArgumentNullException.ThrowIfNull(password);
        // Plik.
        AccountFile file = Load();
        // Konto.
        AccountRecord? account = file.Accounts.FirstOrDefault(item => string.Equals(item.Login, login.Trim(), StringComparison.OrdinalIgnoreCase));

        // An unknown login still costs one hash, so the time does not tell whether the login exists.
        byte[] salt = account is null ? new byte[16] : Convert.FromBase64String(account.Salt);
        // Oczekiwany skrót.
        byte[] expected = account is null ? new byte[32] : Convert.FromBase64String(account.Hash);
        // Sprawdzamy hasło.
        bool correct = PasswordHasher.Verify(password, salt, account?.Iterations ?? _iterations, expected);
        // Brak konta albo złe hasło…
        if (account is null || !correct)
        {
            // …błąd (ten sam w obu przypadkach).
            return AccountResult.Failure(Ui.AccountWrongCredentials);
        }

        // Zapis ostatniego loginu.
        Save(file with { LastLogin = remember ? account.Login : null, RememberLogin = remember });
        // Sukces.
        return AccountResult.Success(account.Login);
    }

    // Wczytuje plik kont.
    private AccountFile Load()
    {
        // Próbujemy…
        try
        {
            // …plik poprawny…
            if (File.Exists(Path)
                && JsonSerializer.Deserialize(File.ReadAllText(Path), AccountJson.Default.AccountFile) is { Accounts: not null } file)
            {
                // …zwracamy.
                return file;
            }
        }
        // Błąd odczytu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or FormatException)
        {
            // A damaged file: no accounts.
        }

        // Pusty plik.
        return new AccountFile([], null);
    }

    // Written to a temporary file first, so a failure halfway never leaves a half-written accounts file.
    private bool Save(AccountFile file)
    {
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            // …plik tymczasowy…
            string temporary = Path + ".tmp";
            // …zapis…
            File.WriteAllText(temporary, JsonSerializer.Serialize(file, AccountJson.Default.AccountFile));
            // …podmiana…
            File.Move(temporary, Path, overwrite: true);
            // …sukces.
            return true;
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …porażka.
            return false;
        }
    }
}
