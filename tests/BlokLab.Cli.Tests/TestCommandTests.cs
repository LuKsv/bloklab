using System.Text;

namespace BlokLab.Cli.Tests;

public sealed class TestCommandTests
{
    [Fact]
    public void Test_ExamplesFolder_AllFilesOk()
    {
        int fileCount = Directory.EnumerateFiles(CliRun.ExamplesDirectory, "*.blok").Count();

        CliRun run = CliRun.Of("test", CliRun.ExamplesDirectory);

        Assert.True(run.ExitCode == 0, run.Output + run.Error);
        Assert.Contains($"{fileCount}/{fileCount} OK", run.Output);
        Assert.DoesNotContain("BŁĄD", run.Output);
    }

    [Fact]
    public void Test_WrongExpectation_ReportsBothMethodsAndReturnsOne()
    {
        string folder = TempFolder(
            ("dobry.blok", File.ReadAllText(CliRun.Example("01"), Encoding.UTF8)),
            ("zly.blok", "tytuł: zły\nwejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\noczekiwane Y/U = G1/(1 - G1)\n"));

        CliRun run = CliRun.Of("test", folder);

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("OK    dobry.blok", run.Output);
        Assert.Contains("BŁĄD  zly.blok", run.Output);
        Assert.Contains("Y/U (Mason)", run.Output);
        Assert.Contains("Y/U (Cramer)", run.Output);
        Assert.Contains("1/2 OK, pliki z błędami: 1.", run.Output);
    }

    [Fact]
    public void Test_FileWithSyntaxError_IsReportedWithLine()
    {
        string folder = TempFolder(("zly.blok", "wejścia: U\nwyjścia: Y\nU -> -G1 -> Y\noczekiwane Y/U = G1\n"));

        CliRun run = CliRun.Of("test", folder);

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("Linia 3", run.Output);
    }

    [Fact]
    public void Test_MissingOrEmptyFolder_ExplainsAndReturnsOne()
    {
        Assert.Contains("Nie znaleziono folderu", CliRun.Of("test", "nie-ma-takiego-folderu").Error);
        Assert.Contains("nie ma plików .blok", CliRun.Of("test", TempFolder()).Error);
        Assert.Contains("Podaj folder", CliRun.Of("test").Error);
    }

    private static string TempFolder(params (string Name, string Text)[] files)
    {
        string folder = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        foreach ((string name, string text) in files)
        {
            File.WriteAllText(Path.Combine(folder, name), text, new UTF8Encoding(false));
        }

        return folder;
    }
}
