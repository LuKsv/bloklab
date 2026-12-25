// Biblioteki: formatowanie liczb, odczyt wersji, kodowanie tekstu i BlokScript.
using System.Globalization;
using System.Reflection;
using System.Text;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary>Entry point of the <c>bloklab</c> command-line tool, testable without a console.</summary>
// Narzędzie konsolowe: wybiera polecenie i je uruchamia.
public static class CliApp
{
    /// <summary>Runs one command and returns the process exit code (0 = success, 1 = error).</summary>
    // Uruchamia polecenie; zwraca kod wyjścia (0 = sukces).
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(args);
        // Wyjście musi być podane.
        ArgumentNullException.ThrowIfNull(output);
        // Wyjście błędów musi być podane.
        ArgumentNullException.ThrowIfNull(error);

        // Bez polecenia.
        if (args.Count == 0)
        {
            // Komunikat.
            error.WriteLine(CliText.MissingCommand);
            // Błąd.
            return 1;
        }

        // Polecenie małymi literami.
        string command = args[0].ToLowerInvariant();
        // Reszta argumentów.
        string[] rest = [.. args.Skip(1)];
        // Wybór polecenia.
        switch (command)
        {
            // Pomoc.
            case "help" or "pomoc" or "-h" or "--help":
                // Opis użycia.
                output.WriteLine(CliText.Usage);
                // Sukces.
                return 0;
            // Wersja.
            case "version" or "wersja" or "--version":
                // Numer wersji.
                output.WriteLine($"bloklab {Version}");
                // Sukces.
                return 0;
            // Sprawdzenie pliku.
            case "check" or "sprawdz" or "sprawdź":
                // Sprawdzamy.
                return Check(rest, output, error);
            // Rozwiązanie.
            case "solve" or "rozwiaz" or "rozwiąż":
                // Rozwiązujemy.
                return SolveCommand.Run(rest, output, error);
            // Test plików przykładów.
            case "test":
                // Testujemy.
                return TestCommand.Run(rest, output, error);
            // Nieznane polecenie.
            default:
                // Komunikat.
                error.WriteLine(Format(CliText.UnknownCommand, args[0]));
                // Błąd.
                return 1;
        }
    }

    /// <summary>Program version without build metadata.</summary>
    // Wersja programu z atrybutu biblioteki.
    public static string Version
    {
        // Liczymy przy odczycie.
        get
        {
            // Wersja z atrybutu.
            string? informational = typeof(CliApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            // Bez części po plusie.
            return (informational ?? "0.0.0").Split('+')[0];
        }
    }

    // Polecenie check: sprawdza składnię pliku.
    private static int Check(string[] args, TextWriter output, TextWriter error)
    {
        // Odczyt jednego pliku.
        if (!TryReadSingleFile(args, "check", error, out string path, out string source))
        {
            // Błąd.
            return 1;
        }

        // Parsujemy.
        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(source);
        // Poprawny.
        if (result.IsSuccess)
        {
            // OK.
            output.WriteLine(CliText.Ok);
            // Sukces.
            return 0;
        }

        // Błędy.
        WriteErrors(path, result, error);
        // Błąd.
        return 1;
    }

    /// <summary>Reads the single file argument of a command as UTF-8; writes a Polish message on failure.</summary>
    // Odczytuje dokładnie jeden plik z argumentów.
    internal static bool TryReadSingleFile(string[] args, string command, TextWriter error, out string path, out string source)
    {
        // Na start pusta ścieżka.
        path = "";
        // Na start pusta treść.
        source = "";
        // Brak pliku.
        if (args.Length == 0)
        {
            // Komunikat.
            error.WriteLine(Format(CliText.MissingFile, command));
            // Błąd.
            return false;
        }

        // Za dużo argumentów.
        if (args.Length > 1)
        {
            // Komunikat.
            error.WriteLine(Format(CliText.TooManyArguments, string.Join(' ', args.Skip(1))));
            // Błąd.
            return false;
        }

        // Odczyt pliku.
        return TryReadFile(args[0], error, out path, out source);
    }

    /// <summary>Reads a BlokScript file as UTF-8 (with or without BOM).</summary>
    // Odczytuje plik w UTF-8.
    internal static bool TryReadFile(string file, TextWriter error, out string path, out string source)
    {
        // Ścieżka.
        path = file;
        // Na start pusta treść.
        source = "";
        // Brak pliku.
        if (!File.Exists(file))
        {
            // Komunikat.
            error.WriteLine(Format(CliText.FileNotFound, file));
            // Błąd.
            return false;
        }

        // Odczyt może się nie udać.
        try
        {
            // Treść.
            source = File.ReadAllText(file, Encoding.UTF8);
            // Sukces.
            return true;
        }
        // Błąd odczytu.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Komunikat.
            error.WriteLine(Format(CliText.FileUnreadable, file, exception.Message));
            // Błąd.
            return false;
        }
    }

    /// <summary>Writes parser and validation errors with their line numbers.</summary>
    // Wypisuje błędy BlokScript.
    internal static void WriteErrors(string path, BlokScriptParseResult result, TextWriter error)
    {
        // Liczba błędów.
        error.WriteLine(Format(CliText.ErrorCount, path, result.Errors.Length));
        // Każdy błąd.
        foreach (BlokScriptDiagnostic diagnostic in result.Errors)
        {
            // Komunikat z wcięciem.
            error.WriteLine($"  {diagnostic.Message}");
        }
    }

    // Wstawia wartości do szablonu komunikatu.
    internal static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
