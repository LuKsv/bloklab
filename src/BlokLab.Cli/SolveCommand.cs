using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Cli;

/// <summary><c>bloklab solve</c>: transfer functions of a .blok file.</summary>
internal static class SolveCommand
{
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        SolveOptions? options = SolveOptions.Parse(args, out string? optionError);
        if (options is null)
        {
            error.WriteLine(optionError);
            return 1;
        }

        if (!CliApp.TryReadFile(options.File, error, out string path, out string source))
        {
            return 1;
        }

        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(source);
        if (!parsed.IsSuccess)
        {
            CliApp.WriteErrors(path, parsed, error);
            return 1;
        }

        Diagram diagram = parsed.Diagram!;
        if (!TrySelectPairs(diagram, options, error, out List<(string Input, string Output)> pairs))
        {
            return 1;
        }

        bool allSolved = true;
        for (int index = 0; index < pairs.Count; index++)
        {
            (string input, string outputName) = pairs[index];
            if (index > 0)
            {
                output.WriteLine();
            }

            MasonResult result = MasonSolver.Solve(diagram, input, outputName);
            allSolved &= WriteResult(diagram, result, options, output, error);
        }

        return allSolved ? 0 : 1;
    }

    private static bool TrySelectPairs(Diagram diagram, SolveOptions options, TextWriter error, out List<(string Input, string Output)> pairs)
    {
        pairs = [];
        string[] inputs = [.. diagram.Elements.OfType<InputElement>().Select(element => element.Name)];
        string[] outputs = [.. diagram.Elements.OfType<OutputElement>().Select(element => element.Name)];
        if (options.Output is null || options.Input is null)
        {
            pairs = [.. inputs.SelectMany(input => outputs.Select(output => (input, output)))];
            return true;
        }

        if (!outputs.Contains(options.Output, StringComparer.Ordinal))
        {
            error.WriteLine(CliApp.Format(CliText.NotAnOutput, options.Output, string.Join(", ", outputs)));
            return false;
        }

        if (!inputs.Contains(options.Input, StringComparer.Ordinal))
        {
            error.WriteLine(CliApp.Format(CliText.NotAnInput, options.Input, string.Join(", ", inputs)));
            return false;
        }

        pairs.Add((options.Input, options.Output));
        return true;
    }

    private static bool WriteResult(Diagram diagram, MasonResult result, SolveOptions options, TextWriter output, TextWriter error)
    {
        string label = $"{result.OutputName}/{result.InputName}";
        if (options.Details)
        {
            output.WriteLine(SolutionTextWriter.Write(MasonExplainer.Explain(diagram, result)));
            output.WriteLine();
        }

        if (result.Result is null)
        {
            error.WriteLine($"{label}: {result.Message}");
            return false;
        }

        output.WriteLine($"{label} = {FormatFunction(result.Result, options.Format)}");
        RationalFunction? substituted = result.ValueSubstitutedResult;
        if (substituted is not null && substituted != result.Result)
        {
            output.WriteLine($"{label} = {FormatFunction(substituted, options.Format)}   {CliText.AfterSubstitution}");
        }

        if (result.Message is not null)
        {
            output.WriteLine($"  {result.Message}");
        }

        return true;
    }

    /// <summary>Formats a transfer function in the selected format.</summary>
    public static string FormatFunction(RationalFunction function, OutputFormat format)
    {
        MathNode node = DisplayBuilder.FromRational(function);
        return format switch
        {
            OutputFormat.Text => TextFormatter.Format(node),
            OutputFormat.Latex => LatexFormatter.Format(node),
            _ => UnicodeFormatter.Format(node),
        };
    }
}
