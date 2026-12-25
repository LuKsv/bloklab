// Biblioteki: algebra, schemat, metody i BlokScript.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary><c>bloklab test</c>: checks every expected transfer in a folder of .blok files with Mason and Cramer.</summary>
// Polecenie test: sprawdza linie „oczekiwane” we wszystkich plikach folderu.
internal static class TestCommand
{
    // Uruchamia polecenie.
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        // Dokładnie jeden folder.
        if (args.Length != 1)
        {
            // Komunikat.
            error.WriteLine(args.Length == 0
                ? CliText.MissingFolder
                : CliApp.Format(CliText.TooManyArguments, string.Join(' ', args.Skip(1))));
            // Błąd.
            return 1;
        }

        // Folder.
        string folder = args[0];
        // Nie ma folderu.
        if (!Directory.Exists(folder))
        {
            // Komunikat.
            error.WriteLine(CliApp.Format(CliText.FolderNotFound, folder));
            // Błąd.
            return 1;
        }

        // Pliki .blok posortowane.
        string[] files = [.. Directory.EnumerateFiles(folder, "*.blok").Order(StringComparer.Ordinal)];
        // Brak plików.
        if (files.Length == 0)
        {
            // Komunikat.
            error.WriteLine(CliApp.Format(CliText.NoBlokFiles, folder));
            // Błąd.
            return 1;
        }

        // Liczba poprawnych.
        int passed = 0;
        // Każdy plik.
        foreach (string file in files)
        {
            // Problemy pliku.
            List<string> problems = CheckFile(file, error);
            // Nazwa pliku.
            string name = Path.GetFileName(file);
            // Bez problemów.
            if (problems.Count == 0)
            {
                // Liczymy.
                passed++;
                // OK.
                output.WriteLine($"OK    {name}");
                // Dalej.
                continue;
            }

            // Błąd.
            output.WriteLine($"BŁĄD  {name}");
            // Każdy problem.
            foreach (string problem in problems)
            {
                // Opis.
                output.WriteLine($"      {problem}");
            }
        }

        // Pusta linia.
        output.WriteLine();
        // Podsumowanie.
        output.WriteLine(passed == files.Length
            ? $"{passed}/{files.Length} OK"
            : CliApp.Format(CliText.TestSummaryFailed, passed, files.Length, files.Length - passed));
        // Kod wyjścia.
        return passed == files.Length ? 0 : 1;
    }

    // Sprawdza jeden plik; zwraca listę problemów.
    private static List<string> CheckFile(string file, TextWriter error)
    {
        // Odczyt pliku.
        if (!CliApp.TryReadFile(file, error, out _, out string source))
        {
            // Nieczytelny.
            return [CliText.Unreadable];
        }

        // Parsujemy.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(source);
        // Błędy składni.
        if (!parsed.IsSuccess)
        {
            // Komunikaty.
            return [.. parsed.Errors.Select(diagnostic => diagnostic.Message)];
        }

        // Schemat.
        Diagram diagram = parsed.Diagram!;
        // Problemy.
        List<string> problems = [];
        // Każde oczekiwanie.
        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            // Para.
            string label = $"{expectation.OutputName}/{expectation.InputName}";
            // Oczekiwana transmitancja.
            RationalFunction expected = BlockValues.Parse(expectation.Expression);
            // Mason.
            RationalFunction? mason = MasonSolver.Solve(diagram, expectation.InputName, expectation.OutputName).Result;
            // Cramer.
            RationalFunction? cramer = CramerSolver.Solve(diagram, expectation.InputName, expectation.OutputName);
            // Porównanie Masona.
            Compare("Mason", mason);
            // Porównanie Cramera.
            Compare("Cramer", cramer);

            // Porównuje wynik metody z oczekiwanym.
            void Compare(string method, RationalFunction? symbolic)
            {
                // Wynik po podstawieniu albo ogólny.
                RationalFunction? actual = expectation.Mode == DiagramExpectationMode.Numeric
                    ? MasonValueSubstitutor.Substitute(symbolic, diagram)
                    : symbolic;
                // Niezgodny.
                if (actual != expected)
                {
                    // Problem z opisem.
                    problems.Add(CliApp.Format(
                        CliText.TestMismatch,
                        label,
                        method,
                        SolveCommand.FormatFunction(expected, OutputFormat.Unicode),
                        actual is null ? CliText.SingularShort : SolveCommand.FormatFunction(actual, OutputFormat.Unicode)));
                }
            }
        }

        // Brak oczekiwań.
        if (diagram.Expectations.IsEmpty)
        {
            // Problem.
            problems.Add(CliText.NoExpectations);
        }

        // Problemy.
        return problems;
    }
}
