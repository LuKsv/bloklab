// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary>Parsed arguments of <c>bloklab solve</c>.</summary>
/// <param name="File">Path of the .blok file.</param>
/// <param name="Output">Selected output name, or null for all pairs.</param>
/// <param name="Input">Selected input name, or null for all pairs.</param>
/// <param name="Format">Formula format.</param>
/// <param name="Details">Whether to print the full method description.</param>
/// <param name="Method">Method that computes and describes the transfer.</param>
// Opcje polecenia solve.
public sealed record SolveOptions(string File, string? Output, string? Input, OutputFormat Format, bool Details, SolveMethod Method)
{
    /// <summary>Parses solve arguments; returns null and a Polish message when they are invalid.</summary>
    // Odczyt opcji z argumentów.
    public static SolveOptions? Parse(IReadOnlyList<string> args, out string? error)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(args);
        // Plik.
        string? file = null;
        // Wyjście.
        string? output = null;
        // Wejście.
        string? input = null;
        // Format domyślny.
        OutputFormat format = OutputFormat.Unicode;
        // Bez szczegółów.
        bool details = false;
        // Metoda domyślna.
        SolveMethod method = SolveMethod.Mason;
        // Na start bez błędu.
        error = null;

        // Każdy argument.
        for (int index = 0; index < args.Count; index++)
        {
            // Argument.
            string argument = args[index];
            // Nazwa opcji i wartość po =.
            (string name, string? inlineValue) = SplitOption(argument);
            // Wybór opcji.
            switch (name)
            {
                // Para.
                case "--para" or "--pair":
                    // Wartość.
                    string? pair = inlineValue ?? NextValue(args, ref index);
                    // Części Y/U.
                    string[] parts = pair?.Split('/', StringSplitOptions.TrimEntries) ?? [];
                    // Zła postać.
                    if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                    {
                        // Komunikat.
                        error = CliText.InvalidPair;
                        // Błąd.
                        return null;
                    }

                    // Zapamiętujemy.
                    (output, input) = (parts[0], parts[1]);
                    // Koniec przypadku.
                    break;
                // Format.
                case "--format":
                    // Wartość.
                    string? formatText = inlineValue ?? NextValue(args, ref index);
                    // Wybór formatu.
                    switch (formatText?.ToLowerInvariant())
                    {
                        // Unicode.
                        case "unicode":
                            // Zapamiętujemy.
                            format = OutputFormat.Unicode;
                            // Koniec przypadku.
                            break;
                        // Tekst.
                        case "text" or "tekst":
                            // Zapamiętujemy.
                            format = OutputFormat.Text;
                            // Koniec przypadku.
                            break;
                        // LaTeX.
                        case "latex":
                            // Zapamiętujemy.
                            format = OutputFormat.Latex;
                            // Koniec przypadku.
                            break;
                        // Inny.
                        default:
                            // Komunikat.
                            error = CliApp.Format(CliText.InvalidFormat, formatText ?? "");
                            // Błąd.
                            return null;
                    }

                    // Koniec przypadku.
                    break;
                // Metoda.
                case "--metoda" or "--method":
                    // Wartość.
                    string? methodText = inlineValue ?? NextValue(args, ref index);
                    // Wybór metody.
                    switch (methodText?.ToLowerInvariant())
                    {
                        // Mason.
                        case "mason":
                            // Zapamiętujemy.
                            method = SolveMethod.Mason;
                            // Koniec przypadku.
                            break;
                        // Równania.
                        case "rownania" or "równania" or "podstawianie" or "equations":
                            // Zapamiętujemy.
                            method = SolveMethod.Equations;
                            // Koniec przypadku.
                            break;
                        // Cramer.
                        case "cramer":
                            // Zapamiętujemy.
                            method = SolveMethod.Cramer;
                            // Koniec przypadku.
                            break;
                        // Przekształcenia.
                        case "przeksztalcenia" or "przekształcenia" or "kroki" or "reduction":
                            // Zapamiętujemy.
                            method = SolveMethod.Reduction;
                            // Koniec przypadku.
                            break;
                        // Inna.
                        default:
                            // Komunikat.
                            error = CliApp.Format(CliText.InvalidMethod, methodText ?? "");
                            // Błąd.
                            return null;
                    }

                    // Koniec przypadku.
                    break;
                // Szczegóły.
                case "--szczegoly" or "--szczegóły" or "--details":
                    // Zapamiętujemy.
                    details = true;
                    // Koniec przypadku.
                    break;
                // Inny argument.
                default:
                    // Nieznana opcja.
                    if (argument.StartsWith("--", StringComparison.Ordinal))
                    {
                        // Komunikat.
                        error = CliApp.Format(CliText.UnknownOption, argument);
                        // Błąd.
                        return null;
                    }

                    // Drugi plik.
                    if (file is not null)
                    {
                        // Komunikat.
                        error = CliApp.Format(CliText.TooManyArguments, argument);
                        // Błąd.
                        return null;
                    }

                    // Plik.
                    file = argument;
                    // Koniec przypadku.
                    break;
            }
        }

        // Brak pliku.
        if (file is null)
        {
            // Komunikat.
            error = CliApp.Format(CliText.MissingFile, "solve");
            // Błąd.
            return null;
        }

        // Opcje.
        return new SolveOptions(file, output, input, format, details, method);
    }

    // Dzieli --nazwa=wartość.
    private static (string Name, string? Value) SplitOption(string argument)
    {
        // Położenie =.
        int equals = argument.IndexOf('=', StringComparison.Ordinal);
        // Opcja z wartością albo bez.
        return argument.StartsWith("--", StringComparison.Ordinal) && equals > 0
            ? (argument[..equals].ToLowerInvariant(), argument[(equals + 1)..])
            : (argument.StartsWith("--", StringComparison.Ordinal) ? argument.ToLowerInvariant() : argument, null);
    }

    // Następny argument jako wartość opcji.
    private static string? NextValue(IReadOnlyList<string> args, ref int index) =>
        index + 1 < args.Count ? args[++index] : null;
}
