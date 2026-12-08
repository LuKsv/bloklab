using BlokLab.Editing;

namespace BlokLab.WinForms;

/// <summary>
/// All user-facing texts of the Windows Forms app (Polish). Forms and controls never contain literal UI strings.
/// Texts that also exist on the website have the same names and values as in <c>BlokLab.Web.Ui</c> (docs/UX.md §9.2).
/// </summary>
public static class Ui
{
    // Application
    public const string AppName = "BlokLab";

    /// <summary>Window title when the diagram has a title (as page titles on the website: „X · BlokLab”).</summary>
    public const string WindowTitleWithDiagram = "{0} · BlokLab";

    // Menu (Windows: the letter after & is the Alt shortcut)
    public const string MenuView = "&Widok";

    // Formulas (on the website: MathView)
    public const string CopyAsText = "Kopiuj jako tekst";
    public const string CopyAsLatex = "Kopiuj jako LaTeX";
    public const string Copied = "Skopiowano.";
    public const string CopyFailedWindows = "Nie udało się skopiować: schowek jest zajęty przez inny program. Spróbuj jeszcze raz.";

    // Solution view (on the website: SolutionView)
    public const string SolutionResultTitle = "Wynik";
    public const string SolutionWarningsTitle = "Ostrzeżenia";
    public const string SolutionVerifiedByTitle = "Zgodne metody";

    // „Wyrażenie” view (on the website: the page "/wyrazenie")
    public const string ExpressionHeading = "Wyrażenie";
    public const string ExpressionLead = "Wpisz transmitancję. Na bieżąco zobaczysz wzór tak, jak go wpisano, i postać uproszczoną.";
    public const string ExpressionInputLabel = "Transmitancja";
    public const string ExpressionHint = "Wpisz wzór, np. K/(Ts+1) albo 1/(s+1) + 1/(s+2). Iloczyn można pisać bez gwiazdki: 2s, G1G2.";
    public const string ExpressionExamplesLabel = "Przykłady:";
    public const string ExpressionAsTyped = "Tak jak wpisano";
    public const string ExpressionSimplified = "Postać uproszczona";
    public const string ExpressionErrorAt = "Miejsce błędu";
    public const string ExpressionDivideByZero = "Ten wzór dzieli przez zero: któryś mianownik jest równy 0. Popraw mianownik.";

    /// <summary>Formulas to try with one click (the same as on the website).</summary>
    public static readonly IReadOnlyList<string> ExpressionExamples =
        ["K/(Ts+1)", "1/(s+1) + 1/(s+2)", "G1G2/(1 + G1G2H1)", "ω_n^2/(s^2 + 2ζω_n s + ω_n^2)"];

    // Theme (on the website: the switch in the top bar)
    public const string ThemeLabel = "Motyw";
    public const string ThemeSystem = "systemowy";
    public const string ThemeLight = "jasny";
    public const string ThemeDark = "ciemny";

    // Text diagram page (on the website: /tekst)
    public const string MenuText = "Tekst";
    public const string TextPageTitle = "Tekst · BlokLab";
    public const string TextHeading = "Rozwiąż schemat z tekstu";
    public const string TextLead = "Wklej BlokScript, aby zobaczyć rozwiązanie metodą Masona i metodą równań.";
    public const string TextScriptLabel = "BlokScript";
    public const string TextResolve = "Rozwiąż";
    public const string TextParseErrorsTitle = "Nie można wczytać schematu";
    public const string TextTransferTitle = "Transmitancja";
    public const string TextStarterScript = "wejścia: U\nwyjścia: Y\nU -> G1 -> Y";

    // Test window with sample formulas (dotnet run -- --wzory)
    public const string FormulaPreviewTitle = "BlokLab: podgląd wzorów";

    /// <summary>The diagram whose Cramer solution the test window shows (examples/07-ogata-zazebione.blok).</summary>
    public const string FormulaPreviewScript =
        "wejścia: U\nwyjścia: Y\nU -> S1 -> S2 -> G1 -> S3 -> G2 -> P1 -> G3 -> P2 -> Y\nP1 -> H1 -> +S2\nP2 -> H2 -> -S3\nP2 -> -S1";

