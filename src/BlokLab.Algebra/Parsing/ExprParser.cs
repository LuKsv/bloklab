// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>
/// Parser of formulas typed by the user, such as <c>K/(T*s+1)</c>, <c>1/2s</c> or <c>ω_n²/(s² + 2ζω_n s + ω_n²)</c>.
/// </summary>
/// <remarks>
/// Grammar (from the lowest precedence):
/// <code>
/// sum        := product (('+' | '−') product)*
/// product    := unary (('*' | '/') unary)*
/// unary      := ('−' | '+') unary | adjacency
/// adjacency  := power power*            implicit product, binds tighter than '/', so 1/2s = 1/(2s)
/// power      := atom ('^' exponent)?    -s^2 = −(s²)
/// exponent   := ['+' | '−'] integer | '(' ['+' | '−'] integer ')'
/// atom       := number | symbol | '(' sum ')'
/// </code>
/// In an implicit product every factor after the first must start with a symbol or '(' (<c>2s</c>, <c>G1G2</c>,
/// <c>(s+1)(s+2)</c>); a number there (<c>s 2</c>) is reported as a missing operator.
/// </remarks>
// Parser wzorów wpisanych przez użytkownika (zejście rekurencyjne według gramatyki powyżej).
public static class ExprParser
{
    // Największy dozwolony wykładnik.
    private const int MaxExponent = 1000;

    /// <summary>Parses <paramref name="text"/>; errors have a position and a Polish message with a hint.</summary>
    // Czyta wzór z tekstu; błędy mają pozycję i komunikat po polsku.
    public static ParseResult Parse(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Dzielimy na tokeny; błąd…
        if (!ExprTokenizer.TryTokenize(text, out IReadOnlyList<Token>? tokens, out ParseError? tokenError))
        {
            // …zwracamy jako wynik nieudany.
            return ParseResult.Failure(tokenError);
        }

        // Brak tokenów…
        if (tokens.Count == 0)
        {
            // …to pusty wzór.
            return ParseResult.Failure(new ParseError(0, "Wzór jest pusty. Wpisz np. 1/(s+1) albo K."));
        }

        // Obiekt parsera z tokenami.
        var parser = new Parser(tokens, text.Length);
        // Próbujemy czytać.
        try
        {
            // Cały wzór to suma.
            Expr expr = parser.ParseSum();
            // Po sumie nic nie może zostać.
            parser.ExpectEnd();
            // Sukces.
            return ParseResult.Success(expr);
        }
        // Błąd składni…
        catch (SyntaxException e)
        {
            // …zwracamy jako wynik nieudany.
            return ParseResult.Failure(e.Error);
        }
    }

    // Recursive descent; the first error stops parsing (thrown and caught in Parse).
    // Klasa wewnętrzna parsera (konstruktor główny z tokenami i długością tekstu).
    private sealed class Parser(IReadOnlyList<Token> tokens, int textLength)
    {
        // Numer bieżącego tokenu.
        private int _index;

        // Bieżący token albo null na końcu.
        private Token? Current => _index < tokens.Count ? tokens[_index] : null;

        // Suma: iloczyny połączone + i −.
        public Expr ParseSum()
        {
            // Pierwszy iloczyn.
            Expr left = ParseProduct();
            // Dopóki stoi plus albo minus…
            while (Current is { Kind: TokenKind.Plus or TokenKind.Minus } op)
            {
                // …pomijamy znak…
                _index++;
                // …kolejny iloczyn…
                Expr right = ParseProduct();
                // …łączymy w węzeł dodawania albo odejmowania.
                left = op.Kind == TokenKind.Plus
                    ? new Expr.Add(left, right) { Position = left.Position }
                    : new Expr.Sub(left, right) { Position = left.Position };
            }

            // Wynik.
            return left;
        }

        // Sprawdza, czy wzór się skończył.
        public void ExpectEnd()
        {
            // Brak tokenów…
            if (Current is not { } token)
            {
                // …w porządku.
                return;
            }

            // Został token: błąd.
            throw Unexpected(token);
        }

