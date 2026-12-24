// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// User-facing texts the editor core needs (history descriptions, error messages).
/// Each interface fills them from its own <c>Ui.cs</c>, so no interface text lives in this project.
/// Texts with <c>{0}</c> slots are used with <see cref="string.Format(string, object?)"/>.
/// </summary>
// Rekord z napisami edytora (podaje je interfejs z Ui.cs, bo Editing nie zawiera napisów).
public sealed record EditorTexts
{
    /// <summary>Text for <c>EditorClipboardEmpty</c>.</summary>
    // Schowek pusty.
    public required string EditorClipboardEmpty { get; init; }

    /// <summary>Text for <c>EditorClipboardInvalid</c>.</summary>
    // Schowek zawiera zły tekst.
    public required string EditorClipboardInvalid { get; init; }

    /// <summary>Text for <c>EditorClipboardParameterConflict</c>.</summary>
    // Konflikt parametrów przy wklejaniu.
    public required string EditorClipboardParameterConflict { get; init; }

    /// <summary>Text for <c>EditorConnectDropHint</c>.</summary>
    // Podpowiedź przy upuszczeniu przewodu.
    public required string EditorConnectDropHint { get; init; }

    /// <summary>Text for <c>EditorConnectInputOccupied</c>.</summary>
    // Wejście już zajęte.
    public required string EditorConnectInputOccupied { get; init; }

    /// <summary>Text for <c>EditorConnectMissingPort</c>.</summary>
    // Brak portu.
    public required string EditorConnectMissingPort { get; init; }

    /// <summary>Text for <c>EditorConnectNoActiveConnection</c>.</summary>
    // Brak rysowanego połączenia.
    public required string EditorConnectNoActiveConnection { get; init; }

    /// <summary>Text for <c>EditorElementMissing</c>.</summary>
    // Brak elementu.
    public required string EditorElementMissing { get; init; }

    /// <summary>Text for <c>EditorElementOrientationInvalid</c>.</summary>
    // Zła orientacja elementu.
    public required string EditorElementOrientationInvalid { get; init; }

    /// <summary>Text for <c>EditorHistoryAddDescription</c>.</summary>
    // Historia: dodanie.
    public required string EditorHistoryAddDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryArrange</c>.</summary>
    // Historia: porządkowanie.
    public required string EditorHistoryArrange { get; init; }

    /// <summary>Text for <c>EditorHistoryConnectDescription</c>.</summary>
    // Historia: połączenie.
    public required string EditorHistoryConnectDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryDeleteDescription</c>.</summary>
    // Historia: usunięcie.
    public required string EditorHistoryDeleteDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryDeleteWireDescription</c>.</summary>
    // Historia: usunięcie przewodu.
    public required string EditorHistoryDeleteWireDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryEditBlockDescription</c>.</summary>
    // Historia: edycja bloku.
    public required string EditorHistoryEditBlockDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryEditSumDescription</c>.</summary>
    // Historia: edycja sumatora.
    public required string EditorHistoryEditSumDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryResizeDescription</c>.</summary>
    // Historia: zmiana rozmiaru.
    public required string EditorHistoryResizeDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryFlipDescription</c>.</summary>
    // Historia: odbicie.
    public required string EditorHistoryFlipDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryInsertConnectedDescription</c>.</summary>
    // Historia: wstawienie połączonego bloku.
    public required string EditorHistoryInsertConnectedDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryMoveDescription</c>.</summary>
    // Historia: przesunięcie.
    public required string EditorHistoryMoveDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryOrientationDescription</c>.</summary>
    // Historia: obrót.
    public required string EditorHistoryOrientationDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryPasteDescription</c>.</summary>
    // Historia: wklejenie.
    public required string EditorHistoryPasteDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryQuickChainDescription</c>.</summary>
    // Historia: szybki łańcuch.
    public required string EditorHistoryQuickChainDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryQuickFeedbackDescription</c>.</summary>
    // Historia: szybkie sprzężenie zwrotne.
    public required string EditorHistoryQuickFeedbackDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryRenameDescription</c>.</summary>
    // Historia: zmiana nazwy.
    public required string EditorHistoryRenameDescription { get; init; }

    /// <summary>Text for <c>EditorHistoryValueDescription</c>.</summary>
    // Historia: zmiana wartości.
    public required string EditorHistoryValueDescription { get; init; }

    /// <summary>Text for <c>EditorQuickChainConnectionError</c>.</summary>
    // Błąd szybkiego łańcucha.
    public required string EditorQuickChainConnectionError { get; init; }

    /// <summary>Text for <c>EditorQuickFeedbackSelectionError</c>.</summary>
    // Błąd zaznaczenia przy szybkim sprzężeniu.
    public required string EditorQuickFeedbackSelectionError { get; init; }

    /// <summary>Text for <c>EditorQuickFeedbackSumFull</c>.</summary>
    // Sumator nie ma wolnego wejścia.
    public required string EditorQuickFeedbackSumFull { get; init; }

    /// <summary>Text for <c>EditorQuickMenuOutputUnavailable</c>.</summary>
    // Wyjście niedostępne w szybkim menu.
    public required string EditorQuickMenuOutputUnavailable { get; init; }

    /// <summary>Text for <c>ExpressionDivideByZero</c>.</summary>
    // Dzielenie przez zero we wzorze.
    public required string ExpressionDivideByZero { get; init; }

    /// <summary>Text for <c>EditorSolveNeedsDiagram</c>.</summary>
    // Rozwiązanie wymaga schematu.
    public required string EditorSolveNeedsDiagram { get; init; }

    /// <summary>Text for <c>EditorSolveBlocked</c> (<c>{0}</c> the number of errors, <c>{1}</c> the first of them).</summary>
    // Rozwiązanie zablokowane.
    public required string EditorSolveBlocked { get; init; }

    /// <summary>Text for <c>SolutionInconsistent</c>.</summary>
    // Rozwiązanie niespójne.
    public required string SolutionInconsistent { get; init; }
}
