using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

// Each text is its own name, so a test can tell which one the editor used; the slots match the real texts.
internal static class TestTexts
{
    public static EditorTexts Instance { get; } = new()
    {
        EditorClipboardEmpty = "EditorClipboardEmpty {0}",
        EditorClipboardInvalid = "EditorClipboardInvalid {0}",
        EditorClipboardParameterConflict = "EditorClipboardParameterConflict {0}",
        EditorConnectDropHint = "EditorConnectDropHint {0}",
        EditorConnectInputOccupied = "EditorConnectInputOccupied {0}",
        EditorConnectMissingPort = "EditorConnectMissingPort {0}",
        EditorConnectNoActiveConnection = "EditorConnectNoActiveConnection {0}",
        EditorElementMissing = "EditorElementMissing {0}",
        EditorElementOrientationInvalid = "EditorElementOrientationInvalid {0}",
        EditorHistoryAddDescription = "EditorHistoryAddDescription {0}",
        EditorHistoryArrange = "EditorHistoryArrange {0}",
        EditorHistoryConnectDescription = "EditorHistoryConnectDescription {0} {1}",
        EditorHistoryDeleteDescription = "EditorHistoryDeleteDescription {0}",
        EditorHistoryDeleteWireDescription = "EditorHistoryDeleteWireDescription {0}",
        EditorHistoryEditBlockDescription = "EditorHistoryEditBlockDescription {0}",
        EditorSolveNeedsDiagram = "EditorSolveNeedsDiagram",
        EditorSolveBlocked = "EditorSolveBlocked {0} {1}",
        SolutionInconsistent = "SolutionInconsistent",
        EditorHistoryEditSumDescription = "EditorHistoryEditSumDescription {0}",
        EditorHistoryFlipDescription = "EditorHistoryFlipDescription {0}",
        EditorHistoryResizeDescription = "EditorHistoryResizeDescription {0}",
        EditorHistoryInsertConnectedDescription = "EditorHistoryInsertConnectedDescription {0}",
        EditorHistoryMoveDescription = "EditorHistoryMoveDescription {0}",
        EditorHistoryOrientationDescription = "EditorHistoryOrientationDescription {0}",
        EditorHistoryPasteDescription = "EditorHistoryPasteDescription {0}",
        EditorHistoryQuickChainDescription = "EditorHistoryQuickChainDescription {0}",
        EditorHistoryQuickFeedbackDescription = "EditorHistoryQuickFeedbackDescription {0} {1}",
        EditorHistoryRenameDescription = "EditorHistoryRenameDescription {0}",
        EditorHistoryValueDescription = "EditorHistoryValueDescription {0}",
        EditorQuickChainConnectionError = "EditorQuickChainConnectionError {0}",
        EditorQuickFeedbackSelectionError = "EditorQuickFeedbackSelectionError {0}",
        EditorQuickFeedbackSumFull = "EditorQuickFeedbackSumFull {0}",
        EditorQuickMenuOutputUnavailable = "EditorQuickMenuOutputUnavailable {0}",
        ExpressionDivideByZero = "ExpressionDivideByZero {0}",
    };
}
