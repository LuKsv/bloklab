using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Reads a linear differential equation with constant coefficients typed like on paper (D24, docs/DSL.md §10):
/// <c>x'' + 4x' + 13x = 0, x(0) = 1, x'(0) = 0</c>, <c>3x' + e^(-t) + x = 4</c>, <c>½(z' + z) = e^(-t)</c>,
/// <c>d2y/dt2 + 2dy/dt + y = sin 2t</c>. The order is at most <see cref="MaxOrder"/>; the right side may hold constants, tⁿ, e^(at), sin ωt, cos ωt,
/// sinh, cosh, 1(t) and their products that are in the table. Initial conditions may follow after a comma, a semicolon or a new line.
/// The unknown function is the letter marked as a function: with primes (<c>x'</c>), with <c>(t)</c> or in <c>dx/dt</c>;
/// every other letter is a constant parameter (<c>L i' + R i = E</c>, <c>x'' + ω²x = 0, x(0) = A</c>).
/// </summary>
/// <remarks>
/// Multiplication without a sign has the same precedence as <c>*</c> and <c>/</c> and goes from the left, so
/// <c>1/2(z' + z)</c> is <c>½(z′ + z)</c>, as on paper.
/// </remarks>
public static class OdeParser
{
    private const int MaxExponent = 20;

    /// <summary>The highest order of an equation the program solves (docs/DSL.md §10).</summary>
    public const int MaxOrder = 8;

    private static readonly RationalFunction MinusOne = ParamValue.Of(new BigRational(-1));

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
            int equationIndex = segments.FindIndex(s => !LooksLikeCondition(s));
            if (equationIndex < 0)
            {
                throw new SyntaxException(segments[0][0].Position, "Brakuje równania: wpisane są same warunki początkowe. Wpisz np. x' + 2x = 0.");
            }

            var state = new State { Unknown = FindUnknown(segments[equationIndex]) };
            LinearOde equation = new Parser(segments[equationIndex], state, text.Length).ParseEquation();
            var conditions = ImmutableSortedDictionary.CreateBuilder<int, RationalFunction>();
            for (int i = 0; i < segments.Count; i++)
            {
                if (i != equationIndex)
                {
                    (int order, RationalFunction value, int position) = new Parser(segments[i], state, text.Length).ParseCondition();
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

            task = new OdeTask(equation, conditions.ToImmutable()) { Typed = TypedEquation.Show(segments[equationIndex]) };
            error = null;
            return true;
        }
        catch (SyntaxException e)
        {
            error = e.Error;
            return false;
        }
    }

    /// <summary>Parses a value typed into a field of an initial condition: <c>2</c>, <c>-1/2</c>, <c>0,5</c>, <c>⅔</c>, <c>A</c>, <c>U/R</c>; empty means 0.</summary>
    public static bool TryParseValue(string text, out RationalFunction value, [NotNullWhen(false)] out ParseError? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        value = RationalFunction.Zero;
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

    // The unknown: the one name written as a function (x', x(t), dx/dt); null when there is none.
    private static string? FindUnknown(List<TaskToken> tokens)
    {
        string? unknown = null;
        for (int i = 0; i < tokens.Count; i++)
        {
            TaskToken token = tokens[i];
            bool marked = token switch
            {
                { Kind: TaskTokenKind.Derivative, Name.Length: > 0 } => true,
                { Kind: TaskTokenKind.Name } when i > 0 && (tokens[i - 1] is { Kind: TaskTokenKind.Derivative, Name.Length: 0 }
                    || (i > 1 && tokens[i - 1].Kind == TaskTokenKind.LeftParenthesis && tokens[i - 2] is { Kind: TaskTokenKind.Derivative, Name.Length: 0 })) => true,
                { Kind: TaskTokenKind.Name } => (i + 1 < tokens.Count && tokens[i + 1].Kind == TaskTokenKind.Prime)
                    || (i + 3 < tokens.Count && tokens[i + 1].Kind == TaskTokenKind.LeftParenthesis && tokens[i + 2] is { Kind: TaskTokenKind.Variable, Name: "t" } && tokens[i + 3].Kind == TaskTokenKind.RightParenthesis),
                _ => false,
            };
            if (!marked)
            {
                continue;
            }

            if (unknown is null)
            {
                unknown = token.Name;
            }
            else if (unknown != token.Name)
            {
                throw new SyntaxException(token.Position, $"W równaniu może być jedna niewiadoma funkcja: jest „{unknown}”, a tu „{token.Name}”. Litery bez (t) i bez ′ są stałymi parametrami.");
            }
        }

        return unknown;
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

        public List<MathNode> Identities { get; } = [];

        public bool Leibniz { get; set; }
    }

    // A linear combination of the derivatives of the unknown and of known functions of time.
    private readonly record struct Form(ImmutableArray<OdeTerm> Terms)
    {
        public static Form Constant(RationalFunction value) =>
            new(value.IsZero ? [] : [new OdeTerm(value, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero))]);

        public static Form Known(ParamTimeTerm term) =>
            new(term.Coefficient.IsZero ? [] : [new OdeTerm(term.Coefficient, 0, term.WithCoefficient(RationalFunction.One))]);

        public bool IsConstant => Terms.All(t => !t.IsShifted && t.Known is { Power: 0, Shape: TimeShape.Plain } k && k.Rate.IsZero);

        public bool HasShifted => Terms.Any(t => t.IsShifted);

        public static Form Shifted(BigRational delay, bool impulse) =>
            new([new OdeTerm(RationalFunction.One, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero)) { Delay = delay, Impulse = impulse }]);

