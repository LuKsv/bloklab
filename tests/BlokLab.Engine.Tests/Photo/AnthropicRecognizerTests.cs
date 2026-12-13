using System.Net;
using System.Text.Json;
using BlokLab.Engine.Photo;

namespace BlokLab.Engine.Tests.Photo;

public class AnthropicRecognizerTests
{
    private sealed class FakeHandler(Func<HttpRequestMessage, string, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((request, body));
            return respond(request, body);
        }
    }

    private static HttpResponseMessage Ok(string text) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(new { content = new[] { new { type = "text", text } } })) };

    private static AnthropicRecognizer Make(FakeHandler handler) => new(new HttpClient(handler), "klucz-testowy");

    [Fact]
    public async Task TheRequest_CarriesTheKey_TheImageAndThePrompt_AndTheTextComesBack()
    {
        var handler = new FakeHandler((_, _) => Ok("U -> Y\n"));

        string answer = await Make(handler).RecognizeAsync(new RecognitionRequest([9, 8, 7], "image/png"), TestContext.Current.CancellationToken);

        Assert.Equal("U -> Y\n", answer);
        (HttpRequestMessage request, string body) = Assert.Single(handler.Calls);
        Assert.Equal("klucz-testowy", request.Headers.GetValues("x-api-key").Single());
        Assert.Equal("2023-06-01", request.Headers.GetValues("anthropic-version").Single());
        using JsonDocument json = JsonDocument.Parse(body);
        JsonElement content = json.RootElement.GetProperty("messages")[0].GetProperty("content");
        Assert.Equal("image/png", content[0].GetProperty("source").GetProperty("media_type").GetString());
        Assert.Equal(Convert.ToBase64String([9, 8, 7]), content[0].GetProperty("source").GetProperty("data").GetString());
        Assert.Equal(DiagramPrompt.Text, content[1].GetProperty("text").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("messages").GetArrayLength());
    }

    [Fact]
    public async Task TheCorrectionRound_AddsTheAnswerAndTheProblems()
    {
        var handler = new FakeHandler((_, _) => Ok("ok"));

        await Make(handler).RecognizeAsync(new RecognitionRequest([1], "image/jpeg", "U -> ???", ["wiersz 1: coś jest nie tak"]), TestContext.Current.CancellationToken);

        using JsonDocument json = JsonDocument.Parse(handler.Calls[0].Body);
        JsonElement messages = json.RootElement.GetProperty("messages");
        Assert.Equal(3, messages.GetArrayLength());
        Assert.Equal("assistant", messages[1].GetProperty("role").GetString());
        Assert.Equal("U -> ???", messages[1].GetProperty("content").GetString());
        Assert.Contains("wiersz 1: coś jest nie tak", messages[2].GetProperty("content").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "odrzuciła klucz")]
    [InlineData(HttpStatusCode.TooManyRequests, "limit")]
    [InlineData(HttpStatusCode.InternalServerError, "chwilowo nie działa")]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, "za duże")]
    [InlineData(HttpStatusCode.BadRequest, "nie przyjęła zdjęcia")]
    public async Task ErrorStatuses_GiveAPolishMessage_WithoutTheKey(HttpStatusCode status, string fragment)
    {
        var handler = new FakeHandler((_, _) => new HttpResponseMessage(status) { Content = new StringContent("{\"error\":\"x\"}") });

        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(() => Make(handler).RecognizeAsync(new RecognitionRequest([1], "image/jpeg"), TestContext.Current.CancellationToken));

        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("klucz-testowy", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NoNetwork_GivesAPolishMessage()
    {
        var handler = new FakeHandler((_, _) => throw new HttpRequestException("boom"));

        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(() => Make(handler).RecognizeAsync(new RecognitionRequest([1], "image/jpeg"), TestContext.Current.CancellationToken));

        Assert.Contains("połączenie z internetem", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnreadableAnswer_GivesAPolishMessage()
    {
        var handler = new FakeHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("to nie jest json") });

        RecognitionException error = await Assert.ThrowsAsync<RecognitionException>(() => Make(handler).RecognizeAsync(new RecognitionRequest([1], "image/jpeg"), TestContext.Current.CancellationToken));

        Assert.Contains("nieczytelna", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cancelling_IsNotReportedAsAFailure()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var handler = new FakeHandler((_, _) => Ok("x"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Make(handler).RecognizeAsync(new RecognitionRequest([1], "image/jpeg"), cancellation.Token));
    }

    [Fact]
    public void AnEmptyKey_IsRefused() =>
        Assert.Throws<ArgumentException>(() => new AnthropicRecognizer(new HttpClient(), "  "));
}
