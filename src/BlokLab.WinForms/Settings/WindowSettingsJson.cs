// Biblioteka generatora JSON.
using System.Text.Json.Serialization;

// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>JSON of <see cref="WindowSettings"/> (System.Text.Json source generator).</summary>
// Atrybuty: generator źródeł JSON (wcięcia, wyliczenia jako tekst, typ ustawień).
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(WindowSettings))]
internal sealed partial class WindowSettingsJson : JsonSerializerContext;
