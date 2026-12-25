// Biblioteki: algebra, wzory, parser, schemat, metody rozwiązania i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary><c>bloklab solve</c>: transfer functions of a .blok file.</summary>
// Polecenie solve: transmitancje schematu wybraną metodą.
internal static class SolveCommand
{
    // Uruchamia polecenie.
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        // Opcje.
        SolveOptions? options = SolveOptions.Parse(args, out string? optionError);
        // Błędne opcje.
        if (options is null)
        {
            // Komunikat.
            error.WriteLine(optionError);
            // Błąd.
            return 1;
        }

        // Odczyt pliku.
        if (!CliApp.TryReadFile(options.File, error, out string path, out string source))
        {
            // Błąd.
            return 1;
        }

        // Parsujemy.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(source);
        // Błędy składni.
        if (!parsed.IsSuccess)
        {
            // Wypisujemy błędy.
            CliApp.WriteErrors(path, parsed, error);
            // Błąd.
            return 1;
        }

        // Schemat.
        Diagram diagram = parsed.Diagram!;
        // Pary wejście–wyjście.
        if (!TrySelectPairs(diagram, options, error, out List<(string Input, string Output)> pairs))
        {
            // Błąd.
            return 1;
        }

        // Czy wszystkie się udały.
        bool allSolved = true;
        // Każda para.
        for (int index = 0; index < pairs.Count; index++)
        {
            // Para.
            (string input, string outputName) = pairs[index];
            // Odstęp między parami.
            if (index > 0)
            {
                // Pusta linia.
                output.WriteLine();
            }

            // Liczymy.
            MethodResult result = Compute(diagram, input, outputName, options.Method);
            // Wypisujemy.
            allSolved &= WriteResult(diagram, result, $"{outputName}/{input}", options, output, error);
        }

