using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public class BlokScriptTokenizerTests
{
    [Fact]
    public void Tokenize_AllExampleFiles_FindsNoLexicalErrors()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

        foreach (string path in Directory.EnumerateFiles(examples, "*.blok"))
        {
            ScriptToken[] tokens = BlokScriptTokenizer.Tokenize(File.ReadAllText(path)).ToArray();
            Assert.NotEmpty(tokens);
            Assert.Equal(ScriptTokenKind.End, tokens[^1].Kind);
        }
    }

    [Fact]
    public void Tokenize_RecognizesKeywordVariantsAndSeparators()
    {
        ScriptToken[] tokens = BlokScriptTokenizer.Tokenize("TYTUŁ: test; inputs: U\r\nwejscia: Z # komentarz\n").ToArray();

        Assert.Equal(["title", "inputs", "inputs"], tokens.Where(token => token.Kind == ScriptTokenKind.Keyword).Select(token => token.CanonicalValue));
        Assert.Single(tokens, token => token.Kind == ScriptTokenKind.Semicolon);
        Assert.Equal(2, tokens.Count(token => token.Kind == ScriptTokenKind.NewLine));
        Assert.DoesNotContain(tokens, token => token.Text == "komentarz");
    }

    [Theory]
    [InlineData("wejścia", "inputs")]
    [InlineData("WEJŚCIA", "inputs")]
    [InlineData("wyjścia", "outputs")]
    [InlineData("Wyjścia", "outputs")]
    [InlineData("węzły", "branches")]
    [InlineData("WĘZŁY", "branches")]
    [InlineData("tytuł", "title")]
    [InlineData("odwrócony", "flip")]
    public void Tokenize_PolishKeywordsWithDiacritics_AreRecognized(string keyword, string canonical)
    {
        // Must not depend on ICU data: the web app and the CLI run with InvariantGlobalization.
        ScriptToken token = BlokScriptTokenizer.Tokenize(keyword).First();

        Assert.Equal(ScriptTokenKind.Keyword, token.Kind);
        Assert.Equal(canonical, token.CanonicalValue);
    }

    [Fact]
    public void Tokenize_RecognizesBothArrowsSignsAndNestedBlockExpression()
    {
        ScriptToken[] tokens = BlokScriptTokenizer.Tokenize("U -> -S1; S1 → [K/(s*(s+2))]").ToArray();

        Assert.Equal(2, tokens.Count(token => token.Kind == ScriptTokenKind.Arrow));
        Assert.Contains(tokens, token => token.Kind == ScriptTokenKind.Minus);
        Assert.Contains(tokens, token => token.Kind == ScriptTokenKind.BracketExpression && token.Text == "K/(s*(s+2))");
        Assert.Contains(tokens, token => token.Kind == ScriptTokenKind.Semicolon);
    }

    [Fact]
    public void Tokenize_ReportsLineAndColumnForUnclosedBracket()
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptTokenizer.Tokenize("U -> G1\nG1 -> [1/(s+1)"));

        Assert.Contains("Linia 2, kolumna 7", exception.Message);
    }

    [Fact]
    public void Tokenize_ReportsAccuratePositionsAcrossCrlf()
    {
        ScriptToken token = BlokScriptTokenizer.Tokenize("U -> Y\r\nG1 = 2").Single(item => item.Text == "G1");

        Assert.Equal(2, token.Line);
        Assert.Equal(1, token.Column);
    }
}
