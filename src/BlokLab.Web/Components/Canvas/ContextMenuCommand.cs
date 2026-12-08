namespace BlokLab.Web.Components.Canvas;

/// <summary>One command of the element context menu.</summary>
/// <param name="Id">Stable command id, such as <c>delete</c>.</param>
/// <param name="Label">Polish label shown in the menu.</param>
public sealed record ContextMenuCommand(string Id, string Label);
