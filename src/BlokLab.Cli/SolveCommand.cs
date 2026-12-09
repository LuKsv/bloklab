using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Reduction;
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

            MethodResult result = Compute(diagram, input, outputName, options.Method);
            allSolved &= WriteResult(diagram, result, $"{outputName}/{input}", options, output, error);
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

    private static bool WriteResult(Diagram diagram, MethodResult result, string label, SolveOptions options, TextWriter output, TextWriter error)
    {
        if (options.Details)
        {
            output.WriteLine(SolutionTextWriter.Write(result.Explanation));
            output.WriteLine();
        }

        if (result.Symbolic is null)
        {
            error.WriteLine($"{label}: {result.Message ?? CliText.Singular}");
            return false;
        }

        output.WriteLine($"{label} = {FormatFunction(result.Symbolic, options.Format)}");
        if (result.Substituted is not null && result.Substituted != result.Symbolic)
        {
            output.WriteLine($"{label} = {FormatFunction(result.Substituted, options.Format)}   {CliText.AfterSubstitution}");
        }

        if (result.Message is not null)
        {
            output.WriteLine($"  {result.Message}");
        }

        return true;
    }

    private static MethodResult Compute(Diagram diagram, string input, string outputName, SolveMethod method)
    {
        switch (method)
        {
            case SolveMethod.Equations:
                Solution solution = SubstitutionSolver.Solve(diagram, input, outputName);
                Solution symbolic = SubstitutionSolver.Solve(WithoutValues(diagram), input, outputName);
                return new MethodResult(ToFunction(symbolic.Result), ToFunction(solution.Result), solution.Warnings.FirstOrDefault(), solution);
            case SolveMethod.Cramer:
                RationalFunction? transfer = CramerSolver.Solve(diagram, input, outputName);
                Solution explanation = CramerExplainer.Explain(diagram, input, outputName);
                return new MethodResult(transfer, MasonValueSubstitutor.Substitute(transfer, diagram), explanation.Warnings.FirstOrDefault(), explanation);
            case SolveMethod.Reduction:
                ReductionResult reduction = ReductionEngine.Solve(diagram, input, outputName);
                Solution steps = ReductionSolution.Build(diagram, input, outputName);
                return new MethodResult(reduction.Transfer, MasonValueSubstitutor.Substitute(reduction.Transfer, diagram), steps.Warnings.FirstOrDefault(), steps);
            default:
                MasonResult mason = MasonSolver.Solve(diagram, input, outputName);
                return new MethodResult(mason.Result, mason.ValueSubstitutedResult, mason.Message, MasonExplainer.Explain(diagram, mason));
        }
    }

    // The substitution method substitutes values while solving; without values it gives the symbolic transfer.
    private static Diagram WithoutValues(Diagram diagram)
    {
        Diagram result = diagram;
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            result = result.ReplaceElement(block with { Value = null });
        }

        foreach (string name in diagram.Values.Keys.Order(StringComparer.Ordinal))
        {
            result = result.WithoutValue(name);
        }

        return result;
    }

    private static RationalFunction? ToFunction(MathNode node)
    {
        if (node is MathNode.Text)
        {
            return null;
        }

        ParseResult parsed = ExprParser.Parse(TextFormatter.Format(node));
        return parsed.IsSuccess ? parsed.Value!.ToRationalFunction() : null;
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
