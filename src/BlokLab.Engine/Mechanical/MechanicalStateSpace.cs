// Biblioteki: kolekcje niezmienne, algebra, wzory, równania stanu i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.StateSpace;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The state equations and the output equation of a mechanical system (MEC-007, docs/MATH.md §14.5): for every mass (in the
/// order of the notation) the position and the velocity (x₁ = h, x₂ = ḣ), for a point without a mass but with a damper its
/// position; a point with springs only is eliminated from its balance of forces. ẋ = A·x + B·u, y = C·x + D·u; the check
/// C(sI − A)⁻¹B + D = G(s).
/// </summary>
// Równania stanu układu mechanicznego.
public sealed class MechanicalStateSpace
{
    // Konstruktor prywatny.
    private MechanicalStateSpace(StateSpaceModel model, ImmutableArray<(string Point, bool Velocity)> states)
    {
        // Model.
        Model = model;
        // Zmienne stanu.
        States = states;
    }

    /// <summary>The model ẋ = A·x + B·u, y = C·x + D·u.</summary>
    // Model stanu.
    public StateSpaceModel Model { get; }

    /// <summary>The state variables: the point and whether it is its velocity.</summary>
    // Zmienne stanu.
    public ImmutableArray<(string Point, bool Velocity)> States { get; }

    /// <summary>The state model, or null when the state equations would need the derivative of the input.</summary>
    // Model stanu (null, gdy potrzebna byłaby pochodna wejścia).
    public static MechanicalStateSpace? Of(MechanicalSystem system) => new Builder(system).Build();

