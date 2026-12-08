using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds a solution explanation for a transfer calculated with Cramer's rule.</summary>
public static class CramerExplainer
{
    private const int MaximumDisplayedSize = 6;

    /// <summary>Explains the Cramer calculation, showing matrices only when the system has at most six signals.</summary>
    /// <param name="diagram">Diagram being solved.</param>
    /// <param name="inputName">Selected input; other inputs are set to zero.</param>
    /// <param name="outputName">Selected output signal.</param>
    /// <returns>A solution with the Cramer formula and reduced transfer.</returns>
    public static Solution Explain(Diagram diagram, string inputName, string outputName)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        SignalEquations equations = SignalEquations.Build(diagram);
        SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, inputName);
        int outputIndex = system.Unknowns.IndexOf(outputName);
        if (outputIndex < 0)
        {
            throw new ArgumentException($"Output signal '{outputName}' does not occur in the equation system.", nameof(outputName));
        }

        RationalFunction? transfer = CramerSolver.Solve(diagram, inputName, outputName);
        string title = string.IsNullOrWhiteSpace(diagram.Title) ? $"Transmitancja {outputName}/{inputName}" : diagram.Title;
        List<SolutionStep> steps = [];
        if (system.Unknowns.Length <= MaximumDisplayedSize)
        {
            steps.Add(ExplainCramerStep(system, outputIndex, inputName, outputName));
        }

        if (transfer is null)
        {
            const string SingularMessage = "Układ jest osobliwy: wyznacznik macierzy współczynników jest równy zero, więc nie można wyznaczyć transmitancji.";
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "cramer.singular", new RichTextBuilder().AddText(SingularMessage).Build()));
            return new Solution(title, "Wzory Cramera", steps, new MathNode.Text("Układ osobliwy"), [SingularMessage]);
        }

        RationalFunction? substituted = MasonValueSubstitutor.Substitute(transfer, diagram);
        if (substituted is null)
        {
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "cramer.singular", new RichTextBuilder().AddText(MasonValueSubstitutor.SingularAfterSubstitutionMessage).Build()));
            return new Solution(title, "Wzory Cramera", steps, new MathNode.Text("Układ osobliwy"), [MasonValueSubstitutor.SingularAfterSubstitutionMessage]);
        }

        RationalFunction withValues = substituted;
        MathNode input = SignalEquationDisplayBuilder.SignalNode(inputName);
        MathNode output = SignalEquationDisplayBuilder.SignalNode(outputName);
        MathNode ratio = new MathNode.Fraction(output, input);
        List<MathNode> resultFormulas = [MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer))];
        if (withValues != transfer)
        {
            resultFormulas.Add(MathNode.EquationOf(ratio, DisplayBuilder.FromRational(withValues)));
        }

        string text = withValues == transfer ? "Otrzymujemy transmitancję." : "Otrzymujemy transmitancję i podstawiamy przypisane wartości bloków.";
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "cramer.result", new RichTextBuilder().AddText(text).Build(), resultFormulas));
        string[] warnings = transfer.IsZero ? [$"Sygnał {inputName} nie wpływa na {outputName}, więc transmitancja wynosi 0."] : [];
        return new Solution(title, "Wzory Cramera", steps, DisplayBuilder.FromRational(withValues), warnings);
    }

    private static SolutionStep ExplainCramerStep(SignalEquationSystem system, int outputIndex, string inputName, string outputName)
    {
        MathNode.Symbol matrixName = new("M");
        MathNode.Symbol inputVectorName = new("b");
        MathNode.Symbol unknownVectorName = new("x");
        MathNode input = SignalEquationDisplayBuilder.SignalNode(inputName);
        MathNode output = SignalEquationDisplayBuilder.SignalNode(outputName);
        MathNode.Symbol replacedMatrixName = new("M", outputName);
        MathNode.Matrix matrix = ToMatrix(system.Matrix);
        MathNode.Matrix inputVector = ToVector(system.InputVector);
        MathNode.Matrix replacedMatrix = ToReplacedColumnMatrix(system, outputIndex);
        MathNode.Matrix unknownVector = new(new ValueList<ValueList<MathNode>>(
            system.Unknowns.Select(name => new ValueList<MathNode>([SignalEquationDisplayBuilder.SignalNode(name)]))));
        MathNode ratio = new MathNode.Fraction(output, input);
        MathNode determinantRatio = new MathNode.Fraction(
            Determinant(replacedMatrixName),
            Determinant(matrixName));
        MathNode matrixEquation = MathNode.EquationOf(
            MathNode.ProductOf(matrixName, unknownVector),
            MathNode.ProductOf(inputVectorName, input));
        MathNode cramerEquation = MathNode.EquationOf(ratio, determinantRatio);
        MathNode[] formulas =
        [
            MathNode.EquationOf(matrixName, matrix),
            MathNode.EquationOf(inputVectorName, inputVector),
            matrixEquation,
            MathNode.EquationOf(replacedMatrixName, replacedMatrix),
            cramerEquation,
        ];
        RichText body = new RichTextBuilder()
            .AddText("Zapisujemy układ w postaci macierzowej i zastępujemy kolumnę macierzy M odpowiadającą wyjściu wektorem b.")
            .Build();
        return new SolutionStep(1, "Wzory Cramera", "cramer.matrix", body, formulas);
    }

    private static MathNode.Matrix ToMatrix(ImmutableArray<ImmutableArray<Polynomial>> matrix) =>
        new(new ValueList<ValueList<MathNode>>(matrix.Select(row => new ValueList<MathNode>(row.Select(DisplayBuilder.FromPolynomial)))));

    private static MathNode.Matrix ToVector(ImmutableArray<Polynomial> vector) =>
        new(new ValueList<ValueList<MathNode>>(vector.Select(value => new ValueList<MathNode>([DisplayBuilder.FromPolynomial(value)]))));

    private static MathNode.Matrix ToReplacedColumnMatrix(SignalEquationSystem system, int replacedColumn) =>
        new(new ValueList<ValueList<MathNode>>(system.Matrix.Select((row, rowIndex) => new ValueList<MathNode>(row.Select((value, column) =>
            DisplayBuilder.FromPolynomial(column == replacedColumn ? system.InputVector[rowIndex] : value))))));

    private static MathNode Determinant(MathNode node) => MathNode.RowOf(new MathNode.Text("det"), new MathNode.Group(node));
}
