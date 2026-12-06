namespace BlokLab.Web.Services;

/// <summary>A notification shown to the user.</summary>
/// <param name="Id">Unique id used to dismiss this message.</param>
/// <param name="Kind">Notification severity.</param>
/// <param name="Text">Polish message text.</param>
public sealed record NotificationMessage(long Id, NotificationKind Kind, string Text);
