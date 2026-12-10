using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlokLab.Web.Services;

/// <summary>JSON of <see cref="AppSettings"/> through the source generator (trimming-safe); enums as words.</summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppSettings))]
public sealed partial class AppSettingsJson : JsonSerializerContext
{
    /// <summary>Settings as JSON text.</summary>
    public static string Write(AppSettings settings) => JsonSerializer.Serialize(settings, Default.AppSettings);

    /// <summary>Settings from JSON text; the defaults when the text is missing or damaged.</summary>
    public static AppSettings Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new AppSettings();
        }

        try
        {
            return JsonSerializer.Deserialize(json, Default.AppSettings) ?? new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
    }
}
