// Atrybuty null; potem przestrzenie nazw algebry, wzorów i parsera.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw zapisu zadań Laplace’a.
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
// Odczyt funkcji s (np. F(s) = e^(−2s)/(s+1)); klasa statyczna.
public static class TaskSFunctionParser
{
    // Największy wykładnik.
    private const int MaxExponent = 100;

    /// <summary>Parses <paramref name="text"/>; on failure returns the first error (Polish message with a hint).</summary>
    // Czyta zadanie; przy błędzie zwraca opis z pozycją.
    public static bool TryParse(string text, [NotNullWhen(true)] out SFunctionTask? task, [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Na razie brak.
        task = null;
        // Tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            // …porażka.
            return false;
        }

        // Pusto…
        if (tokens.Count == 0)
        {
            // …podpowiedź…
            error = new ParseError(0, "Wyrażenie jest puste. Wpisz np. F(s) = 1/(s+1).");
            // …porażka.
            return false;
        }

        // Próbujemy…
        try
        {
            // …parser…
            var parser = new Parser(tokens, text.Length);
            // …zadanie…
            task = parser.ParseTask();
            // Postać wpisana (prawa strona „F(s) =”), gdy da się ją zapisać wzorem.
            task = task with { Given = GivenOf(task.Name.Length > 0 ? text[(text.IndexOf('=', StringComparison.Ordinal) + 1)..] : text, task) };
            // …bez błędu…
            error = null;
            // …sukces.
            return true;
        }
        // Błąd składni…
        catch (SyntaxException e)
        {
            // …opis…
            error = e.Error;
            // …porażka.
            return false;
        }
    }

    // The typed function as a formula (LDZ-039): only without a delay and when it reads to the same function.
    private static MathNode? GivenOf(string text, SFunctionTask task)
    {
        // Z opóźnieniem…
        if (!task.Delay.IsZero)
        {
            // …bez postaci wpisanej.
            return null;
        }

        // Wyrażenie z tekstu.
        ParseResult parsed = ExprParser.Parse(text);
        // Czytelne i ta sama funkcja: wzór z wpisanego wyrażenia, inaczej null.
        return parsed.Value is { } expr && expr.ToRationalFunction().Equals(task.Function) ? DisplayBuilder.FromExpr(expr) : null;
    }

    // Wartość: funkcja i opóźnienie.
    private readonly record struct Value(RationalFunction Function, BigRational Delay);

    // Parser zstępujący.
    private sealed class Parser(IReadOnlyList<TaskToken> tokens, int textLength)
    {
        // Pozycja.
        private int _index;

        // Bieżący token.
        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        // Pozycja w tekście.
        private int Position => Current?.Position ?? textLength;

        // Czyta całe zadanie.
        public SFunctionTask ParseTask()
        {
            // Nazwa.
            string name = "";
            // „F(s) =” na początku…
            if (HasNamePrefix())
            {
                // …nazwa…
                name = tokens[0].Name;
                // …za przedrostek.
                _index = 5;
            }

            // Wyrażenie.
            Value value = ParseSum();
            // Coś zostało…
            if (Current is { } extra)
            {
                // …błąd.
                throw Fail(extra.Position, extra.Kind is TaskTokenKind.RightParenthesis
                    ? "Nawias zamykający „)” nie ma pary. Dopisz „(” albo usuń „)”."
                    : $"Nie rozumiem „{extra.Text}” w tym miejscu. Między czynnikami wpisz * albo użyj nawiasów.");
            }

            // Zadanie.
            return new SFunctionTask(name, value.Function, value.Delay);
        }

        // Czy jest przedrostek „F(s) =”.
        private bool HasNamePrefix() =>
            tokens.Count > 5
            && tokens[0].Kind == TaskTokenKind.Name
            && tokens[1].Kind == TaskTokenKind.LeftParenthesis
            && tokens[2] is { Kind: TaskTokenKind.Variable, Name: "s" }
            && tokens[3].Kind == TaskTokenKind.RightParenthesis
            && tokens[4].Kind == TaskTokenKind.Equals;

