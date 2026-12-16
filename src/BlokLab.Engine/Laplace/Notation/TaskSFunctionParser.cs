using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;

namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Parses a transform in <c>s</c> typed like on paper (<c>F(s) = 2/(s^2(3s+1))</c>, <c>(s+2)(s-3)^2</c>, <c>e^(-2s)/(s+1)</c>)
/// into a <see cref="SFunctionTask"/>: numbers and <c>s</c> only, implicit multiplication, fractions, integer powers, and a delay
/// factor <c>e^(−as)</c> that is recognized separately (it may stand only as a factor of the whole expression).
/// </summary>
/// <remarks>
/// <code>
/// task       := [Name '(' s ')' '='] sum
/// sum        := product (('+' | '−') product)*
/// product    := unary (('*' | '/') unary)*
/// unary      := ('−' | '+') unary | adjacency
/// adjacency  := power power*            the next factor starts with s, '(' or e (so 2s(s+1)); implicit product binds tighter than '/'
/// power      := atom ('^' integer)?
/// atom       := number | s | '(' sum ')' | e '^' exponent | exp '(' exponent ')'
/// </code>
/// </remarks>
public static class TaskSFunctionParser
{
    private const int MaxExponent = 100;

    /// <summary>Parses <paramref name="text"/>; on failure returns the first error (Polish message with a hint).</summary>
    public static bool TryParse(string text, [NotNullWhen(true)] out SFunctionTask? task, [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        task = null;
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            return false;
        }

        if (tokens.Count == 0)
        {
            error = new ParseError(0, "Wyrażenie jest puste. Wpisz np. F(s) = 1/(s+1).");
            return false;
        }

        try
        {
            var parser = new Parser(tokens, text.Length);
            task = parser.ParseTask();
            error = null;
            return true;
        }
        catch (SyntaxException e)
        {
            error = e.Error;
            return false;
        }
    }

    private readonly record struct Value(RationalFunction Function, BigRational Delay);

    private sealed class Parser(IReadOnlyList<TaskToken> tokens, int textLength)
    {
        private int _index;

        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        private int Position => Current?.Position ?? textLength;

        public SFunctionTask ParseTask()
        {
            string name = "";
            if (HasNamePrefix())
            {
                name = tokens[0].Name;
                _index = 5;
            }

            Value value = ParseSum();
            if (Current is { } extra)
            {
                throw Fail(extra.Position, extra.Kind is TaskTokenKind.RightParenthesis
                    ? "Nawias zamykający „)” nie ma pary. Dopisz „(” albo usuń „)”."
                    : $"Nie rozumiem „{extra.Text}” w tym miejscu. Między czynnikami wpisz * albo użyj nawiasów.");
            }

            return new SFunctionTask(name, value.Function, value.Delay);
        }

        private bool HasNamePrefix() =>
            tokens.Count > 5
            && tokens[0].Kind == TaskTokenKind.Name
            && tokens[1].Kind == TaskTokenKind.LeftParenthesis
            && tokens[2] is { Kind: TaskTokenKind.Variable, Name: "s" }
            && tokens[3].Kind == TaskTokenKind.RightParenthesis
            && tokens[4].Kind == TaskTokenKind.Equals;

        private Value ParseSum()
        {
            Value left = ParseProduct();
            while (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } op)
            {
                _index++;
                Value right = ParseProduct();
                if (left.Delay != right.Delay)
                {
                    throw Fail(op.Position, "Czynnik e^(−as) może stać tylko przy całym wyrażeniu, nie przy jednym składniku sumy. Wyłącz go przed nawias.");
                }

                left = new Value(op.Kind == TaskTokenKind.Plus ? left.Function + right.Function : left.Function - right.Function, left.Delay);
            }

            return left;
        }

        private Value ParseProduct()
        {
            Value left = ParseUnary();
            while (Current is { Kind: TaskTokenKind.Times or TaskTokenKind.Divide } op)
            {
                _index++;
                Value right = ParseUnary();
                if (op.Kind == TaskTokenKind.Times)
                {
                    left = new Value(left.Function * right.Function, left.Delay + right.Delay);
                    continue;
                }

                if (right.Delay != BigRational.Zero)
                {
                    throw Fail(op.Position, "Czynnik e^(−as) może stać w liczniku, nie w mianowniku. Użyj e^(−as) jako mnożnika całego ułamka.");
                }

                if (right.Function.IsZero)
                {
                    throw Fail(op.Position, "Dzielenie przez zero. Mianownik musi być różny od zera.");
                }

                left = new Value(left.Function / right.Function, left.Delay);
            }

            return left;
        }

