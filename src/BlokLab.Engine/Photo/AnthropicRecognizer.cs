// Biblioteki: kody HTTP, kodowanie tekstu i JSON.
using System.Net;
using System.Text;
using System.Text.Json;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// The recognizer that asks a Claude model with image input through the Anthropic Messages API, with the key of the user (D18).
/// The <see cref="HttpClient"/> is given from outside so tests use a fake handler and never reach the network.
/// </summary>
// Rozpoznawanie schematu ze zdjęcia przez API Anthropic (implementacja interfejsu IDiagramRecognizer).
public sealed class AnthropicRecognizer : IDiagramRecognizer
{
    /// <summary>The default model.</summary>
    // Domyślny model.
    public const string DefaultModel = "claude-sonnet-5-5";

    // Adres API.
    private const string Endpoint = "https://api.anthropic.com/v1/messages";

    // Klient HTTP.
    private readonly HttpClient _http;
    // Klucz API użytkownika (tylko w pamięci, nigdy w repozytorium).
    private readonly string _apiKey;
    // Nazwa modelu.
    private readonly string _model;

    /// <summary>A recognizer that uses <paramref name="http"/> and the key <paramref name="apiKey"/>.</summary>
    /// <exception cref="ArgumentException">The key is empty.</exception>
    // Tworzy rozpoznawanie z klientem, kluczem i modelem.
    public AnthropicRecognizer(HttpClient http, string apiKey, string model = DefaultModel)
    {
        // Klient musi być podany.
        ArgumentNullException.ThrowIfNull(http);
        // Klucz nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        // Model nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        // Zapamiętujemy klienta.
        _http = http;
        // Zapamiętujemy klucz bez spacji.
        _apiKey = apiKey.Trim();
        // Zapamiętujemy model.
        _model = model;
    }

    /// <inheritdoc/>
    // Wysyła zdjęcie i zwraca tekst odpowiedzi (BlokScript).
    public async Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
    {
        // Prośba musi być podana.
        ArgumentNullException.ThrowIfNull(request);
        // Przerwanie przed wysłaniem.
        cancellation.ThrowIfCancellationRequested();
        // Zapytanie POST.
        using var message = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            // Treść JSON.
            Content = new StringContent(BuildBody(request), Encoding.UTF8, "application/json"),
        };
        // Nagłówek z kluczem.
        message.Headers.Add("x-api-key", _apiKey);
        // Wersja API.
        message.Headers.Add("anthropic-version", "2023-06-01");
        // Odpowiedź.
        HttpResponseMessage response;
        // Wysyłanie może się nie udać.
        try
        {
            // Wysyłamy.
            response = await _http.SendAsync(message, cancellation).ConfigureAwait(false);
        }
        // Brak połączenia.
        catch (HttpRequestException exception)
        {
            // Komunikat dla użytkownika.
            throw new RecognitionException("Nie udało się połączyć z usługą rozpoznawania. Sprawdź połączenie z internetem i spróbuj ponownie.", exception);
        }
        // Przekroczony czas (a nie przerwanie przez użytkownika).
        catch (TaskCanceledException exception) when (!cancellation.IsCancellationRequested)
        {
            // Komunikat dla użytkownika.
            throw new RecognitionException("Usługa rozpoznawania nie odpowiedziała na czas. Spróbuj ponownie za chwilę.", exception);
        }

        // Odpowiedź zwalniamy po użyciu.
        using (response)
        {
            // Treść odpowiedzi.
            string body = await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false);
            // Kod błędu.
            if (!response.IsSuccessStatusCode)
            {
                // Komunikat zależny od kodu.
                throw new RecognitionException(ExplainStatus(response.StatusCode));
            }

