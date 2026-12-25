// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds a step-by-step solution by eliminating intermediate signals (docs/MATH.md §5).</summary>
// Rozwiązanie metodą podstawiania (jak w zeszycie); klasa statyczna.
public static class SubstitutionSolver
{
    // Nazwa metody.
    private const string Method = "Metoda podstawiania";
    private const string SingularMessage = "Układ jest osobliwy: równania nie mają jednoznacznego rozwiązania, więc nie można wyznaczyć transmitancji.";

    /// <summary>Solves one input-to-output transfer and explains each signal substitution.</summary>
    /// <param name="diagram">Diagram being solved.</param>
    /// <param name="inputName">Selected input; other inputs are set to zero.</param>
    /// <param name="outputName">Selected output signal.</param>
    /// <returns>An immutable solution with substitution steps and the final transfer.</returns>
    /// <exception cref="ArgumentException">The selected input or output is not part of the equation system.</exception>
    // Rozwiązuje schemat dla pary wejście–wyjście.
    public static Solution Solve(Diagram diagram, string inputName, string outputName)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wejście niepuste.
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        // Wyjście niepuste.
        ArgumentException.ThrowIfNullOrWhiteSpace(outputName);
        // Wejście nie jest wejściem…
        if (diagram.FindByName(inputName) is not InputElement)
        {
            // …błąd.
            throw new ArgumentException($"'{inputName}' is not an input of the diagram.", nameof(inputName));
        }

