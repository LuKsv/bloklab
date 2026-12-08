using System.Text.Json.Serialization;

namespace BlokLab.WinForms.Settings;

/// <summary>JSON of <see cref="WindowSettings"/> (System.Text.Json source generator).</summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(WindowSettings))]
internal sealed partial class WindowSettingsJson : JsonSerializerContext;
