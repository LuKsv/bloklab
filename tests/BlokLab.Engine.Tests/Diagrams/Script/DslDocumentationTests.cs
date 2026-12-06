using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Script;

/// <summary>Every example from docs/DSL.md must load (DSL-008). Positions (`@…`) are tested in DSL-007 (decision D12).</summary>
public sealed class DslDocumentationTests
{
    private static string Documentation => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "DSL.md"));

    [Fact]
    public void Section1Example_LoadsAndMeetsItsExpectations()
    {
        Match example = Regex.Match(Documentation, "## 1\\. Przykład\\s*```\\s*(.*?)```", RegexOptions.Singleline);
        Assert.True(example.Success, "docs/DSL.md §1 must contain a code block.");

        Diagram diagram = BlokScriptParser.Parse(example.Groups[1].Value);

        Assert.Equal("Pętla z zakłóceniem", diagram.Title);
        Assert.Equal(2, diagram.Expectations.Length);
        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            RationalFunction expected = ExprParser.Parse(expectation.Expression).Value!.ToRationalFunction();
            Assert.Equal(expected, MasonSolver.Solve(diagram, expectation.InputName, expectation.OutputName).Result);
        }
    }

    [Theory]
    [InlineData("U -> S1 -> G1 -> +S2 -> G2 -> P1 -> Y")]
    [InlineData("tytuł: dowolny tekst")]
    [InlineData("wejścia: U, Z")]
    [InlineData("wyjścia: Y, E")]
    [InlineData("sumatory: A, B")]
    [InlineData("A -> B -> -S1")]
    [InlineData("G1 = 1/(s+1)")]
    [InlineData("K = 5")]
    [InlineData("oczekiwane Y/U = G1*G2/(1 + G1*G2*H1)")]
    [InlineData("[1/(s+2)]")]
    public void InlineExamples_AreQuotedFromTheDocument(string example) =>
        Assert.Contains(example, Documentation, StringComparison.Ordinal);

    [Theory]
    [InlineData("instrukcje w linii i komentarz (§2)", "wejścia: U; wyjścia: Y # komentarz\nU -> G1 -> Y", "Inp:U Blo:G1 Out:Y")]
    [InlineData("słowa bez polskich znaków (§2)", "wejscia: U\nwyjscia: Y\nwezly: B\nU -> G1 -> B -> Y", "Inp:U Blo:G1 Bra:B Out:Y")]
    [InlineData("słowa po angielsku (§2, §7)", "title: T\ninputs: U\noutputs: Y\nsums: A\nbranches: B\nblocks: C\nU -> A -> C -> B -> Y\nB -> -A\nexpect Y/U = C/(1+C)", "Inp:U Sum:A Blo:C Bra:B Out:Y")]
    [InlineData("wielkość liter w słowach kluczowych (§2)", "WEJŚCIA: U\nWyjścia: Y\nU -> G1 -> Y", "Inp:U Blo:G1 Out:Y")]
    [InlineData("nazwy z indeksami (§3)", "wejścia: U\nwyjścia: Y\nU -> G_c -> K_p -> ω_n -> H12 -> Y", "Inp:U Blo:G_c Blo:K_p Blo:ω_n Blo:H12 Out:Y")]
    [InlineData("jawny rodzaj: blok o nazwie P1 (§3)", "wejścia: U\nwyjścia: Y\nsumatory: A\nwęzły: B\nbloki: P1\nU -> A -> P1 -> B -> Y\nB -> -A", "Inp:U Sum:A Blo:P1 Bra:B Out:Y")]
    [InlineData("strzałka i minus Unicode (§4)", "wejścia: U\nwyjścia: Y\nU → S1 → G1 → P1 → Y\nP1 → H1 → −S1", "Inp:U Sum:S1 Blo:G1 Bra:P1 Out:Y Blo:H1")]
    [InlineData("bloki anonimowe (§5)", "wejścia: U\nwyjścia: Y\nU -> S1 -> [1/(s+2)] -> P1 -> Y\nP1 -> [2] -> -S1", "Inp:U Sum:S1 Blo:G1 Bra:P1 Out:Y Blo:G2")]
    [InlineData("automatyczny węzeł zaczepowy (§5)", "wejścia: U\nwyjścia: Y, E\nU -> S1 -> G1 -> Y\nS1 -> E\nG1 -> -S1", "Inp:U Sum:S1 Bra:P1 Blo:G1 Bra:P2 Out:Y Out:E")]
    [InlineData("wyrażenia (§6)", "wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = 2s·3×(s+1)(s+2)/(s² + s³ + s^-1) − 0,5 + 3/4", "Inp:U Blo:G1 Out:Y")]
    public void LanguageRules_FromTheDocument_Load(string rule, string script, string expectedElements)
    {
        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(script);

        Assert.True(result.Diagram is not null, $"{rule}: {string.Join(" | ", result.Errors.Select(error => error.Message))}");
        Assert.Equal(expectedElements, string.Join(" ", result.Diagram.Elements.Select(element => $"{element.GetType().Name[..3]}:{element.Name}")));
    }

    [Theory]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nU -> G1", "blok G1 ma już sygnał wejściowy (z linii 3). Rozgałęź sygnał węzłem P albo użyj sumatora.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> −G2 -> Y", "można podać tylko przy sumatorze, a G2 jest blokiem.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nY -> G2", "Y jest wyjściem, więc nie może wysyłać sygnału dalej.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> Gp -> Y", "Indeks oddziel podkreśleniem, np. G_p.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = 1/s^0.5", "Wykładnik musi być liczbą całkowitą")]
    [InlineData("wyjścia: Y\nU -> G1 -> Y", "Brak deklaracji „wejścia:”. Dodaj np. „wejścia: U”.")]
    public void ErrorTable_FromSection8_GivesTheDocumentedHint(string script, string expectedMessage)
    {
        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(script);

        Assert.Null(result.Diagram);
        Assert.Contains(result.Errors, error => error.Message.Contains(expectedMessage, StringComparison.Ordinal));
    }
}
