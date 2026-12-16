using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Reads a linear differential equation with constant coefficients typed like on paper (D24, docs/DSL.md §10):
/// <c>x'' + 4x' + 13x = 0, x(0) = 1, x'(0) = 0</c>, <c>3x' + e^(-t) + x = 4</c>, <c>½(z' + z) = e^(-t)</c>,
/// <c>d2y/dt2 + 2dy/dt + y = sin 2t</c>. The order is any; the right side may hold constants, tⁿ, e^(at), sin ωt, cos ωt,
/// sinh, cosh, 1(t) and their products that are in the table. Initial conditions may follow after a comma, a semicolon or a new line.
/// </summary>
/// <remarks>
/// Multiplication without a sign has the same precedence as <c>*</c> and <c>/</c> and goes from the left, so
/// <c>1/2(z' + z)</c> is <c>½(z′ + z)</c>, as on paper.
/// </remarks>
public static class OdeParser
{
    private const int MaxExponent = 20;

    private static readonly BigRational MinusOne = new(-1);

    /// <summary>Parses an equation with optional conditions; on failure returns the first error (Polish message with a hint).</summary>
    public static bool TryParse(string text, [NotNullWhen(true)] out OdeTask? task, [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        task = null;
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            return false;
        }

        List<List<TaskToken>> segments = Split(tokens);
        if (segments.Count == 0)
        {
            error = new ParseError(0, "Wpisz równanie, np. x'' + 4x' + 13x = 0.");
            return false;
        }

        try
        {
            var state = new State();
            int equationIndex = segments.FindIndex(s => !LooksLikeCondition(s));
            if (equationIndex < 0)
            {
                throw new SyntaxException(segments[0][0].Position, "Brakuje równania: wpisane są same warunki początkowe. Wpisz np. x' + 2x = 0.");
            }

            LinearOde equation = new Parser(segments[equationIndex], state, text.Length).ParseEquation();
            var conditions = ImmutableSortedDictionary.CreateBuilder<int, BigRational>();
            for (int i = 0; i < segments.Count; i++)
            {
                if (i != equationIndex)
                {
                    (int order, BigRational value, int position) = new Parser(segments[i], state, text.Length).ParseCondition();
                    if (order >= equation.Order)
                    {
                        throw new SyntaxException(position, $"Równanie jest rzędu {equation.Order}, więc potrzebne są warunki do pochodnej rzędu {equation.Order - 1}. Usuń ten warunek.");
                    }

                    if (!conditions.TryAdd(order, value))
                    {
                        throw new SyntaxException(position, "Ten warunek początkowy jest wpisany dwa razy. Zostaw jeden.");
                    }
                }
            }

            task = new OdeTask(equation, conditions.ToImmutable());
            error = null;
            return true;
        }
        catch (SyntaxException e)
        {
            error = e.Error;
            return false;
        }
    }

    /// <summary>Parses a number typed into a field of an initial condition: <c>2</c>, <c>-1/2</c>, <c>0,5</c>, <c>⅔</c>; empty means 0.</summary>
    public static bool TryParseValue(string text, out BigRational value, [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        value = BigRational.Zero;
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            return false;
        }

        if (tokens.Count == 0)
        {
            return true;
        }

        try
        {
            var parser = new Parser([.. tokens], new State(), text.Length);
            value = parser.ParseConstantToEnd();
            return true;
        }
        catch (SyntaxException e)
        {
            error = e.Error;
            return false;
        }
    }

    // Splits at commas, semicolons and line breaks outside parentheses.
    private static List<List<TaskToken>> Split(IReadOnlyList<TaskToken> tokens)
    {
        var segments = new List<List<TaskToken>>();
        var current = new List<TaskToken>();
        int depth = 0;
        foreach (TaskToken token in tokens)
        {
            if (token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.LeftBracket)
            {
                depth++;
            }
            else if (token.Kind is TaskTokenKind.RightParenthesis or TaskTokenKind.RightBracket)
            {
                depth = Math.Max(0, depth - 1);
            }

            if (depth == 0 && token.Kind is TaskTokenKind.Comma or TaskTokenKind.Semicolon or TaskTokenKind.NewLine)
            {
                if (current.Count > 0)
                {
                    segments.Add(current);
                }

                current = [];
            }
            else
            {
                current.Add(token);
            }
        }

        if (current.Count > 0)
        {
            segments.Add(current);
        }

        return segments;
    }

