using System.Net;
using System.Text;
using System.Text.Json;

namespace BlokLab.Engine.Photo;

/// <summary>
/// The recognizer that asks a Claude model with image input through the Anthropic Messages API, with the key of the user (D18).
/// The <see cref="HttpClient"/> is given from outside so tests use a fake handler and never reach the network.
/// </summary>
public sealed class AnthropicRecognizer : IDiagramRecognizer
{
    /// <summary>The default model.</summary>
    public const string DefaultModel = "claude-sonnet-5-5";

    private const string Endpoint = "https://api.anthropic.com/v1/messages";

    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _model;

    /// <summary>A recognizer that uses <paramref name="http"/> and the key <paramref name="apiKey"/>.</summary>
    /// <exception cref="ArgumentException">The key is empty.</exception>
    public AnthropicRecognizer(HttpClient http, string apiKey, string model = DefaultModel)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        _http = http;
        _apiKey = apiKey.Trim();
        _model = model;
    }

    /// <inheritdoc/>
    public async Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellation.ThrowIfCancellationRequested();
        using var message = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(BuildBody(request), Encoding.UTF8, "application/json"),
        };
        message.Headers.Add("x-api-key", _apiKey);
        message.Headers.Add("anthropic-version", "2023-06-01");
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(message, cancellation).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new RecognitionException("Nie udało się połączyć z usługą rozpoznawania. Sprawdź połączenie z internetem i spróbuj ponownie.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellation.IsCancellationRequested)
        {
            throw new RecognitionException("Usługa rozpoznawania nie odpowiedziała na czas. Spróbuj ponownie za chwilę.", exception);
        }

        using (response)
        {
            string body = await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new RecognitionException(ExplainStatus(response.StatusCode));
            }

            return ExtractText(body);
        }
    }

    private string BuildBody(RecognitionRequest request)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("model", _model);
            writer.WriteNumber("max_tokens", 2000);
            writer.WriteStartArray("messages");

            writer.WriteStartObject();
            writer.WriteString("role", "user");
            writer.WriteStartArray("content");
            writer.WriteStartObject();
            writer.WriteString("type", "image");
            writer.WriteStartObject("source");
            writer.WriteString("type", "base64");
            writer.WriteString("media_type", request.MediaType);
            writer.WriteString("data", Convert.ToBase64String(request.Image));
            writer.WriteEndObject();
            writer.WriteEndObject();
            writer.WriteStartObject();
            writer.WriteString("type", "text");
            writer.WriteString("text", DiagramPrompt.Text);
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();

            if (request.PreviousScript is not null)
            {
                writer.WriteStartObject();
                writer.WriteString("role", "assistant");
                writer.WriteString("content", request.PreviousScript);
                writer.WriteEndObject();

                writer.WriteStartObject();
                writer.WriteString("role", "user");
                writer.WriteString("content", "Twój zapis ma błędy BlokScript:\n" + string.Join("\n", request.ProblemList.Select(problem => "- " + problem)) + "\nPopraw je i odpowiedz tylko poprawionym kodem BlokScript.");
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static string ExtractText(string body)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            StringBuilder text = new();
            foreach (JsonElement part in document.RootElement.GetProperty("content").EnumerateArray())
            {
                if (part.TryGetProperty("type", out JsonElement kind) && kind.GetString() == "text" && part.TryGetProperty("text", out JsonElement value))
                {
                    text.Append(value.GetString());
                }
            }

            return text.Length > 0 ? text.ToString() : throw new RecognitionException("Usługa rozpoznawania nie zwróciła żadnego tekstu. Spróbuj z wyraźniejszym zdjęciem.");
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new RecognitionException("Odpowiedź usługi rozpoznawania jest nieczytelna. Spróbuj ponownie.", exception);
        }
    }

    private static string ExplainStatus(HttpStatusCode status) => (int)status switch
    {
        401 or 403 => "Usługa odrzuciła klucz API (nieprawidłowy albo bez uprawnień). Sprawdź klucz w oknie wczytywania zdjęcia.",
        413 => "Zdjęcie jest za duże dla usługi. Wybierz mniejsze albo przytnij je do samego schematu.",
        400 => "Usługa nie przyjęła zdjęcia (zły format albo zbyt duży obraz). Użyj pliku JPG lub PNG.",
        429 => "Przekroczono limit zapytań albo saldo klucza. Poczekaj chwilę lub sprawdź konto u dostawcy.",
        >= 500 => "Usługa rozpoznawania chwilowo nie działa. Spróbuj ponownie za kilka minut.",
        _ => $"Usługa rozpoznawania zwróciła błąd ({(int)status}). Spróbuj ponownie.",
    };
}
