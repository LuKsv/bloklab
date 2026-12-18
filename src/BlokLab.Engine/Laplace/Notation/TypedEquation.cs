using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// The equation as the user typed it, as a formula for display only: <c>½(z′ + z) = e^(−t)</c> keeps its parenthesis and
/// <c>x′ + x = 1(t)</c> keeps the unit step, where <see cref="LinearOde.ToMathNode"/> shows the equation put in order.
/// </summary>
public static class TypedEquation
{
    /// <summary>The formula of the tokens of one equation; null when they are not an equation this display understands.</summary>
    public static MathNode? Show(IReadOnlyList<TaskToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var reader = new Reader(tokens);
        try
        {
            MathNode left = reader.Sum();
            if (!reader.Take(TaskTokenKind.Equals))
            {
                return null;
            }

            MathNode right = reader.Sum();
            return reader.AtEnd ? MathNode.EquationOf(left, right) : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private sealed class Reader(IReadOnlyList<TaskToken> tokens)
    {
        private static readonly MathNode Time = new MathNode.Symbol("t");
        private int _index;

        public bool AtEnd => _index >= tokens.Count;

        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        private TaskToken? Next => _index + 1 < tokens.Count ? tokens[_index + 1] : null;

        public bool Take(TaskTokenKind kind)
        {
            if (Current?.Kind == kind)
            {
                _index++;
                return true;
            }

            return false;
        }

        private TaskToken Expect(TaskTokenKind kind) =>
            Current?.Kind == kind ? tokens[_index++] : throw new FormatException();

        // a ± b ± c, with an optional sign before the first term.
        public MathNode Sum()
        {
            var terms = new List<MathNode.SumTerm>();
            bool negative = Take(TaskTokenKind.Minus);
            if (!negative)
            {
                Take(TaskTokenKind.Plus);
            }

            terms.Add(new MathNode.SumTerm(negative, Product()));
            while (Current?.Kind is TaskTokenKind.Plus or TaskTokenKind.Minus)
            {
                bool minus = tokens[_index++].Kind == TaskTokenKind.Minus;
                terms.Add(new MathNode.SumTerm(minus, Product()));
            }

            return terms is [{ Negative: false } only] ? only.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
        }

        // 2x′, 3·x, a/b: factors side by side, a slash makes a fraction of what stands before it.
        private MathNode Product()
        {
            var factors = new List<MathNode> { Power() };
            while (Current is { } token)
            {
                if (token.Kind == TaskTokenKind.Times)
                {
                    _index++;
                    factors.Add(Power());
                }
                else if (token.Kind == TaskTokenKind.Divide)
                {
                    _index++;
                    MathNode numerator = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
                    factors = [new MathNode.Fraction(Plain(numerator), Plain(Power()))];
                }
                else if (StartsFactor(token))
                {
                    factors.Add(Power());
                }
                else
                {
                    break;
                }
            }

            return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
        }

        // A parenthesis around a whole numerator or denominator is the bar itself.
        private static MathNode Plain(MathNode node) => node is MathNode.Group group ? group.Inner : node;

        private static bool StartsFactor(TaskToken token) => token.Kind is TaskTokenKind.Number or TaskTokenKind.Variable or TaskTokenKind.Name
            or TaskTokenKind.Function or TaskTokenKind.Pi or TaskTokenKind.UnitStep or TaskTokenKind.Delta or TaskTokenKind.Derivative
            or TaskTokenKind.LeftParenthesis;

        private MathNode Power()
        {
            MathNode value = Atom();
            while (Take(TaskTokenKind.Caret))
            {
                value = new MathNode.Power(value, Exponent());
            }

            return value;
        }

        // ^2, ^(−2t), ^−t: the exponent without its parentheses.
        private MathNode Exponent()
        {
            if (Take(TaskTokenKind.Minus))
            {
                return new MathNode.Sum(new ValueList<MathNode.SumTerm>([new MathNode.SumTerm(true, Atom())]));
            }

            MathNode atom = Atom();
            return Plain(atom);
        }

        private MathNode Atom()
        {
            TaskToken token = Current ?? throw new FormatException();
            _index++;
            switch (token.Kind)
            {
                case TaskTokenKind.Number:
                    return MathNode.FromNumber(token.Number);
                case TaskTokenKind.Variable:
                    return new MathNode.Symbol(token.Name);
                case TaskTokenKind.Pi:
                    return new MathNode.Symbol("π");
                case TaskTokenKind.LeftParenthesis:
                    MathNode inner = Sum();
                    Expect(TaskTokenKind.RightParenthesis);
                    return new MathNode.Group(inner);
                case TaskTokenKind.UnitStep:
                    return new MathNode.Step(Argument());
                case TaskTokenKind.Delta:
                    return new MathNode.Delta(Argument());
                case TaskTokenKind.Name:
                    return Name(token);
                case TaskTokenKind.Derivative:
                    return Leibniz(token);
                case TaskTokenKind.Function:
                    return Function(token);
                default:
                    throw new FormatException();
            }
        }

        // (t), (t − 2): the argument of a step or an impulse.
        private MathNode Argument()
        {
            Expect(TaskTokenKind.LeftParenthesis);
            MathNode inner = Sum();
            Expect(TaskTokenKind.RightParenthesis);
            return inner;
        }

        // x, x′, x″(t), i_L: a name with its primes; „(t)” after the unknown stays as typed.
        private MathNode Name(TaskToken token)
        {
            MathNode symbol = LinearOde.SymbolOf(token.Name);
            if (Current is { Kind: TaskTokenKind.Prime } primes)
            {
                _index++;
                symbol = new MathNode.Derivative(symbol, primes.Order);
            }

            if (Current?.Kind == TaskTokenKind.LeftParenthesis && Next?.Kind == TaskTokenKind.Variable
                && _index + 2 < tokens.Count && tokens[_index + 2].Kind == TaskTokenKind.RightParenthesis)
            {
                _index += 3;
                return MathNode.RowOf(symbol, new MathNode.Group(Time));
            }

            return symbol;
        }

        // dx/dt, d²x/dt², and d/dt before a name or a parenthesis.
        private MathNode Leibniz(TaskToken token)
        {
            MathNode subject = token.Name.Length > 0 ? LinearOde.SymbolOf(token.Name) : Power();
            return new MathNode.Derivative(subject, Math.Max(1, token.Order), DerivativeNotation.Leibniz);
        }

        // e^(…), sin(3t), sin 3t, cos(ωt), sqrt(…).
        private MathNode Function(TaskToken token)
        {
            if (token.Name is "e" or "exp")
            {
                if (token.Name == "e" && Take(TaskTokenKind.Caret))
                {
                    return new MathNode.Power(new MathNode.Symbol("e"), Exponent());
                }

                return new MathNode.Power(new MathNode.Symbol("e"), Argument());
            }

            if (token.Name is not ("sin" or "cos" or "sinh" or "cosh" or "sqrt"))
            {
                throw new FormatException();
            }

            MathNode argument = Current?.Kind == TaskTokenKind.LeftParenthesis ? Argument() : ShortArgument();
            return token.Name == "sqrt" ? new MathNode.Root(argument) : new MathNode.Function(token.Name, argument);
        }

        // sin 3t, cos ωt: numbers and letters right after the name.
        private MathNode ShortArgument()
        {
            var factors = new List<MathNode>();
            while (Current is { Kind: TaskTokenKind.Number or TaskTokenKind.Variable or TaskTokenKind.Name or TaskTokenKind.Pi })
            {
                factors.Add(Atom());
            }

            return factors.Count switch
            {
                0 => throw new FormatException(),
                1 => factors[0],
                _ => MathNode.ProductOf(factors),
            };
        }
    }
}