    // x(0) = …, x'(0+) = …, dx/dt(0) = …
    private static bool LooksLikeCondition(List<TaskToken> segment)
    {
        int i = 0;
        if (i < segment.Count && segment[i].Kind == TaskTokenKind.Name)
        {
            i++;
            if (i < segment.Count && segment[i].Kind == TaskTokenKind.Prime)
            {
                i++;
            }
        }
        else if (i < segment.Count && segment[i] is { Kind: TaskTokenKind.Derivative, Name.Length: > 0 })
        {
            i++;
        }
        else
        {
            return false;
        }

        return i + 2 < segment.Count
            && segment[i].Kind == TaskTokenKind.LeftParenthesis
            && (segment[i + 1] is { Kind: TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus } || segment[i + 1] is { Kind: TaskTokenKind.Number } n && n.Number.IsZero)
            && segment[i + 2].Kind == TaskTokenKind.RightParenthesis;
    }

    private sealed class State
    {
        public string? Unknown { get; set; }

        public bool Leibniz { get; set; }
    }

    // A linear combination of the derivatives of the unknown and of known functions of time.
    private readonly record struct Form(ImmutableArray<OdeTerm> Terms)
    {
        public static Form Constant(BigRational value) =>
            new(value.IsZero ? [] : [new OdeTerm(value, 0, new TimeTerm(BigRational.One, 0, BigRational.Zero))]);

        public static Form Known(TimeTerm term) =>
            new(term.Coefficient.IsZero ? [] : [new OdeTerm(term.Coefficient, 0, new TimeTerm(BigRational.One, term.Power, term.Rate, term.Shape, term.Frequency))]);

        public bool IsConstant => Terms.All(t => t.Known is { Power: 0, Shape: TimeShape.Plain } k && k.Rate.IsZero);

        public bool HasUnknown => Terms.Any(t => t.IsUnknown);

        public BigRational ConstantValue => Terms.Aggregate(BigRational.Zero, (sum, t) => sum + t.Coefficient);

        public Form Scaled(BigRational factor) =>
            factor.IsZero ? new Form([]) : new Form([.. Terms.Select(t => t with { Coefficient = t.Coefficient * factor })]);

        public Form Plus(Form other) => new(Terms.AddRange(other.Terms));
    }

    private sealed class Parser(List<TaskToken> tokens, State state, int textLength)
    {
        private int _index;

        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        private TaskToken? Peek(int offset) => _index + offset < tokens.Count ? tokens[_index + offset] : null;

        private int Position => Current?.Position ?? textLength;

        public LinearOde ParseEquation()
        {
            Form left = ParseSum();
            if (Current is not { Kind: TaskTokenKind.Equals })
            {
                throw Current is { } token
                    ? Unexpected(token)
                    : new SyntaxException(textLength, "Brakuje znaku „=” i prawej strony równania. Dopisz np. „= 0”.");
            }

            int equalsPosition = Current.Position;
            _index++;
            if (Current is null)
            {
                throw new SyntaxException(textLength, "Po znaku „=” brakuje prawej strony. Dopisz np. 0.");
            }

            Form right = ParseSum();
            if (Current is { } extra)
            {
                throw extra.Kind == TaskTokenKind.Equals
                    ? new SyntaxException(extra.Position, "W równaniu może być tylko jeden znak „=”. Warunki początkowe oddziel przecinkiem.")
                    : Unexpected(extra);
            }

            if (state.Unknown is null)
            {
                throw new SyntaxException(0, "W równaniu nie ma niewiadomej funkcji. Wpisz np. x' + 2x = 1 (x to niewiadoma, t to czas).");
            }

            try
            {
                return new LinearOde(state.Unknown, left.Terms, right.Terms, state.Leibniz ? DerivativeNotation.Leibniz : DerivativeNotation.Prime);
            }
            catch (ArgumentException)
            {
                throw new SyntaxException(equalsPosition, $"W równaniu nie ma pochodnej {state.Unknown}′ (albo pochodne się skracają), więc to nie jest równanie różniczkowe.");
            }
        }