        private Value ParseUnary()
        {
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                _index++;
                Value operand = ParseUnary();
                return sign.Kind == TaskTokenKind.Minus ? operand with { Function = operand.Function.Negate() } : operand;
            }

            return ParseAdjacency();
        }

        private Value ParseAdjacency()
        {
            Value left = ParsePower();
            while (Current is { } next && StartsFactor(next))
            {
                Value right = ParsePower();
                left = new Value(left.Function * right.Function, left.Delay + right.Delay);
            }

            return left;
        }

        private static bool StartsFactor(TaskToken token) =>
            token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.Variable
            || token.Kind == TaskTokenKind.Function && token.Name is "e" or "exp";

        private Value ParsePower()
        {
            Value baseValue = ParseAtom();
            if (Current is not { Kind: TaskTokenKind.Caret } caret)
            {
                return baseValue;
            }

            _index++;
            int exponent = ReadInteger(caret.Position);
            if (exponent < 0 && baseValue.Function.IsZero)
            {
                throw Fail(caret.Position, "Dzielenie przez zero. Zero nie może być w ujemnej potędze.");
            }

            if (exponent < 0 && baseValue.Delay != BigRational.Zero)
            {
                throw Fail(caret.Position, "Czynnik e^(−as) może stać w liczniku, nie w mianowniku.");
            }

            return new Value(baseValue.Function.Pow(exponent), baseValue.Delay * exponent);
        }

        // An integer exponent: 2, -1, +3, (2), (-2).
        private int ReadInteger(int caretPosition)
        {
            bool parenthesis = Current is { Kind: TaskTokenKind.LeftParenthesis };
            if (parenthesis)
            {
                _index++;
            }

            int sign = 1;
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } signToken)
            {
                sign = signToken.Kind == TaskTokenKind.Minus ? -1 : 1;
                _index++;
            }

            if (Current is not { Kind: TaskTokenKind.Number } number || !number.Number.IsInteger || number.Number > MaxExponent)
            {
                throw Fail(Current?.Position ?? caretPosition, $"Wykładnik potęgi musi być całkowity, od −{MaxExponent} do {MaxExponent}, np. s^2 albo (s+1)^(-1). Wykładnik z s jest dozwolony tylko jako e^(−as).");
            }

            _index++;
            if (parenthesis)
            {
                if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                {
                    throw Fail(Position, "Brakuje „)” po wykładniku.");
                }

                _index++;
            }

            return sign * (int)number.Number.Numerator;
        }

        private Value ParseAtom()
        {
            if (Current is not { } token)
            {
                throw Fail(textLength, "Wyrażenie kończy się za wcześnie. Dopisz brakujący składnik.");
            }

            switch (token.Kind)
            {
                case TaskTokenKind.Number:
                    _index++;
                    return new Value(RationalFunction.Constant(token.Number), BigRational.Zero);
                case TaskTokenKind.Variable when token.Name == "s":
                    _index++;
                    return new Value(RationalFunction.Of(Symbol.S), BigRational.Zero);
                case TaskTokenKind.Variable:
                    throw Fail(token.Position, "W transformacie jest zmienna s, a „t” należy do oryginału. Zapisz transformatę względem s.");
                case TaskTokenKind.LeftParenthesis:
                    _index++;
                    Value inner = ParseSum();
                    if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                    {
                        throw Fail(Position, "Brakuje nawiasu zamykającego „)”.");
                    }

                    _index++;
                    return inner;
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    return ParseExponential(token);
                case TaskTokenKind.Function:
                    throw Fail(token.Position, $"Funkcja „{token.Text}” nie może stać w transformacie wymiernej. Dozwolony jest tylko czynnik e^(−as).");
                case TaskTokenKind.Name:
                    throw Fail(token.Position, $"Nazwa „{token.Text}” nie jest liczbą. W transformacie mogą być tylko liczby i s (parametry zamień na liczby).");
                default:
                    throw Fail(token.Position, $"Nie rozumiem „{token.Text}” w tym miejscu. Oczekiwałem liczby, s albo nawiasu.");
            }
        }

        // e^(−as), e^-as, exp(−as): only a delay factor e^(−τs) with τ ≥ 0 is allowed.
        private Value ParseExponential(TaskToken token)
        {
            _index++;
            bool exp = token.Name == "exp";
            if (exp ? Current is not { Kind: TaskTokenKind.LeftParenthesis } : Current is not { Kind: TaskTokenKind.Caret })
            {
                throw Fail(Position, exp ? "Po „exp” wpisz argument w nawiasie, np. exp(-2s)." : "Po „e” wpisz wykładnik, np. e^(-2s).");
            }

            int exponentPosition = Current.Position;
            _index++;
            bool parenthesis = exp || Current is { Kind: TaskTokenKind.LeftParenthesis };
            if (!exp && parenthesis)
            {
                _index++;
            }

            Value exponent = ReadExponentBody(parenthesis);
            if (parenthesis)
            {
                if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                {
                    throw Fail(Position, "Brakuje „)” po wykładniku.");
                }

                _index++;
            }

            return ToDelay(exponent, exponentPosition);
        }

        // Inside parentheses a whole sum; without them: [sign] [number] [s].
        private Value ReadExponentBody(bool parenthesis)
        {
            if (parenthesis)
            {
                return ParseSum();
            }

            int sign = 1;
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } signToken)
            {
                sign = signToken.Kind == TaskTokenKind.Minus ? -1 : 1;
                _index++;
            }

            RationalFunction factor = RationalFunction.Constant(sign);
            bool any = false;
            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                factor *= RationalFunction.Constant(number.Number);
                _index++;
                any = true;
            }

            if (Current is { Kind: TaskTokenKind.Variable, Name: "s" })
            {
                factor *= RationalFunction.Of(Symbol.S);
                _index++;
                any = true;
            }

            if (!any)
            {
                throw Fail(Position, "Brakuje wykładnika. Wpisz np. e^(-2s).");
            }

            return new Value(factor, BigRational.Zero);
        }

        // The exponent must be −τ·s with τ ≥ 0 (a delay); the factor equals 1 for τ = 0.
        private Value ToDelay(Value exponent, int position)
        {
            RationalFunction f = exponent.Function;
            if (exponent.Delay != BigRational.Zero || f.Denominator.Variables.Count != 0 || f.Numerator.Variables.Any(v => v != Symbol.S))
            {
                throw Fail(position, "Wykładnik z s jest dozwolony tylko jako e^(−as), np. e^(-2s) (opóźnienie o a).");
            }

            (BigRational constant, BigRational linear, bool onlyLinear) = LinearParts(f.Numerator);
            if (!onlyLinear)
            {
                throw Fail(position, "Wykładnik z s jest dozwolony tylko jako e^(−as), np. e^(-2s) (opóźnienie o a).");
            }

            if (!constant.IsZero)
            {
                throw Fail(position, "Stała w wykładniku nie jest opóźnieniem. Zapisz e^(−as) bez dodatkowych składników.");
            }

            BigRational denominator = LinearParts(f.Denominator).Constant;
            BigRational coefficient = linear / denominator;
            if (coefficient.Sign > 0)
            {
                throw Fail(position, "Czynnik e^(as) z dodatnim a rośnie i nie jest opóźnieniem. Opóźnienie ma postać e^(−as), a ≥ 0.");
            }

            return new Value(RationalFunction.One, -coefficient);
        }

        // c + l·s of a polynomial in s with numeric coefficients; OnlyLinear is false for a higher degree.
        private static (BigRational Constant, BigRational Linear, bool OnlyLinear) LinearParts(Algebra.Polynomial polynomial)
        {
            var coefficients = polynomial.CoefficientsIn(Symbol.S);
            BigRational At(int power) => power < coefficients.Count && !coefficients[coefficients.Count - 1 - power].IsZero
                ? coefficients[coefficients.Count - 1 - power].Terms[0].Coefficient
                : BigRational.Zero;
            return (At(0), At(1), coefficients.Count <= 2);
        }

        private static SyntaxException Fail(int position, string message) => new(position, message);
    }

    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        public ParseError Error { get; } = new(position, message);
    }
}
