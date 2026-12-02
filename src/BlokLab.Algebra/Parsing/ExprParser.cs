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
public static class ExprParser
{
    private const int MaxExponent = 1000;

    /// <summary>Parses <paramref name="text"/>; errors have a position and a Polish message with a hint.</summary>
    public static ParseResult Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!ExprTokenizer.TryTokenize(text, out IReadOnlyList<Token>? tokens, out ParseError? tokenError))
        {
            return ParseResult.Failure(tokenError);
        }

        if (tokens.Count == 0)
        {
            return ParseResult.Failure(new ParseError(0, "Wzór jest pusty. Wpisz np. 1/(s+1) albo K."));
        }

        var parser = new Parser(tokens, text.Length);
        try
        {
            Expr expr = parser.ParseSum();
            parser.ExpectEnd();
            return ParseResult.Success(expr);
        }
        catch (SyntaxException e)
        {
            return ParseResult.Failure(e.Error);
        }
    }

    // Recursive descent; the first error stops parsing (thrown and caught in Parse).
    private sealed class Parser(IReadOnlyList<Token> tokens, int textLength)
    {
        private int _index;

        private Token? Current => _index < tokens.Count ? tokens[_index] : null;

        public Expr ParseSum()
        {
            Expr left = ParseProduct();
            while (Current is { Kind: TokenKind.Plus or TokenKind.Minus } op)
            {
                _index++;
                Expr right = ParseProduct();
                left = op.Kind == TokenKind.Plus
                    ? new Expr.Add(left, right) { Position = left.Position }
                    : new Expr.Sub(left, right) { Position = left.Position };
            }

            return left;
        }

        public void ExpectEnd()
        {
            if (Current is not { } token)
            {
                return;
            }

            throw Unexpected(token);
        }

        private Expr ParseProduct()
        {
            Expr left = ParseUnary();
            while (Current is { Kind: TokenKind.Times or TokenKind.Divide } op)
            {
                _index++;
                Expr right = ParseUnary();
                left = op.Kind == TokenKind.Times
                    ? new Expr.Mul(left, right) { Position = left.Position }
                    : new Expr.Div(left, right) { Position = left.Position };
            }

            return left;
        }

        private Expr ParseUnary()
        {
            if (Current is { Kind: TokenKind.Minus or TokenKind.Plus } sign)
            {
                _index++;
                Expr operand = ParseUnary();
                return sign.Kind == TokenKind.Minus ? new Expr.Neg(operand) { Position = sign.Position } : operand;
            }

            return ParseAdjacency();
        }

        private Expr ParseAdjacency()
        {
            Expr left = ParsePower();
            while (Current is { Kind: TokenKind.Symbol or TokenKind.LeftParenthesis })
            {
                Expr right = ParsePower();
                left = new Expr.Mul(left, right, Implicit: true) { Position = left.Position };
            }

            return left;
        }

        private Expr ParsePower()
        {
            Expr atom = ParseAtom();
            if (Current is not { Kind: TokenKind.Caret })
            {
                return atom;
            }

            _index++;
            int exponent = ParseExponent();
            return new Expr.Pow(atom, exponent) { Position = atom.Position };
        }

        private int ParseExponent()
        {
            bool parenthesized = Current is { Kind: TokenKind.LeftParenthesis };
            Token? open = Current;
            if (parenthesized)
            {
                _index++;
            }

            bool negative = false;
            if (Current is { Kind: TokenKind.Minus or TokenKind.Plus } sign)
            {
                negative = sign.Kind == TokenKind.Minus;
                _index++;
            }

            if (Current is not { Kind: TokenKind.Number } number)
            {
                throw new SyntaxException(Current?.Position ?? textLength, Current is null
                    ? "Po „^” brakuje wykładnika. Wpisz liczbę całkowitą, np. s^2."
                    : $"Wykładnik musi być liczbą całkowitą (np. s^2 albo s^-1), a nie „{Current.Text}”.");
            }

            if (!number.Number.IsInteger)
            {
                throw new SyntaxException(number.Position, $"Wykładnik musi być liczbą całkowitą, a nie „{number.Text}”. Ułamkowe potęgi nie są obsługiwane.");
            }

            if (number.Number > MaxExponent)
            {
                throw new SyntaxException(number.Position, $"Wykładnik „{number.Text}” jest za duży (najwyżej {MaxExponent}).");
            }

            _index++;
            if (parenthesized)
            {
                if (Current is not { Kind: TokenKind.RightParenthesis })
                {
                    throw MissingRightParenthesis(open!);
                }

                _index++;
            }

            int value = (int)number.Number.Numerator;
            return negative ? -value : value;
        }

        private Expr ParseAtom()
        {
            if (Current is not { } token)
            {
                Token? previous = _index > 0 ? tokens[_index - 1] : null;
                throw new SyntaxException(textLength, previous is null
                    ? "Wzór jest pusty."
                    : $"Wzór urywa się po „{previous.Text}”. Dopisz liczbę, nazwę albo nawias.");
            }

            switch (token.Kind)
            {
                case TokenKind.Number:
                    _index++;
                    return new Expr.Number(token.Number) { Position = token.Position };
                case TokenKind.Symbol:
                    _index++;
                    return new Expr.Symbol(token.Symbol!) { Position = token.Position };
                case TokenKind.LeftParenthesis:
                    _index++;
                    if (Current is { Kind: TokenKind.RightParenthesis } empty)
                    {
                        throw new SyntaxException(empty.Position, "Nawias jest pusty. Wpisz coś między „(” a „)”.");
                    }

                    Expr inner = ParseSum();
                    if (Current is not { Kind: TokenKind.RightParenthesis })
                    {
                        throw Current is null ? MissingRightParenthesis(token) : Unexpected(Current);
                    }

                    _index++;
                    return inner with { Position = token.Position };
                case TokenKind.RightParenthesis:
                    throw new SyntaxException(token.Position, "Nawias „)” nie ma pasującego „(”. Usuń go albo dopisz „(” wcześniej.");
                default:
                    throw new SyntaxException(token.Position, $"Przed „{token.Text}” brakuje liczby albo nazwy.");
            }
        }

        private SyntaxException MissingRightParenthesis(Token open) =>
            new(textLength, $"Brakuje nawiasu zamykającego „)” do nawiasu „(” na pozycji {open.Position + 1}.");

        // A token that cannot continue a complete expression.
        private static SyntaxException Unexpected(Token token) => new(token.Position, token.Kind switch
        {
            TokenKind.RightParenthesis => "Nawias „)” nie ma pasującego „(”. Usuń go albo dopisz „(” wcześniej.",
            TokenKind.Caret => "Potęgę potęgi zapisz z nawiasem, np. (s^2)^3.",
            TokenKind.Number => $"Między wyrażeniem a liczbą „{token.Text}” brakuje znaku działania, np. „*”.",
            _ => $"Nieoczekiwany znak „{token.Text}”.",
        });
    }

    private sealed class SyntaxException(int position, string message) : Exception(message)
    {
        public ParseError Error { get; } = new(position, message);
    }
}
