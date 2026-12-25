// Biblioteki: algebra, wzory, schemat, Mason i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>
/// Explains the state equations of a block diagram: the state variables of every block, the connections between the blocks,
/// and the resulting matrices A, B, C, D. The transfer function of the equations is checked against Mason's formula.
/// </summary>
// Tłumaczy równania stanu schematu krok po kroku.
public static class DiagramStateSpaceExplainer
{
    /// <summary>The solution for the pair <paramref name="inputName"/> → <paramref name="outputName"/>.</summary>
    /// <exception cref="ArgumentException">The model cannot be built (see <see cref="DiagramStateSpace.Of"/>).</exception>
    // Rozwiązanie.
    public static Solution Explain(Diagram diagram, string inputName, string outputName)
    {
        // Równania stanu schematu.
        DiagramStateSpace built = DiagramStateSpace.Of(diagram, inputName, outputName);
        // Model.
        StateSpaceModel model = built.Model;
        // Kroki.
        List<SolutionStep> steps = [];

        // Wzory bloków.
        List<MathNode> blockFormulas = [];
        // Każdy blok.
        foreach (StateBlock block in built.Blocks)
        {
            // Transmitancja bloku.
            MathNode transfer = MathNode.EquationOf(new MathNode.Text($"{block.Name}(s)"), DisplayBuilder.FromRational(block.Transfer));
            // Dodajemy.
            blockFormulas.Add(transfer);
            // Opis stanów.
            blockFormulas.Add(new MathNode.Text(block.Order == 0
                ? $"{block.Name} jest samym wzmocnieniem: nie ma zmiennych stanu, wyjście to {TextFormatter.Format(DisplayBuilder.FromRational(block.Transfer))}·wejście."
                : $"{block.Name}: rząd {block.Order}, zmienne stanu x{block.FirstState + 1}{(block.Order > 1 ? $"…x{block.FirstState + block.Order}" : string.Empty)} (postać sterowalna: wejście bloku napędza ostatni stan)."));
        }

        // Krok: zmienne stanu bloków.
        steps.Add(new SolutionStep(steps.Count + 1, "Zmienne stanu bloków", "ss.diagram.blocks",
            new RichTextBuilder().AddText($"Każdy człon dynamiczny zapisujemy w postaci kanonicznej (jak całkujący łańcuch 1/s). Razem układ ma {model.Order} zmiennych stanu: x₁ … x{Sub(model.Order)}.").Build(),
            blockFormulas));

        // Krok: połączenia.
        steps.Add(new SolutionStep(steps.Count + 1, "Połączenia", "ss.diagram.connections",
            new RichTextBuilder().AddText($"Sumatory i węzły to zwykłe zależności liniowe między sygnałami. u(·) to wejście bloku, y(·) jego wyjście; wejście całego układu to {inputName}, a wyjście {outputName}.").Build(),
            [.. built.Connections.Select(line => (MathNode)new MathNode.Text(line))]));

        // Krok: macierze.
        steps.Add(new SolutionStep(steps.Count + 1, "Macierze A, B, C, D", "ss.diagram.matrices",
            new RichTextBuilder().AddText("Podstawiamy połączenia do równań bloków i porządkujemy do postaci ẋ = A·x + B·u, y = C·x + D·u.").Build(),
            [Named("A", model.A), Named("B", model.B), Named("C", model.C), Named("D", model.D)]));

        // Transmitancja z modelu.
        Solution inner = StateSpaceExplainer.Explain(model);
        // Transmitancja z równań stanu.
        RationalFunction fromState = model.Transfer()[0, 0];
        // Ostrzeżenia.
        List<string> warnings = [.. inner.Warnings];
        // Co sprawdzone.
        List<string> verified = [.. inner.VerifiedBy];
        // Mason dla porównania.
        MasonResult mason = MasonSolver.Solve(diagram, inputName, outputName);
        // Mason z wartościami.
        RationalFunction? reference = MasonValueSubstitutor.Substitute(mason.Result, diagram);
        // Gdy jest.
        if (reference is not null)
        {
            // Zgodne.
            if (reference.Equals(fromState))
            {
                // Zapisujemy.
                verified.Add("zgodność z wzorem Masona dla schematu");
            }
            // Inaczej.
            else
            {
                // Ostrzeżenie.
                warnings.Add("Transmitancja z równań stanu różni się od wyniku wzoru Masona. To błąd programu: zgłoś go razem ze schematem.");
            }
        }

        // Krok: transmitancja.
        steps.Add(new SolutionStep(steps.Count + 1, "Transmitancja z równań stanu", "ss.diagram.transfer",
            new RichTextBuilder().AddText("Z macierzy liczymy G(s) = C·(sI − A)⁻¹·B + D i porównujemy z wynikiem wzoru Masona.").Build(),
            [inner.Result]));

        // Rozwiązanie.
        return new Solution($"Równania stanu schematu: {inputName} → {outputName}", "Zmienne stanu na wyjściach członów", steps, inner.Result, warnings, verified);
    }

    // Indeks dolny cyframi Unicode.
    private static string Sub(int number) => string.Concat(number.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => (char)('₀' + (digit - '0'))));

    // Macierz z nazwą jako równanie.
    private static MathNode Named(string name, RationalMatrix matrix) =>
        MathNode.EquationOf(new MathNode.Text(name), new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c])))))));
}
