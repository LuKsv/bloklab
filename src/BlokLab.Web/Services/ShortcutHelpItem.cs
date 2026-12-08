namespace BlokLab.Web.Services;

/// <summary>One line of the shortcut help: keys as shown to the user and what they do.</summary>
/// <param name="Group">Help group the line belongs to.</param>
/// <param name="Keys">Keys as displayed, such as <c>Ctrl+Z</c>; alternatives are joined with <c> / </c>.</param>
/// <param name="Description">Polish description of the action.</param>
public sealed record ShortcutHelpItem(ShortcutGroup Group, string Keys, string Description);
