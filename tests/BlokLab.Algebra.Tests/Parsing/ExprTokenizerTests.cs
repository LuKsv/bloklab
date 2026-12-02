using BlokLab.Algebra.Parsing;

namespace BlokLab.Algebra.Tests.Parsing;

public class ExprTokenizerTests
{
    private static string Tokens(string text)
    {
        Assert.True(ExprTokenizer.TryTokenize(text, out IReadOnlyList<Token>? tokens, out ParseError? error), error?.Message);
        return string.Join(" ", tokens.Select(t => t.ToString()));
    }

    // 20+ strings, including those from the plan.

    [Theory]
    [InlineData("2s", "Number(2) Symbol(s)")]
    [InlineData("G1G2", "Symbol(G1) Symbol(G2)")]
    [InlineData("Ts", "Symbol(T) Symbol(s)")]
    [InlineData("ω_n²", "Symbol(ω_n) Caret Number(2)")]
    [InlineData("0,5s", "Number(1/2) Symbol(s)")]
    [InlineData("K_p", "Symbol(K_p)")]
    [InlineData("Gp", "Symbol(G) Symbol(p)")]
    [InlineData("G12H3", "Symbol(G12) Symbol(H3)")]
    [InlineData("1.25", "Number(5/4)")]
    [InlineData("K/(T*s+1)", "Symbol(K) Divide LeftParenthesis Symbol(T) Times Symbol(s) Plus Number(1) RightParenthesis")]
    [InlineData("s^-1", "Symbol(s) Caret Minus Number(1)")]
    [InlineData("-s^2", "Minus Symbol(s) Caret Number(2)")]
    [InlineData("(s+1)(s+2)", "LeftParenthesis Symbol(s) Plus Number(1) RightParenthesis LeftParenthesis Symbol(s) Plus Number(2) RightParenthesis")]
    [InlineData("1 − G1·H1", "Number(1) Minus Symbol(G1) Times Symbol(H1)")]
    [InlineData("2×s³", "Number(2) Times Symbol(s) Caret Number(3)")]
    [InlineData("s¹⁰", "Symbol(s) Caret Number(10)")]
    [InlineData("2ζω_n s", "Number(2) Symbol(ζ) Symbol(ω_n) Symbol(s)")]
    [InlineData("G_z1", "Symbol(G_z1)")]
    [InlineData("  10  ", "Number(10)")]
    [InlineData("1/2s", "Number(1) Divide Number(2) Symbol(s)")]
    [InlineData("K_p2s", "Symbol(K_p2s)")]
    [InlineData("Ω1 + α", "Symbol(Ω1) Plus Symbol(α)")]
    [InlineData("", "")]
    public void Tokenize_Valid(string text, string expected)
    {
        Assert.Equal(expected, Tokens(text));
    }

    [Fact]
    public void Positions_And_Text()
    {
        Assert.True(ExprTokenizer.TryTokenize("0,5 * ω_n²", out IReadOnlyList<Token>? tokens, out _));

        Assert.Equal([0, 4, 6, 9, 9], tokens.Select(t => t.Position));
        Assert.Equal(["0,5", "*", "ω_n", "²", "²"], tokens.Select(t => t.Text));
        Assert.Equal(new BigRational(1, 2), tokens[0].Number);
        Assert.Equal(new Symbol("ω_n"), tokens[2].Symbol);
        Assert.Null(tokens[1].Symbol);
    }

    // Errors: position and a Polish message saying what to do.

    [Theory]
    [InlineData("1 & 2", 2, "Nieoczekiwany znak „&”")]
    [InlineData("1,2,3", 3, "więcej niż jeden przecinek")]
    [InlineData(".5", 0, "między cyframi")]
    [InlineData("2,", 1, "między cyframi")]
    [InlineData("K_", 1, "Po znaku „_”")]
    [InlineData("K_+1", 1, "Po znaku „_”")]
    [InlineData("s + ą", 4, "Litera „ą”")]
    [InlineData("G1234567890", 0, "za długi")]
    [InlineData("_p", 0, "tylko w nazwie")]
    [InlineData("s⁻¹", 1, "Nieoczekiwany znak „⁻”")]
    public void Tokenize_Invalid_ReportsPositionAndMessage(string text, int position, string messagePart)
    {
        Assert.False(ExprTokenizer.TryTokenize(text, out IReadOnlyList<Token>? tokens, out ParseError? error));

        Assert.Null(tokens);
        Assert.Equal(position, error.Position);
        Assert.Contains(messagePart, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("exception", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Tokenize_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ExprTokenizer.TryTokenize(null!, out _, out _));
    }

    // Property: tokens cover the non-space text in order, and their texts glue back to it.

    [Fact]
    public void Tokens_CoverTheText()
    {
        // A subscript takes all following letters and digits, so names with a subscript are followed by a space.
        string[] pieces = ["G1", "H2", "K_p ", "ω_n ", "s", "T", "2", "0,5", "1.25", "+", "-", "−", "*", "·", "/", "^", "(", ")", "²", " "];
        Property.ForAll(20261241, 300, r => string.Concat(Enumerable.Range(0, r.Next(1, 12)).Select(_ => pieces[r.Next(pieces.Length)])), t => t.Length, text =>
        {
            if (!ExprTokenizer.TryTokenize(text, out IReadOnlyList<Token>? tokens, out _))
            {
                // Glued pieces may form an invalid number such as "0,51.25"; that is the only allowed failure here.
                Assert.Contains(text, t => t is ',' or '.');
                return;
            }

            // Superscripts give two tokens with the same text; count it once.
            string glued = string.Concat(tokens.Where((t, k) => !(t.Kind == TokenKind.Number && k > 0 && tokens[k - 1].Kind == TokenKind.Caret && tokens[k - 1].Text == t.Text)).Select(t => t.Text));
            Assert.Equal(text.Replace(" ", "", StringComparison.Ordinal), glued);
            Assert.True(tokens.Select(t => t.Position).SequenceEqual(tokens.Select(t => t.Position).Order()), "positions are not increasing");
        });
    }
}