        // Równania.
        SignalEquations equations = SignalEquations.Build(diagram);
        // Układ.
        SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, inputName);
        // Numer wyjścia.
        int output = system.Unknowns.IndexOf(outputName);
        // Brak…
        if (output < 0)
        {
            // …błąd.
            throw new ArgumentException($"Output signal '{outputName}' does not occur in the equation system.", nameof(outputName));
        }

        // Tytuł.
        string title = string.IsNullOrWhiteSpace(diagram.Title) ? $"Transmitancja {outputName}/{inputName}" : diagram.Title;
        // Potrzebne sygnały.
        int[] relevant = FindRelevantSignals(system, output);
        // Pokazywane równania (bez innych wejść).
        ImmutableDictionary<int, SignalEquation> shown = relevant.ToImmutableDictionary(
            index => index,
            index => WithoutOtherInputs(equations.Equations[index], system));
        // Krok 1: równania.
        List<SolutionStep> steps = [ExplainEquations(diagram, inputName, relevant.Select(index => shown[index]))];

        // Układ osobliwy…
        if (BareissDeterminant.Calculate(system.Matrix).IsZero)
        {
            // …krok…
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "substitution.singular", new RichTextBuilder().AddText(SingularMessage).Build()));
            // …rozwiązanie.
            return new Solution(title, Method, steps, new MathNode.Text("Układ osobliwy"), [SingularMessage]);
        }

        // Eliminacja.
        Elimination elimination = new(system, relevant);
        // Do wyeliminowania: od najkrótszych równań.
        List<int> pending = [.. relevant.Where(index => index != output).OrderBy(index => shown[index].Terms.Length).ThenBy(index => index)];
        // Dopóki są…
        while (pending.Count > 0)
        {
            // …wybór sygnału i wiersza…
            (int signal, int row) = elimination.ChoosePivot(pending);
            // …usuwamy z listy…
            pending.Remove(signal);
            // …krok podstawienia.
            steps.Add(ExplainSubstitution(steps.Count + 1, equations, elimination, signal, row));
        }

        // Transmitancja.
        RationalFunction transfer = elimination.Transfer(output, out MathNode? collected);
        // Z wartościami.
        RationalFunction? substituted = MasonValueSubstitutor.Substitute(transfer, diagram);
        // Osobliwy po podstawieniu…
        if (substituted is null)
        {
            // …krok…
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "substitution.singular", new RichTextBuilder().AddText(MasonValueSubstitutor.SingularAfterSubstitutionMessage).Build()));
            // …rozwiązanie.
            return new Solution(title, Method, steps, new MathNode.Text("Układ osobliwy"), [MasonValueSubstitutor.SingularAfterSubstitutionMessage]);
        }

        // Z wartościami.
        RationalFunction withValues = substituted;
        // Krok wyniku.
        steps.Add(ExplainResult(steps.Count + 1, inputName, outputName, transfer, withValues, collected));
        // Ostrzeżenie, gdy wynik 0.
        string[] warnings = transfer.IsZero ? [$"Sygnał {inputName} nie wpływa na {outputName}, więc transmitancja wynosi 0."] : [];
        // Rozwiązanie.
        return new Solution(title, Method, steps, DisplayBuilder.FromRational(withValues), warnings);
    }

    // Signals that the output depends on, directly or through other signals; the rest would only add pointless steps.
    private static int[] FindRelevantSignals(SignalEquationSystem system, int output)
    {
        // Znalezione.
        SortedSet<int> found = [output];
        // Kolejka.
        Queue<int> pending = new([output]);
        // Dopóki są…
        while (pending.TryDequeue(out int row))
        {
            // …dla każdej kolumny…
            for (int column = 0; column < system.Unknowns.Length; column++)
            {
                // …niezerowa i nowa…
                if (!system.Matrix[row][column].IsZero && found.Add(column))
                {
                    // …do kolejki.
                    pending.Enqueue(column);
                }
            }
        }

        // Wynik posortowany.
        return [.. found];
    }

    // Równanie bez składników z innych wejść.
    private static SignalEquation WithoutOtherInputs(SignalEquation equation, SignalEquationSystem system) => equation with
    {
        // Tylko wejście i niewiadome.
        Terms = [.. equation.Terms.Where(term => term.SourceName == system.InputName || system.Unknowns.Contains(term.SourceName))],
    };

    // Krok z równaniami sygnałów.
    private static SolutionStep ExplainEquations(Diagram diagram, string inputName, IEnumerable<SignalEquation> equations)
    {
        // Opis.
        RichTextBuilder body = new();
        // Pozostałe wejścia (zerowe).
        string[] zeroInputs = [.. diagram.Elements.OfType<InputElement>().Where(input => input.Name != inputName).Select(input => $"{input.Name} = 0")];
        // Są…
        if (zeroInputs.Length > 0)
        {
            // …piszemy, że są zerowe.
            body.AddText($"Przyjmujemy {string.Join(", ", zeroInputs)}. ");
        }

        // Opis.
        body.AddText("Zapisujemy równania sygnałów.");
        // Wzory (puste równanie to 0).
        IEnumerable<MathNode> formulas = equations.Select(equation => equation.Terms.IsEmpty
            ? MathNode.EquationOf(SignalEquationDisplayBuilder.SignalNode(equation.Name), new MathNode.Number(0))
            : SignalEquationDisplayBuilder.Build(equation));
        // Krok.
        return new SolutionStep(1, "Równania sygnałów", "substitution.equations", body.Build(), formulas);
    }

    // Krok podstawienia jednego sygnału.
    private static SolutionStep ExplainSubstitution(int number, SignalEquations equations, Elimination elimination, int signal, int row)
    {
        // Wyznaczany sygnał.
        SignalEquation solved = equations.Equations[signal];
        // Czy po obu stronach.
        bool onBothSides = elimination.HasOwnTerm(signal, row);
        // Podstawienie; zmienione wiersze.
        ImmutableArray<int> changed = elimination.Substitute(signal, row);
        // Opis.
        RichTextBuilder body = new();
        // Skąd wyznaczamy…
        body.AddText(row == signal ? "Wyznaczamy " : $"Z równania sygnału {equations.Equations[row].Name} wyznaczamy ")
            .AddReference(solved.ElementId, solved.Name);
        // …po obu stronach…
        if (onBothSides)
        {
            // …dopisek.
            body.AddText(" (występuje po obu stronach równania)");
        }

        // Dokąd podstawiamy…
        body.AddText(changed.Length == 1 ? ", podstawiamy do równania sygnału " : ", podstawiamy do równań sygnałów ");
        // …dla każdego…
        for (int index = 0; index < changed.Length; index++)
        {
            // …równanie…
            SignalEquation target = equations.Equations[changed[index]];
            // …odnośnik.
            body.AddText(index == 0 ? "" : ", ").AddReference(target.ElementId, target.Name);
        }

        // Zakończenie.
        body.AddText(" i upraszczamy.");
        // Krok z równaniami.
        return new SolutionStep(
            number,
            $"Podstawienie {solved.Name}",
            "substitution.eliminate",
            body.Build(),
            [elimination.SolvedEquation(signal, row), .. changed.Select(elimination.RemainingEquation)]);
    }

    // Krok z wynikiem.
    private static SolutionStep ExplainResult(
        int number,
        string inputName,
        string outputName,
        RationalFunction transfer,
        RationalFunction withValues,
        MathNode? collected)
    {
        // U.
        MathNode input = SignalEquationDisplayBuilder.SignalNode(inputName);
        // Y.
        MathNode output = SignalEquationDisplayBuilder.SignalNode(outputName);
        // Y/U.
        MathNode ratio = new MathNode.Fraction(output, input);
        // Wzory.
        List<MathNode> formulas = [];
        // Zebrane wyrazy…
        if (collected is not null)
        {
            // …wzór.
            formulas.Add(collected);
        }

        // Y = G·U.
        formulas.Add(MathNode.EquationOf(output, Elimination.Combine([(transfer, input)])));
        // Y/U = G.
        formulas.Add(MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer)));
        // Opis.
        string text = collected is null
            ? $"Sygnał {outputName} zależy już tylko od {inputName}."
            : $"Przenosimy wyrazy z {outputName} na lewą stronę i wyznaczamy {outputName}.";
        // Są wartości…
        if (withValues != transfer)
        {
            // …dopisek…
            text += " Na końcu podstawiamy wartości bloków.";
            // …wzór z wartościami.
            formulas.Add(MathNode.EquationOf(ratio, DisplayBuilder.FromRational(withValues)));
        }

        // Krok.
        return new SolutionStep(number, "Wynik", "substitution.result", new RichTextBuilder().AddText(text).Build(), formulas);
    }

    // Working copy of M·x = b·u. Row i starts as the equation of signal i; a used row defines an eliminated signal.
    private sealed class Elimination
    {
        // Macierz robocza.
        private readonly RationalFunction[][] _matrix;
        // Wektor wejścia.
        private readonly RationalFunction[] _inputGains;
        // Układ.
        private readonly SignalEquationSystem _system;
        // Pozostałe wiersze.
        private readonly SortedSet<int> _rows;
        // Wyeliminowane sygnały.
        private readonly HashSet<int> _eliminated = [];

        // Konstruktor: kopie macierzy i wektora.
        public Elimination(SignalEquationSystem system, IEnumerable<int> rows)
        {
            // Układ.
            _system = system;
            // Wiersze.
            _rows = [.. rows];
            // Macierz.
            _matrix = [.. system.Matrix.Select(row => row.Select(RationalFunction.FromPolynomial).ToArray())];
            // Wektor.
            _inputGains = [.. system.InputVector.Select(RationalFunction.FromPolynomial)];
        }

        // Prefers the equation of the signal itself, as in a notebook. Another equation is needed only when the signal
        // cancels out of its own (a unit positive loop). The system is nonsingular, so a pivot always exists.
        public (int Signal, int Row) ChoosePivot(IReadOnlyList<int> signals)
        {
            // Dla każdego sygnału…
            foreach (int signal in signals)
            {
                // …własne równanie z niezerowym współczynnikiem…
                if (_rows.Contains(signal) && !_matrix[signal][signal].IsZero)
                {
                    // …wybieramy je.
                    return (signal, signal);
                }
            }

            // Inaczej inne równanie z tym sygnałem.
            return (signals[0], _rows.First(row => !_matrix[row][signals[0]].IsZero));
        }

        // Czy sygnał jest po obu stronach.
        public bool HasOwnTerm(int signal, int row) => row == signal && _matrix[row][signal] != RationalFunction.One;

        // Solves the row for the signal and removes the signal from the remaining rows; returns the changed rows.
        public ImmutableArray<int> Substitute(int signal, int row)
        {
            // Element główny.
            RationalFunction pivot = _matrix[row][signal];
            // Dzielimy wiersz…
            _matrix[row] = [.. _matrix[row].Select(value => value / pivot)];
            // …i wejście.
            _inputGains[row] /= pivot;
            // Wiersz zużyty.
            _rows.Remove(row);
            // Sygnał wyeliminowany.
            _eliminated.Add(signal);
            // Wiersze z tym sygnałem.
            ImmutableArray<int> changed = [.. _rows.Where(target => !_matrix[target][signal].IsZero)];
            // Dla każdego…
            foreach (int target in changed)
            {
                // …współczynnik…
                RationalFunction factor = _matrix[target][signal];
                // …odejmujemy wiersz…
                _matrix[target] = [.. _matrix[target].Select((value, column) => value - (factor * _matrix[row][column]))];
                // …i wejście.
                _inputGains[target] -= factor * _inputGains[row];
            }

            // Zmienione.
            return changed;
        }

        // Równanie wyznaczonego sygnału.
        public MathNode SolvedEquation(int signal, int row) => Equation(row, signal);

        // Równanie pozostałego wiersza.
        public MathNode RemainingEquation(int row) => Equation(row, _eliminated.Contains(row) ? null : row);

        // The last row reads d·Y = b·U; that equation is worth showing only when Y was on both sides.
        public RationalFunction Transfer(int output, out MathNode? collected)
        {
            // Ostatni wiersz.
            int row = _rows.Single();
            // Współczynnik Y.
            RationalFunction coefficient = _matrix[row][output];
            // Zebrane wyrazy (gdy współczynnik nie 1).
            collected = coefficient == RationalFunction.One
                ? null
                : MathNode.EquationOf(Combine([(coefficient, Signal(output))]), Combine([(_inputGains[row], InputNode)]));
            // Y/U.
            return _inputGains[row] / coefficient;
        }

        // Suma składników „wzmocnienie·sygnał”.
        public static MathNode Combine(IEnumerable<(RationalFunction Gain, MathNode Signal)> parts)
        {
            // Składniki.
            List<MathNode.SumTerm> terms = [];
            // Dla każdego niezerowego…
            foreach ((RationalFunction gain, MathNode signal) in parts.Where(part => !part.Gain.IsZero))
            {
                // …ujemny…
                bool negative = gain.Numerator.Terms.All(term => term.Coefficient.Sign < 0);
                // …składnik.
                terms.Add(new MathNode.SumTerm(negative, Multiply(negative ? -gain : gain, signal)));
            }

            // Postać sumy…
            return terms switch
            {
                // …pusta: 0…
                [] => new MathNode.Number(0),
                // …jeden dodatni: on…
                [{ Negative: false } single] => single.Node,
                // …inaczej suma.
                _ => MathNode.SumOf(terms),
            };
        }

        // Wzór wejścia.
        private MathNode InputNode => SignalEquationDisplayBuilder.SignalNode(_system.InputName);

        // Wzór sygnału.
        private MathNode Signal(int index) => SignalEquationDisplayBuilder.SignalNode(_system.Unknowns[index]);

        // Row as "left = the rest"; without a left signal the row is written as "0 = …".
        private MathNode Equation(int row, int? left)
        {
            // Składniki prawej strony.
            IEnumerable<(RationalFunction, MathNode)> signals = Enumerable.Range(0, _system.Unknowns.Length)
                .Select(column => ((column == left ? RationalFunction.One : RationalFunction.Zero) - _matrix[row][column], Signal(column)));
            // Równanie.
            return MathNode.EquationOf(
                left is int index ? Signal(index) : new MathNode.Number(0),
                Combine(signals.Prepend((_inputGains[row], InputNode))));
        }

        // Iloczyn wzmocnienia i sygnału.
        private static MathNode Multiply(RationalFunction gain, MathNode signal)
        {
            // Wzmocnienie 1…
            if (gain == RationalFunction.One)
            {
                // …sam sygnał.
                return signal;
            }

            // Wzór wzmocnienia.
            MathNode node = DisplayBuilder.FromRational(gain);
            // Postać…
            return node switch
            {
                // …iloczyn: dopisujemy…
                MathNode.Product product => MathNode.ProductOf([.. product.Factors, signal]),
                // …suma lub ułamek: w nawiasie…
                MathNode.Sum or MathNode.Fraction => MathNode.ProductOf(new MathNode.Group(node), signal),
                // …inne: iloczyn.
                _ => MathNode.ProductOf(node, signal),
            };
        }
    }
}