        // Suma.
        private Value ParseSum()
        {
            // Pierwszy.
            Value left = ParseProduct();
            // Dopóki + albo −…
            while (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } op)
            {
                // …dalej…
                _index++;
                // …składnik…
                Value right = ParseProduct();
                // …różne opóźnienia…
                if (left.Delay != right.Delay)
                {
                    // …błąd…
                    throw Fail(op.Position, "Czynnik e^(−as) może stać tylko przy całym wyrażeniu, nie przy jednym składniku sumy. Wyłącz go przed nawias.");
                }

                // …suma albo różnica.
                left = new Value(op.Kind == TaskTokenKind.Plus ? left.Function + right.Function : left.Function - right.Function, left.Delay);
            }

            // Wynik.
            return left;
        }

        // Iloczyn i iloraz.
        private Value ParseProduct()
        {
            // Pierwszy.
            Value left = ParseUnary();
            // Dopóki * albo /…
            while (Current is { Kind: TaskTokenKind.Times or TaskTokenKind.Divide } op)
            {
                // …dalej…
                _index++;
                // …czynnik…
                Value right = ParseUnary();
                // …mnożenie…
                if (op.Kind == TaskTokenKind.Times)
                {
                    // …iloczyn, opóźnienia się dodają…
                    left = new Value(left.Function * right.Function, left.Delay + right.Delay);
                    // …dalej.
                    continue;
                }

                // …opóźnienie w mianowniku…
                if (right.Delay != BigRational.Zero)
                {
                    // …błąd.
                    throw Fail(op.Position, "Czynnik e^(−as) może stać w liczniku, nie w mianowniku. Użyj e^(−as) jako mnożnika całego ułamka.");
                }

                // …zero…
                if (right.Function.IsZero)
                {
                    // …błąd.
                    throw Fail(op.Position, "Dzielenie przez zero. Mianownik musi być różny od zera.");
                }

                // …iloraz.
                left = new Value(left.Function / right.Function, left.Delay);
            }

            // Wynik.
            return left;
        }

        // Znak przed czynnikiem.
        private Value ParseUnary()
        {
            // + albo −…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                // …dalej…
                _index++;
                // …czynnik…
                Value operand = ParseUnary();
                // …ze znakiem.
                return sign.Kind == TaskTokenKind.Minus ? operand with { Function = operand.Function.Negate() } : operand;
            }

