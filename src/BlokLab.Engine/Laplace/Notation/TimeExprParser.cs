using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Reads a function of time written "like on paper" (LWE-003, D24) into a <see cref="TimeExpr"/>: the usual order of operations
/// with multiplication without a sign (<c>2t</c>, <c>3te^(-2t)</c>, <c>t^2 e^(-t)</c>), functions with or without parentheses
/// (<c>sin(3t)</c>, <c>sin 3t</c>, <c>e^-2t</c>, <c>e^(-2t)cos3t</c>: without parentheses the argument is a number, parameters and t),
/// <c>1(t − τ)</c>, <c>δ(t − τ)</c>, <c>sqrt(2)</c> and parameters (A, ω). <c>2/3t</c> is (2/3)·t. A function outside the table
/// (<c>ln t</c>, <c>1/t</c>) gets a Polish message that it has no transform in the table. An optional <c>f(t) =</c> in front names the function.
/// </summary>
public static class TimeExprParser
{
    private const int MaxExponent = 20;

    private const string Derivatives = "Pochodne są w równaniach różniczkowych. Tu wpisz samą funkcję czasu, np. 3te^(-2t).";

    private const string TableHint = "Można użyć: tⁿ, e^(at), sin, cos, sinh, cosh, 1(t − τ), δ(t − τ) i stałych.";

    /// <summary>Parses <paramref name="text"/>; <paramref name="name"/> is the name before <c>(t) =</c>, or <c>f</c> when there is none.</summary>
    public static bool TryParse(string text, [NotNullWhen(true)] out TimeExpr? function, out string name, [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        function = null;
        name = "f";
        if (Pieces.IsPiecewise(text))
        {
            return Pieces.TryParse(text, out function, out name, out error);
        }

        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            return false;
        }

        try
        {
            var parser = new Parser([.. tokens], text.Length);
            name = parser.ReadName() ?? name;
            function = parser.ParseToEnd();
            return true;
        }
        catch (SyntaxException e)
        {
            error = e.Error;
            return false;
        }
    }

    /// <summary>Parses <paramref name="text"/> without caring about the name.</summary>
    public static bool TryParse(string text, [NotNullWhen(true)] out TimeExpr? function, [NotNullWhen(false)] out ParseError? error) =>
        TryParse(text, out function, out _, out error);

    /// <summary>Parses one piece of a function given by intervals: a term with an argument (t − τ) may stay without its step.</summary>
    internal static bool TryParsePiece(string text, [NotNullWhen(true)] out TimeExpr? function, [NotNullWhen(false)] out ParseError? error)
    {
        function = null;
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            return false;
        }

