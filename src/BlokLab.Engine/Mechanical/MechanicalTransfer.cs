// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The transfer functions of a mechanical system (MEC-004, docs/MATH.md §14.2): for every moving point i at zero initial values
/// Σ_j (k + b·s)(X_i − X_j) + m·s²·X_i = F_i, the point of a motion input is known (X = 1, or 1/s for a velocity), the wall has
/// X = 0; the equations are solved exactly by Cramer's rule and checked by eliminating the points one after another.
/// </summary>
// Transmitancje układu mechanicznego z równań punktów.
public sealed record MechanicalTransfer
{
    // Konstruktor prywatny: obiekt powstaje w Of.
    private MechanicalTransfer(MechanicalSystem system, ImmutableArray<string> unknowns, RationalMatrix matrix, ImmutableArray<RationalFunction> right, ImmutableArray<RationalFunction> displacements)
    {
        // Układ.
        System = system;
        // Niewiadome punkty.
        Unknowns = unknowns;
        // Macierz równań.
        Matrix = matrix;
        // Prawe strony.
        Right = right;
        // Przemieszczenia na jednostkę wejścia.
        Displacements = displacements;
        // Transmitancje wyjść.
        Outputs = [.. system.Outputs.Select(OutputOf)];
    }

    /// <summary>The system.</summary>
    // Układ.
    public MechanicalSystem System { get; }

    /// <summary>The moving points in the order of the equations.</summary>
    // Niewiadome punkty.
    public ImmutableArray<string> Unknowns { get; }

    /// <summary>The matrix of the point equations: the diagonal Σ(k + bs) + ms², off the diagonal −(k + bs).</summary>
    // Macierz równań punktów.
    public RationalMatrix Matrix { get; }

    /// <summary>The right sides per unit input: the force, or (k + bs)·X of the known point.</summary>
    // Prawe strony.
    public ImmutableArray<RationalFunction> Right { get; }

    /// <summary>X_i(s) of the moving points per unit input (Cramer's rule).</summary>
    // Przemieszczenia punktów.
    public ImmutableArray<RationalFunction> Displacements { get; }

    /// <summary>G(s) of every output, in the order of the outputs.</summary>
    // Transmitancje wyjść.
    public ImmutableArray<RationalFunction> Outputs { get; }

    /// <summary>G(s) of the first output.</summary>
    // Transmitancja pierwszego wyjścia.
    public RationalFunction Transfer => Outputs[0];

    /// <summary>The operator s.</summary>
    // Zmienna s.
    internal static RationalFunction S { get; } = RationalFunction.Of(Symbol.S);

    /// <summary>The transfer functions, or null when the equations have no single solution (the determinant is zero).</summary>
    // Liczy transmitancje (null, gdy wyznacznik jest zerem).
    public static MechanicalTransfer? Of(MechanicalSystem system)
    {
        // Układ musi być podany.
        ArgumentNullException.ThrowIfNull(system);
        // Wejście jest potrzebne.
        MechanicalInput input = system.Input ?? throw new ArgumentException("Układ nie ma wejścia.", nameof(system));
        // Niewiadome.
        ImmutableArray<string> unknowns = system.MovingPoints;
        // Brak ruchomego punktu: nie ma czego liczyć.
        if (unknowns.IsEmpty)
        {
            // Brak.
            return null;
        }

        // Macierz i prawe strony.
        (RationalMatrix matrix, ImmutableArray<RationalFunction> right) = Equations(system, input, unknowns);
        // Wyznacznik.
        RationalFunction determinant = matrix.Determinant();
        // Brak jednoznacznego rozwiązania.
        if (determinant.IsZero)
        {
            // Brak.
            return null;
        }

        // Wzory Cramera.
        ImmutableArray<RationalFunction> displacements = [.. unknowns.Select((_, column) => WithColumn(matrix, column, right).Determinant() / determinant)];
        // Wynik.
        return new MechanicalTransfer(system, unknowns, matrix, right, displacements);
    }

    /// <summary>X(s) of a point per unit input: the wall 0, the known point of a motion input, or a moving point.</summary>
    // Przemieszczenie punktu.
    public RationalFunction DisplacementOf(string point)
    {
        // Ściana.
        if (point == MechanicalSystem.Wall)
        {
            // Zero.
            return RationalFunction.Zero;
        }

        // Numer niewiadomej.
        int index = Unknowns.IndexOf(point);
        // Punkt ruchomy albo znany punkt wejścia.
        return index >= 0 ? Displacements[index] : KnownDisplacement(System.Input!);
    }

