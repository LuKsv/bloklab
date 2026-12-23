// Alias: Symbol z algebry nazywamy AlgebraSymbol, bo tu jest też węzeł o nazwie Symbol.
using AlgebraSymbol = BlokLab.Algebra.Symbol;

// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>
/// Expression tree of a formula typed by the user (e.g. <c>K/(T*s+1)</c>), kept as written so that it can be shown
/// as typed and evaluated exactly with <see cref="ToRationalFunction"/>. Nodes are immutable records.
/// </summary>
// Abstrakcyjna klasa bazowa drzewa wyrażenia wpisanego przez użytkownika; każdy rodzaj węzła to rekord potomny.
public abstract record Expr
{
    // Only the nested records derive from Expr.
    // Prywatny konstruktor: dziedziczyć mogą tylko rekordy zagnieżdżone (zamknięta hierarchia).
    private Expr()
    {
    }

    /// <summary>Index of the first character of this expression in the source text (0-based).</summary>
    // Pozycja pierwszego znaku wyrażenia w tekście (do komunikatów o błędach).
    public int Position { get; init; }

    /// <summary>The exact value as a rational function of the symbols.</summary>
    /// <exception cref="DivideByZeroException">A division by zero (also <c>0^−1</c>).</exception>
    // Dokładna wartość jako funkcja wymierna; switch po typie węzła (polimorfizm przez dopasowanie wzorca).
    public RationalFunction ToRationalFunction() => this switch
    {
        // Liczba: stała.
        Number n => RationalFunction.Constant(n.Value),
        // Symbol: funkcja równa temu symbolowi.
        Symbol s => RationalFunction.Of(s.Value),
        // Dodawanie.
        Add a => a.Left.ToRationalFunction() + a.Right.ToRationalFunction(),
        // Odejmowanie.
        Sub d => d.Left.ToRationalFunction() - d.Right.ToRationalFunction(),
        // Mnożenie.
        Mul m => m.Left.ToRationalFunction() * m.Right.ToRationalFunction(),
        // Dzielenie.
        Div q => q.Left.ToRationalFunction() / q.Right.ToRationalFunction(),
        // Minus jednoargumentowy.
        Neg n => -n.Operand.ToRationalFunction(),
        // Potęga całkowita.
        Pow p => p.Base.ToRationalFunction().Pow(p.Exponent),
        // Nieznany węzeł to błąd programu.
        _ => throw new InvalidOperationException($"Unknown expression node {GetType().Name}."),
    };

    /// <summary>The distinct symbols of the expression, in <see cref="SymbolOrder"/>.</summary>
    // Różne symbole wyrażenia w stałej kolejności.
    public IReadOnlyList<AlgebraSymbol> Symbols()
    {
        // Zbiór symboli (bez powtórzeń).
        var symbols = new HashSet<AlgebraSymbol>();
        // Zbieramy symbole z całego drzewa.
        Collect(this, symbols);
        // Sortujemy (determinizm: nie kolejność zbioru).
        return [.. symbols.Order(SymbolOrder.Comparer)];

        // Funkcja lokalna: przechodzi drzewo rekurencyjnie.
        static void Collect(Expr expr, HashSet<AlgebraSymbol> symbols)
        {
            // Wybór po typie węzła.
            switch (expr)
            {
                // Symbol…
                case Symbol s:
                    // …dodajemy do zbioru.
                    symbols.Add(s.Value);
                    // Koniec przypadku.
                    break;
                // Działanie dwuargumentowe…
                case Binary b:
                    // …lewa strona…
                    Collect(b.Left, symbols);
                    // …prawa strona.
                    Collect(b.Right, symbols);
                    // Koniec przypadku.
                    break;
                // Minus jednoargumentowy…
                case Neg n:
                    // …jego argument.
                    Collect(n.Operand, symbols);
                    // Koniec przypadku.
                    break;
                // Potęga…
                case Pow p:
                    // …jej podstawa.
                    Collect(p.Base, symbols);
                    // Koniec przypadku.
                    break;
            }
        }
    }

    /// <summary>A number such as <c>2</c>, <c>0,5</c> or <c>3/4</c> (exact).</summary>
    // Węzeł liczby (dokładnej), np. 2, 0,5, 3/4.
    public sealed record Number(BigRational Value) : Expr;

    /// <summary>A symbol such as <c>G1</c>, <c>K_p</c> or <c>s</c>.</summary>
    // Węzeł symbolu, np. G1, K_p, s.
    public sealed record Symbol(AlgebraSymbol Value) : Expr;

    /// <summary>A node with two operands.</summary>
    // Abstrakcyjny węzeł z dwoma argumentami (wspólna klasa bazowa dodawania, odejmowania, mnożenia, dzielenia).
    public abstract record Binary : Expr
    {
        // Konstruktor dostępny tylko dla potomków w tym projekcie.
        private protected Binary(Expr left, Expr right)
        {
            // Lewy nie może być null.
            ArgumentNullException.ThrowIfNull(left);
            // Prawy nie może być null.
            ArgumentNullException.ThrowIfNull(right);
            // Zapamiętujemy lewy.
            Left = left;
            // Zapamiętujemy prawy.
            Right = right;
        }

        /// <summary>The left operand.</summary>
        // Lewy argument.
        public Expr Left { get; init; }

        /// <summary>The right operand.</summary>
        // Prawy argument.
        public Expr Right { get; init; }
    }

    /// <summary><c>Left + Right</c>.</summary>
    // Dodawanie lewy + prawy.
    public sealed record Add(Expr Left, Expr Right) : Binary(Left, Right);

    /// <summary><c>Left − Right</c>.</summary>
    // Odejmowanie lewy − prawy.
    public sealed record Sub(Expr Left, Expr Right) : Binary(Left, Right);

    /// <summary>
    /// <c>Left · Right</c>. <paramref name="Implicit"/> marks a product written without a sign, such as <c>2s</c> or
    /// <c>G1G2</c>, so that it can be shown as typed.
    /// </summary>
    // Mnożenie; Implicit = zapisane bez znaku (2s, G1G2), żeby pokazać tak, jak wpisano.
    public sealed record Mul(Expr Left, Expr Right, bool Implicit = false) : Binary(Left, Right);

    /// <summary><c>Left / Right</c>.</summary>
    // Dzielenie lewy / prawy.
    public sealed record Div(Expr Left, Expr Right) : Binary(Left, Right);

    /// <summary><c>−Operand</c>.</summary>
    // Minus jednoargumentowy −argument.
    public sealed record Neg(Expr Operand) : Expr;

    /// <summary><c>Base^Exponent</c> with an integer exponent (negative allowed).</summary>
    // Potęga z wykładnikiem całkowitym (także ujemnym).
    public sealed record Pow(Expr Base, int Exponent) : Expr;
}
