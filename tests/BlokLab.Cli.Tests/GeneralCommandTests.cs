namespace BlokLab.Cli.Tests;

public sealed class GeneralCommandTests
{
    [Theory]
    [InlineData("help")]
    [InlineData("--help")]
    [InlineData("HELP")]
    public void Help_ListsCommands(string command)
    {
        CliRun run = CliRun.Of(command);

        Assert.Equal(0, run.ExitCode);
        Assert.Contains("bloklab check", run.Output);
    }

    [Fact]
    public void Version_PrintsSemanticVersion()
    {
        CliRun run = CliRun.Of("version");

        Assert.Equal(0, run.ExitCode);
        Assert.Matches(@"^bloklab \d+\.\d+\.\d+", run.Output);
    }

    [Fact]
    public void NoArguments_ReturnsOneWithHint()
    {
        CliRun run = CliRun.Of();

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("bloklab help", run.Error);
    }

    [Fact]
    public void UnknownCommand_ReturnsOneWithHint()
    {
        CliRun run = CliRun.Of("rozwiaz-wszystko");

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("Nieznane polecenie „rozwiaz-wszystko”", run.Error);
    }
}
