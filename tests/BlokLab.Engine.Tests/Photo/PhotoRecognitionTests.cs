using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Photo;

namespace BlokLab.Engine.Tests.Photo;

public class PhotoRecognitionTests
{
    private static readonly byte[] Image = [1, 2, 3];
    private const string Good = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private sealed class Scripted(params string[] answers) : IDiagramRecognizer
    {
        public List<RecognitionRequest> Requests { get; } = [];

        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            Requests.Add(request);
            return Task.FromResult(answers[Math.Min(Requests.Count - 1, answers.Length - 1)]);
        }
    }

    [Fact]
    public async Task ACorrectAnswer_BecomesADiagram_WithoutASecondRound()
    {
        var recognizer = new Scripted("```\n" + Good + "```");

        RecognizedDiagram result = await PhotoRecognition.RecognizeAsync(recognizer, Image, "image/jpeg", TestContext.Current.CancellationToken);

        Assert.Single(recognizer.Requests);
        Assert.False(result.WasCorrected);
        Assert.Equal(Good, result.Script);
        Assert.NotNull(MasonSolver.Solve(result.Diagram, "U", "Y").Result);
    }

    [Fact]
    public async Task AMistake_AsksOnceMore_WithTheParserMessages()
    {
        var recognizer = new Scripted("U -> ???\n", Good);

        RecognizedDiagram result = await PhotoRecognition.RecognizeAsync(recognizer, Image, "image/png", TestContext.Current.CancellationToken);

        Assert.Equal(2, recognizer.Requests.Count);
        Assert.True(result.WasCorrected);
        Assert.Equal("U -> ???\n", recognizer.Requests[1].PreviousScript);
        Assert.NotEmpty(recognizer.Requests[1].ProblemList);
        Assert.All(recognizer.Requests[1].ProblemList, problem => Assert.StartsWith("wiersz ", problem, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TwoBadAnswers_GiveAPolishMessage()
    {
        var recognizer = new Scripted("U -> ???\n");

        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(() => PhotoRecognition.RecognizeAsync(recognizer, Image, "image/jpeg", TestContext.Current.CancellationToken));

        Assert.Equal(2, recognizer.Requests.Count);
        Assert.Contains("Nie udało się odczytać schematu", error.Message, StringComparison.Ordinal);
        Assert.Contains("wpisz schemat ręcznie", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnEmptyFile_IsRejectedBeforeAnyRequest()
    {
        var recognizer = new Scripted(Good);

        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(() => PhotoRecognition.RecognizeAsync(recognizer, [], "image/jpeg", TestContext.Current.CancellationToken));

        Assert.Contains("pusty", error.Message, StringComparison.Ordinal);
        Assert.Empty(recognizer.Requests);
    }

    [Fact]
    public async Task Cancelling_StopsTheRecognition()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => PhotoRecognition.RecognizeAsync(new Scripted(Good), Image, "image/jpeg", cancellation.Token));
    }

    [Fact]
    public void Clean_StripsFencesAndKeepsPlainScript()
    {
        Assert.Equal("a -> b\n", PhotoRecognition.Clean("Oto kod:\n```blokscript\r\na -> b\r\n```\nKoniec."));
        Assert.Equal("a -> b\n", PhotoRecognition.Clean("  a -> b  "));
    }

    [Fact]
    public void UncertainComments_AreCollectedWithTheirElementNames()
    {
        const string Script = "wejścia: U\n# niepewne: S1: nie widać znaku, przyjęto minus\nU -> S1\n# niepewne: cały rysunek jest nieostry\n";

        var places = PhotoRecognition.FindUncertain(Script);

        Assert.Equal(2, places.Length);
        Assert.Equal((2, "S1"), (places[0].Line, places[0].ElementName));
        Assert.Contains("przyjęto minus", places[0].Text, StringComparison.Ordinal);
        Assert.Null(places[1].ElementName);
    }

    [Fact]
    public async Task TheUncertainPlaces_ComeWithTheDiagram()
    {
        RecognizedDiagram result = await PhotoRecognition.RecognizeAsync(new Scripted(DiagramPrompt.Examples[2].Script), Image, "image/jpeg", TestContext.Current.CancellationToken);

        Assert.Equal("S1", Assert.Single(result.Uncertain).ElementName);
    }
}