    // Editor (shared core BlokLab.Editing; the same texts as on the website)
    public const string EditorClipboardEmpty = "Schowek jest pusty lub przeglądarka nie udostępniła jego zawartości. Skopiuj schemat skrótem Ctrl+C.";
    public const string EditorClipboardInvalid = "Schowek nie zawiera poprawnego BlokScriptu. Skopiuj fragment schematu ponownie.";
    public const string EditorClipboardParameterConflict = "Parametr {0} ma już w schemacie inną wartość. Zmień ją przed wklejeniem fragmentu.";
    public const string EditorConnectDropHint = "Upuść przewód na zgodnym porcie wejściowym lub wyjściowym.";
    public const string EditorConnectInputOccupied = "To wejście jest już połączone. Zacznij przeciąganie od wolnego wejścia.";
    public const string EditorConnectMissingPort = "Nie znaleziono tego portu. Wybierz widoczny port elementu.";
    public const string EditorConnectNoActiveConnection = "Najpierw zacznij przeciąganie od portu elementu.";
    public const string EditorElementMissing = "Nie znaleziono zaznaczonego elementu.";
    public const string EditorElementOrientationInvalid = "Wybierz prawidłowy kierunek elementu.";
    public const string EditorHistoryAddDescription = "Dodaj {0}";
    public const string EditorHistoryArrange = "Uporządkuj schemat";
    public const string EditorHistoryConnectDescription = "Połącz {0} z {1}";
    public const string EditorHistoryDeleteDescription = "Usuń zaznaczone elementy";
    public const string EditorHistoryDeleteWireDescription = "Usuń przewód";
    public const string EditorHistoryEditSumDescription = "Edytuj sumator {0}";
    public const string EditorHistoryFlipDescription = "Odwróć: {0}";
    public const string EditorHistoryInsertConnectedDescription = "Wstaw {0} i połącz przewodem";
    public const string EditorHistoryMoveDescription = "przesunięcie {0}";
    public const string EditorHistoryOrientationDescription = "Zmień kierunek {0}";
    public const string EditorHistoryPasteDescription = "Wklej fragment schematu";
    public const string EditorHistoryQuickChainDescription = "Szybkie wstawienie {0}";
    public const string EditorHistoryQuickFeedbackDescription = "Szybkie sprzężenie {0} → {1}";
    public const string EditorHistoryRenameDescription = "Zmień nazwę {0}";
    public const string EditorHistoryValueDescription = "Zmień wartość bloku {0}";
    public const string EditorQuickChainConnectionError = "Nie można dodać elementu za zaznaczonym elementem. Sprawdź jego wyjście.";
    public const string EditorQuickFeedbackSelectionError = "Zaznacz przewód lub kropkę rozgałęzienia, Shift+kliknij jeden sumator, a potem naciśnij H.";
    public const string EditorQuickFeedbackSumFull = "Ten sumator ma już cztery wejścia. Usuń jedno wejście, aby dodać sprzężenie zwrotne.";
    public const string EditorQuickMenuOutputUnavailable = "Wyjście nie może połączyć się z tym wejściem.";

    /// <summary>Texts the shared editor core uses for history descriptions and messages.</summary>
    public static readonly EditorTexts EditorTexts = new()
    {
        EditorClipboardEmpty = EditorClipboardEmpty,
        EditorClipboardInvalid = EditorClipboardInvalid,
        EditorClipboardParameterConflict = EditorClipboardParameterConflict,
        EditorConnectDropHint = EditorConnectDropHint,
        EditorConnectInputOccupied = EditorConnectInputOccupied,
        EditorConnectMissingPort = EditorConnectMissingPort,
        EditorConnectNoActiveConnection = EditorConnectNoActiveConnection,
        EditorElementMissing = EditorElementMissing,
        EditorElementOrientationInvalid = EditorElementOrientationInvalid,
        EditorHistoryAddDescription = EditorHistoryAddDescription,
        EditorHistoryArrange = EditorHistoryArrange,
        EditorHistoryConnectDescription = EditorHistoryConnectDescription,
        EditorHistoryDeleteDescription = EditorHistoryDeleteDescription,
        EditorHistoryDeleteWireDescription = EditorHistoryDeleteWireDescription,
        EditorHistoryEditSumDescription = EditorHistoryEditSumDescription,
        EditorHistoryFlipDescription = EditorHistoryFlipDescription,
        EditorHistoryInsertConnectedDescription = EditorHistoryInsertConnectedDescription,
        EditorHistoryMoveDescription = EditorHistoryMoveDescription,
        EditorHistoryOrientationDescription = EditorHistoryOrientationDescription,
        EditorHistoryPasteDescription = EditorHistoryPasteDescription,
        EditorHistoryQuickChainDescription = EditorHistoryQuickChainDescription,
        EditorHistoryQuickFeedbackDescription = EditorHistoryQuickFeedbackDescription,
        EditorHistoryRenameDescription = EditorHistoryRenameDescription,
        EditorHistoryValueDescription = EditorHistoryValueDescription,
        EditorQuickChainConnectionError = EditorQuickChainConnectionError,
        EditorQuickFeedbackSelectionError = EditorQuickFeedbackSelectionError,
        EditorQuickFeedbackSumFull = EditorQuickFeedbackSumFull,
        EditorQuickMenuOutputUnavailable = EditorQuickMenuOutputUnavailable,
        ExpressionDivideByZero = ExpressionDivideByZero,
    };
}
