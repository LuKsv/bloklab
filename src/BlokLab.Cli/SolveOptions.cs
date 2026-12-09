namespace BlokLab.Cli;

/// <summary>Parsed arguments of <c>bloklab solve</c>.</summary>
/// <param name="File">Path of the .blok file.</param>
/// <param name="Output">Selected output name, or null for all pairs.</param>
/// <param name="Input">Selected input name, or null for all pairs.</param>
/// <param name="Format">Formula format.</param>
/// <param name="Details">Whether to print the full method description.</param>
/// <param name="Method">Method that computes and describes the transfer.</param>
public sealed record SolveOptions(string File, string? Output, string? Input, OutputFormat Format, bool Details, SolveMethod Method)
{
    /// <summary>Parses solve arguments; returns null and a Polish message when they are invalid.</summary>
    public static SolveOptions? Parse(IReadOnlyList<string> args, out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? file = null;
        string? output = null;
        string? input = null;
        OutputFormat format = OutputFormat.Unicode;
        bool details = false;
        SolveMethod method = SolveMethod.Mason;
        error = null;

        for (int index = 0; index < args.Count; index++)
        {
            string argument = args[index];
            (string name, string? inlineValue) = SplitOption(argument);
            switch (name)
            {
                case "--para" or "--pair":
                    string? pair = inlineValue ?? NextValue(args, ref index);
                    string[] parts = pair?.Split('/', StringSplitOptions.TrimEntries) ?? [];
                    if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                    {
                        error = CliText.InvalidPair;
                        return null;
                    }

                    (output, input) = (parts[0], parts[1]);
                    break;
                case "--format":
                    string? formatText = inlineValue ?? NextValue(args, ref index);
                    switch (formatText?.ToLowerInvariant())
                    {
                        case "unicode":
                            format = OutputFormat.Unicode;
                            break;
                        case "text" or "tekst":
                            format = OutputFormat.Text;
                            break;
                        case "latex":
                            format = OutputFormat.Latex;
                            break;
                        default:
                            error = CliApp.Format(CliText.InvalidFormat, formatText ?? "");
                            return null;
                    }

                    break;
                case "--metoda" or "--method":
                    string? methodText = inlineValue ?? NextValue(args, ref index);
                    switch (methodText?.ToLowerInvariant())
                    {
                        case "mason":
                            method = SolveMethod.Mason;
                            break;
                        case "rownania" or "równania" or "podstawianie" or "equations":
                            method = SolveMethod.Equations;
                            break;
                        case "cramer":
                            method = SolveMethod.Cramer;
                            break;
                        case "przeksztalcenia" or "przekształcenia" or "kroki" or "reduction":
                            method = SolveMethod.Reduction;
                            break;
                        default:
                            error = CliApp.Format(CliText.InvalidMethod, methodText ?? "");
                            return null;
                    }

                    break;
                case "--szczegoly" or "--szczegóły" or "--details":
                    details = true;
                    break;
                default:
                    if (argument.StartsWith("--", StringComparison.Ordinal))
                    {
                        error = CliApp.Format(CliText.UnknownOption, argument);
                        return null;
                    }

                    if (file is not null)
                    {
                        error = CliApp.Format(CliText.TooManyArguments, argument);
                        return null;
                    }

                    file = argument;
                    break;
            }
        }

        if (file is null)
        {
            error = CliApp.Format(CliText.MissingFile, "solve");
            return null;
        }

        return new SolveOptions(file, output, input, format, details, method);
    }

    private static (string Name, string? Value) SplitOption(string argument)
    {
        int equals = argument.IndexOf('=', StringComparison.Ordinal);
        return argument.StartsWith("--", StringComparison.Ordinal) && equals > 0
            ? (argument[..equals].ToLowerInvariant(), argument[(equals + 1)..])
            : (argument.StartsWith("--", StringComparison.Ordinal) ? argument.ToLowerInvariant() : argument, null);
    }

    private static string? NextValue(IReadOnlyList<string> args, ref int index) =>
        index + 1 < args.Count ? args[++index] : null;
}