        // Iloczyn: wyrażenia połączone * i /.
        private Expr ParseProduct()
        {
            // Pierwszy argument.
            Expr left = ParseUnary();
            // Dopóki stoi razy albo dzielenie…
            while (Current is { Kind: TokenKind.Times or TokenKind.Divide } op)
            {
                // …pomijamy znak…
                _index++;
                // …kolejny argument…
                Expr right = ParseUnary();
                // …łączymy w węzeł mnożenia albo dzielenia.
                left = op.Kind == TokenKind.Times
                    ? new Expr.Mul(left, right) { Position = left.Position }
                    : new Expr.Div(left, right) { Position = left.Position };
            }

            // Wynik.
            return left;
        }

        // Minus albo plus jednoargumentowy.
        private Expr ParseUnary()
        {
            // Znak na początku…
            if (Current is { Kind: TokenKind.Minus or TokenKind.Plus } sign)
            {
                // …pomijamy go…
                _index++;
                // …czytamy dalszą część…
                Expr operand = ParseUnary();
                // …minus daje węzeł negacji, plus nic nie zmienia.
                return sign.Kind == TokenKind.Minus ? new Expr.Neg(operand) { Position = sign.Position } : operand;
            }

            // Bez znaku: iloczyn bez gwiazdki.
            return ParseAdjacency();
        }

        // Iloczyn bez znaku (2s, G1G2): wiąże mocniej niż „/”, więc 1/2s = 1/(2s).
        private Expr ParseAdjacency()
        {
            // Pierwsza potęga.
            Expr left = ParsePower();
            // Dopóki dalej stoi symbol albo nawias…
            while (Current is { Kind: TokenKind.Symbol or TokenKind.LeftParenthesis })
            {
                // …kolejna potęga…
                Expr right = ParsePower();
                // …mnożenie oznaczone jako niejawne.
                left = new Expr.Mul(left, right, Implicit: true) { Position = left.Position };
            }

            // Wynik.
            return left;
        }

        // Potęga: atom i opcjonalnie ^wykładnik.
        private Expr ParsePower()
        {
            // Atom.
            Expr atom = ParseAtom();
            // Brak daszka…
            if (Current is not { Kind: TokenKind.Caret })
            {
                // …sam atom.
                return atom;
            }

            // Pomijamy daszek.
            _index++;
            // Wykładnik.
            int exponent = ParseExponent();
            // Węzeł potęgi.
            return new Expr.Pow(atom, exponent) { Position = atom.Position };
        }

        // Wykładnik: liczba całkowita ze znakiem, może być w nawiasie.
        private int ParseExponent()
        {
            // Czy wykładnik jest w nawiasie.
            bool parenthesized = Current is { Kind: TokenKind.LeftParenthesis };
            // Nawias otwierający (do komunikatu o błędzie).
            Token? open = Current;
            // W nawiasie…
            if (parenthesized)
            {
                // …pomijamy nawias.
                _index++;
            }

            // Czy wykładnik jest ujemny.
            bool negative = false;
            // Znak…
            if (Current is { Kind: TokenKind.Minus or TokenKind.Plus } sign)
            {
                // …minus daje ujemny…
                negative = sign.Kind == TokenKind.Minus;
                // …pomijamy znak.
                _index++;
            }

            // Brak liczby…
            if (Current is not { Kind: TokenKind.Number } number)
            {
                // …błąd: brak wykładnika albo zły wykładnik.
                throw new SyntaxException(Current?.Position ?? textLength, Current is null
                    ? "Po „^” brakuje wykładnika. Wpisz liczbę całkowitą, np. s^2."
                    : $"Wykładnik musi być liczbą całkowitą (np. s^2 albo s^-1), a nie „{Current.Text}”.");
            }

            // Liczba niecałkowita…
            if (!number.Number.IsInteger)
            {
                // …błąd: tylko potęgi całkowite.
                throw new SyntaxException(number.Position, $"Wykładnik musi być liczbą całkowitą, a nie „{number.Text}”. Ułamkowe potęgi nie są obsługiwane.");
            }

            // Za duży wykładnik…
            if (number.Number > MaxExponent)
            {
                // …błąd.
                throw new SyntaxException(number.Position, $"Wykładnik „{number.Text}” jest za duży (najwyżej {MaxExponent}).");
            }

            // Pomijamy liczbę.
            _index++;
            // W nawiasie…
            if (parenthesized)
            {
                // …musi być nawias zamykający…
                if (Current is not { Kind: TokenKind.RightParenthesis })
                {
                    // …inaczej błąd.
                    throw MissingRightParenthesis(open!);
                }

                // Pomijamy nawias.
                _index++;
            }

            // Wartość liczby.
            int value = (int)number.Number.Numerator;
            // Ze znakiem.
            return negative ? -value : value;
        }

