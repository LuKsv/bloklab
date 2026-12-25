// Przestrzenie nazw algebry i wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Converts signal equations to notebook-style math display trees.</summary>
// Równanie jako wzór do wyświetlenia; klasa statyczna.
public static class SignalEquationDisplayBuilder
{
    /// <summary>Builds an equation node with adjacent symbols for block products.</summary>
    /// <param name="equation">Signal equation to display.</param>
    /// <returns>An equation with signed input terms.</returns>
    // Buduje wzór równania.
    public static MathNode.Equation Build(SignalEquation equation)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(equation);
        // Lewa strona.
        MathNode left = SignalNode(equation.Name);
        // Prawa: jeden składnik albo suma ze znakami.
        MathNode right = equation.Terms.Length == 1 && equation.Terms[0].Sign == Engine.Diagrams.Sign.Plus
            ? TermNode(equation.Terms[0])
            : new MathNode.Sum(new ValueList<MathNode.SumTerm>(equation.Terms.Select(term =>
                new MathNode.SumTerm(term.Sign == Engine.Diagrams.Sign.Minus, TermNode(term)))));
        // Wzór.
        return MathNode.EquationOf(left, right);
    }

    // Składnik jako iloczyn.
    private static MathNode TermNode(SignalTerm term)
    {
        // Czynniki wzmocnienia.
        List<MathNode> factors = [.. term.Gain.Factors.Select(factor => MathNode.FromSymbol(factor.Symbol))];
        // Sygnał.
        factors.Add(SignalNode(term.SourceName));
        // Jeden czynnik albo iloczyn.
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    // Nazwa sygnału jako symbol (albo tekst).
    internal static MathNode SignalNode(string name) =>
        Symbol.TryCreate(name, out Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(name);
}
