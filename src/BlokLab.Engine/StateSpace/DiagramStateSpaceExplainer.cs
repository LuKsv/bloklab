using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.StateSpace;

/// <summary>
/// Explains the state equations of a block diagram: the state variables of every block, the connections between the blocks,
/// and the resulting matrices A, B, C, D. The transfer function of the equations is checked against Mason's formula.
/// </summary>
public static class DiagramStateSpaceExplainer
{
    /// <summary>The solution for the pair <paramref name="inputName"/> → <paramref name="outputName"/>.</summary>
    /// <exception cref="ArgumentException">The model cannot be built (see <see cref="DiagramStateSpace.Of"/>).</exception>
    public static Solution Explain(Diagram diagram, string inputName, string outputName)
    {
        DiagramStateSpace built = DiagramStateSpace.Of(diagram, inputName, outputName);
        StateSpaceModel model = built.Model;
        List<SolutionStep> steps = [];

        List<MathNode> blockFormulas = [];
        foreach (StateBlock block in built.Blocks)
        {
            MathNode transfer = MathNode.EquationOf(new MathNode.Text($"{block.Name}(s)"), DisplayBuilder.FromRational(block.Transfer));
            blockFormulas.Add(transfer);
            blockFormulas.Add(new MathNode.Text(block.Order == 0
                ? $"{block.Name} jest samym wzmocnieniem: nie ma zmiennych stanu, wyjście to {TextFormatter.Format(DisplayBuilder.FromRational(block.Transfer))}·wejście."
                : $"{block.Name}: rząd {block.Order}, zmienne stanu x{block.FirstState + 1}{(block.Order > 1 ? $"…x{block.FirstState + block.Order}" : string.Empty)} (postać sterowalna: wejście bloku napędza ostatni stan)."));
        }

        steps.Add(new SolutionStep(steps.Count + 1, "Zmienne stanu bloków", "ss.diagram.blocks",
            new RichTextBuilder().AddText($"Każdy człon dynamiczny zapisujemy w postaci kanonicznej (jak całkujący łańcuch 1/s). Razem układ ma {model.Order} zmiennych stanu: x₁ … x{Sub(model.Order)}.").Build(),
            blockFormulas));

        steps.Add(new SolutionStep(steps.Count + 1, "Połączenia", "ss.diagram.connections",
            new RichTextBuilder().AddText($"Sumatory i węzły to zwykłe zależności liniowe między sygnałami. u(·) to wejście bloku, y(·) jego wyjście; wejście całego układu to {inputName}, a wyjście {outputName}.").Build(),
            [.. built.Connections.Select(line => (MathNode)new MathNode.Text(line))]));

        steps.Add(new SolutionStep(steps.Count + 1, "Macierze A, B, C, D", "ss.diagram.matrices",
            new RichTextBuilder().AddText("Podstawiamy połączenia do równań bloków i porządkujemy do postaci ẋ = A·x + B·u, y = C·x + D·u.").Build(),
            [Named("A", model.A), Named("B", model.B), Named("C", model.C), Named("D", model.D)]));

        Solution inner = StateSpaceExplainer.Explain(model);
        RationalFunction fromState = model.Transfer()[0, 0];
        List<string> warnings = [.. inner.Warnings];
        List<string> verified = [.. inner.VerifiedBy];
        MasonResult mason = MasonSolver.Solve(diagram, inputName, outputName);
        RationalFunction? reference = MasonValueSubstitutor.Substitute(mason.Result, diagram);
        if (reference is not null)
        {
            if (reference.Equals(fromState))
            {
                verified.Add("zgodność z wzorem Masona dla schematu");
            }
            else
            {
                warnings.Add("Transmitancja z równań stanu różni się od wyniku wzoru Masona. To błąd programu: zgłoś go razem ze schematem.");
            }
        }

        steps.Add(new SolutionStep(steps.Count + 1, "Transmitancja z równań stanu", "ss.diagram.transfer",
            new RichTextBuilder().AddText("Z macierzy liczymy G(s) = C·(sI − A)⁻¹·B + D i porównujemy z wynikiem wzoru Masona.").Build(),
            [inner.Result]));

        return new Solution($"Równania stanu schematu: {inputName} → {outputName}", "Zmienne stanu na wyjściach członów", steps, inner.Result, warnings, verified);
    }

    private static string Sub(int number) => string.Concat(number.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => (char)('₀' + (digit - '0'))));

    private static MathNode Named(string name, RationalMatrix matrix) =>
        MathNode.EquationOf(new MathNode.Text(name), new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c])))))));
}
