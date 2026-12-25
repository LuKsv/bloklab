// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds a solution explanation for a transfer calculated with Cramer's rule.</summary>
// Rozwiązanie wzorami Cramera krok po kroku; klasa statyczna.
public static class CramerExplainer
{
    // Największa macierz pokazywana w krokach.
    private const int MaximumDisplayedSize = 6;

    /// <summary>Explains the Cramer calculation, showing matrices only when the system has at most six signals.</summary>
    /// <param name="diagram">Diagram being solved.</param>
    /// <param name="inputName">Selected input; other inputs are set to zero.</param>
    /// <param name="outputName">Selected output signal.</param>
    /// <returns>A solution with the Cramer formula and reduced transfer.</returns>
    // Rozwiązanie z krokami.
    public static Solution Explain(Diagram diagram, string inputName, string outputName)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Równania.
        SignalEquations equations = SignalEquations.Build(diagram);
        // Układ.
        SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, inputName);
        // Numer wyjścia.
        int outputIndex = system.Unknowns.IndexOf(outputName);
        // Brak…
        if (outputIndex < 0)
        {
            // …błąd programu.
            throw new ArgumentException($"Output signal '{outputName}' does not occur in the equation system.", nameof(outputName));
        }

        // Transmitancja.
        RationalFunction? transfer = CramerSolver.Solve(diagram, inputName, outputName);
        // Tytuł.
        string title = string.IsNullOrWhiteSpace(diagram.Title) ? $"Transmitancja {outputName}/{inputName}" : diagram.Title;
        // Kroki.
        List<SolutionStep> steps = [];
        // Mała macierz…
        if (system.Unknowns.Length <= MaximumDisplayedSize)
        {
            // …krok z macierzami.
            steps.Add(ExplainCramerStep(system, outputIndex, inputName, outputName));
        }

        // Osobliwy…
        if (transfer is null)
        {
            // …komunikat…
            const string SingularMessage = "Układ jest osobliwy: wyznacznik macierzy współczynników jest równy zero, więc nie można wyznaczyć transmitancji.";
            // …krok…
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "cramer.singular", new RichTextBuilder().AddText(SingularMessage).Build()));
            // …rozwiązanie.
            return new Solution(title, "Wzory Cramera", steps, new MathNode.Text("Układ osobliwy"), [SingularMessage]);
        }

        // Z wartościami.
        RationalFunction? substituted = MasonValueSubstitutor.Substitute(transfer, diagram);
        // Osobliwy po podstawieniu…
        if (substituted is null)
        {
            // …krok…
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "cramer.singular", new RichTextBuilder().AddText(MasonValueSubstitutor.SingularAfterSubstitutionMessage).Build()));
            // …rozwiązanie.
            return new Solution(title, "Wzory Cramera", steps, new MathNode.Text("Układ osobliwy"), [MasonValueSubstitutor.SingularAfterSubstitutionMessage]);
        }

        // Z wartościami.
        RationalFunction withValues = substituted;
        // Wejście.
        MathNode input = SignalEquationDisplayBuilder.SignalNode(inputName);
        // Wyjście.
        MathNode output = SignalEquationDisplayBuilder.SignalNode(outputName);
        // Y/U.
        MathNode ratio = new MathNode.Fraction(output, input);
        // Wzory wyniku.
        List<MathNode> resultFormulas = [MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer))];
        // Wartości coś zmieniły…
        if (withValues != transfer)
        {
            // …dopisujemy.
            resultFormulas.Add(MathNode.EquationOf(ratio, DisplayBuilder.FromRational(withValues)));
        }

        // Opis.
        string text = withValues == transfer ? "Otrzymujemy transmitancję." : "Otrzymujemy transmitancję i podstawiamy przypisane wartości bloków.";
        // Krok.
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "cramer.result", new RichTextBuilder().AddText(text).Build(), resultFormulas));
        // Ostrzeżenia.
        string[] warnings = transfer.IsZero ? [$"Sygnał {inputName} nie wpływa na {outputName}, więc transmitancja wynosi 0."] : [];
        // Rozwiązanie.
        return new Solution(title, "Wzory Cramera", steps, DisplayBuilder.FromRational(withValues), warnings);
    }

    // Krok z macierzami.
    private static SolutionStep ExplainCramerStep(SignalEquationSystem system, int outputIndex, string inputName, string outputName)
    {
        // M.
        MathNode.Symbol matrixName = new("M");
        // b.
        MathNode.Symbol inputVectorName = new("b");
        // x.
        MathNode.Symbol unknownVectorName = new("x");
        // Wejście.
        MathNode input = SignalEquationDisplayBuilder.SignalNode(inputName);
        // Wyjście.
        MathNode output = SignalEquationDisplayBuilder.SignalNode(outputName);
        // M z indeksem wyjścia.
        MathNode.Symbol replacedMatrixName = new("M", outputName);
        // Macierz.
        MathNode.Matrix matrix = ToMatrix(system.Matrix);
        // Wektor b.
        MathNode.Matrix inputVector = ToVector(system.InputVector);
        // Macierz z zastąpioną kolumną.
        MathNode.Matrix replacedMatrix = ToReplacedColumnMatrix(system, outputIndex);
        // Wektor niewiadomych.
        MathNode.Matrix unknownVector = new(new ValueList<ValueList<MathNode>>(
            system.Unknowns.Select(name => new ValueList<MathNode>([SignalEquationDisplayBuilder.SignalNode(name)]))));
        // Y/U.
        MathNode ratio = new MathNode.Fraction(output, input);
        // det(M_Y)/det(M).
        MathNode determinantRatio = new MathNode.Fraction(
            Determinant(replacedMatrixName),
            Determinant(matrixName));
        // M·x = b·U.
        MathNode matrixEquation = MathNode.EquationOf(
            MathNode.ProductOf(matrixName, unknownVector),
            MathNode.ProductOf(inputVectorName, input));
        // Wzór Cramera.
        MathNode cramerEquation = MathNode.EquationOf(ratio, determinantRatio);
        // Wzory.
        MathNode[] formulas =
        [
            MathNode.EquationOf(matrixName, matrix),
            MathNode.EquationOf(inputVectorName, inputVector),
            matrixEquation,
            MathNode.EquationOf(replacedMatrixName, replacedMatrix),
            cramerEquation,
        ];
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Zapisujemy układ w postaci macierzowej i zastępujemy kolumnę macierzy M odpowiadającą wyjściu wektorem b.")
            .Build();
        // Krok.
        return new SolutionStep(1, "Wzory Cramera", "cramer.matrix", body, formulas);
    }

    // Macierz jako wzór.
    private static MathNode.Matrix ToMatrix(ImmutableArray<ImmutableArray<Polynomial>> matrix) =>
        new(new ValueList<ValueList<MathNode>>(matrix.Select(row => new ValueList<MathNode>(row.Select(DisplayBuilder.FromPolynomial)))));

    // Wektor jako wzór.
    private static MathNode.Matrix ToVector(ImmutableArray<Polynomial> vector) =>
        new(new ValueList<ValueList<MathNode>>(vector.Select(value => new ValueList<MathNode>([DisplayBuilder.FromPolynomial(value)]))));

    // Macierz z zastąpioną kolumną.
    private static MathNode.Matrix ToReplacedColumnMatrix(SignalEquationSystem system, int replacedColumn) =>
        new(new ValueList<ValueList<MathNode>>(system.Matrix.Select((row, rowIndex) => new ValueList<MathNode>(row.Select((value, column) =>
            DisplayBuilder.FromPolynomial(column == replacedColumn ? system.InputVector[rowIndex] : value))))));

    // det(…).
    private static MathNode Determinant(MathNode node) => MathNode.RowOf(new MathNode.Text("det"), new MathNode.Group(node));
}