    /// <summary>The steps in the way of the notebook, or null when there is no state model.</summary>
    // Rozwiązanie krok po kroku.
    public static Solution? Explain(MechanicalSystem system)
    {
        // Układ musi być podany.
        ArgumentNullException.ThrowIfNull(system);
        // Model i transmitancje.
        if (Of(system) is not { } space || MechanicalTransfer.Of(system) is not { } transfer || system.Input is not { } input)
        {
            // Brak.
            return null;
        }

        // Model.
        StateSpaceModel model = space.Model;
        // Nazwy zmiennych stanu.
        MathNode[] x = [.. space.States.Select((_, index) => (MathNode)new MathNode.Symbol("x", (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)))];
        // Pochodne zmiennych stanu.
        MathNode[] dx = [.. space.States.Select((_, index) => (MathNode)new MathNode.Symbol("ẋ", (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)))];
        // Sygnał wejścia.
        MathNode signal = MechanicalSignals.InputSignal(input);
        // Wejście: u, gdy nazwa wejścia zaczyna się od x (jak zmienne stanu).
        MathNode u = signal is MathNode.Symbol { Letter: "x" } ? new MathNode.Symbol("u") : signal;
        // Kroki.
        List<SolutionStep> steps = [];
        // Zmienne stanu.
        steps.Add(new SolutionStep(1, "Zmienne stanu", "mech.state.variables",
            // Opis.
            new RichTextBuilder().AddText("Za zmienne stanu bierzemy położenie i prędkość każdej masy (w kolejności z zapisu), a dla punktu bez masy z tłumikiem samo jego położenie. Wejściem jest ").AddText(ReferenceEquals(u, signal) ? UnicodeFormatter.Format(u) : $"u = {UnicodeFormatter.Format(signal)}").AddText(".").Build(),
            // Wzory.
            space.States.Select((state, index) => MathNode.EquationOf(x[index], MechanicalSignals.Dotted(state.Point, state.Velocity ? 1 : 0)))));
        // Pochodne zmiennych stanu.
        steps.Add(new SolutionStep(2, "Pochodne zmiennych stanu", "mech.state.rates",
            // Opis.
            new RichTextBuilder().AddText("Pochodna położenia masy to jej prędkość. Pochodną prędkości wyznaczamy z równania ruchu m·ḧ = ΣF podzielonego przez m; dla punktu bez masy prędkość wynika z równowagi sił ΣF = 0. Położenia i prędkości zastępujemy zmiennymi stanu.").Build(),
            // Wzory.
            space.States.Select((state, index) => MathNode.EquationOf(dx[index], MechanicalSignals.Dotted(state.Point, state.Velocity ? 2 : 1), Combination(model.A, model.B, index, x, u)))));
        // Równanie stanu.
        steps.Add(new SolutionStep(3, "Równanie stanu", "mech.state.state",
            // Opis.
            new RichTextBuilder().AddText($"Równanie stanu w postaci macierzowej: ẋ = A·x + B·u, gdzie u = {UnicodeFormatter.Format(u)}.").Build(),
            // Wzory.
            [MathNode.EquationOf(Column(dx), MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(Matrix(model.A), Column(x))), MathNode.Plus(MathNode.ProductOf(Matrix(model.B), u)))), MathNode.EquationOf(new MathNode.Text("A"), Matrix(model.A)), MathNode.EquationOf(new MathNode.Text("B"), Matrix(model.B))]));
        // Sygnały wyjść.
        MathNode[] y = [.. system.Outputs.Select(output => MechanicalSignals.OutputSignal(output))];
        // Równanie wyjścia.
        steps.Add(new SolutionStep(4, "Równanie wyjścia", "mech.state.output",
            // Opis.
            new RichTextBuilder().AddText(y.Length > 1 ? "Każde wyjście wyrażamy przez zmienne stanu i wejście: każde wyjście to jeden wiersz macierzy C." : "Wyjście wyrażamy przez zmienne stanu i wejście: y = C·x + D·u.").Build(),
            // Wzory.
            [MathNode.EquationOf(y.Length > 1 ? Column(y) : y[0], MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(Matrix(model.C), Column(x))), MathNode.Plus(MathNode.ProductOf(Matrix(model.D), u)))), MathNode.EquationOf(new MathNode.Text("C"), Matrix(model.C)), MathNode.EquationOf(new MathNode.Text("D"), Matrix(model.D))]));
        // Transmitancje z modelu.
        RationalMatrix fromModel = model.Transfer();
        // Zgodność z transmitancją z równań punktów.
        bool same = Enumerable.Range(0, system.Outputs.Length).All(row => fromModel[row, 0] == transfer.Outputs[row]);
        // Sprawdzenie.
        steps.Add(new SolutionStep(5, "Sprawdzenie: transmitancja z równań stanu", "mech.state.check",
            // Opis.
            new RichTextBuilder().AddText("Liczymy G(s) = C(sI − A)⁻¹B + D i porównujemy z transmitancją z równań punktów.").Build(),
            // Wzory.
            Enumerable.Range(0, system.Outputs.Length).Select(row => (MathNode)MathNode.EquationOf(new MathNode.Text(system.Outputs.Length > 1 ? $"G{row + 1}(s)" : "C(sI − A)⁻¹B + D"), CircuitTransfer.Display(fromModel[row, 0]))),
            // Rodzaj i werdykt.
            kind: StepKind.Check, verdict: same ? "Transmitancja z równań stanu jest równa transmitancji układu." : "Transmitancje się różnią: to błąd programu, zgłoś go razem z układem."));
        // Wynik: macierze.
        MathNode result = MathNode.RowOf(MathNode.EquationOf(new MathNode.Text("A"), Matrix(model.A)), MathNode.EquationOf(new MathNode.Text("B"), Matrix(model.B)), MathNode.EquationOf(new MathNode.Text("C"), Matrix(model.C)), MathNode.EquationOf(new MathNode.Text("D"), Matrix(model.D)));
        // Rozwiązanie.
        return new Solution("Równania stanu i równanie wyjścia układu", "Równania ruchu (zasada d’Alemberta)", steps, result, same ? [] : ["Równania stanu nie zgadzają się z transmitancją."], same ? ["transmitancja układu: C(sI − A)⁻¹B + D"] : []);
    }

    // Kombinacja zmiennych stanu i wejścia w wierszu.
    private static MathNode Combination(RationalMatrix a, RationalMatrix b, int row, MathNode[] x, MathNode u)
    {
        // Wyrazy.
        List<MathNode.SumTerm> terms = [];
        // Każdy współczynnik z nazwą.
        foreach ((RationalFunction value, MathNode name) in Enumerable.Range(0, x.Length).Select(column => (a[row, column], x[column])).Append((b[row, 0], u)))
        {
            // Pomijamy zera.
            if (value.IsZero)
            {
                // Następny.
                continue;
            }

            // Znak.
            bool negative = value.Numerator.Terms.All(term => term.Coefficient.Sign < 0);
            // Wyraz.
            terms.Add(new MathNode.SumTerm(negative, CircuitLoopTransfer.Times(negative ? -value : value, name)));
        }

        // Zero, jeden wyraz albo suma.
        return terms.Count == 0 ? new MathNode.Number(BigRational.Zero) : terms is [{ Negative: false } single] ? single.Node : MathNode.SumOf(terms);
    }

    // Kolumna wzorów.
    private static MathNode Column(MathNode[] items) => new MathNode.Matrix(new ValueList<ValueList<MathNode>>(items.Select(item => new ValueList<MathNode>([item]))));

    // Macierz jako wzór.
    private static MathNode Matrix(RationalMatrix matrix) =>
        // Każdy element w postaci wyniku.
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(row => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(column => CircuitTransfer.Display(matrix[row, column]))))));

    // Budowa modelu: kombinacje liniowe zmiennych stanu i wejścia (ostatnia pozycja).
    private sealed class Builder(MechanicalSystem system)
    {
        // Wejście.
        private readonly MechanicalInput? _input = system.Input;

        // Zmienne stanu.
        private readonly List<(string Point, bool Velocity)> _states = [];

        // Położenia punktów tylko ze sprężynami.
        private readonly Dictionary<string, RationalFunction[]> _springPositions = new(StringComparer.Ordinal);

        // Prędkości punktów bez masy z tłumikiem.
        private readonly Dictionary<string, RationalFunction[]> _damperVelocities = new(StringComparer.Ordinal);

        // Liczba zmiennych stanu.
        private int Size => _states.Count;

        // Buduje model.
        public MechanicalStateSpace? Build()
        {
            // Wejście jest potrzebne.
            if (_input is null || system.Outputs.IsEmpty)
            {
                // Brak.
                return null;
            }

            // Ruchome punkty.
            ImmutableArray<string> moving = system.MovingPoints;
            // Masy w kolejności zapisu.
            string[] masses = [.. system.Masses.Select(mass => mass.At).Where(moving.Contains)];
            // Punkty bez masy z tłumikiem.
            string[] dampers = [.. moving.Where(point => !masses.Contains(point) && system.LinksOf(point).Any(part => part.Order == 1))];
            // Punkty tylko ze sprężynami.
            string[] springs = [.. moving.Where(point => !masses.Contains(point) && !dampers.Contains(point))];
            // Położenie i prędkość każdej masy.
            foreach (string point in masses)
            {
                // Położenie.
                _states.Add((point, false));
                // Prędkość.
                _states.Add((point, true));
            }

            // Położenie punktu z tłumikiem.
            _states.AddRange(dampers.Select(point => (point, false)));
            // Za duży rząd albo brak stanu.
            if (Size == 0 || Size > StateSpaceModel.MaxOrder)
            {
                // Brak.
                return null;
            }

            // Położenia punktów sprężynowych z równowagi sił.
            if (!SolveSprings(springs) || !SolveDampers(dampers))
            {
                // Brak.
                return null;
            }

            // Wiersze pochodnych.
            List<RationalFunction[]> rates = [];
            // Każda zmienna stanu.
            foreach ((string point, bool velocity) in _states)
            {
                // Pochodna położenia masy: prędkość.
                if (masses.Contains(point) && !velocity)
                {
                    // Jednostkowy wektor prędkości.
                    rates.Add(Unit(_states.IndexOf((point, true))));
                }
                // Pochodna prędkości masy: siły przez masę.
                else if (velocity)
                {
                    // Siły.
                    if (Forces(point) is not { } forces)
                    {
                        // Brak.
                        return null;
                    }

                    // Przez masę.
                    rates.Add(Scale(forces, RationalFunction.One / system.MassAt(point)!.Value));
                }
                // Punkt z tłumikiem: prędkość z równowagi.
                else
                {
                    // Prędkość.
                    rates.Add(_damperVelocities[point]);
                }
            }

            // Wiersze wyjść.
            List<RationalFunction[]> outputs = [];
            // Każde wyjście.
            foreach (MechanicalOutput output in system.Outputs)
            {
                // Kombinacja wyjścia.
                if (OutputOf(output) is not { } row)
                {
                    // Brak.
                    return null;
                }

                // Dodajemy.
                outputs.Add(row);
            }

            // Macierze.
            RationalMatrix a = new(rates.Select(row => row.Take(Size)));
            // B.
            RationalMatrix b = new(rates.Select(row => new[] { row[Size] }));
            // C.
            RationalMatrix c = new(outputs.Select(row => row.Take(Size)));
            // D.
            RationalMatrix d = new(outputs.Select(row => new[] { row[Size] }));
            // Model.
            return new MechanicalStateSpace(new StateSpaceModel(a, b, c, d), [.. _states]);
        }

        // Wyjście jako kombinacja.
        private RationalFunction[]? OutputOf(MechanicalOutput output) => output.Kind switch
        {
            // Przemieszczenie.
            MechanicalOutputKind.Displacement => Position(output.Target),
            // Prędkość.
            MechanicalOutputKind.Velocity => Velocity(output.Target),
            // Kąt.
            MechanicalOutputKind.Angle => Position(output.Target) is { } position ? Scale(position, RationalFunction.One / output.Arm!) : null,
            // Siła w elemencie.
            _ => system.Find(output.Target) is TwoPointPart part ? PartForce(part) : null,
        };

        // Siła elementu: współczynnik razy różnica końców (prawy − lewy).
        private RationalFunction[]? PartForce(TwoPointPart part)
        {
            // Sprężyna: położenia, tłumik: prędkości.
            (RationalFunction[]? right, RationalFunction[]? left) = part.Order == 0 ? (Position(part.Right), Position(part.Left)) : (Velocity(part.Right), Velocity(part.Left));
            // Brak kombinacji.
            return right is null || left is null ? null : Scale(Add(right, left, -1), part.Value);
        }

        // Suma sił działających na punkt (bez masy).
        private RationalFunction[]? Forces(string point)
        {
            // Suma.
            RationalFunction[] sum = Zero();
            // Każdy element.
            foreach (TwoPointPart part in system.LinksOf(point))
            {
                // Drugi koniec.
                string other = part.Other(point);
                // Wydłużenie: położenia albo prędkości.
                (RationalFunction[]? own, RationalFunction[]? far) = part.Order == 0 ? (Position(point), Position(other)) : (Velocity(point), Velocity(other));
                // Brak kombinacji.
                if (own is null || far is null)
                {
                    // Brak.
                    return null;
                }

                // −wartość·(własny − drugi).
                sum = Add(sum, Scale(Add(own, far, -1), part.Value), -1);
            }

            // Siła wejścia.
            if (_input is { Kind: MechanicalInputKind.Force } input && input.Point == point)
            {
                // +u.
                sum[Size] += RationalFunction.One;
            }

            // Suma.
            return sum;
        }

        // Położenie punktu.
        private RationalFunction[]? Position(string point)
        {
            // Ściana.
            if (point == MechanicalSystem.Wall)
            {
                // Zero.
                return Zero();
            }

            // Punkt wejścia.
            if (_input is { SetsMotion: true } input && input.Point == point)
            {
                // Przemieszczenie: u; prędkość: brak (całka wejścia).
                return input.Kind == MechanicalInputKind.Displacement ? Unit(Size) : null;
            }

            // Zmienna stanu.
            int index = _states.IndexOf((point, false));
            // Stan albo punkt sprężynowy.
            return index >= 0 ? Unit(index) : _springPositions.GetValueOrDefault(point);
        }

        // Prędkość punktu.
        private RationalFunction[]? Velocity(string point)
        {
            // Ściana.
            if (point == MechanicalSystem.Wall)
            {
                // Zero.
                return Zero();
            }

            // Punkt wejścia.
            if (_input is { SetsMotion: true } input && input.Point == point)
            {
                // Prędkość: u; przemieszczenie: brak (pochodna wejścia).
                return input.Kind == MechanicalInputKind.Velocity ? Unit(Size) : null;
            }

            // Zmienna stanu prędkości.
            int index = _states.IndexOf((point, true));
            // Stan albo punkt z tłumikiem.
            return index >= 0 ? Unit(index) : _damperVelocities.GetValueOrDefault(point);
        }

        // Położenia punktów sprężynowych: Σk(x_i − x_j) = F_i.
        private bool SolveSprings(string[] springs)
        {
            // Układ równań położeń.
            return Solve(springs, 0, (point, combination) => _springPositions[point] = combination, Position);
        }

        // Prędkości punktów z tłumikiem: Σb(v_i − v_j) = −Σk(x_i − x_j) + F_i.
        private bool SolveDampers(string[] dampers)
        {
            // Układ równań prędkości.
            return Solve(dampers, 1, (point, combination) => _damperVelocities[point] = combination, Velocity);
        }

        // Rozwiązuje równowagę sił punktów dla wielkości rzędu order (0 położenia, 1 prędkości).
        private bool Solve(string[] points, int order, Action<string, RationalFunction[]> store, Func<string, RationalFunction[]?> known)
        {
            // Brak punktów.
            if (points.Length == 0)
            {
                // Nic do liczenia.
                return true;
            }

            // Współczynniki.
            RationalFunction[,] matrix = new RationalFunction[points.Length, points.Length];
            // Prawe strony.
            RationalFunction[][] right = new RationalFunction[points.Length][];
            // Każdy punkt.
            for (int row = 0; row < points.Length; row++)
            {
                // Zera.
                for (int column = 0; column < points.Length; column++)
                {
                    // Zero.
                    matrix[row, column] = RationalFunction.Zero;
                }

                // Prawa strona.
                RationalFunction[] sum = Zero();
                // Każdy element przy punkcie.
                foreach (TwoPointPart part in system.LinksOf(points[row]))
                {
                    // Drugi koniec.
                    string other = part.Other(points[row]);
                    // Element tego rzędu: niewiadome.
                    if (part.Order == order)
                    {
                        // Na przekątnej.
                        matrix[row, row] += part.Value;
                        // Numer drugiego końca.
                        int column = Array.IndexOf(points, other);
                        // Drugi koniec niewiadomy.
                        if (column >= 0)
                        {
                            // Poza przekątną.
                            matrix[row, column] -= part.Value;
                        }
                        // Drugi koniec znany.
                        else if (known(other) is { } far)
                        {
                            // Na prawą stronę.
                            sum = Add(sum, Scale(far, part.Value), 1);
                        }
                        // Nieznany (pochodna albo całka wejścia).
                        else
                        {
                            // Brak.
                            return false;
                        }
                    }
                    // Sprężyna przy punkcie z tłumikiem: siła na prawą stronę.
                    else if (order == 1 && Position(points[row]) is { } own && Position(other) is { } far)
                    {
                        // −k(x_i − x_j).
                        sum = Add(sum, Scale(Add(own, far, -1), part.Value), -1);
                    }
                    // Brak położenia.
                    else
                    {
                        // Brak.
                        return false;
                    }
                }

                // Siła wejścia.
                if (_input is { Kind: MechanicalInputKind.Force } input && input.Point == points[row])
                {
                    // +u.
                    sum[Size] += RationalFunction.One;
                }

                // Prawa strona.
                right[row] = sum;
            }

            // Macierz.
            RationalMatrix coefficients = new(Enumerable.Range(0, points.Length).Select(row => Enumerable.Range(0, points.Length).Select(column => matrix[row, column])));
            // Osobliwa.
            if (coefficients.Determinant().IsZero)
            {
                // Brak.
                return false;
            }

            // Odwrotność.
            RationalMatrix inverse = coefficients.Inverse();
            // Każdy punkt.
            for (int row = 0; row < points.Length; row++)
            {
                // Kombinacja.
                RationalFunction[] combination = Zero();
                // Suma prawych stron z odwrotnością.
                for (int column = 0; column < points.Length; column++)
                {
                    // Dodajemy.
                    combination = Add(combination, Scale(right[column], inverse[row, column]), 1);
                }

                // Zapisujemy.
                store(points[row], combination);
            }

            // Udało się.
            return true;
        }

        // Wektor zerowy.
        private RationalFunction[] Zero() => [.. Enumerable.Repeat(RationalFunction.Zero, Size + 1)];

        // Wektor jednostkowy.
        private RationalFunction[] Unit(int index) => [.. Enumerable.Range(0, Size + 1).Select(position => position == index ? RationalFunction.One : RationalFunction.Zero)];

        // Iloczyn przez liczbę.
        private static RationalFunction[] Scale(RationalFunction[] vector, RationalFunction factor) => [.. vector.Select(value => value * factor)];

        // Suma z mnożnikiem drugiego składnika.
        private static RationalFunction[] Add(RationalFunction[] left, RationalFunction[] right, int sign) => [.. left.Zip(right, (a, b) => sign > 0 ? a + b : a - b)];
    }
}