        // Kod wyjścia.
        return allSolved ? 0 : 1;
    }

    // Wybiera pary wejście–wyjście (wszystkie albo jedną z --para).
    private static bool TrySelectPairs(Diagram diagram, SolveOptions options, TextWriter error, out List<(string Input, string Output)> pairs)
    {
        // Na start pusto.
        pairs = [];
        // Wejścia.
        string[] inputs = [.. diagram.Elements.OfType<InputElement>().Select(element => element.Name)];
        // Wyjścia.
        string[] outputs = [.. diagram.Elements.OfType<OutputElement>().Select(element => element.Name)];
        // Bez --para: wszystkie pary.
        if (options.Output is null || options.Input is null)
        {
            // Każde wejście z każdym wyjściem.
            pairs = [.. inputs.SelectMany(input => outputs.Select(output => (input, output)))];
            // Sukces.
            return true;
        }

        // Nieznane wyjście.
        if (!outputs.Contains(options.Output, StringComparer.Ordinal))
        {
            // Komunikat.
            error.WriteLine(CliApp.Format(CliText.NotAnOutput, options.Output, string.Join(", ", outputs)));
            // Błąd.
            return false;
        }

        // Nieznane wejście.
        if (!inputs.Contains(options.Input, StringComparer.Ordinal))
        {
            // Komunikat.
            error.WriteLine(CliApp.Format(CliText.NotAnInput, options.Input, string.Join(", ", inputs)));
            // Błąd.
            return false;
        }

        // Jedna para.
        pairs.Add((options.Input, options.Output));
        // Sukces.
        return true;
    }

    // Wypisuje wynik pary.
    private static bool WriteResult(Diagram diagram, MethodResult result, string label, SolveOptions options, TextWriter output, TextWriter error)
    {
        // Ze szczegółami.
        if (options.Details)
        {
            // Pełne rozwiązanie.
            output.WriteLine(SolutionTextWriter.Write(result.Explanation));
            // Pusta linia.
            output.WriteLine();
        }

        // Brak wyniku.
        if (result.Symbolic is null)
        {
            // Komunikat.
            error.WriteLine($"{label}: {result.Message ?? CliText.Singular}");
            // Błąd.
            return false;
        }

        // Wynik ogólny.
        output.WriteLine($"{label} = {FormatFunction(result.Symbolic, options.Format)}");
        // Wynik po podstawieniu, gdy inny.
        if (result.Substituted is not null && result.Substituted != result.Symbolic)
        {
            // Wypisujemy.
            output.WriteLine($"{label} = {FormatFunction(result.Substituted, options.Format)}   {CliText.AfterSubstitution}");
        }

        // Komunikat, gdy jest.
        if (result.Message is not null)
        {
            // Wypisujemy.
            output.WriteLine($"  {result.Message}");
        }

        // Sukces.
        return true;
    }

    // Liczy wynik wybraną metodą.
    private static MethodResult Compute(Diagram diagram, string input, string outputName, SolveMethod method)
    {
        // Wybór metody.
        switch (method)
        {
            // Równania (podstawianie).
            case SolveMethod.Equations:
                // Z wartościami.
                Solution solution = SubstitutionSolver.Solve(diagram, input, outputName);
                // Bez wartości.
                Solution symbolic = SubstitutionSolver.Solve(WithoutValues(diagram), input, outputName);
                // Wynik.
                return new MethodResult(ToFunction(symbolic.Result), ToFunction(solution.Result), solution.Warnings.FirstOrDefault(), solution);
            // Cramer.
            case SolveMethod.Cramer:
                // Transmitancja.
                RationalFunction? transfer = CramerSolver.Solve(diagram, input, outputName);
                // Opis.
                Solution explanation = CramerExplainer.Explain(diagram, input, outputName);
                // Wynik.
                return new MethodResult(transfer, MasonValueSubstitutor.Substitute(transfer, diagram), explanation.Warnings.FirstOrDefault(), explanation);
            // Przekształcenia schematu.
            case SolveMethod.Reduction:
                // Redukcja.
                ReductionResult reduction = ReductionEngine.Solve(diagram, input, outputName);
                // Kroki.
                Solution steps = ReductionSolution.Build(diagram, input, outputName);
                // Wynik.
                return new MethodResult(reduction.Transfer, MasonValueSubstitutor.Substitute(reduction.Transfer, diagram), steps.Warnings.FirstOrDefault(), steps);
            // Mason (domyślnie).
            default:
                // Mason.
                MasonResult mason = MasonSolver.Solve(diagram, input, outputName);
                // Wynik.
                return new MethodResult(mason.Result, mason.ValueSubstitutedResult, mason.Message, MasonExplainer.Explain(diagram, mason));
        }
    }

    // The substitution method substitutes values while solving; without values it gives the symbolic transfer.
    private static Diagram WithoutValues(Diagram diagram)
    {
        // Kopia schematu.
        Diagram result = diagram;
        // Każdy blok z wartością.
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            // Bez wartości.
            result = result.ReplaceElement(block with { Value = null });
        }

        // Każdy parametr.
        foreach (string name in diagram.Values.Keys.Order(StringComparer.Ordinal))
        {
            // Bez wartości.
            result = result.WithoutValue(name);
        }

        // Schemat.
        return result;
    }

    // Wzór na funkcję wymierną (brak dla tekstu).
    private static RationalFunction? ToFunction(MathNode node)
    {
        // Tekst to nie wzór.
        if (node is MathNode.Text)
        {
            // Brak.
            return null;
        }

        // Zapis tekstowy parsujemy z powrotem.
        ParseResult parsed = ExprParser.Parse(TextFormatter.Format(node));
        // Funkcja albo brak.
        return parsed.IsSuccess ? parsed.Value!.ToRationalFunction() : null;
    }

    /// <summary>Formats a transfer function in the selected format.</summary>
    // Funkcja jako tekst w wybranym formacie.
    public static string FormatFunction(RationalFunction function, OutputFormat format)
    {
        // Wzór.
        MathNode node = DisplayBuilder.FromRational(function);
        // Format.
        return format switch
        {
            // Tekst.
            OutputFormat.Text => TextFormatter.Format(node),
            // LaTeX.
            OutputFormat.Latex => LatexFormatter.Format(node),
            // Unicode.
            _ => UnicodeFormatter.Format(node),
        };
    }
}
