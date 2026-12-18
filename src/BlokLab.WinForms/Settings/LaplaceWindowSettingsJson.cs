using System.Text.Json.Serialization;

namespace BlokLab.WinForms.Settings;

/// <summary>JSON of <see cref="LaplaceWindowSettings"/> (System.Text.Json source generator).</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(LaplaceWindowSettings))]
internal sealed partial class LaplaceWindowSettingsJson : JsonSerializerContext;
