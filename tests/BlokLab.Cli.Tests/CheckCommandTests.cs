using System.Text;

namespace BlokLab.Cli.Tests;

public sealed class CheckCommandTests
{
    [Fact]
    public void Check_Example01_PrintsOkAndReturnsZero()
    {
        CliRun run = CliRun.Of("check", CliRun.Example("01"));

        Assert.Equal(0, run.ExitCode);
        Assert.Equal("OK", run.Output.Trim());
        Assert.Empty(run.Error);
    }

    [Fact]
    public void Check_AllExamples_AreOk()
    {
        foreach (string path in Directory.EnumerateFiles(CliRun.ExamplesDirectory, "*.blok").Order(StringComparer.Ordinal))
        {
            CliRun run = CliRun.Of("check", path);
            Assert.True(run.ExitCode == 0, $"{Path.GetFileName(path)}: {run.Error}");
        }
    }

    [Fact]
    public void Check_FileWithErrors_ListsErrorsWithLinesAndReturnsOne()
    {
        string path = WriteTemp("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nU -> -G2 -> Y\n");

        CliRun run = CliRun.Of("check", path);

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("Linia 4", run.Error);
        Assert.DoesNotContain("Exception", run.Error);
        Assert.Empty(run.Output);
    }

    [Fact]
    public void Check_Utf8FileWithBom_IsReadCorrectly()
    {
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}.blok");
        File.WriteAllText(path, File.ReadAllText(CliRun.Example("01"), Encoding.UTF8), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        Assert.Equal(0, CliRun.Of("check", path).ExitCode);
    }

    [Fact]
    public void Check_MissingFile_ExplainsAndReturnsOne()
    {
        CliRun run = CliRun.Of("check", "nie-ma-takiego-pliku.blok");

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("Nie znaleziono pliku", run.Error);
    }

    [Fact]
    public void Check_WithoutFile_ExplainsUsage()
    {
        CliRun run = CliRun.Of("check");

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("Podaj plik .blok", run.Error);
    }

    internal static string WriteTemp(string text)
    {
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}.blok");
        File.WriteAllText(path, text, new UTF8Encoding(false));
        return path;
    }
}