        public (int Order, BigRational Value, int Position) ParseCondition()
        {
            TaskToken first = Current!;
            int order = 0;
            string name;
            if (first.Kind == TaskTokenKind.Derivative)
            {
                name = first.Name;
                order = first.Order;
                _index++;
            }
            else
            {
                name = first.Name;
                _index++;
                if (Current is { Kind: TaskTokenKind.Prime } prime)
                {
                    order = prime.Order;
                    _index++;
                }
            }

            if (state.Unknown is not null && name != state.Unknown)
            {
                throw new SyntaxException(first.Position, $"Warunek dotyczy „{name}”, a niewiadomą w równaniu jest „{state.Unknown}”.");
            }

            _index += 3;
            if (Current is not { Kind: TaskTokenKind.Equals })
            {
                throw new SyntaxException(Position, "Po warunku x(0) wpisz „=” i wartość, np. x(0) = 1.");
            }

            _index++;
            BigRational value = ParseConstantToEnd();
            return (order, value, first.Position);
        }

        public BigRational ParseConstantToEnd()
        {
            int start = Position;
            if (Current is null)
            {
                throw new SyntaxException(textLength, "Brakuje wartości. Wpisz liczbę, np. 1 albo -1/2.");
            }

            Form value = ParseSum();
            if (Current is { } extra)
            {
                throw Unexpected(extra);
            }

            if (!value.IsConstant)
            {
                throw new SyntaxException(start, "Wartość warunku początkowego musi być liczbą, np. 2 albo -1/2.");
            }

            return value.ConstantValue;
        }

        private Form ParseSum()
        {
            Form left = ParseProduct();
            while (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } op)
            {
                _index++;
                Form right = ParseProduct();
                left = left.Plus(op.Kind == TaskTokenKind.Plus ? right : right.Scaled(MinusOne));
            }

            return left;
        }

        private Form ParseProduct()
        {
            Form left = ParseUnary();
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
                    Form divisor = ParseUnary();
                    if (!divisor.IsConstant)
                    {
                        throw new SyntaxException(next.Position, "Dzielić można tylko przez liczbę. Zapisz np. x/2 albo ½x.");
                    }

                    if (divisor.ConstantValue.IsZero)
                    {
                        throw new SyntaxException(next.Position, "Dzielenie przez zero. Popraw mianownik.");
                    }

                    left = left.Scaled(divisor.ConstantValue.Inverse());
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
            or TaskTokenKind.Name or TaskTokenKind.Function or TaskTokenKind.Derivative or TaskTokenKind.UnitStep or TaskTokenKind.Delta or TaskTokenKind.Pi;

        private Form ParseUnary()
        {
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                _index++;
                Form operand = ParseUnary();
                return sign.Kind == TaskTokenKind.Minus ? operand.Scaled(MinusOne) : operand;
            }

            return ParsePower();
        }

