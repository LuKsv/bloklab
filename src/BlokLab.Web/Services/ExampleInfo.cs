namespace BlokLab.Web.Services;

/// <summary>A built-in example: its file name, number shown in the list and title.</summary>
/// <param name="FileName">Resource file name, for example <c>07-ogata-zazebione.blok</c>.</param>
/// <param name="Number">Number from the file name, for example <c>07</c>.</param>
/// <param name="Title">Title from the <c>tytuł:</c> line.</param>
public sealed record ExampleInfo(string FileName, string Number, string Title);
