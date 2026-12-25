// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// The equation as the user typed it, as a formula for display only: <c>½(z′ + z) = e^(−t)</c> keeps its parenthesis and
/// <c>x′ + x = 1(t)</c> keeps the unit step, where <see cref="LinearOde.ToMathNode"/> shows the equation put in order.
/// </summary>
// Równanie jako wzór dokładnie tak, jak je wpisano; klasa statyczna.
public static class TypedEquation
{
    /// <summary>The formula of the tokens of one equation; null when they are not an equation this display understands.</summary>
    // Wzór albo null, gdy się nie da.
    public static MathNode? Show(IReadOnlyList<TaskToken> tokens)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(tokens);
        // Czytnik.
        var reader = new Reader(tokens);
        // Próbujemy…
        try
        {
            // …lewa strona…
            MathNode left = reader.Sum();
            // …brak „=”…
            if (!reader.Take(TaskTokenKind.Equals))
            {
                // …null.
                return null;
            }

            // …prawa strona…
            MathNode right = reader.Sum();
            // …wzór, gdy wszystko przeczytane.
            return reader.AtEnd ? MathNode.EquationOf(left, right) : null;
        }
        // Błąd…
        catch (FormatException)
        {
            // …null.
            return null;
        }
    }

    // Czytnik tokenów.
    private sealed class Reader(IReadOnlyList<TaskToken> tokens)
    {
        // Symbol t.
        private static readonly MathNode Time = new MathNode.Symbol("t");
        // Pozycja.
        private int _index;

        // Czy koniec.
        public bool AtEnd => _index >= tokens.Count;

        // Bieżący token.
        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        // Następny token.
        private TaskToken? Next => _index + 1 < tokens.Count ? tokens[_index + 1] : null;

        // Pobiera token danego rodzaju.
        public bool Take(TaskTokenKind kind)
        {
            // Pasuje…
            if (Current?.Kind == kind)
            {
                // …dalej…
                _index++;
                // …tak.
                return true;
            }

            // Nie.
            return false;
        }

        // Wymagany token.
        private TaskToken Expect(TaskTokenKind kind) =>
            Current?.Kind == kind ? tokens[_index++] : throw new FormatException();

        // a ± b ± c, with an optional sign before the first term.
        public MathNode Sum()
        {
            // Składniki.
            var terms = new List<MathNode.SumTerm>();
            // Minus na początku.
            bool negative = Take(TaskTokenKind.Minus);
            // Brak…
            if (!negative)
            {
                // …może być plus.
                Take(TaskTokenKind.Plus);
            }

            // Pierwszy.
            terms.Add(new MathNode.SumTerm(negative, Product()));
            // Dopóki + albo −…
            while (Current?.Kind is TaskTokenKind.Plus or TaskTokenKind.Minus)
            {
                // …znak…
                bool minus = tokens[_index++].Kind == TaskTokenKind.Minus;
                // …składnik.
                terms.Add(new MathNode.SumTerm(minus, Product()));
            }

            // Postać.
            return terms is [{ Negative: false } only] ? only.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
        }

        // 2x′, 3·x, a/b: factors side by side, a slash makes a fraction of what stands before it.
        private MathNode Product()
        {
            // Czynniki.
            var factors = new List<MathNode> { Power() };
            // Dopóki są tokeny…
            while (Current is { } token)
            {
                // …razy…
                if (token.Kind == TaskTokenKind.Times)
                {
                    // …dalej…
                    _index++;
                    // …czynnik.
                    factors.Add(Power());
                }
                // …dzielenie…
                else if (token.Kind == TaskTokenKind.Divide)
                {
                    // …dalej…
                    _index++;
                    // …licznik…
                    MathNode numerator = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
                    // …ułamek.
                    factors = [new MathNode.Fraction(Plain(numerator), Plain(Power()))];
                }
                // …czynnik bez znaku…
                else if (StartsFactor(token))
                {
                    // …dodajemy.
                    factors.Add(Power());
                }
                // …inne…
                else
                {
                    // …koniec.
                    break;
                }
            }

            // Postać.
            return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
        }

        // A parenthesis around a whole numerator or denominator is the bar itself.
        private static MathNode Plain(MathNode node) => node is MathNode.Group group ? group.Inner : node;

        // Czy token zaczyna czynnik.
        private static bool StartsFactor(TaskToken token) => token.Kind is TaskTokenKind.Number or TaskTokenKind.Variable or TaskTokenKind.Name
            or TaskTokenKind.Function or TaskTokenKind.Pi or TaskTokenKind.UnitStep or TaskTokenKind.Delta or TaskTokenKind.Derivative
            or TaskTokenKind.LeftParenthesis;

        // Potęga.
        private MathNode Power()
        {
            // Podstawa.
            MathNode value = Atom();
            // Kolejne „^”…
            while (Take(TaskTokenKind.Caret))
            {
                // …potęga.
                value = new MathNode.Power(value, Exponent());
            }

            // Wynik.
            return value;
        }

        // ^2, ^(−2t), ^−t: the exponent without its parentheses.
        private MathNode Exponent()
        {
            // Minus…
            if (Take(TaskTokenKind.Minus))
            {
                // …−wykładnik.
                return new MathNode.Sum(new ValueList<MathNode.SumTerm>([new MathNode.SumTerm(true, Atom())]));
            }

            // Element.
            MathNode atom = Atom();
            // Bez nawiasu.
            return Plain(atom);
        }

        // Element podstawowy.
        private MathNode Atom()
        {
            // Token.
            TaskToken token = Current ?? throw new FormatException();
            // Dalej.
            _index++;
            // Według rodzaju…
            switch (token.Kind)
            {
                // …liczba…
                case TaskTokenKind.Number:
                    // …wzór.
                    return MathNode.FromNumber(token.Number);
                // …zmienna…
                case TaskTokenKind.Variable:
                    // …symbol.
                    return new MathNode.Symbol(token.Name);
                // …π…
                case TaskTokenKind.Pi:
                    // …symbol.
                    return new MathNode.Symbol("π");
                // …nawias…
                case TaskTokenKind.LeftParenthesis:
                    // …wnętrze…
                    MathNode inner = Sum();
                    // …zamknięcie…
                    Expect(TaskTokenKind.RightParenthesis);
                    // …w nawiasie.
                    return new MathNode.Group(inner);
                // …skok…
                case TaskTokenKind.UnitStep:
                    // …1(…).
                    return new MathNode.Step(Argument());
                // …impuls…
                case TaskTokenKind.Delta:
                    // …δ(…).
                    return new MathNode.Delta(Argument());
                // …nazwa…
                case TaskTokenKind.Name:
                    // …z primami.
                    return Name(token);
                // …pochodna…
                case TaskTokenKind.Derivative:
                    // …Leibniz.
                    return Leibniz(token);
                // …funkcja…
                case TaskTokenKind.Function:
                    // …wzór funkcji.
                    return Function(token);
                // …inne…
                default:
                    // …błąd.
                    throw new FormatException();
            }
        }

        // (t), (t − 2): the argument of a step or an impulse.
        private MathNode Argument()
        {
            // „(”.
            Expect(TaskTokenKind.LeftParenthesis);
            // Wnętrze.
            MathNode inner = Sum();
            // „)”.
            Expect(TaskTokenKind.RightParenthesis);
            // Wynik.
            return inner;
        }

        // x, x′, x″(t), i_L: a name with its primes; „(t)” after the unknown stays as typed.
        private MathNode Name(TaskToken token)
        {
            // Symbol.
            MathNode symbol = LinearOde.SymbolOf(token.Name);
            // Primy…
            if (Current is { Kind: TaskTokenKind.Prime } primes)
            {
                // …dalej…
                _index++;
                // …pochodna.
                symbol = new MathNode.Derivative(symbol, primes.Order);
            }

            // „(t)” za nazwą…
            if (Current?.Kind == TaskTokenKind.LeftParenthesis && Next?.Kind == TaskTokenKind.Variable
                && _index + 2 < tokens.Count && tokens[_index + 2].Kind == TaskTokenKind.RightParenthesis)
            {
                // …pomijamy…
                _index += 3;
                // …x(t).
                return MathNode.RowOf(symbol, new MathNode.Group(Time));
            }

            // Symbol.
            return symbol;
        }

        // dx/dt, d²x/dt², and d/dt before a name or a parenthesis.
        private MathNode Leibniz(TaskToken token)
        {
            // Podmiot.
            MathNode subject = token.Name.Length > 0 ? LinearOde.SymbolOf(token.Name) : Power();
            // Pochodna.
            return new MathNode.Derivative(subject, Math.Max(1, token.Order), DerivativeNotation.Leibniz);
        }

        // e^(…), sin(3t), sin 3t, cos(ωt), sqrt(…).
        private MathNode Function(TaskToken token)
        {
            // e albo exp…
            if (token.Name is "e" or "exp")
            {
                // …e^…
                if (token.Name == "e" && Take(TaskTokenKind.Caret))
                {
                    // …potęga.
                    return new MathNode.Power(new MathNode.Symbol("e"), Exponent());
                }

                // …exp(…).
                return new MathNode.Power(new MathNode.Symbol("e"), Argument());
            }

            // Inna funkcja…
            if (token.Name is not ("sin" or "cos" or "sinh" or "cosh" or "sqrt"))
            {
                // …błąd.
                throw new FormatException();
            }

            // Argument.
            MathNode argument = Current?.Kind == TaskTokenKind.LeftParenthesis ? Argument() : ShortArgument();
            // Pierwiastek albo funkcja.
            return token.Name == "sqrt" ? new MathNode.Root(argument) : new MathNode.Function(token.Name, argument);
        }

        // sin 3t, cos ωt: numbers and letters right after the name.
        private MathNode ShortArgument()
        {
            // Czynniki.
            var factors = new List<MathNode>();
            // Liczby i litery…
            while (Current is { Kind: TaskTokenKind.Number or TaskTokenKind.Variable or TaskTokenKind.Name or TaskTokenKind.Pi })
            {
                // …dodajemy.
                factors.Add(Atom());
            }

            // Postać…
            return factors.Count switch
            {
                // …brak: błąd…
                0 => throw new FormatException(),
                // …jeden…
                1 => factors[0],
                // …iloczyn.
                _ => MathNode.ProductOf(factors),
            };
        }
    }
}
