using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

public sealed class PhotoSettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-photo-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void NoFile_GivesNoConsentAndNoKey()
    {
        var store = new PhotoSettingsStore(Path.Combine(_directory, "foto.json"));

        Assert.Equal(new PhotoSettings(false, null), store.Load());
    }

    [Fact]
    public void ConsentAndKey_SurviveARestart_ButTheFileHoldsNoPlainKey()
    {
        string path = Path.Combine(_directory, "dir", "foto.json");
        var store = new PhotoSettingsStore(path);

        Assert.True(store.Save(new PhotoSettings(true, "  sk-tajny-klucz  ")));

        Assert.Equal(new PhotoSettings(true, "sk-tajny-klucz"), new PhotoSettingsStore(path).Load());
        Assert.DoesNotContain("sk-tajny-klucz", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyKey_IsNotStored()
    {
        string path = Path.Combine(_directory, "foto.json");
        var store = new PhotoSettingsStore(path);

        store.Save(new PhotoSettings(true, "  "));

        Assert.Equal(new PhotoSettings(true, null), store.Load());
    }

    [Theory]
    [InlineData("to nie jest json")]
    [InlineData("{\"ConsentGiven\":true,\"ProtectedKey\":\"%%%nie-base64%%%\"}")]
    public void ADamagedFile_GivesTheDefaults(string content)
    {
        Directory.CreateDirectory(_directory);
        string path = Path.Combine(_directory, "foto.json");
        File.WriteAllText(path, content);

        Assert.Equal(new PhotoSettings(false, null), new PhotoSettingsStore(path).Load());
    }
}
