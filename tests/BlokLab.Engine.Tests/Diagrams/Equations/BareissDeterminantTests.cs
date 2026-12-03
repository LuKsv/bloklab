using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class BareissDeterminantTests
{
    [Fact]
    public void Calculate_ZeroLeadingPivot_SwapsRowsAndChangesSign()
    {
        Symbol g = new("G1");
        Symbol h = new("H1");
        ImmutableArray<ImmutableArray<Polynomial>> matrix =
        [
            [Polynomial.Zero, Polynomial.Of(g)],
            [Polynomial.Of(h), Polynomial.One],
        ];

        Polynomial determinant = BareissDeterminant.Calculate(matrix);

        Assert.Equal(-(Polynomial.Of(g) * Polynomial.Of(h)), determinant);
    }

    [Fact]
    public void Calculate_MatchesLaplaceExpansion_ForSeededPolynomialMatrices()
    {
        const int Seed = 817263;
        Random random = new(Seed);
        Symbol[] symbols = [new Symbol("G1"), new Symbol("H1")];
        for (int size = 1; size <= 5; size++)
        {
            for (int sample = 0; sample < 12; sample++)
            {
                ImmutableArray<ImmutableArray<Polynomial>> matrix = Enumerable.Range(0, size)
                    .Select(_ => Enumerable.Range(0, size).Select(_ => RandomPolynomial(random, symbols)).ToImmutableArray())
                    .ToImmutableArray();

                Polynomial expected = LaplaceDeterminant(matrix);
                Polynomial actual = BareissDeterminant.Calculate(matrix);

                Assert.True(expected == actual, $"Seed {Seed}, size {size}, sample {sample}: expected {expected}, actual {actual}.");
            }
        }
    }

    [Fact]
    public void Calculate_MatchesMasonDelta_ForAllExamples()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        foreach (string path in Directory.EnumerateFiles(examples, "*.blok").Order(StringComparer.Ordinal))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
            SignalEquations equations = SignalEquations.Build(diagram);
            foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
            {
                SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, mason.InputName);
                Polynomial determinant = BareissDeterminant.Calculate(system.Matrix);
                Assert.Equal(mason.Delta.Polynomial, determinant);
            }
        }
    }

    [Fact]
    public void Calculate_NonsquareMatrix_Throws()
    {
        ImmutableArray<ImmutableArray<Polynomial>> matrix = [[Polynomial.One, Polynomial.Zero]];

        Assert.Throws<ArgumentException>(() => BareissDeterminant.Calculate(matrix));
    }

    private static Polynomial RandomPolynomial(Random random, Symbol[] symbols)
    {
        Polynomial result = Polynomial.Zero;
        for (int index = 0; index < 3; index++)
        {
            int coefficient = random.Next(-1, 2);
            if (coefficient == 0)
            {
                continue;
            }

            Polynomial term = random.Next(3) switch
            {
                0 => Polynomial.Constant(coefficient),
                1 => coefficient * Polynomial.Of(symbols[0]),
                _ => coefficient * Polynomial.Of(symbols[1]),
            };
            result += term;
        }

        return result;
    }

    private static Polynomial LaplaceDeterminant(ImmutableArray<ImmutableArray<Polynomial>> matrix)
    {
        int size = matrix.Length;
        if (size == 0)
        {
            return Polynomial.One;
        }

        Polynomial determinant = Polynomial.Zero;
        for (int column = 0; column < size; column++)
        {
            ImmutableArray<ImmutableArray<Polynomial>> minor = Enumerable.Range(1, size - 1)
                .Select(row => Enumerable.Range(0, size)
                    .Where(candidate => candidate != column)
                    .Select(candidate => matrix[row][candidate])
                    .ToImmutableArray())
                .ToImmutableArray();
            Polynomial term = matrix[0][column] * LaplaceDeterminant(minor);
            determinant += column % 2 == 0 ? term : -term;
        }

        return determinant;
    }
}
