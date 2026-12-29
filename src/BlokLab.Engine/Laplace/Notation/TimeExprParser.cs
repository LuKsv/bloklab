// Atrybuty null; potem przestrzenie nazw projektu.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Reads a function of time written "like on paper" (LWE-003, D24) into a <see cref="TimeExpr"/>: the usual order of operations
/// with multiplication without a sign (<c>2t</c>, <c>3te^(-2t)</c>, <c>t^2 e^(-t)</c>), functions with or without parentheses
/// (<c>sin(3t)</c>, <c>sin 3t</c>, <c>e^-2t</c>, <c>e^(-2t)cos3t</c>: without parentheses the argument is a number, parameters and t),
/// <c>1(t − τ)</c>, <c>δ(t − τ)</c>, <c>sqrt(2)</c> and parameters (A, ω). <c>2/3t</c> is (2/3)·t. A function outside the table
/// (<c>ln t</c>, <c>1/t</c>) gets a Polish message that it has no transform in the table. An optional <c>f(t) =</c> in front names the function.
/// </summary>
// Odczyt funkcji czasu (np. f(t) = 2e^(−t) + sin 3t); klasa statyczna.
public static class TimeExprParser
{
    // Największy wykładnik.
    private const int MaxExponent = 20;

    // Komunikat o pochodnych.
    private const string Derivatives = "Pochodne są w równaniach różniczkowych. Tu wpisz samą funkcję czasu, np. 3te^(-2t).";

    // Podpowiedź z tablicą.
    private const string TableHint = "Można użyć: tⁿ, e^(at), sin, cos, sinh, cosh, 1(t − τ), δ(t − τ) i stałych.";