        // Atom: liczba, symbol albo suma w nawiasie.
        private Expr ParseAtom()
        {
            // Brak tokenu…
            if (Current is not { } token)
            {
                // …poprzedni token (do komunikatu)…
                Token? previous = _index > 0 ? tokens[_index - 1] : null;
                // …błąd: wzór pusty albo urwany.
                throw new SyntaxException(textLength, previous is null
                    ? "Wzór jest pusty."
                    : $"Wzór urywa się po „{previous.Text}”. Dopisz liczbę, nazwę albo nawias.");
            }

            // Wybór po rodzaju tokenu.
            switch (token.Kind)
            {
                // Liczba…
                case TokenKind.Number:
                    // …pomijamy token…
                    _index++;
                    // …węzeł liczby.
                    return new Expr.Number(token.Number) { Position = token.Position };
                // Symbol…
                case TokenKind.Symbol:
                    // …pomijamy token…
                    _index++;
                    // …węzeł symbolu.
                    return new Expr.Symbol(token.Symbol!) { Position = token.Position };
                // Nawias otwierający…
                case TokenKind.LeftParenthesis:
                    // …pomijamy go…
                    _index++;
                    // …pusty nawias…
                    if (Current is { Kind: TokenKind.RightParenthesis } empty)
                    {
                        // …to błąd.
                        throw new SyntaxException(empty.Position, "Nawias jest pusty. Wpisz coś między „(” a „)”.");
                    }

                    // Suma w nawiasie.
                    Expr inner = ParseSum();
                    // Brak nawiasu zamykającego…
                    if (Current is not { Kind: TokenKind.RightParenthesis })
                    {
                        // …błąd: brak nawiasu albo nieoczekiwany token.
                        throw Current is null ? MissingRightParenthesis(token) : Unexpected(Current);
                    }

                    // Pomijamy nawias zamykający.
                    _index++;
                    // Wnętrze z pozycją nawiasu.
                    return inner with { Position = token.Position };
                // Nawias zamykający bez otwierającego…
                case TokenKind.RightParenthesis:
                    // …błąd.
                    throw new SyntaxException(token.Position, "Nawias „)” nie ma pasującego „(”. Usuń go albo dopisz „(” wcześniej.");
                // Inny token…
                default:
                    // …błąd: brak liczby albo nazwy.
                    throw new SyntaxException(token.Position, $"Przed „{token.Text}” brakuje liczby albo nazwy.");
            }
        }

        // Błąd: brak nawiasu zamykającego.
        private SyntaxException MissingRightParenthesis(Token open) =>
            new(textLength, $"Brakuje nawiasu zamykającego „)” do nawiasu „(” na pozycji {open.Position + 1}.");

        // A token that cannot continue a complete expression.
        // Błąd: token, który nie może kontynuować wyrażenia (komunikat zależny od rodzaju).
        private static SyntaxException Unexpected(Token token) => new(token.Position, token.Kind switch
        {
            TokenKind.RightParenthesis => "Nawias „)” nie ma pasującego „(”. Usuń go albo dopisz „(” wcześniej.",
            TokenKind.Caret => "Potęgę potęgi zapisz z nawiasem, np. (s^2)^3.",
            TokenKind.Number => $"Między wyrażeniem a liczbą „{token.Text}” brakuje znaku działania, np. „*”.",
            _ => $"Nieoczekiwany znak „{token.Text}”.",
        });
    }

    // Wyjątek składni z błędem do zwrócenia (dziedziczy po Exception).
    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        // Błąd z pozycją i komunikatem.
        public ParseError Error { get; } = new(position, message);
    }
}
