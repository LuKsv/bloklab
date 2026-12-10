using BlokLab.WinForms.Accounts;

namespace BlokLab.WinForms.Tests.Accounts;

public sealed class AccountStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-accounts-" + Guid.NewGuid().ToString("N"));

    private AccountStore Store => new(Path.Combine(_directory, "accounts.json"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void CreateThenLogIn_Works_AndRemembersTheLastLogin()
    {
        AccountStore store = Store;

        AccountResult created = store.Create("Ola_12", "tajne-haslo");
        AccountResult loggedIn = Store.LogIn("Ola_12", "tajne-haslo");

        Assert.True(created.Succeeded);
        Assert.True(loggedIn.Succeeded);
        Assert.Equal("Ola_12", loggedIn.Login);
        Assert.Equal("Ola_12", Store.LastLogin);
        Assert.Equal(["Ola_12"], Store.Logins);
    }

    [Fact]
    public void LogIn_IgnoresLetterCaseOfTheLogin_ButNotOfThePassword()
    {
        Store.Create("Ola", "Haslo123");

        Assert.Equal("Ola", Store.LogIn("  oLA ", "Haslo123").Login);
        Assert.False(Store.LogIn("Ola", "haslo123").Succeeded);
    }

    [Fact]
    public void WrongPasswordAndUnknownLogin_GiveTheSameMessage()
    {
        Store.Create("Ola", "Haslo123");

        AccountResult wrongPassword = Store.LogIn("Ola", "zle-haslo");
        AccountResult unknown = Store.LogIn("Ala", "Haslo123");

        Assert.False(wrongPassword.Succeeded);
        Assert.Equal(Ui.AccountWrongCredentials, wrongPassword.Error);
        Assert.Equal(wrongPassword.Error, unknown.Error);
        Assert.Null(wrongPassword.Login);
    }

    [Fact]
    public void DuplicateLogin_IsRefused_RegardlessOfLetterCase()
    {
        Store.Create("Ola", "Haslo123");

        AccountResult again = Store.Create("OLA", "inne-haslo");

        Assert.Equal(Ui.AccountExists, again.Error);
        Assert.Single(Store.Logins);
    }

    [Theory]
    [InlineData("ab", "Haslo123", "AccountLoginLength")]
    [InlineData("a-very-long-login-longer-than-thirty-two-characters", "Haslo123", "AccountLoginLength")]
    [InlineData("ola smith", "Haslo123", "AccountLoginChars")]
    [InlineData("ola@x", "Haslo123", "AccountLoginChars")]
    [InlineData("Ola", "12345", "AccountPasswordShort")]
    public void InvalidInput_IsRefused_WithAPolishHint(string login, string password, string messageName)
    {
        string expected = (string)typeof(Ui).GetField(messageName)!.GetRawConstantValue()!;

        AccountResult result = Store.Create(login, password);

        Assert.Equal(expected, result.Error);
        Assert.Empty(Store.Logins);
    }

    [Fact]
    public void File_NeverContainsThePassword_OnlySaltAndHash()
    {
        AccountStore store = Store;
        store.Create("Ola", "bardzo-tajne-haslo");

        string text = File.ReadAllText(store.Path);

        Assert.DoesNotContain("bardzo-tajne-haslo", text, StringComparison.Ordinal);
        Assert.Contains("\"Salt\"", text, StringComparison.Ordinal);
        Assert.Contains("\"Hash\"", text, StringComparison.Ordinal);
        Assert.Contains("\"Iterations\": 100000", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoAccountsWithTheSamePassword_HaveDifferentSaltsAndHashes()
    {
        AccountStore store = Store;
        store.Create("Ola", "to-samo-haslo");
        store.Create("Ala", "to-samo-haslo");

        string text = File.ReadAllText(store.Path);
        string[] hashes = [.. System.Text.RegularExpressions.Regex.Matches(text, "\"Hash\": \"([^\"]+)\"").Select(match => match.Groups[1].Value)];

        Assert.Equal(2, hashes.Length);
        Assert.NotEqual(hashes[0], hashes[1]);
    }

    [Fact]
    public void DamagedOrMissingFile_MeansNoAccounts_AndANewAccountStillWorks()
    {
        AccountStore store = Store;
        Assert.Empty(store.Logins);
        Assert.False(store.LogIn("Ola", "Haslo123").Succeeded);
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.Path, "{ to nie jest json");

        Assert.Empty(store.Logins);
        Assert.Null(store.LastLogin);
        Assert.True(store.Create("Ola", "Haslo123").Succeeded);
        Assert.True(Store.LogIn("Ola", "Haslo123").Succeeded);
    }

    [Fact]
    public void PasswordHasher_VerifiesOnlyTheRightPassword()
    {
        byte[] salt = PasswordHasher.NewSalt();
        byte[] hash = PasswordHasher.Hash("abc123", salt, 1000);

        Assert.True(PasswordHasher.Verify("abc123", salt, 1000, hash));
        Assert.False(PasswordHasher.Verify("abc124", salt, 1000, hash));
        Assert.NotEqual(salt, PasswordHasher.NewSalt());
    }
}