    /// <summary>Parses <paramref name="text"/>; <paramref name="name"/> is the name before <c>(t) =</c>, or <c>f</c> when there is none.</summary>
    // Czyta funkcję z nazwą; przy błędzie zwraca opis.
    public static bool TryParse(string text, [NotNullWhen(true)] out TimeExpr? function, out string name, [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Na razie brak.
        function = null;
        // Domyślna nazwa.
        name = "f";
        // Funkcja przedziałami…
        if (Pieces.IsPiecewise(text))
        {
            // …osobny odczyt.
            return Pieces.TryParse(text, out function, out name, out error);
        }

        // Tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            // …porażka.
            return false;
        }

        // Próbujemy…
        try
        {
            // …parser…
            var parser = new Parser([.. tokens], text.Length);
            // …nazwa…
            name = parser.ReadName() ?? name;
            // …funkcja…
            function = parser.ParseToEnd();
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

    /// <summary>Parses <paramref name="text"/> without caring about the name.</summary>
    // Czyta funkcję bez nazwy.
    public static bool TryParse(string text, [NotNullWhen(true)] out TimeExpr? function, [NotNullWhen(false)] out ParseError? error) =>
        TryParse(text, out function, out _, out error);

    /// <summary>Parses one piece of a function given by intervals: a term with an argument (t − τ) may stay without its step.</summary>
    // Czyta jeden przedział (przesunięcia dozwolone).
    internal static bool TryParsePiece(string text, [NotNullWhen(true)] out TimeExpr? function, [NotNullWhen(false)] out ParseError? error)
    {
        // Na razie brak.
        function = null;
        // Tokeny; błąd…
        if (!TaskTokenizer.TryTokenize(text, out IReadOnlyList<TaskToken>? tokens, out error))
        {
            // …porażka.
            return false;
        }

        // Próbujemy…
        try
        {
            // …funkcja…
            function = new Parser([.. tokens], text.Length) { AllowShifted = true }.ParseToEnd();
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

    // Parser zstępujący.
    private sealed class Parser(List<TaskToken> tokens, int textLength)
    {
        // Wyrazy z argumentem przesuniętym bez 1(t − τ).
        private readonly List<(BigRational Delay, int Position)> _shifted = [];

        // Pozycja.
        private int _index;

        // In a piece of a function given by intervals the step comes from the interval.
        public bool AllowShifted { get; init; }

        // Bieżący token.
        private TaskToken? Current => _index < tokens.Count ? tokens[_index] : null;

        // Token dalej.
        private TaskToken? Peek(int offset) => _index + offset < tokens.Count ? tokens[_index + offset] : null;

        // Pozycja w tekście.
        private int Position => Current?.Position ?? textLength;

        // f(t) =, x(t) =: the name of the function.
        public string? ReadName()
        {
            // „nazwa(t) =”…
            if (Current is { Kind: TaskTokenKind.Name } name && Peek(1) is { Kind: TaskTokenKind.LeftParenthesis }
                && Peek(2) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(3) is { Kind: TaskTokenKind.RightParenthesis }
                && Peek(4) is { Kind: TaskTokenKind.Equals })
            {
                // …pomijamy…
                _index += 5;
                // …nazwa.
                return name.Name;
            }

            // Brak nazwy.
            return null;
        }

        // Czyta funkcję do końca.
        public TimeExpr ParseToEnd()
        {
            // Pusto…
            if (Current is null)
            {
                // …błąd.
                throw new SyntaxException(Position, "Wpisz funkcję czasu, np. 2e^(-t) + sin(3t).");
            }

            // Wyrażenie.
            TimeExpr value = ParseSum();
            // Coś zostało…
            if (Current is { } extra)
            {
                // …błąd.
                throw Unexpected(extra);
            }

            // Przesunięty bez skoku…
            if (!AllowShifted && _shifted.Count > 0)
            {
                // …pierwszy…
                (BigRational delay, int position) = _shifted[0];
                // …błąd.
                throw new SyntaxException(position, $"Funkcję z argumentem (t − {delay}) pomnóż przez 1(t − {delay}), np. e^(-2(t-{delay}))·1(t-{delay}); bez skoku nie ma jej w tablicy.");
            }

            // Wynik.
            return value;
        }

        // Suma.
        private TimeExpr ParseSum()
        {
            // Pierwszy.
            TimeExpr left = ParseProduct();
            // Dopóki + albo −…
            while (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } op)
            {
                // …dalej…
                _index++;
                // …składnik…
                TimeExpr right = ParseProduct();
                // …suma albo różnica.
                left = op.Kind == TaskTokenKind.Plus ? left + right : left - right;
            }

            // Wynik.
            return left;
        }

        // Iloczyn i iloraz.
        private TimeExpr ParseProduct()
        {
            // Pierwszy.
            TimeExpr left = ParseUnary();
            // Dopóki są tokeny…
            while (Current is { } next)
            {
                // …razy…
                if (next.Kind == TaskTokenKind.Times)
                {
                    // …dalej…
                    _index++;
                    // …iloczyn.
                    left = Multiply(left, ParseUnary(), next.Position);
                }
                // …dzielenie…
                else if (next.Kind == TaskTokenKind.Divide)
                {
                    // …dalej…
                    _index++;
                    // …dzielnik…
                    TimeExpr divisor = ParseUnary();
                    // …nie stały…
                    if (!divisor.IsConstant(out RationalFunction value))
                    {
                        // …błąd…
                        throw new SyntaxException(next.Position, "Dzielenie przez funkcję czasu (np. 1/t) nie ma transformaty w tablicy. Dzielić można tylko przez stałą, np. t/2 albo t/R.");
                    }

                    // …zero…
                    if (value.IsZero)
                    {
                        // …błąd…
                        throw new SyntaxException(next.Position, "Dzielenie przez zero. Popraw mianownik.");
                    }

                    // …razy odwrotność.
                    left = left.Times(value.Inverse());
                }
                // …czynnik bez znaku…
                else if (StartsFactor(next))
                {
                    // …iloczyn.
                    left = Multiply(left, ParsePower(), next.Position);
                }
                // …inne…
                else
                {
                    // …koniec.
                    break;
                }
            }

            // Wynik.
            return left;
        }

        // Czy token zaczyna czynnik.
        private static bool StartsFactor(TaskToken token) => token.Kind is TaskTokenKind.LeftParenthesis or TaskTokenKind.Variable
            or TaskTokenKind.Name or TaskTokenKind.Function or TaskTokenKind.UnitStep or TaskTokenKind.Delta or TaskTokenKind.Pi;

        // Znak przed czynnikiem.
        private TimeExpr ParseUnary()
        {
            // + albo −…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                // …dalej…
                _index++;
                // …czynnik…
                TimeExpr operand = ParseUnary();
                // …ze znakiem.
                return sign.Kind == TaskTokenKind.Minus ? -operand : operand;
            }

            // Potęga.
            return ParsePower();
        }

        // Potęga elementu.
        private TimeExpr ParsePower() => ApplyPower(ParseAtom());

        // value^n with an integer 0 ≤ n ≤ 20: t², (t + 1)², sin²(t) written as sin(t)^2.
        private TimeExpr ApplyPower(TimeExpr value)
        {
            // Brak „^”…
            if (Current is not { Kind: TaskTokenKind.Caret } caret)
            {
                // …bez zmian.
                return value;
            }

            // Za „^”.
            _index++;
            // Wykładnik.
            int exponent = ReadExponent(caret.Position);
            // Wynik.
            TimeExpr result = Constant(RationalFunction.One);
            // Mnożymy…
            for (int i = 0; i < exponent; i++)
            {
                // …tyle razy.
                result = Multiply(result, value, caret.Position);
            }

            // Wynik.
            return result;
        }

        // Czyta wykładnik całkowity.
        private int ReadExponent(int caretPosition)
        {
            // Komunikat.
            const string Message = "Wykładnik potęgi musi być liczbą całkowitą od 0 do 20, np. t^2. Funkcja z innym wykładnikiem (np. t^(1/2), 1/t) nie ma transformaty w tablicy.";
            // Nawias…
            bool parenthesis = Current is { Kind: TaskTokenKind.LeftParenthesis };
            // …jest…
            if (parenthesis)
            {
                // …pomijamy.
                _index++;
            }

            // Nie liczba całkowita w zakresie…
            if (Current is not { Kind: TaskTokenKind.Number } number || !number.Number.IsInteger || number.Number > MaxExponent)
            {
                // …błąd.
                throw new SyntaxException(Current?.Position ?? caretPosition, Message);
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
                    throw new SyntaxException(number.Position, Message);
                }

                // …dalej.
                _index++;
            }

            // Wykładnik.
            return (int)number.Number.Numerator;
        }

        // Element podstawowy.
        private TimeExpr ParseAtom()
        {
            // Koniec…
            if (Current is not { } token)
            {
                // …błąd.
                throw new SyntaxException(textLength, "Wyrażenie kończy się za wcześnie. Dopisz brakujący składnik.");
            }

            // Według rodzaju…
            switch (token.Kind)
            {
                // …liczba…
                case TaskTokenKind.Number:
                    // …dalej…
                    _index++;
                    // …stała.
                    return Constant(ParamValue.Of(token.Number));
                // …t…
                case TaskTokenKind.Variable when token.Name == "t":
                    // …dalej…
                    _index++;
                    // …t.
                    return Time();
                // …s…
                case TaskTokenKind.Variable:
                    // …błąd.
                    throw new SyntaxException(token.Position, "W funkcji czasu zmienną jest t, a nie s. Funkcję zmiennej s wpisz jako F(s) = …");
                // …x(t)…
                case TaskTokenKind.Name when Peek(1) is { Kind: TaskTokenKind.LeftParenthesis } && Peek(2) is { Kind: TaskTokenKind.Variable, Name: "t" } && Peek(3) is { Kind: TaskTokenKind.RightParenthesis }:
                    // …błąd: niewiadoma.
                    throw new SyntaxException(token.Position, $"„{token.Name}(t)” to niewiadoma funkcja. Tu wpisz znaną funkcję czasu, np. 2e^(-t) albo t·sin(3t).");
                // …nazwa…
                case TaskTokenKind.Name:
                    // …parametr.
                    return Parameter(token);
                // …nawias…
                case TaskTokenKind.LeftParenthesis:
                    // …dalej…
                    _index++;
                    // …wnętrze…
                    TimeExpr inner = ParseSum();
                    // …zamknięcie…
                    ExpectRight();
                    // …wynik.
                    return inner;
                // …e albo exp…
                case TaskTokenKind.Function when token.Name is "e" or "exp":
                    // …wykładnicza.
                    return Exponential(token);
                // …sin, cos, sinh, cosh…
                case TaskTokenKind.Function when token.Name is "sin" or "cos" or "sinh" or "cosh":
                    // …fala.
                    return Wave(token);
                // …pierwiastek…
                case TaskTokenKind.Function when token.Name == "sqrt":
                    // …liczba.
                    return Root(token);
                // …inna funkcja…
                case TaskTokenKind.Function:
                    // …błąd.
                    throw new SyntaxException(token.Position, $"Funkcja „{token.Text}” nie ma transformaty w tablicy. {TableHint}");
                // …skok…
                case TaskTokenKind.UnitStep:
                    // …dalej…
                    _index++;
                    // …skok przesunięty.
                    return Of(new TimeWave(RationalFunction.One, 0, RationalFunction.Zero, delay: ShiftArgument(token, "1")));
                // …impuls…
                case TaskTokenKind.Delta:
                    // …dalej…
                    _index++;
                    // …impuls przesunięty.
                    return Of(new TimeImpulse(RationalFunction.One, delay: ShiftArgument(token, "δ")));
                // …π…
                case TaskTokenKind.Pi:
                    // …błąd.
                    throw new SyntaxException(token.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
                // …nawias kwadratowy…
                case TaskTokenKind.LeftBracket or TaskTokenKind.RightBracket:
                    // …błąd.
                    throw new SyntaxException(token.Position, "Użyj zwykłych nawiasów ( ).");
                // …pochodna…
                case TaskTokenKind.Prime or TaskTokenKind.Derivative:
                    // …błąd.
                    throw new SyntaxException(token.Position, Derivatives);
                // …inne…
                default:
                    // …błąd.
                    throw Unexpected(token);
            }
        }

        // Parametr (stała).
        private TimeExpr Parameter(TaskToken token)
        {
            // Zła nazwa…
            if (!Symbol.TryCreate(token.Name, out Symbol? symbol, out string? message))
            {
                // …błąd.
                throw new SyntaxException(token.Position, message);
            }

            // Dalej.
            _index++;
            // Stała.
            return Constant(RationalFunction.Of(symbol));
        }

        // e^(at), e^-at, e^-2t, exp(at).
        private TimeExpr Exponential(TaskToken token)
        {
            // Dalej.
            _index++;
            // Wykładnik.
            TimeExpr exponent;
            // exp…
            if (token.Name == "exp")
            {
                // …brak nawiasu…
                if (Current is not { Kind: TaskTokenKind.LeftParenthesis })
                {
                    // …błąd…
                    throw new SyntaxException(Position, "Po „exp” wpisz wykładnik w nawiasie, np. exp(-2t).");
                }

                // …dalej…
                _index++;
                // …wnętrze…
                exponent = ParseSum();
                // …zamknięcie.
                ExpectRight();
            }
            // e…
            else
            {
                // …brak „^”…
                if (Current is not { Kind: TaskTokenKind.Caret })
                {
                    // …błąd…
                    throw new SyntaxException(token.Position, "„e” to liczba niewymierna, a program liczy dokładnie na ułamkach. Funkcję wykładniczą wpisz z wykładnikiem, np. e^(-2t).");
                }

                // …dalej…
                _index++;
                // …nawias…
                if (Current is { Kind: TaskTokenKind.LeftParenthesis })
                {
                    // …dalej…
                    _index++;
                    // …wnętrze…
                    exponent = ParseSum();
                    // …zamknięcie.
                    ExpectRight();
                }
                // …bez nawiasu…
                else
                {
                    // …krótki argument.
                    exponent = ShortArgument();
                }
            }

            // a i opóźnienie.
            (RationalFunction rate, BigRational delay) = LinearOfTime(exponent, token.Position, "Wykładnik e musi mieć postać a·t albo a(t − τ), np. e^(-2t), e^(-t/3), e^(-at) albo e^(-2(t-1)); inny wykładnik nie ma transformaty w tablicy.");
            // e^(at), może przesunięte.
            return Shifted(new TimeWave(RationalFunction.One, 0, rate, delay: delay), token.Position);
        }

        // sin 3t, sin(3t), cos ωt, sinh(2t), cosh t.
        private TimeExpr Wave(TaskToken token)
        {
            // Dalej.
            _index++;
            // Argument.
            TimeExpr argument;
            // Nawias…
            if (Current is { Kind: TaskTokenKind.LeftParenthesis })
            {
                // …dalej…
                _index++;
                // …wnętrze…
                argument = ParseSum();
                // …zamknięcie.
                ExpectRight();
            }
            // Bez nawiasu…
            else
            {
                // …krótki argument.
                argument = ShortArgument();
            }

            // ω i opóźnienie.
            (RationalFunction frequency, BigRational delay) = LinearOfTime(argument, token.Position, $"Argument {token.Name} musi mieć postać ω·t albo ω(t − τ), np. {token.Name}(3t), {token.Name}(ωt) albo {token.Name}(3(t-2)).");
            // ω = 0…
            if (frequency.IsZero)
            {
                // …stała 1 albo 0.
                return Constant(token.Name is "cos" or "cosh" ? RationalFunction.One : RationalFunction.Zero);
            }

            // Kształt…
            WaveShape shape = token.Name switch
            {
                // …sin…
                "sin" => WaveShape.Sine,
                // …cos…
                "cos" => WaveShape.Cosine,
                // …sinh…
                "sinh" => WaveShape.HyperbolicSine,
                // …cosh.
                _ => WaveShape.HyperbolicCosine,
            };
            // Fala, może przesunięta.
            return Shifted(new TimeWave(RationalFunction.One, 0, RationalFunction.Zero, shape, frequency, delay), token.Position);
        }

        // sqrt(2), sqrt(3/4): an exact root of a non-negative number (D26).
        private TimeExpr Root(TaskToken token)
        {
            // Dalej.
            _index++;
            // Brak nawiasu…
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis })
            {
                // …błąd.
                throw new SyntaxException(Position, "Po „sqrt” wpisz liczbę w nawiasie, np. sqrt(2).");
            }

            // Dalej.
            _index++;
            // Początek.
            int start = Position;
            // Wnętrze.
            TimeExpr inside = ParseSum();
            // Zamknięcie.
            ExpectRight();
            // Nie liczba nieujemna…
            if (!inside.IsConstant(out RationalFunction value) || ParamValue.AsNumber(value) is not { Sign: >= 0 } number)
            {
                // …błąd.
                throw new SyntaxException(start, "Pod pierwiastkiem wpisz liczbę nieujemną, np. sqrt(2).");
            }

            // Dokładny pierwiastek.
            return Constant(Surds.Sqrt(number));
        }

        // Without parentheses: [sign] [number] [parameters] t, e.g. e^-2t, sin 3t, cos ωt; a power of t stays (and is refused later).
        private TimeExpr ShortArgument()
        {
            // Współczynnik.
            TimeExpr factor = Constant(RationalFunction.One);
            // Znak…
            if (Current is { Kind: TaskTokenKind.Plus or TaskTokenKind.Minus } sign)
            {
                // …minus…
                factor = sign.Kind == TaskTokenKind.Minus ? -factor : factor;
                // …dalej.
                _index++;
            }

            // Liczba…
            if (Current is { Kind: TaskTokenKind.Number } number)
            {
                // …mnożymy…
                factor = factor.Times(ParamValue.Of(number.Number));
                // …dalej.
                _index++;
            }

            // Parametry…
            while (Current is { Kind: TaskTokenKind.Name } name)
            {
                // …mnożymy.
                factor = factor.Times(Parameter(name).Terms[0].Coefficient);
            }

            // Brak t…
            if (Current is not { Kind: TaskTokenKind.Variable, Name: "t" } time)
            {
                // …błąd.
                throw new SyntaxException(Position, "Argument funkcji wpisz w nawiasie, np. e^(-2t) albo sin(3t).");
            }

            // Dalej.
            _index++;
            // Współczynnik razy t (z potęgą).
            return Multiply(factor, ApplyPower(Time()), time.Position);
        }

        // a·t, or a·t + b = a(t − τ) with τ = −b/a a number > 0 (the term then starts at τ).
        private static (RationalFunction Factor, BigRational Delay) LinearOfTime(TimeExpr argument, int position, string message)
        {
            // a.
            RationalFunction factor = RationalFunction.Zero;
            // b.
            RationalFunction constant = RationalFunction.Zero;
            // Dla każdego wyrazu…
            foreach (TimeExprTerm term in argument.Terms)
            {
                // …nie a·t ani b…
                if (term is not TimeWave { Shape: WaveShape.Plain, Delay.IsZero: true, Power: 0 or 1 } wave || !wave.Rate.IsZero)
                {
                    // …błąd.
                    throw new SyntaxException(position, message);
                }

                // …t…
                if (wave.Power == 1)
                {
                    // …a…
                    factor = wave.Coefficient;
                }
                // …stała…
                else
                {
                    // …b.
                    constant = wave.Coefficient;
                }
            }

            // Bez b…
            if (constant.IsZero)
            {
                // …bez opóźnienia.
                return (factor, BigRational.Zero);
            }

            // τ nie dodatnie…
            if (factor.IsZero || ParamValue.AsNumber(Surds.Reduce(-constant / factor)) is not { Sign: > 0 } delay)
            {
                // …błąd.
                throw new SyntaxException(position, message);
            }

            // a i τ.
            return (factor, delay);
        }

        // A term with the argument a(t − τ): it is in the table only together with 1(t − τ), which must follow (or come from the interval).
        private TimeExpr Shifted(TimeWave wave, int position)
        {
            // Przesunięty…
            if (!wave.Delay.IsZero)
            {
                // …zapamiętujemy.
                _shifted.Add((wave.Delay, position));
            }

            // Wyraz.
            return Of(wave);
        }

        // (t) or (t − τ) with a number τ ≥ 0, after 1 or δ.
        private BigRational ShiftArgument(TaskToken token, string name)
        {
            // Komunikat.
            string message = $"Po {name} wpisz argument (t) albo (t − τ) z liczbą τ ≥ 0, np. {name}(t-2).";
            // Brak „(t”…
            if (Current is not { Kind: TaskTokenKind.LeftParenthesis } || Peek(1) is not { Kind: TaskTokenKind.Variable, Name: "t" })
            {
                // …błąd.
                throw new SyntaxException(token.Position, message);
            }

            // Za „(t”.
            _index += 2;
            // Opóźnienie.
            BigRational delay = BigRational.Zero;
            // „− π”…
            if (Current is { Kind: TaskTokenKind.Minus } && Peek(1) is { Kind: TaskTokenKind.Pi } pi)
            {
                // …błąd.
                throw new SyntaxException(pi.Position, "Liczba π nie jest wymierna, a program liczy dokładnie na ułamkach. Wpisz liczbę wymierną.");
            }

            // „− liczba”…
            if (Current is { Kind: TaskTokenKind.Minus } && Peek(1) is { Kind: TaskTokenKind.Number } number)
            {
                // …opóźnienie…
                delay = number.Number;
                // …dalej…
                _index += 2;
                // …ułamek…
                if (Current is { Kind: TaskTokenKind.Divide } && Peek(1) is { Kind: TaskTokenKind.Number } below && !below.Number.IsZero)
                {
                    // …dzielimy…
                    delay /= below.Number;
                    // …dalej.
                    _index += 2;
                }
            }

            // Brak „)”…
            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                // …błąd.
                throw new SyntaxException(Current?.Position ?? token.Position, message);
            }

            // Za „)”.
            _index++;
            // Wynik.
            return delay;
        }

