namespace BlokLab.Cli.Tests;

/// <summary>Runs the CLI in memory and captures its output.</summary>
internal sealed record CliRun(int ExitCode, string Output, string Error)
{
    public static string ExamplesDirectory { get; } =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    public static string Example(string prefix) =>
        Directory.EnumerateFiles(ExamplesDirectory, $"{prefix}-*.blok").Single();

    public static CliRun Of(params string[] args)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CliApp.Run(args, output, error);
        return new CliRun(exitCode, output.ToString(), error.ToString());
    }
}