        try
        {
            function = new Parser([.. tokens], text.Length) { AllowShifted = true }.ParseToEnd();
            return true;
        }
        catch (SyntaxException e)
        {
            error = e.Error;
            return false;
        }
    }

    private sealed class Parser(List<TaskToken> tokens, int textLength)
    {
        private readonly List<(BigRational Delay, int Position)> _shifted = [];

        private int _index;

        // In a piece of a function given by intervals the step comes from the interval.
        public bool AllowShifted { get; init; }

        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        private TaskToken? Peek(int offset) => _index + offset < tokens.Count ? tokens[_index + offset] : null;

        private int Position => Current?.Position ?? textLength;

        // f(t) =, x(t) =: the name of the function.
        public string? ReadName()
        {
            if (Current is { Kind: TaskTokenKind.Name } name && Peek(1) is { Kind: TaskTokenKind.LeftParenthesis }
                && Peek(2) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(3) is { Kind: TaskTokenKind.RightParenthesis }
                && Peek(4) is { Kind: TaskTokenKind.Equals })
            {
                _index += 5;
                return name.Name;
            }

            return null;
        }

        public TimeExpr ParseToEnd()
        {
            if (Current is null)
            {
                throw new SyntaxException(Position, "Wpisz funkcję czasu, np. 2e^(-t) + sin(3t).");
            }

            TimeExpr value = ParseSum();
            if (Current is { } extra)
            {
                throw Unexpected(extra);
            }

            if (!AllowShifted && _shifted.Count > 0)
            {
                (BigRational delay, int position) = _shifted[0];
                throw new SyntaxException(position, $"Funkcję z argumentem (t − {delay}) pomnóż przez 1(t − {delay}), np. e^(-2(t-{delay}))·1(t-{delay}); bez skoku nie ma jej w tablicy.");
            }

            return value;
        }

        private TimeExpr ParseSum()
        {
            TimeExpr left = ParseProduct();
            while (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } op)
            {
                _index++;
                TimeExpr right = ParseProduct();
                left = op.Kind == TaskTokenKind.Plus ? left + right : left - right;
            }

            return left;
        }

        private TimeExpr ParseProduct()
        {
            TimeExpr left = ParseUnary();
            while (Current is { } next)
            {
                if (next.Kind == TaskTokenKind.Times)
                {
                    _index++;
                    left = Multiply(left, ParseUnary(), next.Position);
                }
                else if (next.Kind == TaskTokenKind.Divide)
                {
                    _index++;
                    TimeExpr divisor = ParseUnary();
                    if (!divisor.IsConstant(out RationalFunction value))
                    {
                        throw new SyntaxException(next.Position, "Dzielenie przez funkcję czasu (np. 1/t) nie ma transformaty w tablicy. Dzielić można tylko przez stałą, np. t/2 albo t/R.");
                    }

                    if (value.IsZero)
                    {
                        throw new SyntaxException(next.Position, "Dzielenie przez zero. Popraw mianownik.");
                    }

                    left = left.Times(value.Inverse());
                }
                else if (StartsFactor(next))
                {
                    left = Multiply(left, ParsePower(), next.Position);
                }
                else
                {
                    break;
                }
            }

            return left;
        }

        private static bool StartsFactor(TaskToken token) => token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.Variable
            or TaskTokenKind.Name or TaskTokenKind.Function or TaskTokenKind.UnitStep or TaskTokenKind.Delta or TaskTokenKind.Pi;

        private TimeExpr ParseUnary()
        {
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                _index++;
                TimeExpr operand = ParseUnary();
                return sign.Kind == TaskTokenKind.Minus ? -operand : operand;
            }

            return ParsePower();
        }

        private TimeExpr ParsePower() => ApplyPower(ParseAtom());

        // value^n with an integer 0 ≤ n ≤ 20: t², (t + 1)², sin²(t) written as sin(t)^2.
        private TimeExpr ApplyPower(TimeExpr value)
        {
            if (Current is not { Kind: TaskTokenKind.Caret } caret)
            {
                return value;
            }

            _index++;
            int exponent = ReadExponent(caret.Position);
            TimeExpr result = Constant(RationalFunction.One);
            for (int i = 0; i < exponent; i++)
            {
                result = Multiply(result, value, caret.Position);
            }

            return result;
        }

        private int ReadExponent(int caretPosition)
        {
            const string Message = "Wykładnik potęgi musi być liczbą całkowitą od 0 do 20, np. t^2. Funkcja z innym wykładnikiem (np. t^(1/2), 1/t) nie ma transformaty w tablicy.";
            bool parenthesis = Current is { Kind: TaskTokenKind.LeftParenthesis };
            if (parenthesis)
            {
                _index++;
            }

            if (Current is not { Kind: TaskTokenKind.Number } number || !number.Number.IsInteger || number.Number > MaxExponent)
            {
                throw new SyntaxException(Current?.Position ?? caretPosition, Message);
            }

            _index++;
            if (parenthesis)
            {
                if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                {
                    throw new SyntaxException(number.Position, Message);
                }

                _index++;
            }

            return (int)number.Number.Numerator;
        }

        private TimeExpr ParseAtom()
        {
            if (Current is not { } token)
            {
                throw new SyntaxException(textLength, "Wyrażenie kończy się za wcześnie. Dopisz brakujący składnik.");
            }

            switch (token.Kind)
            {
                case TaskTokenKind.Number:
                    _index++;
                    return Constant(ParamValue.Of(token.Number));
                case TaskTokenKind.Variable when token.Name == "t":
                    _index++;
                    return Time();
                case TaskTokenKind.Variable:
                    throw new SyntaxException(token.Position, "W funkcji czasu zmienną jest t, a nie s. Funkcję zmiennej s wpisz jako F(s) = …");
                case TaskTokenKind.Name when Peek(1) is { Kind: TaskTokenKind.LeftParenthesis } && Peek(2) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(3) is { Kind: TaskTokenKind.RightParenthesis }:
                    throw new SyntaxException(token.Position, $"„{token.Name}(t)” to niewiadoma funkcja. Tu wpisz znaną funkcję czasu, np. 2e^(-t) albo t·sin(3t).");
                case TaskTokenKind.Name:
                    return Parameter(token);
                case TaskTokenKind.LeftParenthesis:
                    _index++;
                    TimeExpr inner = ParseSum();
                    ExpectRight();
                    return inner;
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    return Exponential(token);
                case TaskTokenKind.Function when token.Name is "sin" or "cos" or "sinh" or "cosh":
                    return Wave(token);
                case TaskTokenKind.Function when token.Name == "sqrt":
                    return Root(token);
                case TaskTokenKind.Function:
                    throw new SyntaxException(token.Position, $"Funkcja „{token.Text}” nie ma transformaty w tablicy. {TableHint}");
                case TaskTokenKind.UnitStep:
                    _index++;
                    return Of(new TimeWave(RationalFunction.One, 0, RationalFunction.Zero, delay: ShiftArgument(token, "1")));
                case TaskTokenKind.Delta:
                    _index++;
                    return Of(new TimeImpulse(RationalFunction.One, delay: ShiftArgument(token, "δ")));
                case TaskTokenKind.Pi:
                    throw new SyntaxException(token.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
                case TaskTokenKind.LeftBracket or TaskTokenKind.RightBracket:
                    throw new SyntaxException(token.Position, "Użyj zwykłych nawiasów ( ).");
                case TaskTokenKind.Prime or TaskTokenKind.Derivative:
                    throw new SyntaxException(token.Position, Derivatives);
                default:
                    throw Unexpected(token);
            }
        }

        private TimeExpr Parameter(TaskToken token)
        {
            if (!Symbol.TryCreate(token.Name, out Symbol? symbol, out string? message))
            {
                throw new SyntaxException(token.Position, message);
            }

            _index++;
            return Constant(RationalFunction.Of(symbol));
        }

        // e^(at), e^-at, e^-2t, exp(at).
        private TimeExpr Exponential(TaskToken token)
        {
            _index++;
            TimeExpr exponent;
            if (token.Name == "exp")
            {
                if (Current is not { Kind: TaskTokenKind.LeftParenthesis })
                {
                    throw new SyntaxException(Position, "Po „exp” wpisz wykładnik w nawiasie, np. exp(-2t).");
                }

                _index++;
                exponent = ParseSum();
                ExpectRight();
            }
            else
            {
                if (Current is not { Kind: TaskTokenKind.Caret })
                {
                    throw new SyntaxException(token.Position, "„e” to liczba niewymierna, a program liczy dokładnie na ułamkach. Funkcję wykładniczą wpisz z wykładnikiem, np. e^(-2t).");
                }

                _index++;
                if (Current is { Kind: TaskTokenKind.LeftParenthesis })
                {
                    _index++;
                    exponent = ParseSum();
                    ExpectRight();
                }
                else
                {
                    exponent = ShortArgument();
                }
            }

            (RationalFunction rate, BigRational delay) = LinearOfTime(exponent, token.Position, "Wykładnik e musi mieć postać a·t albo a(t − τ), np. e^(-2t), e^(-t/3), e^(-at) albo e^(-2(t-1)); inny wykładnik nie ma transformaty w tablicy.");
            return Shifted(new TimeWave(RationalFunction.One, 0, rate, delay: delay), token.Position);
        }

        // sin 3t, sin(3t), cos ωt, sinh(2t), cosh t.
        private TimeExpr Wave(TaskToken token)
        {
            _index++;
            TimeExpr argument;
            if (Current is { Kind: TaskTokenKind.LeftParenthesis })
            {
                _index++;
                argument = ParseSum();
                ExpectRight();
            }
            else
            {
                argument = ShortArgument();
            }

            (RationalFunction frequency, BigRational delay) = LinearOfTime(argument, token.Position, $"Argument {token.Name} musi mieć postać ω·t albo ω(t − τ), np. {token.Name}(3t), {token.Name}(ωt) albo {token.Name}(3(t-2)).");
            if (frequency.IsZero)
            {
                return Constant(token.Name is "cos" or "cosh" ? RationalFunction.One : RationalFunction.Zero);
            }

            WaveShape shape = token.Name switch
            {
                "sin" => WaveShape.Sine,
                "cos" => WaveShape.Cosine,
                "sinh" => WaveShape.HyperbolicSine,
                _ => WaveShape.HyperbolicCosine,
            };
            return Shifted(new TimeWave(RationalFunction.One, 0, RationalFunction.Zero, shape, frequency, delay), token.Position);
        }

        // sqrt(2), sqrt(3/4): an exact root of a non-negative number (D26).
        private TimeExpr Root(TaskToken token)
        {
            _index++;
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis })
            {
                throw new SyntaxException(Position, "Po „sqrt” wpisz liczbę w nawiasie, np. sqrt(2).");
            }

            _index++;
            int start = Position;
            TimeExpr inside = ParseSum();
            ExpectRight();
            if (!inside.IsConstant(out RationalFunction value) || ParamValue.AsNumber(value) is not { Sign: >= 0 } number)
            {
                throw new SyntaxException(start, "Pod pierwiastkiem wpisz liczbę nieujemną, np. sqrt(2).");
            }

            return Constant(Surds.Sqrt(number));
        }

        // Without parentheses: [sign] [number] [parameters] t, e.g. e^-2t, sin 3t, cos ωt; a power of t stays (and is refused later).
        private TimeExpr ShortArgument()
        {
            TimeExpr factor = Constant(RationalFunction.One);
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                factor = sign.Kind == TaskTokenKind.Minus ? -factor : factor;
                _index++;
            }

            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                factor = factor.Times(ParamValue.Of(number.Number));
                _index++;
            }

            while (Current is { Kind: TaskTokenKind.Name } name)
            {
                factor = factor.Times(Parameter(name).Terms[0].Coefficient);
            }

            if (Current is not { Kind: TaskTokenKind.Variable, Name: "t" } time)
            {
                throw new SyntaxException(Position, "Argument funkcji wpisz w nawiasie, np. e^(-2t) albo sin(3t).");
            }

            _index++;
            return Multiply(factor, ApplyPower(Time()), time.Position);
        }

        // a·t, or a·t + b = a(t − τ) with τ = −b/a a number > 0 (the term then starts at τ).
        private static (RationalFunction Factor, BigRational Delay) LinearOfTime(TimeExpr argument, int position, string message)
        {
            RationalFunction factor = RationalFunction.Zero;
            RationalFunction constant = RationalFunction.Zero;
            foreach (TimeExprTerm term in argument.Terms)
            {
                if (term is not TimeWave { Shape: WaveShape.Plain, Delay.IsZero: true, Power: 0 or 1 } wave || !wave.Rate.IsZero)
                {
                    throw new SyntaxException(position, message);
                }

                if (wave.Power == 1)
                {
                    factor = wave.Coefficient;
                }
                else
                {
                    constant = wave.Coefficient;
                }
            }

            if (constant.IsZero)
            {
                return (factor, BigRational.Zero);
            }

            if (factor.IsZero || ParamValue.AsNumber(Surds.Reduce(-constant / factor)) is not { Sign: > 0 } delay)
            {
                throw new SyntaxException(position, message);
            }

            return (factor, delay);
        }

        // A term with the argument a(t − τ): it is in the table only together with 1(t − τ), which must follow (or come from the interval).
        private TimeExpr Shifted(TimeWave wave, int position)
        {
            if (!wave.Delay.IsZero)
            {
                _shifted.Add((wave.Delay, position));
            }

            return Of(wave);
        }

        // (t) or (t − τ) with a number τ ≥ 0, after 1 or δ.
        private BigRational ShiftArgument(TaskToken token, string name)
        {
            string message = $"Po {name} wpisz argument (t) albo (t − τ) z liczbą τ ≥ 0, np. {name}(t-2).";
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis } || Peek(1) is not { Kind: TaskTokenKind.Variable, Name: "t" })
            {
                throw new SyntaxException(token.Position, message);
            }

            _index += 2;
            BigRational delay = BigRational.Zero;
            if (Current is { Kind: TaskTokenKind.Minus } && Peek(1) is { Kind: TaskTokenKind.Pi } pi)
            {
                throw new SyntaxException(pi.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
            }

            if (Current is { Kind: TaskTokenKind.Minus } && Peek(1) is { Kind: TaskTokenKind.Number } number)
            {
                delay = number.Number;
                _index += 2;
                if (Current is { Kind: TaskTokenKind.Divide } && Peek(1) is { Kind: TaskTokenKind.Number } below && !below.Number.IsZero)
                {
                    delay /= below.Number;
                    _index += 2;
                }
            }

            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                throw new SyntaxException(Current?.Position ?? token.Position, message);
            }

            _index++;
            return delay;
        }

        private TimeExpr Multiply(TimeExpr left, TimeExpr right, int position)
        {
            TimeExpr product = left.TryMultiply(right) ?? throw new SyntaxException(position, "Tego iloczynu nie da się zapisać dokładnie: skok 1(t − τ) przesuwa tylko wielomiany i funkcje z argumentem (t − τ), np. t·1(t-2) albo e^(-(t-2))·1(t-2); impuls mnoży się tylko przez stałą.");
            foreach ((TimeExpr step, TimeExpr other) in new[] { (left, right), (right, left) })
            {
                if (step.Terms is [TimeWave { Power: 0, Shape: WaveShape.Plain, Delay.IsZero: false } s] && s.Rate.IsZero)
                {
                    int count = other.Terms.Count(t => t.Delay == s.Delay && t is TimeWave w && !(w is { Power: 0, Shape: WaveShape.Plain } && w.Rate.IsZero));
                    for (int i = 0; i < count && _shifted.FindIndex(p => p.Delay == s.Delay) is var at && at >= 0; i++)
                    {
                        _shifted.RemoveAt(at);
                    }
                }
            }

            return product;
        }

        private void ExpectRight()
        {
            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                throw new SyntaxException(Position, "Brakuje nawiasu zamykającego „)”.");
            }

            _index++;
        }

        private static TimeExpr Constant(RationalFunction value) => Of(new TimeWave(value, 0, RationalFunction.Zero));

        private static TimeExpr Time() => Of(new TimeWave(RationalFunction.One, 1, RationalFunction.Zero));

        private static TimeExpr Of(TimeExprTerm term) => TimeExpr.Of(term);

        private static SyntaxException Unexpected(TaskToken token) => token.Kind switch
        {
            TaskTokenKind.RightParenthesis => new SyntaxException(token.Position, "Nawias zamykający „)” nie ma pary. Dopisz „(” albo usuń „)”."),
            TaskTokenKind.Prime or TaskTokenKind.Derivative => new SyntaxException(token.Position, Derivatives),
            TaskTokenKind.Equals => new SyntaxException(token.Position, "Wpisz samą funkcję albo f(t) = … z jednym znakiem „=”."),
            _ => new SyntaxException(token.Position, $"W tym miejscu nie pasuje „{token.Text}”. Sprawdź zapis funkcji, np. 3te^(-2t) + sin(3t)."),
        };
    }

    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        public ParseError Error { get; } = new(position, message);
    }
}