            // Iloczyn bez znaku.
            return ParseAdjacency();
        }

        // Czynniki obok siebie (2s, s(s+1)).
        private Value ParseAdjacency()
        {
            // Pierwszy.
            Value left = ParsePower();
            // Dopóki kolejny zaczyna czynnik…
            while (Current is { } next && StartsFactor(next))
            {
                // …czynnik…
                Value right = ParsePower();
                // …iloczyn.
                left = new Value(left.Function * right.Function, left.Delay + right.Delay);
            }

            // Wynik.
            return left;
        }

        // Czy token zaczyna czynnik.
        private static bool StartsFactor(TaskToken token) =>
            token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.Variable
            || token.Kind == TaskTokenKind.Function && token.Name is "e" or "exp";

        // Potęga.
        private Value ParsePower()
        {
            // Podstawa.
            Value baseValue = ParseAtom();
            // Brak „^”…
            if (Current is not { Kind: TaskTokenKind.Caret } caret)
            {
                // …podstawa.
                return baseValue;
            }

            // Za „^”.
            _index++;
            // Wykładnik.
            int exponent = ReadInteger(caret.Position);
            // 0 w ujemnej potędze…
            if (exponent < 0 && baseValue.Function.IsZero)
            {
                // …błąd.
                throw Fail(caret.Position, "Dzielenie przez zero. Zero nie może być w ujemnej potędze.");
            }

            // Opóźnienie w ujemnej potędze…
            if (exponent < 0 && baseValue.Delay != BigRational.Zero)
            {
                // …błąd.
                throw Fail(caret.Position, "Czynnik e^(−as) może stać w liczniku, nie w mianowniku.");
            }

            // Potęga.
            return new Value(baseValue.Function.Pow(exponent), baseValue.Delay * exponent);
        }

        // An integer exponent: 2, -1, +3, (2), (-2).
        private int ReadInteger(int caretPosition)
        {
            // Nawias…
            bool parenthesis = Current is { Kind: TaskTokenKind.LeftParenthesis };
            // …jest…
            if (parenthesis)
            {
                // …pomijamy.
                _index++;
            }

            // Znak.
            int sign = 1;
            // Jest…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } signToken)
            {
                // …minus albo plus…
                sign = signToken.Kind == TaskTokenKind.Minus ? -1 : 1;
                // …dalej.
                _index++;
            }

            // Nie liczba całkowita w zakresie…
            if (Current is not { Kind: TaskTokenKind.Number } number || !number.Number.IsInteger || number.Number > MaxExponent)
            {
                // …błąd.
                throw Fail(Current?.Position ?? caretPosition, $"Wykładnik potęgi musi być całkowity, od −{MaxExponent} do {MaxExponent}, np. s^2 albo (s+1)^(-1). Wykładnik z s jest dozwolony tylko jako e^(−as).");
            }

            // Za liczbą.
            _index++;
            // Był nawias…
            if (parenthesis)
            {
                // …brak „)”…
                if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                {
                    // …błąd.
                    throw Fail(Position, "Brakuje „)” po wykładniku.");
                }

                // …dalej.
                _index++;
            }

            // Wynik ze znakiem.
            return sign * (int)number.Number.Numerator;
        }

        // Element podstawowy.
        private Value ParseAtom()
        {
            // Koniec…
            if (Current is not { } token)
            {
                // …błąd.
                throw Fail(textLength, "Wyrażenie kończy się za wcześnie. Dopisz brakujący składnik.");
            }

            // Według rodzaju…
            switch (token.Kind)
            {
                // …liczba…
                case TaskTokenKind.Number:
                    // …dalej…
                    _index++;
                    // …stała.
                    return new Value(RationalFunction.Constant(token.Number), BigRational.Zero);
                // …s…
                case TaskTokenKind.Variable when token.Name == "s":
                    // …dalej…
                    _index++;
                    // …s.
                    return new Value(RationalFunction.Of(Symbol.S), BigRational.Zero);
                // …t…
                case TaskTokenKind.Variable:
                    // …błąd.
                    throw Fail(token.Position, "W transformacie jest zmienna s, a „t” należy do oryginału. Zapisz transformatę względem s.");
                // …nawias…
                case TaskTokenKind.LeftParenthesis:
                    // …dalej…
                    _index++;
                    // …wnętrze…
                    Value inner = ParseSum();
                    // …brak „)”…
                    if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                    {
                        // …błąd…
                        throw Fail(Position, "Brakuje nawiasu zamykającego „)”.");
                    }

                    // …dalej…
                    _index++;
                    // …wnętrze.
                    return inner;
                // …e albo exp…
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    // …opóźnienie.
                    return ParseExponential(token);
                // …inna funkcja…
                case TaskTokenKind.Function:
                    // …błąd.
                    throw Fail(token.Position, $"Funkcja „{token.Text}” nie może stać w transformacie wymiernej. Dozwolony jest tylko czynnik e^(−as).");
                // …nazwa…
                case TaskTokenKind.Name:
                    // …błąd.
                    throw Fail(token.Position, $"Nazwa „{token.Text}” nie jest liczbą. W transformacie mogą być tylko liczby i s (parametry zamień na liczby).");
                // …inne…
                default:
                    // …błąd.
                    throw Fail(token.Position, $"Nie rozumiem „{token.Text}” w tym miejscu. Oczekiwałem liczby, s albo nawiasu.");
            }
        }

        // e^(−as), e^-as, exp(−as): only a delay factor e^(−τs) with τ ≥ 0 is allowed.
        private Value ParseExponential(TaskToken token)
        {
            // Dalej.
            _index++;
            // Czy exp.
            bool exp = token.Name == "exp";
            // Brak nawiasu albo „^”…
            if (exp ? Current is not { Kind: TaskTokenKind.LeftParenthesis } : Current is not { Kind: TaskTokenKind.Caret })
            {
                // …błąd.
                throw Fail(Position, exp ? "Po „exp” wpisz argument w nawiasie, np. exp(-2s)." : "Po „e” wpisz wykładnik, np. e^(-2s).");
            }

            // Pozycja wykładnika.
            int exponentPosition = Current.Position;
            // Dalej.
            _index++;
            // Nawias.
            bool parenthesis = exp || Current is { Kind: TaskTokenKind.LeftParenthesis };
            // e^( …
            if (!exp && parenthesis)
            {
                // …dalej.
                _index++;
            }

            // Wykładnik.
            Value exponent = ReadExponentBody(parenthesis);
            // Był nawias…
            if (parenthesis)
            {
                // …brak „)”…
                if (Current is not { Kind: TaskTokenKind.RightParenthesis })
                {
                    // …błąd.
                    throw Fail(Position, "Brakuje „)” po wykładniku.");
                }

                // …dalej.
                _index++;
            }

            // Opóźnienie.
            return ToDelay(exponent, exponentPosition);
        }

        // Inside parentheses a whole sum; without them: [sign] [number] [s].
        private Value ReadExponentBody(bool parenthesis)
        {
            // W nawiasie…
            if (parenthesis)
            {
                // …cała suma.
                return ParseSum();
            }

            // Znak.
            int sign = 1;
            // Jest…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } signToken)
            {
                // …minus albo plus…
                sign = signToken.Kind == TaskTokenKind.Minus ? -1 : 1;
                // …dalej.
                _index++;
            }

            // Współczynnik.
            RationalFunction factor = RationalFunction.Constant(sign);
            // Czy coś przeczytano.
            bool any = false;
            // Liczba…
            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                // …mnożymy…
                factor *= RationalFunction.Constant(number.Number);
                // …dalej…
                _index++;
                // …przeczytano.
                any = true;
            }

            // s…
            if (Current is { Kind: TaskTokenKind.Variable, Name: "s" })
            {
                // …mnożymy…
                factor *= RationalFunction.Of(Symbol.S);
                // …dalej…
                _index++;
                // …przeczytano.
                any = true;
            }

            // Nic…
            if (!any)
            {
                // …błąd.
                throw Fail(Position, "Brakuje wykładnika. Wpisz np. e^(-2s).");
            }

            // Wykładnik.
            return new Value(factor, BigRational.Zero);
        }

        // The exponent must be −τ·s with τ ≥ 0 (a delay); the factor equals 1 for τ = 0.
        private Value ToDelay(Value exponent, int position)
        {
            // Funkcja wykładnika.
            RationalFunction f = exponent.Function;
            // Nie wielomian liczbowy w s…
            if (exponent.Delay != BigRational.Zero || f.Denominator.Variables.Count != 0 || f.Numerator.Variables.Any(v => v != Symbol.S))
            {
                // …błąd.
                throw Fail(position, "Wykładnik z s jest dozwolony tylko jako e^(−as), np. e^(-2s) (opóźnienie o a).");
            }

            // Części stała i liniowa.
            (BigRational constant, BigRational linear, bool onlyLinear) = LinearParts(f.Numerator);
            // Wyższy stopień…
            if (!onlyLinear)
            {
                // …błąd.
                throw Fail(position, "Wykładnik z s jest dozwolony tylko jako e^(−as), np. e^(-2s) (opóźnienie o a).");
            }

            // Stała…
            if (!constant.IsZero)
            {
                // …błąd.
                throw Fail(position, "Stała w wykładniku nie jest opóźnieniem. Zapisz e^(−as) bez dodatkowych składników.");
            }

            // Mianownik.
            BigRational denominator = LinearParts(f.Denominator).Constant;
            // Współczynnik przy s.
            BigRational coefficient = linear / denominator;
            // Dodatni…
            if (coefficient.Sign > 0)
            {
                // …błąd.
                throw Fail(position, "Czynnik e^(as) z dodatnim a rośnie i nie jest opóźnieniem. Opóźnienie ma postać e^(−as), a ≥ 0.");
            }

            // Czynnik 1 z opóźnieniem.
            return new Value(RationalFunction.One, -coefficient);
        }

        // c + l·s of a polynomial in s with numeric coefficients; OnlyLinear is false for a higher degree.
        private static (BigRational Constant, BigRational Linear, bool OnlyLinear) LinearParts(Algebra.Polynomial polynomial)
        {
            // Współczynniki.
            var coefficients = polynomial.CoefficientsIn(Symbol.S);
            // Funkcja lokalna: współczynnik przy potędze.
            BigRational At(int power) => power < coefficients.Count && !coefficients[coefficients.Count - 1 - power].IsZero
                ? coefficients[coefficients.Count - 1 - power].Terms[0].Coefficient
                : BigRational.Zero;
            // Wynik.
            return (At(0), At(1), coefficients.Count <= 2);
        }

        // Wyjątek z pozycją.
        private static SyntaxException Fail(int position, string message) => new(position, message);
    }

    // Wewnętrzny wyjątek z pozycją błędu.
    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        // Opis błędu.
        public ParseError Error { get; } = new(position, message);
    }
}
