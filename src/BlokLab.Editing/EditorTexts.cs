namespace BlokLab.Editing;

/// <summary>
/// User-facing texts the editor core needs (history descriptions, error messages).
/// Each interface fills them from its own <c>Ui.cs</c>, so no interface text lives in this project.
/// Texts with <c>{0}</c> slots are used with <see cref="string.Format(string, object?)"/>.
/// </summary>
public sealed record EditorTexts
{
    /// <summary>Text for <c>EditorClipboardEmpty</c>.</summary>
    public required string EditorClipboardEmpty { get; init; }

    /// <summary>Text for <c>EditorClipboardInvalid</c>.</summary>
    public required string EditorClipboardInvalid { get; init; }

    /// <summary>Text for <c>EditorClipboardParameterConflict</c>.</summary>
    public required string EditorClipboardParameterConflict { get; init; }

    /// <summary>Text for <c>EditorConnectDropHint</c>.</summary>
    public required string EditorConnectDropHint { get; init; }

    /// <summary>Text for <c>EditorConnectInputOccupied</c>.</summary>
    public required string EditorConnectInputOccupied { get; init; }

    /// <summary>Text for <c>EditorConnectMissingPort</c>.</summary>
    public required string EditorConnectMissingPort { get; init; }

    /// <summary>Text for <c>EditorConnectNoActiveConnection</c>.</summary>
    public required string EditorConnectNoActiveConnection { get; init; }

    /// <summary>Text for <c>EditorElementMissing</c>.</summary>
    public required string EditorElementMissing { get; init; }

    /// <summary>Text for <c>EditorElementOrientationInvalid</c>.</summary>
    public required string EditorElementOrientationInvalid { get; init; }

    /// <summary>Text for <c>EditorHistoryAddDescription</c>.</summary>
    public required string EditorHistoryAddDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryArrange</c>.</summary>
    public required string EditorHistoryArrange { get; init; }

    /// <summary>Text for <c>EditorHistoryConnectDescription</c>.</summary>
    public required string EditorHistoryConnectDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryDeleteDescription</c>.</summary>
    public required string EditorHistoryDeleteDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryDeleteWireDescription</c>.</summary>
    public required string EditorHistoryDeleteWireDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryEditBlockDescription</c>.</summary>
    public required string EditorHistoryEditBlockDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryEditSumDescription</c>.</summary>
    public required string EditorHistoryEditSumDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryResizeDescription</c>.</summary>
    public required string EditorHistoryResizeDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryFlipDescription</c>.</summary>
    public required string EditorHistoryFlipDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryInsertConnectedDescription</c>.</summary>
    public required string EditorHistoryInsertConnectedDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryMoveDescription</c>.</summary>
    public required string EditorHistoryMoveDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryOrientationDescription</c>.</summary>
    public required string EditorHistoryOrientationDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryPasteDescription</c>.</summary>
    public required string EditorHistoryPasteDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryQuickChainDescription</c>.</summary>
    public required string EditorHistoryQuickChainDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryQuickFeedbackDescription</c>.</summary>
    public required string EditorHistoryQuickFeedbackDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryRenameDescription</c>.</summary>
    public required string EditorHistoryRenameDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryValueDescription</c>.</summary>
    public required string EditorHistoryValueDescription { get; init; }

    /// <summary>Text for <c>EditorQuickChainConnectionError</c>.</summary>
    public required string EditorQuickChainConnectionError { get; init; }

    /// <summary>Text for <c>EditorQuickFeedbackSelectionError</c>.</summary>
    public required string EditorQuickFeedbackSelectionError { get; init; }

    /// <summary>Text for <c>EditorQuickFeedbackSumFull</c>.</summary>
    public required string EditorQuickFeedbackSumFull { get; init; }

    /// <summary>Text for <c>EditorQuickMenuOutputUnavailable</c>.</summary>
    public required string EditorQuickMenuOutputUnavailable { get; init; }

    /// <summary>Text for <c>ExpressionDivideByZero</c>.</summary>
    public required string ExpressionDivideByZero { get; init; }

    /// <summary>Text for <c>EditorSolveNeedsDiagram</c>.</summary>
    public required string EditorSolveNeedsDiagram { get; init; }

    /// <summary>Text for <c>EditorSolveBlocked</c> (<c>{0}</c> the number of errors, <c>{1}</c> the first of them).</summary>
    public required string EditorSolveBlocked { get; init; }

    /// <summary>Text for <c>SolutionInconsistent</c>.</summary>
    public required string SolutionInconsistent { get; init; }
}
