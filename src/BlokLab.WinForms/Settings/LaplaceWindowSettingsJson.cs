// Biblioteka generatora JSON.
using System.Text.Json.Serialization;

// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>JSON of <see cref="LaplaceWindowSettings"/> (System.Text.Json source generator).</summary>
// Atrybuty: generator źródeł JSON (wcięcia, typ ustawień).
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(LaplaceWindowSettings))]
internal sealed partial class LaplaceWindowSettingsJson : JsonSerializerContext;