        // Iloczyn; skok usuwa ostrzeżenie o przesunięciu.
        private TimeExpr Multiply(TimeExpr left, TimeExpr right, int position)
        {
            // Iloczyn albo błąd.
            TimeExpr product = left.TryMultiply(right) ?? throw new SyntaxException(position, "Tego iloczynu nie da się zapisać dokładnie: skok 1(t − τ) przesuwa tylko wielomiany i funkcje z argumentem (t − τ), np. t·1(t-2) albo e^(-(t-2))·1(t-2); impuls mnoży się tylko przez stałą.");
            // Iloczyn dwóch funkcji z tym samym (t − τ) to mniej wyrazów do pomnożenia przez skok: nadmiar ostrzeżeń usuwamy.
            foreach (BigRational delay in _shifted.Select(entry => entry.Delay).Distinct().ToList())
            {
                // …przed: wyrazy przesunięte obu czynników (bez skoków)…
                int before = left.Terms.Count(term => IsShiftedFunction(term, delay)) + right.Terms.Count(term => IsShiftedFunction(term, delay));
                // …po: w iloczynie…
                int after = product.Terms.Count(term => IsShiftedFunction(term, delay));
                // …nadmiar…
                for (int i = 0; i < before - after && _shifted.FindIndex(p => p.Delay == delay) is var at && at >= 0; i++)
                {
                    // …usuwamy.
                    _shifted.RemoveAt(at);
                }
            }

            // W obie strony…
            foreach ((TimeExpr step, TimeExpr other) in new[] { (left, right), (right, left) })
            {
                // …skok przesunięty…
                if (step.Terms is [TimeWave { Power: 0, Shape: WaveShape.Plain, Delay.IsZero: false } s] && s.Rate.IsZero)
                {
                    // …ile wyrazów z tym przesunięciem…
                    int count = other.Terms.Count(t => t.Delay == s.Delay && t is TimeWave w && !(w is { Power: 0, Shape: WaveShape.Plain } && w.Rate.IsZero));
                    // …tyle usuwamy…
                    for (int i = 0; i < count && _shifted.FindIndex(p => p.Delay == s.Delay) is var at && at >= 0; i++)
                    {
                        // …z listy.
                        _shifted.RemoveAt(at);
                    }
                }
            }

            // Wynik.
            return product;
        }