            // Tekst z odpowiedzi.
            return ExtractText(body);
        }
    }

    // Buduje treść zapytania JSON: zdjęcie, instrukcja i (przy poprawce) poprzednia odpowiedź z błędami.
    private string BuildBody(RecognitionRequest request)
    {
        // Bufor.
        using var stream = new MemoryStream();
        // Zapis JSON.
        using (var writer = new Utf8JsonWriter(stream))
        {
            // Początek obiektu.
            writer.WriteStartObject();
            // Model.
            writer.WriteString("model", _model);
            // Limit długości odpowiedzi.
            writer.WriteNumber("max_tokens", 2000);
            // Lista wiadomości.
            writer.WriteStartArray("messages");

            // Wiadomość użytkownika.
            writer.WriteStartObject();
            // Rola.
            writer.WriteString("role", "user");
            // Treść: obraz i tekst.
            writer.WriteStartArray("content");
            // Obraz.
            writer.WriteStartObject();
            // Typ.
            writer.WriteString("type", "image");
            // Źródło obrazu.
            writer.WriteStartObject("source");
            // Zakodowany base64.
            writer.WriteString("type", "base64");
            // Typ pliku.
            writer.WriteString("media_type", request.MediaType);
            // Bajty obrazu.
            writer.WriteString("data", Convert.ToBase64String(request.Image));
            // Koniec źródła.
            writer.WriteEndObject();
            // Koniec obrazu.
            writer.WriteEndObject();
            // Tekst.
            writer.WriteStartObject();
            // Typ.
            writer.WriteString("type", "text");
            // Instrukcja z przykładami.
            writer.WriteString("text", request.Prompt ?? DiagramPrompt.Text);
            // Koniec tekstu.
            writer.WriteEndObject();
            // Koniec treści.
            writer.WriteEndArray();
            // Koniec wiadomości.
            writer.WriteEndObject();

            // Druga próba: dopisujemy poprzednią odpowiedź i błędy.
            if (request.PreviousScript is not null)
            {
                // Wiadomość asystenta.
                writer.WriteStartObject();
                // Rola.
                writer.WriteString("role", "assistant");
                // Poprzedni zapis.
                writer.WriteString("content", request.PreviousScript);
                // Koniec wiadomości.
                writer.WriteEndObject();

                // Wiadomość użytkownika z błędami.
                writer.WriteStartObject();
                // Rola.
                writer.WriteString("role", "user");
                // Lista błędów zapisu (BlokScript albo zapis obwodu).
                writer.WriteString("content", $"Twój zapis ma błędy {request.ScriptName}:\n" + string.Join("\n", request.ProblemList.Select(problem => "- " + problem)) + $"\nPopraw je i odpowiedz tylko poprawionym kodem {request.ScriptName}.");
                // Koniec wiadomości.
                writer.WriteEndObject();
            }

            // Koniec listy wiadomości.
            writer.WriteEndArray();
            // Koniec obiektu.
            writer.WriteEndObject();
        }

        // JSON jako tekst.
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    // Wyciąga tekst z odpowiedzi JSON.
    private static string ExtractText(string body)
    {
        // Odpowiedź może być nieczytelna.
        try
        {
            // Parsujemy JSON.
            using JsonDocument document = JsonDocument.Parse(body);
            // Zebrany tekst.
            StringBuilder text = new();
            // Każda część treści.
            foreach (JsonElement part in document.RootElement.GetProperty("content").EnumerateArray())
            {
                // Część tekstowa.
                if (part.TryGetProperty("type", out JsonElement kind) && kind.GetString() == "text" && part.TryGetProperty("text", out JsonElement value))
                {
                    // Dopisujemy tekst.
                    text.Append(value.GetString());
                }
            }

            // Tekst albo błąd o pustej odpowiedzi.
            return text.Length > 0 ? text.ToString() : throw new RecognitionException("Usługa rozpoznawania nie zwróciła żadnego tekstu. Spróbuj z wyraźniejszym zdjęciem.");
        }
        // Błąd odczytu JSON.
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Komunikat dla użytkownika.
            throw new RecognitionException("Odpowiedź usługi rozpoznawania jest nieczytelna. Spróbuj ponownie.", exception);
        }
    }

    // Komunikat dla kodu błędu HTTP.
    private static string ExplainStatus(HttpStatusCode status) => (int)status switch
    {
        // Zły klucz.
        401 or 403 => "Usługa odrzuciła klucz API (nieprawidłowy albo bez uprawnień). Sprawdź klucz w oknie wczytywania zdjęcia.",
        // Za duże zdjęcie.
        413 => "Zdjęcie jest za duże dla usługi. Wybierz mniejsze albo przytnij je do samego schematu.",
        // Zły format.
        400 => "Usługa nie przyjęła zdjęcia (zły format albo zbyt duży obraz). Użyj pliku JPG lub PNG.",
        // Limit zapytań.
        429 => "Przekroczono limit zapytań albo saldo klucza. Poczekaj chwilę lub sprawdź konto u dostawcy.",
        // Błąd serwera.
        >= 500 => "Usługa rozpoznawania chwilowo nie działa. Spróbuj ponownie za kilka minut.",
        // Inne.
        _ => $"Usługa rozpoznawania zwróciła błąd ({(int)status}). Spróbuj ponownie.",
    };
}
