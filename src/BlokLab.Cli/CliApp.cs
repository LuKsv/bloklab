using System.Globalization;
using System.Reflection;
using System.Text;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Cli;

/// <summary>Entry point of the <c>bloklab</c> command-line tool, testable without a console.</summary>
public static class CliApp
{
    /// <summary>Runs one command and returns the process exit code (0 = success, 1 = error).</summary>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (args.Count == 0)
        {
            error.WriteLine(CliText.MissingCommand);
            return 1;
        }

        string command = args[0].ToLowerInvariant();
        string[] rest = [.. args.Skip(1)];
        switch (command)
        {
            case "help" or "pomoc" or "-h" or "--help":
                output.WriteLine(CliText.Usage);
                return 0;
            case "version" or "wersja" or "--version":
                output.WriteLine($"bloklab {Version}");
                return 0;
            case "check" or "sprawdz" or "sprawdź":
                return Check(rest, output, error);
            case "solve" or "rozwiaz" or "rozwiąż":
                return SolveCommand.Run(rest, output, error);
            case "test":
                return TestCommand.Run(rest, output, error);
            default:
                error.WriteLine(Format(CliText.UnknownCommand, args[0]));
                return 1;
        }
    }

    /// <summary>Program version without build metadata.</summary>
    public static string Version
    {
        get
        {
            string? informational = typeof(CliApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return (informational ?? "0.0.0").Split('+')[0];
        }
    }

    private static int Check(string[] args, TextWriter output, TextWriter error)
    {
        if (!TryReadSingleFile(args, "check", error, out string path, out string source))
        {
            return 1;
        }

        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(source);
        if (result.IsSuccess)
        {
            output.WriteLine(CliText.Ok);
            return 0;
        }

        WriteErrors(path, result, error);
        return 1;
    }

    /// <summary>Reads the single file argument of a command as UTF-8; writes a Polish message on failure.</summary>
    internal static bool TryReadSingleFile(string[] args, string command, TextWriter error, out string path, out string source)
    {
        path = "";
        source = "";
        if (args.Length == 0)
        {
            error.WriteLine(Format(CliText.MissingFile, command));
            return false;
        }

        if (args.Length > 1)
        {
            error.WriteLine(Format(CliText.TooManyArguments, string.Join(' ', args.Skip(1))));
            return false;
        }

        return TryReadFile(args[0], error, out path, out source);
    }

    /// <summary>Reads a BlokScript file as UTF-8 (with or without BOM).</summary>
    internal static bool TryReadFile(string file, TextWriter error, out string path, out string source)
    {
        path = file;
        source = "";
        if (!File.Exists(file))
        {
            error.WriteLine(Format(CliText.FileNotFound, file));
            return false;
        }

        try
        {
            source = File.ReadAllText(file, Encoding.UTF8);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error.WriteLine(Format(CliText.FileUnreadable, file, exception.Message));
            return false;
        }
    }

    /// <summary>Writes parser and validation errors with their line numbers.</summary>
    internal static void WriteErrors(string path, BlokScriptParseResult result, TextWriter error)
    {
        error.WriteLine(Format(CliText.ErrorCount, path, result.Errors.Length));
        foreach (BlokScriptDiagnostic diagnostic in result.Errors)
        {
            error.WriteLine($"  {diagnostic.Message}");
        }
    }

    internal static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