        public bool HasUnknown => Terms.Any(t => t.IsUnknown);

        public RationalFunction ConstantValue => Terms.Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient);

        public Form Scaled(RationalFunction factor) =>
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
            if (Current is { Kind: TaskTokenKind.Equals } doubled)
            {
                throw new SyntaxException(doubled.Position, "Wpisz jeden znak „=”, a nie „==”.");
            }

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
                throw new SyntaxException(0, "W równaniu nie ma niewiadomej funkcji. Oznacz ją pochodną albo (t), np. x' + 2x = 1 albo x'(t) + 2x(t) = 1; same litery (A, R, ω) to stałe parametry.");
            }

            try
            {
                return new LinearOde(state.Unknown, left.Terms, right.Terms, state.Leibniz ? DerivativeNotation.Leibniz : DerivativeNotation.Prime)
                {
                    Identities = [.. state.Identities.Distinct()],
                };
            }
            catch (ArgumentException)
            {
                throw new SyntaxException(equalsPosition, $"W równaniu nie ma pochodnej {state.Unknown}′ (albo pochodne się skracają), więc to nie jest równanie różniczkowe.");
            }
        }

        public (int Order, RationalFunction Value, int Position) ParseCondition()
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

            ExpectInitialPoint();
            if (Current is not { Kind: TaskTokenKind.Equals })
            {
                throw new SyntaxException(Position, "Po warunku x(0) wpisz „=” i wartość, np. x(0) = 1.");
            }

            _index++;
            RationalFunction value = ParseConstantToEnd();
            return (order, value, first.Position);
        }

        // „(0)”, „(0+)”, „(0⁺)”, „(0-)” after the name of a condition; any other point is an error, never silently t = 0.
        private void ExpectInitialPoint()
        {
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis } open)
            {
                throw new SyntaxException(Position, "Warunek początkowy zapisz z punktem w nawiasie, np. x(0) = 1.");
            }

            TaskToken? point = _index + 1 < tokens.Count ? tokens[_index + 1] : null;
            bool zero = point is { Kind: TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus } || point is { Kind: TaskTokenKind.Number } n && n.Number.IsZero;
            if (!zero || _index + 2 >= tokens.Count || tokens[_index + 2].Kind != TaskTokenKind.RightParenthesis)
            {
                throw new SyntaxException(point?.Position ?? open.Position, "Program rozwiązuje zagadnienie początkowe: warunki podaj w t = 0, np. x(0) = 2.");
            }

            _index += 3;
        }

        public RationalFunction ParseConstantToEnd()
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
                throw new SyntaxException(start, "Wartość warunku początkowego musi być stałą: liczbą albo parametrem, np. 2, -1/2 albo A.");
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
                        throw new SyntaxException(next.Position, "Dzielić można tylko przez stałą (liczbę albo parametr). Zapisz np. x/2 albo x/R.");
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

        private Form ParsePower() => ApplyPower(ParseAtom());

        // value^n (and value^a^b = value^(a^b): a tower of exponents is read from the right, as on paper).
        private Form ApplyPower(Form value)
        {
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
                RationalFunction constant = value.ConstantValue;
                if (exponent < 0 && constant.IsZero)
                {
                    throw new SyntaxException(caret.Position, "Dzielenie przez zero: 0 w ujemnej potędze.");
                }

                return Form.Constant(exponent < 0 ? constant.Inverse().Pow(-exponent) : constant.Pow(exponent));
            }

            if (exponent < 0)
            {
                throw new SyntaxException(caret.Position, "Funkcji czasu w ujemnej potędze (np. 1/t) nie ma w tablicy transformat.");
            }

            Form result = Form.Constant(RationalFunction.One);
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
            int value = RaiseByTower((int)number.Number.Numerator);
            if (parenthesis)
            {
                if (Current is not null and not { Kind: TaskTokenKind.RightParenthesis })
                {
                    // t^(1/2), t^(2t): more than one integer in the parentheses, so the exponent itself is wrong.
                    throw new SyntaxException(number.Position, $"Wykładnik potęgi musi być liczbą całkowitą do {MaxExponent}, np. t^2.");
                }

                ExpectRight();
                value = RaiseByTower(value);
            }

            return sign * value;
        }

        // 2^3^2 = 2^(3^2): an exponent written over the exponent belongs to it (read from the right).
        private int RaiseByTower(int value)
        {
            if (Current is not { Kind: TaskTokenKind.Caret } tower)
            {
                return value;
            }

            _index++;
            int upper = ReadInteger(tower.Position);
            BigInteger raised = upper < 0 ? BigInteger.MinusOne : BigInteger.Pow(value, upper);
            if (upper < 0 || raised > MaxExponent)
            {
                throw new SyntaxException(tower.Position, $"Wykładnik potęgi musi być liczbą całkowitą do {MaxExponent}, np. t^2.");
            }

            return (int)raised;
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
                    if (ScientificNotation(token) is { } written)
                    {
                        throw new SyntaxException(token.Position, $"Zapis {written.Text} nie jest obsługiwany: wpisz {written.Value}.");
                    }

                    _index++;
                    return Form.Constant(ParamValue.Of(token.Number));
                case TaskTokenKind.Variable when token.Name == "t":
                    _index++;
                    return Form.Known(new ParamTimeTerm(RationalFunction.One, 1, RationalFunction.Zero));
                case TaskTokenKind.Variable:
                    throw new SyntaxException(token.Position, "W równaniu różniczkowym zmienną jest czas t, a nie s. Transformatę program policzy sam.");
                case TaskTokenKind.Name when token.Name == state.Unknown:
                    return Unknown(token, token.Name, 0, primesAllowed: true);
                case TaskTokenKind.Name:
                    return Parameter(token);
                case TaskTokenKind.Derivative when token.Name.Length > 0:
                    state.Leibniz = true;
                    return Unknown(token, token.Name, token.Order, primesAllowed: false);
                case TaskTokenKind.Derivative:
                    return Operator(token);
                case TaskTokenKind.LeftParenthesis:
                    _index++;
                    Form inner = ParseSum();
                    ExpectRight();
                    return inner;
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    return Exponential(token);
                case TaskTokenKind.Function when token.Name is "sin" or "cos" or "sinh" or "cosh":
                    return Trigonometric(token);
                case TaskTokenKind.Function when token.Name == "sqrt":
                    throw new SyntaxException(token.Position, "Pierwiastek √ zwykle nie jest liczbą wymierną, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną albo oznacz stałą literą (parametrem), np. a.");
                case TaskTokenKind.Function:
                    throw new SyntaxException(token.Position, $"Funkcji „{token.Text}” nie ma w tablicy transformat. Można użyć: e^(at), sin, cos, sinh, cosh, tⁿ i stałych.");
                case TaskTokenKind.UnitStep:
                    return UnitStep(token);
                case TaskTokenKind.Delta:
                    _index++;
                    return Form.Shifted(ShiftArgument(token, "δ"), impulse: true);
                case TaskTokenKind.Pi:
                    throw new SyntaxException(token.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
                case TaskTokenKind.LeftBracket or TaskTokenKind.RightBracket:
                    throw new SyntaxException(token.Position, "Użyj zwykłych nawiasów ( ).");
                case TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus:
                    throw new SyntaxException(token.Position, "Zapis 0⁺ pasuje tylko do warunku początkowego, np. x(0+) = 1, oddzielonego przecinkiem.");
                default:
                    throw Unexpected(token);
            }
        }

        // d/dt x, d/dt(x), d^2/dt^2 x: the operator before the unknown, the same as dx/dt.
        private Form Operator(TaskToken token)
        {
            const string Hint = "Po d/dt wpisz niewiadomą funkcję, np. d/dt x, albo zapisz pochodną jako dx/dt lub x'.";
            bool parenthesis = Peek(1) is { Kind: TaskTokenKind.LeftParenthesis } && Peek(2) is { Kind: TaskTokenKind.Name };
            TaskToken? name = parenthesis ? Peek(2) : Peek(1);
            if (name is not { Kind: TaskTokenKind.Name } || name.Name != state.Unknown)
            {
                throw new SyntaxException(token.Position, Hint);
            }

            _index += parenthesis ? 2 : 1;
            state.Leibniz = true;
            Form form = Unknown(token, name.Name, token.Order, primesAllowed: false);
            if (parenthesis)
            {
                ExpectRight();
            }

            return form;
        }

        // A constant such as A, R_1, ω.
        private Form Parameter(TaskToken token)
        {
            if (!Symbol.TryCreate(token.Name, out Symbol? symbol, out string? message))
            {
                throw new SyntaxException(token.Position, message);
            }

            _index++;
            return Form.Constant(RationalFunction.Of(symbol));
        }

        private Form Unknown(TaskToken token, string name, int order, bool primesAllowed)
        {
            if (state.Unknown != name)
            {
                throw new SyntaxException(token.Position, $"W równaniu może być jedna niewiadoma funkcja: jest „{state.Unknown}”, a tu „{name}”. Litery bez (t) i bez ′ są stałymi parametrami.");
            }

            _index++;
            if (primesAllowed && Current is { Kind: TaskTokenKind.Prime } prime)
            {
                order = prime.Order;
                _index++;
            }

            if (order > MaxOrder)
            {
                throw new SyntaxException(token.Position, $"Program rozwiązuje równania do rzędu {MaxOrder}, a tu jest pochodna rzędu {order}. Sprawdź liczbę primów.");
            }

            if (Current is { Kind: TaskTokenKind.LeftParenthesis })
            {
                if (Peek(1) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(2) is { Kind: TaskTokenKind.RightParenthesis })
                {
                    _index += 3;
                    if (Current is { Kind: TaskTokenKind.Prime } late)
                    {
                        throw new SyntaxException(late.Position, $"Zapisz pochodną jako {name}'(t) albo {name}'.");
                    }
                }
                else if (Peek(1) is { Kind: TaskTokenKind.Number or TaskTokenKind.ZeroPlus or TaskTokenKind.ZeroMinus })
                {
                    throw new SyntaxException(Current.Position, "Warunek początkowy oddziel od równania przecinkiem, np. x' + x = 0, x(0) = 1.");
                }
            }

            return new Form([new OdeTerm(RationalFunction.One, order, null)]);
        }

        // 1e5, 2.5e-3 written without spaces: the number, the letter e and an exponent right after it.
        private (string Text, string Value)? ScientificNotation(TaskToken number)
        {
            int end = number.Position + number.Text.Length;
            if (Peek(1) is not { Kind: TaskTokenKind.Function, Name: "e" } letter || letter.Position != end)
            {
                return null;
            }

            int next = 2;
            bool negative = false;
            if (Peek(next) is { Kind: TaskTokenKind.Minus } minus && minus.Position == letter.Position + 1)
            {
                negative = true;
                next++;
            }

            if (Peek(next) is not { Kind: TaskTokenKind.Number } power || power.Position != Peek(next - 1)!.Position + Peek(next - 1)!.Text.Length || !power.Number.IsInteger || power.Number > 30)
            {
                return null;
            }

            string text = number.Text + "e" + (negative ? "-" : "") + power.Text;
            return (text, ShiftPoint(number.Text, negative ? -(int)power.Number.Numerator : (int)power.Number.Numerator));
        }

        // The decimal point of a number moved by k places (k < 0: to the left), written plainly: 2.5, −3 → 0.0025.
        private static string ShiftPoint(string number, int k)
        {
            char separator = number.Contains(',', StringComparison.Ordinal) ? ',' : '.';
            int point = number.IndexOfAny(['.', ',']);
            string digits = point < 0 ? number : number.Remove(point, 1);
            int position = (point < 0 ? number.Length : point) + k;
            string result = position <= 0
                ? "0" + separator + new string('0', -position) + digits
                : position >= digits.Length
                    ? digits + new string('0', position - digits.Length)
                    : digits[..position] + separator + digits[position..];
            string whole = result.Split(separator)[0].TrimStart('0');
            string fraction = result.Contains(separator, StringComparison.Ordinal) ? result.Split(separator)[1].TrimEnd('0') : "";
            return (whole.Length == 0 ? "0" : whole) + (fraction.Length == 0 ? "" : separator + fraction);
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
                    throw new SyntaxException(token.Position, "„e” to liczba niewymierna, jak π, a program liczy dokładnie na ułamkach. Funkcję wykładniczą wpisz z wykładnikiem, np. e^(-2t).");
                }

                _index++;
                if (Current is { Kind: TaskTokenKind.LeftParenthesis })
                {
                    _index++;
                    exponent = ParseSum();
                    ExpectRight();
                    exponent = ApplyPower(exponent);
                }
                else
                {
                    exponent = ShortArgument();
                }
            }

            RationalFunction rate = MultipleOfTime(exponent, token.Position, "Wykładnik e musi mieć postać a·t, np. e^(-2t), e^(-t/3) albo e^(-at).");
            return Form.Known(new ParamTimeTerm(RationalFunction.One, 0, rate));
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

            RationalFunction omega = MultipleOfTime(argument, token.Position, $"Argument {token.Name} musi mieć postać ω·t, np. {token.Name}(3t) albo {token.Name}(ωt).");
            if (omega.IsZero)
            {
                return Form.Constant(token.Name is "cos" or "cosh" ? RationalFunction.One : RationalFunction.Zero);
            }

            RationalFunction half = ParamValue.Of(new BigRational(1, 2));
            RationalFunction sign = ParamValue.IsNegative(omega) ? MinusOne : RationalFunction.One;
            RationalFunction zero = RationalFunction.Zero;
            return token.Name switch
            {
                "sin" => Form.Known(new ParamTimeTerm(sign, 0, zero, TimeShape.Sine, ParamValue.Abs(omega))),
                "cos" => Form.Known(new ParamTimeTerm(RationalFunction.One, 0, zero, TimeShape.Cosine, ParamValue.Abs(omega))),
                "sinh" => Form.Known(new ParamTimeTerm(half, 0, omega)).Plus(Form.Known(new ParamTimeTerm(-half, 0, -omega))),
                _ => Form.Known(new ParamTimeTerm(half, 0, omega)).Plus(Form.Known(new ParamTimeTerm(half, 0, -omega))),
            };
        }

        // Without parentheses: [sign] [number] t, e.g. e^-2t, sin 3t.
        private Form ShortArgument()
        {
            RationalFunction factor = RationalFunction.One;
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                factor = sign.Kind == TaskTokenKind.Minus ? MinusOne : RationalFunction.One;
                _index++;
            }

            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                factor *= ParamValue.Of(number.Number);
                _index++;
            }

            if (Current is not { Kind: TaskTokenKind.Variable, Name: "t" })
            {
                throw new SyntaxException(Position, "Argument funkcji wpisz w nawiasie, np. e^(-2t) albo sin(3t).");
            }

            TaskToken time = Current;
            _index++;
            Form raised = ApplyPower(Form.Known(new ParamTimeTerm(RationalFunction.One, 1, RationalFunction.Zero)));
            return Multiply(Form.Constant(factor), raised, time.Position);
        }

        private static RationalFunction MultipleOfTime(Form form, int position, string message)
        {
            if (form.Terms.IsEmpty)
            {
                return RationalFunction.Zero;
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
            BigRational delay = ShiftArgument(token, "1");
            return delay.IsZero ? Form.Constant(RationalFunction.One) : Form.Shifted(delay, impulse: false);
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
                throw new SyntaxException(position, "Niewiadomą można mnożyć tylko przez stałą: liczbę albo parametr (równanie liniowe o stałych współczynnikach).");
            }

            if (left.HasShifted || right.HasShifted)
            {
                throw new SyntaxException(position, "Skok 1(t − τ) i impuls δ(t − τ) można mnożyć tylko przez stałą. Iloczyn z inną funkcją rozpisz osobno.");
            }

            var terms = new List<ParamTimeTerm>();
            foreach (OdeTerm a in left.Terms)
            {
                foreach (OdeTerm b in right.Terms)
                {
                    terms.AddRange(TimeCalculus.Product(a.KnownWithCoefficient!, b.KnownWithCoefficient!));
                    if (a.Known!.Shape != TimeShape.Plain && b.Known!.Shape != TimeShape.Plain)
                    {
                        // sin·cos, sin²: the product-to-sum formula is shown in the solution.
                        MathNode first = TimeDisplay.Magnitude(a.Known!);
                        MathNode product = a.Known == b.Known
                            ? new MathNode.Power(first, new MathNode.Number(2))
                            : MathNode.ProductOf(first, TimeDisplay.Magnitude(b.Known!));
                        state.Identities.Add(MathNode.EquationOf(product, TimeDisplay.Sum(TimeCalculus.Product(a.Known!, b.Known!))));
                    }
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