        private Form ParsePower()
        {
            Form value = ParseAtom();
            if (Current is not { Kind: TaskTokenKind.Caret } caret)
            {
                return value;
            }

            _index++;
            int exponent = ReadInteger(caret.Position);
            if (value.HasUnknown)
            {
                throw new SyntaxException(caret.Position, "Niewiadoma nie może być w potędze: równanie ma być liniowe.");
            }

            if (value.IsConstant)
            {
                BigRational constant = value.ConstantValue;
                if (exponent < 0 && constant.IsZero)
                {
                    throw new SyntaxException(caret.Position, "Dzielenie przez zero: 0 w ujemnej potędze.");
                }

                return Form.Constant(constant.Pow(exponent));
            }

            if (exponent < 0)
            {
                throw new SyntaxException(caret.Position, "Funkcji czasu w ujemnej potędze (np. 1/t) nie ma w tablicy transformat.");
            }

            Form result = Form.Constant(BigRational.One);
            for (int i = 0; i < exponent; i++)
            {
                result = Multiply(result, value, caret.Position);
            }

            return result;
        }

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
                throw new SyntaxException(Current?.Position ?? caretPosition, $"Wykładnik potęgi musi być liczbą całkowitą do {MaxExponent}, np. t^2.");
            }

            _index++;
            if (parenthesis)
            {
                ExpectRight();
            }

            return sign * (int)number.Number.Numerator;
        }

        private Form ParseAtom()
        {
            if (Current is not { } token)
            {
                throw new SyntaxException(textLength, "Wyrażenie kończy się za wcześnie. Dopisz brakujący składnik.");
            }

            switch (token.Kind)
            {
                case TaskTokenKind.Number:
                    _index++;
                    return Form.Constant(token.Number);
                case TaskTokenKind.Variable when token.Name == "t":
                    _index++;
                    return Form.Known(new TimeTerm(BigRational.One, 1, BigRational.Zero));
                case TaskTokenKind.Variable:
                    throw new SyntaxException(token.Position, "W równaniu różniczkowym zmienną jest czas t, a nie s. Transformatę program policzy sam.");
                case TaskTokenKind.Name:
                    return Unknown(token, token.Name, 0, primesAllowed: true);
                case TaskTokenKind.Derivative when token.Name.Length > 0:
                    state.Leibniz = true;
                    return Unknown(token, token.Name, token.Order, primesAllowed: false);
                case TaskTokenKind.Derivative:
                    throw new SyntaxException(token.Position, "Zapisz pochodną razem z nazwą funkcji, np. dx/dt albo d2x/dt2.");
                case TaskTokenKind.LeftParenthesis:
                    _index++;
                    Form inner = ParseSum();
                    ExpectRight();
                    return inner;
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    return Exponential(token);
                case TaskTokenKind.Function when token.Name is "sin" or "cos" or "sinh" or "cosh":
                    return Trigonometric(token);
                case TaskTokenKind.Function:
                    throw new SyntaxException(token.Position, $"Funkcji „{token.Text}” nie ma w tablicy transformat. Można użyć: e^(at), sin, cos, sinh, cosh, tⁿ i stałych.");
                case TaskTokenKind.UnitStep:
                    return UnitStep(token);
                case TaskTokenKind.Delta:
                    throw new SyntaxException(token.Position, "Równań z impulsem δ(t) program jeszcze nie rozwiązuje. Usuń δ(t) albo zastąp je inną funkcją.");
                case TaskTokenKind.Pi:
                    throw new SyntaxException(token.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
                case TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus:
                    throw new SyntaxException(token.Position, "Zapis 0⁺ pasuje tylko do warunku początkowego, np. x(0+) = 1, oddzielonego przecinkiem.");
                default:
                    throw Unexpected(token);
            }
        }

        private Form Unknown(TaskToken token, string name, int order, bool primesAllowed)
        {
            if (state.Unknown is null)
            {
                state.Unknown = name;
            }
            else if (state.Unknown != name)
            {
                throw new SyntaxException(token.Position, $"W równaniu może być jedna niewiadoma funkcja: jest „{state.Unknown}”, a tu „{name}”. Parametry zamień na liczby.");
            }

            _index++;
            if (primesAllowed && Current is { Kind: TaskTokenKind.Prime } prime)
            {
                order = prime.Order;
                _index++;
            }

            if (Current is { Kind: TaskTokenKind.LeftParenthesis })
            {
                if (Peek(1) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(2) is { Kind: TaskTokenKind.RightParenthesis })
                {
                    _index += 3;
                }
                else if (Peek(1) is { Kind: TaskTokenKind.Number or TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus })
                {
                    throw new SyntaxException(Current.Position, "Warunek początkowy oddziel od równania przecinkiem, np. x' + x = 0, x(0) = 1.");
                }
            }

            return new Form([new OdeTerm(BigRational.One, order, null)]);
        }

        // e^(at), e^-at, exp(at).
        private Form Exponential(TaskToken token)
        {
            _index++;
            Form exponent;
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
                    throw new SyntaxException(token.Position, "Po „e” wpisz wykładnik, np. e^(-2t).");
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

            BigRational rate = MultipleOfTime(exponent, token.Position, "Wykładnik e musi mieć postać a·t, np. e^(-2t) albo e^(-t/3).");
            return Form.Known(new TimeTerm(BigRational.One, 0, rate));
        }

        // sin 3t, sin(3t), cos t; sinh and cosh as sums of exponentials.
        private Form Trigonometric(TaskToken token)
        {
            _index++;
            Form argument;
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

            BigRational omega = MultipleOfTime(argument, token.Position, $"Argument {token.Name} musi mieć postać ω·t, np. {token.Name}(3t).");
            if (omega.IsZero)
            {
                return Form.Constant(token.Name is "cos" or "cosh" ? BigRational.One : BigRational.Zero);
            }

            BigRational half = new(1, 2);
            return token.Name switch
            {
                "sin" => Form.Known(new TimeTerm(omega.Sign, 0, BigRational.Zero, TimeShape.Sine, omega.Abs())),
                "cos" => Form.Known(new TimeTerm(BigRational.One, 0, BigRational.Zero, TimeShape.Cosine, omega.Abs())),
                "sinh" => Form.Known(new TimeTerm(half, 0, omega)).Plus(Form.Known(new TimeTerm(-half, 0, -omega))),
                _ => Form.Known(new TimeTerm(half, 0, omega)).Plus(Form.Known(new TimeTerm(half, 0, -omega))),
            };
        }

        // Without parentheses: [sign] [number] t, e.g. e^-2t, sin 3t.
        private Form ShortArgument()
        {
            BigRational factor = BigRational.One;
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                factor = sign.Kind == TaskTokenKind.Minus ? MinusOne : BigRational.One;
                _index++;
            }

            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                factor *= number.Number;
                _index++;
            }

            if (Current is not { Kind: TaskTokenKind.Variable, Name: "t" })
            {
                throw new SyntaxException(Position, "Argument funkcji wpisz w nawiasie, np. e^(-2t) albo sin(3t).");
            }

            _index++;
            return Form.Known(new TimeTerm(factor, 1, BigRational.Zero));
        }

        private static BigRational MultipleOfTime(Form form, int position, string message)
        {
            if (form.Terms.IsEmpty)
            {
                return BigRational.Zero;
            }

            if (form.HasUnknown || form.Terms.Any(t => t.Known is not { Power: 1, Shape: TimeShape.Plain } k || !k.Rate.IsZero))
            {
                throw new SyntaxException(position, message);
            }

            return form.ConstantValue;
        }

        private Form UnitStep(TaskToken token)
        {
            _index++;
            if (Current is { Kind: TaskTokenKind.LeftParenthesis } && Peek(1) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(2) is { Kind: TaskTokenKind.RightParenthesis })
            {
                _index += 3;
                return Form.Constant(BigRational.One);
            }

            throw new SyntaxException(token.Position, "Opóźnionego skoku 1(t − τ) program jeszcze nie rozwiązuje w równaniach. Użyj 1(t) albo stałej.");
        }

        private Form Multiply(Form left, Form right, int position)
        {
            if (left.IsConstant)
            {
                return right.Scaled(left.ConstantValue);
            }

            if (right.IsConstant)
            {
                return left.Scaled(right.ConstantValue);
            }

            if (left.HasUnknown || right.HasUnknown)
            {
                throw new SyntaxException(position, "Niewiadomą można mnożyć tylko przez liczbę (równanie liniowe o stałych współczynnikach).");
            }

            var terms = new List<TimeTerm>();
            foreach (OdeTerm a in left.Terms)
            {
                foreach (OdeTerm b in right.Terms)
                {
                    TimeTerm product = TimeCalculus.Multiply(a.KnownWithCoefficient!, b.KnownWithCoefficient!)
                        ?? throw new SyntaxException(position, "Takiego iloczynu (np. t·sin ωt albo sin·cos) nie ma jeszcze w tablicy. Rozpisz go albo użyj prostszej funkcji.");
                    terms.Add(product);
                }
            }

            return new Form([.. TimeCalculus.Combine(terms).SelectMany(t => Form.Known(t).Terms)]);
        }

        private void ExpectRight()
        {
            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                throw new SyntaxException(Position, "Brakuje nawiasu zamykającego „)”.");
            }

            _index++;
        }

        private static SyntaxException Unexpected(TaskToken token) => token.Kind switch
        {
            TaskTokenKind.RightParenthesis => new SyntaxException(token.Position, "Nawias zamykający „)” nie ma pary. Dopisz „(” albo usuń „)”."),
            TaskTokenKind.Equals => new SyntaxException(token.Position, "Po lewej stronie „=” czegoś brakuje. Wpisz np. x' + x = 1."),
            TaskTokenKind.Number => new SyntaxException(token.Position, $"Brakuje działania przed „{token.Text}”. Wpisz +, −, * albo /."),
            _ => new SyntaxException(token.Position, $"Nie rozumiem „{token.Text}” w tym miejscu."),
        };
    }

    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        public ParseError Error { get; } = new(position, message);
    }
}
