using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds a step-by-step solution by eliminating intermediate signals (docs/MATH.md §5).</summary>
public static class SubstitutionSolver
{
    private const string Method = "Metoda podstawiania";
    private const string SingularMessage = "Układ jest osobliwy: równania nie mają jednoznacznego rozwiązania, więc nie można wyznaczyć transmitancji.";

    /// <summary>Solves one input-to-output transfer and explains each signal substitution.</summary>
    /// <param name="diagram">Diagram being solved.</param>
    /// <param name="inputName">Selected input; other inputs are set to zero.</param>
    /// <param name="outputName">Selected output signal.</param>
    /// <returns>An immutable solution with substitution steps and the final transfer.</returns>
    /// <exception cref="ArgumentException">The selected input or output is not part of the equation system.</exception>
    public static Solution Solve(Diagram diagram, string inputName, string outputName)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputName);
        if (diagram.FindByName(inputName) is not InputElement)
        {
            throw new ArgumentException($"'{inputName}' is not an input of the diagram.", nameof(inputName));
        }

        SignalEquations equations = SignalEquations.Build(diagram);
        SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, inputName);
        int output = system.Unknowns.IndexOf(outputName);
        if (output < 0)
        {
            throw new ArgumentException($"Output signal '{outputName}' does not occur in the equation system.", nameof(outputName));
        }

        string title = string.IsNullOrWhiteSpace(diagram.Title) ? $"Transmitancja {outputName}/{inputName}" : diagram.Title;
        int[] relevant = FindRelevantSignals(system, output);
        ImmutableDictionary<int, SignalEquation> shown = relevant.ToImmutableDictionary(
            index => index,
            index => WithoutOtherInputs(equations.Equations[index], system));
        List<SolutionStep> steps = [ExplainEquations(diagram, inputName, relevant.Select(index => shown[index]))];

        if (BareissDeterminant.Calculate(system.Matrix).IsZero)
        {
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "substitution.singular", new RichTextBuilder().AddText(SingularMessage).Build()));
            return new Solution(title, Method, steps, new MathNode.Text("Układ osobliwy"), [SingularMessage]);
        }

        Elimination elimination = new(system, relevant);
        List<int> pending = [.. relevant.Where(index => index != output).OrderBy(index => shown[index].Terms.Length).ThenBy(index => index)];
        while (pending.Count > 0)
        {
            (int signal, int row) = elimination.ChoosePivot(pending);
            pending.Remove(signal);
            steps.Add(ExplainSubstitution(steps.Count + 1, equations, elimination, signal, row));
        }

        RationalFunction transfer = elimination.Transfer(output, out MathNode? collected);
        RationalFunction? substituted = MasonValueSubstitutor.Substitute(transfer, diagram);
        if (substituted is null)
        {
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "substitution.singular", new RichTextBuilder().AddText(MasonValueSubstitutor.SingularAfterSubstitutionMessage).Build()));
            return new Solution(title, Method, steps, new MathNode.Text("Układ osobliwy"), [MasonValueSubstitutor.SingularAfterSubstitutionMessage]);
        }

        RationalFunction withValues = substituted;
        steps.Add(ExplainResult(steps.Count + 1, inputName, outputName, transfer, withValues, collected));
        string[] warnings = transfer.IsZero ? [$"Sygnał {inputName} nie wpływa na {outputName}, więc transmitancja wynosi 0."] : [];
        return new Solution(title, Method, steps, DisplayBuilder.FromRational(withValues), warnings);
    }

    // Signals that the output depends on, directly or through other signals; the rest would only add pointless steps.
    private static int[] FindRelevantSignals(SignalEquationSystem system, int output)
    {
        SortedSet<int> found = [output];
        Queue<int> pending = new([output]);
        while (pending.TryDequeue(out int row))
        {
            for (int column = 0; column < system.Unknowns.Length; column++)
            {
                if (!system.Matrix[row][column].IsZero && found.Add(column))
                {
                    pending.Enqueue(column);
                }
            }
        }

        return [.. found];
    }

    private static SignalEquation WithoutOtherInputs(SignalEquation equation, SignalEquationSystem system) => equation with
    {
        Terms = [.. equation.Terms.Where(term => term.SourceName == system.InputName || system.Unknowns.Contains(term.SourceName))],
    };

    private static SolutionStep ExplainEquations(Diagram diagram, string inputName, IEnumerable<SignalEquation> equations)
    {
        RichTextBuilder body = new();
        string[] zeroInputs = [.. diagram.Elements.OfType<InputElement>().Where(input => input.Name != inputName).Select(input => $"{input.Name} = 0")];
        if (zeroInputs.Length > 0)
        {
            body.AddText($"Przyjmujemy {string.Join(", ", zeroInputs)}. ");
        }

        body.AddText("Zapisujemy równania sygnałów.");
        IEnumerable<MathNode> formulas = equations.Select(equation => equation.Terms.IsEmpty
            ? MathNode.EquationOf(SignalEquationDisplayBuilder.SignalNode(equation.Name), new MathNode.Number(0))
            : SignalEquationDisplayBuilder.Build(equation));
        return new SolutionStep(1, "Równania sygnałów", "substitution.equations", body.Build(), formulas);
    }

    private static SolutionStep ExplainSubstitution(int number, SignalEquations equations, Elimination elimination, int signal, int row)
    {
        SignalEquation solved = equations.Equations[signal];
        bool onBothSides = elimination.HasOwnTerm(signal, row);
        ImmutableArray<int> changed = elimination.Substitute(signal, row);
        RichTextBuilder body = new();
        body.AddText(row == signal ? "Wyznaczamy " : $"Z równania sygnału {equations.Equations[row].Name} wyznaczamy ")
            .AddReference(solved.ElementId, solved.Name);
        if (onBothSides)
        {
            body.AddText(" (występuje po obu stronach równania)");
        }

        body.AddText(changed.Length == 1 ? ", podstawiamy do równania sygnału " : ", podstawiamy do równań sygnałów ");
        for (int index = 0; index < changed.Length; index++)
        {
            SignalEquation target = equations.Equations[changed[index]];
            body.AddText(index == 0 ? "" : ", ").AddReference(target.ElementId, target.Name);
        }

        body.AddText(" i upraszczamy.");
        return new SolutionStep(
            number,
            $"Podstawienie {solved.Name}",
            "substitution.eliminate",
            body.Build(),
            [elimination.SolvedEquation(signal, row), .. changed.Select(elimination.RemainingEquation)]);
    }

    private static SolutionStep ExplainResult(
        int number,
        string inputName,
        string outputName,
        RationalFunction transfer,
        RationalFunction withValues,
        MathNode? collected)
    {
        MathNode input = SignalEquationDisplayBuilder.SignalNode(inputName);
        MathNode output = SignalEquationDisplayBuilder.SignalNode(outputName);
        MathNode ratio = new MathNode.Fraction(output, input);
        List<MathNode> formulas = [];
        if (collected is not null)
        {
            formulas.Add(collected);
        }

        formulas.Add(MathNode.EquationOf(output, Elimination.Combine([(transfer, input)])));
        formulas.Add(MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer)));
        string text = collected is null
            ? $"Sygnał {outputName} zależy już tylko od {inputName}."
            : $"Przenosimy wyrazy z {outputName} na lewą stronę i wyznaczamy {outputName}.";
        if (withValues != transfer)
        {
            text += " Na końcu podstawiamy wartości bloków.";
            formulas.Add(MathNode.EquationOf(ratio, DisplayBuilder.FromRational(withValues)));
        }

        return new SolutionStep(number, "Wynik", "substitution.result", new RichTextBuilder().AddText(text).Build(), formulas);
    }

    // Working copy of M·x = b·u. Row i starts as the equation of signal i; a used row defines an eliminated signal.
    private sealed class Elimination
    {
        private readonly RationalFunction[][] _matrix;
        private readonly RationalFunction[] _inputGains;
        private readonly SignalEquationSystem _system;
        private readonly SortedSet<int> _rows;
        private readonly HashSet<int> _eliminated = [];

        public Elimination(SignalEquationSystem system, IEnumerable<int> rows)
        {
            _system = system;
            _rows = [.. rows];
            _matrix = [.. system.Matrix.Select(row => row.Select(RationalFunction.FromPolynomial).ToArray())];
            _inputGains = [.. system.InputVector.Select(RationalFunction.FromPolynomial)];
        }

        // Prefers the equation of the signal itself, as in a notebook. Another equation is needed only when the signal
        // cancels out of its own (a unit positive loop). The system is nonsingular, so a pivot always exists.
        public (int Signal, int Row) ChoosePivot(IReadOnlyList<int> signals)
        {
            foreach (int signal in signals)
            {
                if (_rows.Contains(signal) && !_matrix[signal][signal].IsZero)
                {
                    return (signal, signal);
                }
            }

            return (signals[0], _rows.First(row => !_matrix[row][signals[0]].IsZero));
        }

        public bool HasOwnTerm(int signal, int row) => row == signal && _matrix[row][signal] != RationalFunction.One;

        // Solves the row for the signal and removes the signal from the remaining rows; returns the changed rows.
        public ImmutableArray<int> Substitute(int signal, int row)
        {
            RationalFunction pivot = _matrix[row][signal];
            _matrix[row] = [.. _matrix[row].Select(value => value / pivot)];
            _inputGains[row] /= pivot;
            _rows.Remove(row);
            _eliminated.Add(signal);
            ImmutableArray<int> changed = [.. _rows.Where(target => !_matrix[target][signal].IsZero)];
            foreach (int target in changed)
            {
                RationalFunction factor = _matrix[target][signal];
                _matrix[target] = [.. _matrix[target].Select((value, column) => value - (factor * _matrix[row][column]))];
                _inputGains[target] -= factor * _inputGains[row];
            }

            return changed;
        }

        public MathNode SolvedEquation(int signal, int row) => Equation(row, signal);

        public MathNode RemainingEquation(int row) => Equation(row, _eliminated.Contains(row) ? null : row);

        // The last row reads d·Y = b·U; that equation is worth showing only when Y was on both sides.
        public RationalFunction Transfer(int output, out MathNode? collected)
        {
            int row = _rows.Single();
            RationalFunction coefficient = _matrix[row][output];
            collected = coefficient == RationalFunction.One
                ? null
                : MathNode.EquationOf(Combine([(coefficient, Signal(output))]), Combine([(_inputGains[row], InputNode)]));
            return _inputGains[row] / coefficient;
        }

        public static MathNode Combine(IEnumerable<(RationalFunction Gain, MathNode Signal)> parts)
        {
            List<MathNode.SumTerm> terms = [];
            foreach ((RationalFunction gain, MathNode signal) in parts.Where(part => !part.Gain.IsZero))
            {
                bool negative = gain.Numerator.Terms.All(term => term.Coefficient.Sign < 0);
                terms.Add(new MathNode.SumTerm(negative, Multiply(negative ? -gain : gain, signal)));
            }

            return terms switch
            {
                [] => new MathNode.Number(0),
                [{ Negative: false } single] => single.Node,
                _ => MathNode.SumOf(terms),
            };
        }

        private MathNode InputNode => SignalEquationDisplayBuilder.SignalNode(_system.InputName);

        private MathNode Signal(int index) => SignalEquationDisplayBuilder.SignalNode(_system.Unknowns[index]);

        // Row as "left = the rest"; without a left signal the row is written as "0 = …".
        private MathNode Equation(int row, int? left)
        {
            IEnumerable<(RationalFunction, MathNode)> signals = Enumerable.Range(0, _system.Unknowns.Length)
                .Select(column => ((column == left ? RationalFunction.One : RationalFunction.Zero) - _matrix[row][column], Signal(column)));
            return MathNode.EquationOf(
                left is int index ? Signal(index) : new MathNode.Number(0),
                Combine(signals.Prepend((_inputGains[row], InputNode))));
        }

        private static MathNode Multiply(RationalFunction gain, MathNode signal)
        {
            if (gain == RationalFunction.One)
            {
                return signal;
            }

            MathNode node = DisplayBuilder.FromRational(gain);
            return node switch
            {
                MathNode.Product product => MathNode.ProductOf([.. product.Factors, signal]),
                MathNode.Sum or MathNode.Fraction => MathNode.ProductOf(new MathNode.Group(node), signal),
                _ => MathNode.ProductOf(node, signal),
            };
        }
    }
}
