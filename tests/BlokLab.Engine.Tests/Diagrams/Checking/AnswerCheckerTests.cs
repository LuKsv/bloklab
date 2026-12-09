using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Checking;

public class AnswerCheckerTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static Diagram Example(string number) => BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, $"{number}-*.blok").Single()));

    [Theory]
    [InlineData("Y/U = G1/(1 + G1*H1)")]
    [InlineData("G1/(H1*G1 + 1)")]
    [InlineData("Y/U = (G1 + G1*G1*H1)/(1 + 2*G1*H1 + G1*G1*H1*H1)")]
    [InlineData("  G1 / ( 1 + H1 * G1 )  ")]
    public void EquivalentForm_IsCorrect(string answer)
    {
        AnswerCheck check = AnswerChecker.Check(Example("01"), "U", "Y", answer);

        Assert.True(check.IsCorrect);
        Assert.Equal(AnswerMistake.None, check.Mistake);
    }

    [Fact]
    public void WrongFeedbackSign_IsRecognised()
    {
        AnswerCheck check = AnswerChecker.Check(Example("01"), "U", "Y", "Y/U = G1/(1 - G1*H1)");

        Assert.Equal(AnswerVerdict.Wrong, check.Verdict);
        Assert.Equal(AnswerMistake.WrongFeedbackSign, check.Mistake);
        Assert.True(check.NumeratorMatches);
        Assert.False(check.DenominatorMatches);
        Assert.Contains("mianownik", check.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingNonTouchingLoopsProduct_IsRecognised()
    {
        AnswerCheck check = AnswerChecker.Check(Example("04"), "U", "Y", "Y/U = G1*G2/(1 + G1*H1 + G2*H2)");

        Assert.Equal(AnswerMistake.MissingNonTouchingLoops, check.Mistake);
        Assert.Contains("niestykających", check.Hint, StringComparison.Ordinal);
        Assert.True(check.NumeratorMatches);
        Assert.False(check.DenominatorMatches);
    }

    [Fact]
    public void PathCofactorTakenAsOne_IsRecognised()
    {
        AnswerCheck check = AnswerChecker.Check(Example("15"), "U", "Y", "Y/U = (G1*G2*G3 + G4)/(1 + G2*H1 + G1*G2*G3*H2)");

        Assert.Equal(AnswerMistake.WrongPathCofactor, check.Mistake);
        Assert.Contains("Δk", check.Hint, StringComparison.Ordinal);
        Assert.False(check.NumeratorMatches);
        Assert.True(check.DenominatorMatches);
    }

    [Fact]
    public void UnexplainedWrongAnswer_ComparesPartsOnly()
    {
        AnswerCheck check = AnswerChecker.Check(Example("01"), "U", "Y", "Y/U = H1/(1 + G1*H1)");

        Assert.Equal(AnswerVerdict.Wrong, check.Verdict);
        Assert.Equal(AnswerMistake.Unknown, check.Mistake);
        Assert.False(check.NumeratorMatches);
        Assert.True(check.DenominatorMatches);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Y/U =")]
    [InlineData("G1/(1 + ")]
    public void UnreadableAnswer_IsReportedInPolish(string answer)
    {
        AnswerCheck check = AnswerChecker.Check(Example("01"), "U", "Y", answer);

        Assert.Equal(AnswerVerdict.Unreadable, check.Verdict);
        Assert.False(string.IsNullOrWhiteSpace(check.Message));
    }
}