    /// <summary>The solution of the point equations by eliminating the points one after another (the second method).</summary>
    // Druga metoda: eliminacja kolejnych punktów.
    public ImmutableArray<RationalFunction> ByElimination()
    {
        // Liczba równań.
        int size = Unknowns.Length;
        // Wiersze rozszerzonej macierzy.
        RationalFunction[][] rows = [.. Enumerable.Range(0, size).Select(row => Enumerable.Range(0, size).Select(column => Matrix[row, column]).Append(Right[row]).ToArray())];
        // Każdy punkt po kolei.
        for (int pivot = 0; pivot < size; pivot++)
        {
            // Wiersz z niezerowym współczynnikiem.
            int chosen = Enumerable.Range(pivot, size - pivot).First(row => !rows[row][pivot].IsZero);
            // Zamiana wierszy.
            (rows[pivot], rows[chosen]) = (rows[chosen], rows[pivot]);
            // Usuwamy punkt z pozostałych równań.
            for (int row = 0; row < size; row++)
            {
                // Pomijamy wiersz główny i zera.
                if (row == pivot || rows[row][pivot].IsZero)
                {
                    // Następny wiersz.
                    continue;
                }

                // Mnożnik.
                RationalFunction factor = rows[row][pivot] / rows[pivot][pivot];
                // Odejmujemy wiersz główny.
                rows[row] = [.. rows[row].Select((value, column) => value - (factor * rows[pivot][column]))];
            }
        }

        // Każdy punkt z jego równania.
        return [.. Enumerable.Range(0, size).Select(row => rows[row][size] / rows[row][row])];
    }

    // Znane przemieszczenie punktu wejścia (1 dla przemieszczenia, 1/s dla prędkości, siła: brak).
    internal static RationalFunction KnownDisplacement(MechanicalInput input) => input.Kind switch
    {
        // Przemieszczenie.
        MechanicalInputKind.Displacement => RationalFunction.One,
        // Prędkość: X = U/s.
        MechanicalInputKind.Velocity => RationalFunction.One / S,
        // Siła nie zadaje ruchu.
        _ => RationalFunction.Zero,
    };

    // Transmitancja jednego wyjścia.
    private RationalFunction OutputOf(MechanicalOutput output)
    {
        // Przemieszczenie punktu wyjścia.
        RationalFunction displacement = output.Kind == MechanicalOutputKind.Force ? RationalFunction.Zero : DisplacementOf(output.Target);
        // Rodzaj wyjścia.
        return output.Kind switch
        {
            // Przemieszczenie.
            MechanicalOutputKind.Displacement => displacement,
            // Prędkość.
            MechanicalOutputKind.Velocity => S * displacement,
            // Kąt pręta.
            MechanicalOutputKind.Angle => displacement / output.Arm!,
            // Siła w elemencie: (k + bs)(X_prawy − X_lewy).
            _ => System.Find(output.Target) is TwoPointPart part ? part.Coefficient * (DisplacementOf(part.Right) - DisplacementOf(part.Left)) : RationalFunction.Zero,
        };
    }

    // Macierz równań punktów i prawe strony.
    private static (RationalMatrix Matrix, ImmutableArray<RationalFunction> Right) Equations(MechanicalSystem system, MechanicalInput input, ImmutableArray<string> unknowns)
    {
        // Liczba równań.
        int size = unknowns.Length;
        // Współczynniki.
        RationalFunction[,] matrix = new RationalFunction[size, size];
        // Prawe strony.
        RationalFunction[] right = new RationalFunction[size];
        // Każdy punkt.
        for (int row = 0; row < size; row++)
        {
            // Punkt.
            string point = unknowns[row];
            // Zera w wierszu.
            for (int column = 0; column < size; column++)
            {
                // Zero.
                matrix[row, column] = RationalFunction.Zero;
            }

            // Masa: m·s².
            matrix[row, row] = system.MassAt(point) is { } mass ? mass.Value * S * S : RationalFunction.Zero;
            // Siła wejścia w tym punkcie.
            right[row] = input.Kind == MechanicalInputKind.Force && input.Point == point ? RationalFunction.One : RationalFunction.Zero;
            // Każda sprężyna i tłumik przy punkcie.
            foreach (TwoPointPart part in system.LinksOf(point))
            {
                // Drugi koniec.
                string other = part.Other(point);
                // Na przekątnej (k + bs).
                matrix[row, row] += part.Coefficient;
                // Numer drugiego końca.
                int column = unknowns.IndexOf(other);
                // Drugi koniec ruchomy: −(k + bs).
                if (column >= 0)
                {
                    // Współczynnik.
                    matrix[row, column] -= part.Coefficient;
                }
                // Znany punkt wejścia: na prawą stronę.
                else if (other == input.Point && input.SetsMotion)
                {
                    // (k + bs)·X_we.
                    right[row] += part.Coefficient * KnownDisplacement(input);
                }
            }
        }

        // Macierz z wierszy.
        return (new RationalMatrix(Enumerable.Range(0, size).Select(row => Enumerable.Range(0, size).Select(column => matrix[row, column]))), [.. right]);
    }

    // Macierz z kolumną zastąpioną prawymi stronami.
    private static RationalMatrix WithColumn(RationalMatrix matrix, int replaced, ImmutableArray<RationalFunction> right) =>
        // Nowe wiersze.
        new(Enumerable.Range(0, matrix.RowCount).Select(row => Enumerable.Range(0, matrix.ColumnCount).Select(column => column == replaced ? right[row] : matrix[row, column])));
}
