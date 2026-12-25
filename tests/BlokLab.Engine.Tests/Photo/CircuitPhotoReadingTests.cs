using System.Collections.Immutable;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Photo;

namespace BlokLab.Engine.Tests.Photo;

/// <summary>Reading a circuit from a photo with a scripted recognizer (no network), ELE-015.</summary>
public sealed class CircuitPhotoReadingTests
{
    private const string Task4 = "e 1 0\nL 1 2\nR 2 0\ne(t) = 5\nwyjście: uR\niL(0) = 0\n# niepewne: e: nieczytelna wartość, przyjęto 5 V\n# niepewne: G9: nie ma takiego elementu\n";

    private static readonly byte[] Image = [1, 2, 3];

    private sealed class Scripted(params string[] answers) : IDiagramRecognizer
    {
        public List<RecognitionRequest> Requests { get; } = [];

        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
        {
            Requests.Add(request);
            return Task.FromResult(answers[Math.Min(Requests.Count - 1, answers.Length - 1)]);
        }
    }

    [Fact]
    public void ThePrompt_HasTheRules_TheMarker_AndTheTasks2To5_WhichAreValidCircuits()
    {
        Assert.Equal(4, CircuitPrompt.Examples.Length);
        Assert.Contains(DiagramPrompt.UncertainMarker, CircuitPrompt.Text, StringComparison.Ordinal);
        Assert.Contains("masa", CircuitPrompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", CircuitPrompt.Text, StringComparison.Ordinal);
        foreach (PromptExample example in CircuitPrompt.Examples)
        {
            Assert.Contains(example.Script.TrimEnd('\n'), CircuitPrompt.Text, StringComparison.Ordinal);
            Assert.NotNull(CircuitScript.Parse(example.Script, out ImmutableArray<CircuitScriptError> errors));
            Assert.Empty(errors);
        }
    }

    [Fact]
    public async Task AnAnswer_GivesTheTask_AndTheUncertainPartsOfTheCircuit()
    {
        var recognizer = new Scripted("```\n" + Task4 + "```");

        var result = Assert.IsType<RecognizedCircuit>(await CircuitPhotoReading.Instance.ReadAsync(recognizer, Image, "image/jpeg", TestContext.Current.CancellationToken));

        Assert.Equal(3, result.Task.Circuit.Parts.Length);
        Assert.Equal(2, result.Uncertain.Length);
        Assert.Equal(["e"], result.UncertainParts);
        Assert.False(result.WasCorrected);
        RecognitionRequest request = Assert.Single(recognizer.Requests);
        Assert.Equal(CircuitPrompt.Text, request.Prompt);
        Assert.Equal("zapisu obwodu", request.ScriptName);
    }

    [Fact]
    public async Task ABrokenAnswer_IsCorrectedOnce_WithTheMessagesOfTheParser()
    {
        var recognizer = new Scripted("X 1 2\n", Task4);

        RecognizedScript result = await CircuitPhotoReading.Instance.ReadAsync(recognizer, Image, "image/png", TestContext.Current.CancellationToken);

        Assert.True(result.WasCorrected);
        Assert.Equal(2, recognizer.Requests.Count);
        Assert.Equal("X 1 2\n", recognizer.Requests[1].PreviousScript);
        Assert.StartsWith("wiersz 1: ", Assert.Single(recognizer.Requests[1].ProblemList), StringComparison.Ordinal);
        Assert.Equal(CircuitPrompt.Text, recognizer.Requests[1].Prompt);
    }

    [Fact]
    public async Task TwoBrokenAnswers_GiveAPolishMessage()
    {
        var error = await Assert.ThrowsAsync<RecognitionException>(() => CircuitPhotoReading.Instance.ReadAsync(new Scripted("X 1 2\n"), Image, "image/png", TestContext.Current.CancellationToken));

        Assert.StartsWith("Nie udało się odczytać obwodu ze zdjęcia: wiersz 1: ", error.Message, StringComparison.Ordinal);
        Assert.EndsWith("narysuj obwód ręcznie.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnEmptyPhoto_IsNotSent()
    {
        var recognizer = new Scripted(Task4);

        await Assert.ThrowsAsync<RecognitionException>(() => CircuitPhotoReading.Instance.ReadAsync(recognizer, [], "image/png", TestContext.Current.CancellationToken));

        Assert.Empty(recognizer.Requests);
    }

    [Fact]
    public async Task TheDiagramReading_KeepsTheDefaultPrompt()
    {
        var recognizer = new Scripted("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");

        Assert.IsType<RecognizedDiagram>(await DiagramPhotoReading.Instance.ReadAsync(recognizer, Image, "image/png", TestContext.Current.CancellationToken));

        Assert.Null(Assert.Single(recognizer.Requests).Prompt);
        Assert.Equal("BlokScript", recognizer.Requests[0].ScriptName);
    }
}