        // Wyraz z argumentem (t − τ), który nie jest samym skokiem.
        private static bool IsShiftedFunction(TimeExprTerm term, BigRational delay) =>
            // Fala z tym przesunięciem, ale nie stała (skok).
            term.Delay == delay && term is TimeWave wave && !(wave is { Power: 0, Shape: WaveShape.Plain } && wave.Rate.IsZero);

        // Wymaga „)”.
        private void ExpectRight()
        {
            // Brak…
            if (Current is not { Kind: TaskTokenKind.RightParenthesis })
            {
                // …błąd.
                throw new SyntaxException(Position, "Brakuje nawiasu zamykającego „)”.");
            }

            // Dalej.
            _index++;
        }

        // Stała.
        private static TimeExpr Constant(RationalFunction value) => Of(new TimeWave(value, 0, RationalFunction.Zero));

        // t.
        private static TimeExpr Time() => Of(new TimeWave(RationalFunction.One, 1, RationalFunction.Zero));

        // Wyrażenie z wyrazu.
        private static TimeExpr Of(TimeExprTerm term) => TimeExpr.Of(term);

        // Błąd dla niespodziewanego tokenu…
        private static SyntaxException Unexpected(TaskToken token) => token.Kind switch
        {
            // …„)” bez pary…
            TaskTokenKind.RightParenthesis => new SyntaxException(token.Position, "Nawias zamykający „)” nie ma pary. Dopisz „(” albo usuń „)”."),
            // …pochodna…
            TaskTokenKind.Prime or TaskTokenKind.Derivative => new SyntaxException(token.Position, Derivatives),
            // …„=”…
            TaskTokenKind.Equals => new SyntaxException(token.Position, "Wpisz samą funkcję albo f(t) = … z jednym znakiem „=”."),
            // …inne.
            _ => new SyntaxException(token.Position, $"W tym miejscu nie pasuje „{token.Text}”. Sprawdź zapis funkcji, np. 3te^(-2t) + sin(3t)."),
        };
    }

    // Wewnętrzny wyjątek z pozycją błędu.
    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        // Opis błędu.
        public ParseError Error { get; } = new(position, message);
    }
}
