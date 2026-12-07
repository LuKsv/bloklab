using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Cli;

/// <summary><c>bloklab test</c>: checks every expected transfer in a folder of .blok files with Mason and Cramer.</summary>
internal static class TestCommand
{
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length != 1)
        {
            error.WriteLine(args.Length == 0
                ? CliText.MissingFolder
                : CliApp.Format(CliText.TooManyArguments, string.Join(' ', args.Skip(1))));
            return 1;
        }

        string folder = args[0];
        if (!Directory.Exists(folder))
        {
            error.WriteLine(CliApp.Format(CliText.FolderNotFound, folder));
            return 1;
        }

        string[] files = [.. Directory.EnumerateFiles(folder, "*.blok").Order(StringComparer.Ordinal)];
        if (files.Length == 0)
        {
            error.WriteLine(CliApp.Format(CliText.NoBlokFiles, folder));
            return 1;
        }

        int passed = 0;
        foreach (string file in files)
        {
            List<string> problems = CheckFile(file, error);
            string name = Path.GetFileName(file);
            if (problems.Count == 0)
            {
                passed++;
                output.WriteLine($"OK    {name}");
                continue;
            }

            output.WriteLine($"BŁĄD  {name}");
            foreach (string problem in problems)
            {
                output.WriteLine($"      {problem}");
            }
        }

        output.WriteLine();
        output.WriteLine(passed == files.Length
            ? $"{passed}/{files.Length} OK"
            : CliApp.Format(CliText.TestSummaryFailed, passed, files.Length, files.Length - passed));
        return passed == files.Length ? 0 : 1;
    }

    private static List<string> CheckFile(string file, TextWriter error)
    {
        if (!CliApp.TryReadFile(file, error, out _, out string source))
        {
            return [CliText.Unreadable];
        }

        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(source);
        if (!parsed.IsSuccess)
        {
            return [.. parsed.Errors.Select(diagnostic => diagnostic.Message)];
        }

        Diagram diagram = parsed.Diagram!;
        List<string> problems = [];
        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            string label = $"{expectation.OutputName}/{expectation.InputName}";
            RationalFunction expected = BlockValues.Parse(expectation.Expression);
            RationalFunction? mason = MasonSolver.Solve(diagram, expectation.InputName, expectation.OutputName).Result;
            RationalFunction? cramer = CramerSolver.Solve(diagram, expectation.InputName, expectation.OutputName);
            Compare("Mason", mason);
            Compare("Cramer", cramer);

            void Compare(string method, RationalFunction? symbolic)
            {
                RationalFunction? actual = expectation.Mode == DiagramExpectationMode.Numeric
                    ? MasonValueSubstitutor.Substitute(symbolic, diagram)
                    : symbolic;
                if (actual != expected)
                {
                    problems.Add(CliApp.Format(
                        CliText.TestMismatch,
                        label,
                        method,
                        SolveCommand.FormatFunction(expected, OutputFormat.Unicode),
                        actual is null ? CliText.SingularShort : SolveCommand.FormatFunction(actual, OutputFormat.Unicode)));
                }
            }
        }

        if (diagram.Expectations.IsEmpty)
        {
            problems.Add(CliText.NoExpectations);
        }

        return problems;
    }
}
