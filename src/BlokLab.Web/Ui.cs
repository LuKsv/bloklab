using BlokLab.Editing;

namespace BlokLab.Web;

/// <summary>All user-facing texts of the web app (Polish). Components never contain literal UI strings.</summary>
public static class Ui
{
    // Application
    public const string AppName = "BlokLab";
    public const string HomeLinkLabel = "BlokLab: strona główna";
    public const string MainMenuLabel = "Menu główne";
    public const string RepositoryUrl = "https://github.com/LuKsv/bloklab";
    public const string IssuesUrl = RepositoryUrl + "/issues/new";

    // Theme switch (top bar)
    public const string ThemeLabel = "Motyw";
    public const string ThemeSystem = "systemowy";
    public const string ThemeLight = "jasny";
    public const string ThemeDark = "ciemny";
    public const string ThemeToggleTitle = "Zmień motyw: systemowy, jasny, ciemny";

    // Error in a page (ErrorBoundary)
    public const string ErrorTitle = "Coś poszło nie tak. Twoja praca jest bezpieczna.";
    public const string ErrorHint = "Kliknij „Spróbuj ponownie”. Jeśli błąd się powtarza, skopiuj szczegóły i zgłoś problem.";
    public const string ErrorRetry = "Spróbuj ponownie";
    public const string ErrorReport = "Zgłoś problem na GitHubie";
    public const string ErrorDetailsSummary = "Szczegóły techniczne (do zgłoszenia błędu)";
    public const string ErrorDetailsLabel = "Szczegóły błędu do skopiowania";

    // Formulas (MathView)
    public const string CopyAsText = "Kopiuj jako tekst";
    public const string CopyAsLatex = "Kopiuj jako LaTeX";
    public const string CopyAsMathML = "Kopiuj jako MathML";
    public const string Copied = "Skopiowano.";
    public const string CopyFailed = "Nie udało się skopiować. Zaznacz wzór i naciśnij Ctrl+C.";

    // Keyboard shortcuts
    public const string ShortcutUndo = "Cofnij";
    public const string ShortcutRedo = "Ponów";
    public const string ShortcutHelp = "Pomoc skrótów";
    public const string ShortcutHelpKey = "?";
    public const string ShortcutHelpTitle = "Skróty klawiszowe";
    public const string ShortcutHelpButtonHint = "Pokaż listę skrótów klawiszowych (?)";
    public const string ShortcutHelpClose = "Zamknij";
    public const string ShortcutHelpNote = "Skróty nie działają, gdy kursor jest w polu tekstowym. Skróty płótna działają, gdy płótno ma fokus (kliknij je).";
    public const string ShortcutHelpKeysColumn = "Klawisze";
    public const string ShortcutHelpActionColumn = "Czynność";
    public const string ShortcutGroupElements = "Elementy";
    public const string ShortcutGroupEditing = "Edycja";
    public const string ShortcutGroupView = "Widok";
    public const string ShortcutGroupSolving = "Rozwiązanie";
    public const string ShortcutGroupHelp = "Pomoc";
    public const string ShortcutAddInput = "Dodaj wejście";
    public const string ShortcutAddOutput = "Dodaj wyjście (połączone z zaznaczonym elementem)";
    public const string ShortcutAddBlock = "Dodaj blok (połączony z zaznaczonym elementem)";
    public const string ShortcutAddSum = "Dodaj sumator (połączony z zaznaczonym elementem)";
    public const string ShortcutAddFeedback = "Sprzężenie zwrotne od zaznaczonego sygnału do sumatora";
    public const string ShortcutEditBlock = "Edytuj zaznaczony blok";
    public const string ShortcutFlip = "Odwróć blok";
    public const string ShortcutMove = "Przesuń o 1 kratkę (z Shift o 5)";
    public const string ShortcutDelete = "Usuń zaznaczone elementy albo przewód";
    public const string ShortcutCopy = "Kopiuj";
    public const string ShortcutPaste = "Wklej";
    public const string ShortcutDuplicate = "Duplikuj";
    public const string ShortcutNextElement = "Zaznacz następny element (z Shift poprzedni)";
    public const string ShortcutCancel = "Anuluj bieżącą czynność";
    public const string ShortcutFit = "Dopasuj widok";
    public const string ShortcutZoom = "Przybliż / oddal";
    public const string EditorUndoTooltip = "Cofnij: {0} ({1})";
    public const string EditorRedoTooltip = "Ponów: {0} ({1} lub {2})";
    public const string EditorUndoUnavailable = "Nie ma operacji do cofnięcia ({0})";
    public const string EditorRedoUnavailable = "Nie ma operacji do ponowienia ({0} lub {1})";
    public const string EditorHistoryAddDescription = "Dodaj {0}";
    public const string EditorHistoryMoveDescription = "przesunięcie {0}";
    public const string EditorHistoryDeleteDescription = "Usuń zaznaczone elementy";
    public const string EditorHistoryDeleteWireDescription = "Usuń przewód";
    public const string EditorHistoryArrange = "Uporządkuj schemat";
    public const string EditorArrange = "Uporządkuj";
    public const string EditorArrangeHint = "Ułóż cały schemat automatycznie: tor główny w linii, sprzężenia pod spodem (da się cofnąć)";
    public const string EditorUndoShortcut = "Ctrl+Z";
    public const string EditorRedoShortcut = "Ctrl+Y";
    public const string EditorRedoShiftShortcut = "Ctrl+Shift+Z";
    public const string EditorHistoryControlsLabel = "Historia zmian";
    public const string EditorHistoryConnectDescription = "Połącz {0} z {1}";
    public const string EditorConnectInputOccupied = "To wejście jest już połączone. Zacznij przeciąganie od wolnego wejścia.";
    public const string EditorConnectMissingPort = "Nie znaleziono tego portu. Wybierz widoczny port elementu.";
    public const string EditorConnectNoActiveConnection = "Najpierw zacznij przeciąganie od portu elementu.";
    public const string EditorConnectDropHint = "Upuść przewód na zgodnym porcie wejściowym lub wyjściowym.";
    public const string EditorConnectValidTarget = "Poprawny port docelowy";
    public const string EditorConnectInvalidTarget = "Nie można połączyć z tym portem";
    public const string EditorConnectPort = "Port połączenia";
    public const string EditorQuickMenuLabel = "Wybierz element do wstawienia";
    public const string EditorQuickMenuBlock = "Blok";
    public const string EditorQuickMenuSum = "Sumator";
    public const string EditorQuickMenuOutput = "Wyjście";
    public const string EditorQuickMenuOutputUnavailable = "Wyjście nie może połączyć się z tym wejściem.";
    public const string EditorHistoryInsertConnectedDescription = "Wstaw {0} i połącz przewodem";
    public const string EditorWireBranchHint = "Przeciągnij z przewodu, aby wstawić rozgałęzienie.";
    public const string EditorBlockEditLabel = "Nazwa i wartość bloku";
    public const string EditorBlockEditPreview = "Podgląd wzoru";
    public const string EditorHistoryEditBlockDescription = "Edytuj blok {0}";
    public const string EditorSumInputCountLabel = "Liczba wejść";
    public const string EditorSumInputSideLabel = "Strona wejścia {0}";
    public const string EditorSumSideLeft = "Lewo";
    public const string EditorSumSideRight = "Prawo";
    public const string EditorSumSideTop = "Góra";
    public const string EditorSumSideBottom = "Dół";
    public const string EditorSumRemoveInputConfirm = "Usunięcie wejścia odłączy podłączony przewód. Czy kontynuować?";
    public const string EditorConfirm = "Potwierdź";
    public const string EditorCancel = "Anuluj";
    public const string EditorHistoryEditSumDescription = "Edytuj sumator {0}";
    public const string EditorSumToggleSign = "Zmień znak wejścia {0} z {1}";
    public const string EditorHistoryFlipDescription = "Odwróć: {0}";
    public const string EditorHistoryResizeDescription = "Rozmiar: {0}";
    public const string EditorElementNameLabel = "Nazwa";
    public const string EditorBlockValueLabel = "Wartość";
    public const string EditorElementOrientationLabel = "Kierunek";
    public const string EditorOrientationRight = "W prawo";
    public const string EditorOrientationLeft = "W lewo";
    public const string EditorOrientationUp = "W górę";
    public const string EditorOrientationDown = "W dół";
    public const string EditorHistoryRenameDescription = "Zmień nazwę {0}";
    public const string EditorHistoryValueDescription = "Zmień wartość bloku {0}";
    public const string EditorHistoryOrientationDescription = "Zmień kierunek {0}";
    public const string EditorHistoryQuickChainDescription = "Szybkie wstawienie {0}";
    public const string EditorQuickChainConnectionError = "Nie można dodać elementu za zaznaczonym elementem. Sprawdź jego wyjście.";
    public const string EditorQuickFeedbackSelectionError = "Zaznacz przewód lub kropkę rozgałęzienia, Shift+kliknij jeden sumator, a potem naciśnij H.";
    public const string EditorQuickFeedbackSumFull = "Ten sumator ma już cztery wejścia. Usuń jedno wejście, aby dodać sprzężenie zwrotne.";
    public const string EditorHistoryQuickFeedbackDescription = "Szybkie sprzężenie {0} → {1}";
    public const string EditorClipboardEmpty = "Schowek jest pusty lub przeglądarka nie udostępniła jego zawartości. Skopiuj schemat skrótem Ctrl+C.";
    public const string EditorClipboardInvalid = "Schowek nie zawiera poprawnego BlokScriptu. Skopiuj fragment schematu ponownie.";
    public const string EditorClipboardParameterConflict = "Parametr {0} ma już w schemacie inną wartość. Zmień ją przed wklejeniem fragmentu.";
    public const string EditorClipboardWriteError = "Nie udało się skopiować BlokScriptu do schowka. Sprawdź uprawnienia przeglądarki.";
    public const string EditorHistoryPasteDescription = "Wklej fragment schematu";
    public const string EditorElementMissing = "Nie znaleziono zaznaczonego elementu.";
    public const string EditorElementOrientationInvalid = "Wybierz prawidłowy kierunek elementu.";

    // Notifications
    public const string NotificationDismiss = "Zamknij powiadomienie";

    // Solution view
    public const string SolutionResultTitle = "Wynik";
    public const string SolutionWarningsTitle = "Ostrzeżenia";
    public const string SolutionVerifiedByTitle = "Zgodne metody";

    // Top bar menu
    public const string MenuExpression = "Wyrażenie";
    public const string MenuText = "Tekst";
    public const string MenuEditor = "Edytor";
    public const string PrintTitle = "BlokLab: rozwiązanie schematu blokowego";
    public const string PrintDiagram = "Schemat";
    public const string PrintTransfer = "Transmitancja {0}";
    public const string PrintMethodReduction = "Sposób 1: przekształcenia schematu";
    public const string PrintMethodMason = "Sposób 2: wzór Masona";
    public const string PrintMethodEquations = "Sposób 3: równania sygnałów";
    public const string PdfButton = "Zapisz PDF";
    public const string PdfButtonHint = "Otwiera okno drukowania: wybierz „Zapisz jako PDF”.";
    public const string PdfAuto = "PDF po rozwiązaniu";
    public const string PdfBlocked = "Przeglądarka zablokowała okno z PDF. Zezwól tej stronie na wyskakujące okna albo użyj przycisku „Zapisz PDF”.";
    public const string SectionBlocks = "Schematy blokowe";
    public const string SectionBlocksLead = "Rysuj schemat jak w Simulinku i rozwiąż go krok po kroku: przekształcenia, wzór Masona, równania, wyniki liczbowe.";
    public const string SectionElectrical = "Układy elektryczne";
    public const string SectionElectricalLead = "Obwody RLC, impedancje, transmitancje obwodów.";
    public const string SectionMechanical = "Układy mechaniczne";
    public const string SectionMechanicalLead = "Masa, sprężyna, tłumik: modele i transmitancje.";
    public const string SectionTime = "Charakterystyki czasowe";
    public const string SectionTimeLead = "Odpowiedź skokowa i impulsowa, miary jakości.";
    public const string SectionFrequency = "Charakterystyki częstotliwościowe";
    public const string SectionFrequencyLead = "Bode, Nyquist, zapas fazy i wzmocnienia.";
    public const string SectionSoon = "wkrótce";
    public const string SectionsMenuLabel = "Działy";
    public const string SubMenuLabel = "Narzędzia działu";
    public const string SectionsHeading = "Wybierz dział";
    public const string SectionsLead = "BlokLab zbiera narzędzia do automatyki w działach. Wybierz dział, w którym chcesz rozwiązać zadanie.";
    public const string SectionsPageTitle = "BlokLab: wybór działu";
    public const string MenuExamples = "Przykłady";
    public const string MenuHelp = "Pomoc";
    public const string MenuAbout = "O projekcie";
    public const string MenuSettings = "Ustawienia";

    public const string SettingsPageTitle = "Ustawienia – BlokLab";
    public const string SettingsHeading = "Ustawienia";
    public const string SettingsLead = "Ustawienia są zapamiętywane w tej przeglądarce.";
    public const string SettingsSumStyle = "Styl sumatora";
    public const string SettingsSumSigns = "znaki ±";
    public const string SettingsSumFilled = "zaczernione pole";
    public const string SettingsSumFilledHint = "Koło podzielone na ćwiartki; przy wejściu ujemnym zaczernione pole (bez znaków + i −).";
    public const string SettingsSeparator = "Separator dziesiętny";
    public const string SettingsSeparatorComma = "przecinek (0,5)";
    public const string SettingsSeparatorDot = "kropka (0.5)";
    public const string SettingsNumbers = "Liczby w rozwiązaniu";
    public const string SettingsGrid = "Siatka na płótnie";
    public const string SettingsGridShow = "pokaż siatkę";
    public const string SettingsReset = "Przywróć domyślne";

    // Navigation pages
    public const string ExamplesPageTitle = "Przykłady · BlokLab";
    public const string ExamplesHeading = "Przykłady schematów";
    public const string ExamplesLead = "Gotowe schematy z rozwiązaniami. Otwórz przykład, a schemat pojawi się w edytorze, ułożony automatycznie.";
    public const string ExamplesListLabel = "Lista przykładów";
    public const string ExamplesOpen = "Otwórz";
    public const string ExamplesOpenLabel = "Otwórz przykład {0}: {1}";
    public const string ExamplesHistoryDescription = "Otwórz przykład {0}";
    public const string ExamplesConfirmQuestion = "Bieżący schemat ma niezapisane zmiany. Otworzyć przykład {0} „{1}” zamiast niego? Zmianę można cofnąć (Ctrl+Z).";
    public const string ExamplesConfirmOpen = "Otwórz przykład";
    public const string ExamplesConfirmCancel = "Zostaw mój schemat";
    public const string HelpPageTitle = "Pomoc · BlokLab";
    public const string HelpHeading = "Pomoc";
    public const string HelpLead = "Wpisz schemat na stronie Tekst albo sprawdź zapis transmitancji na stronie Wyrażenie.";
    public const string HelpTextLink = "Otwórz stronę Tekst";
    public const string HelpExpressionLink = "Otwórz stronę Wyrażenie";
    public const string AboutPageTitle = "O projekcie · BlokLab";
    public const string AboutHeading = "O BlokLab";
    public const string AboutLead = "BlokLab pomaga rozwiązywać schematy blokowe z automatyki dokładnie i krok po kroku.";

    // Editor screen
    public const string EditorPageTitle = "Edytor · BlokLab";
    public const string EditorHeading = "Edytor schematów";
    public const string EditorPaletteLabel = "Paleta";
    public const string EditorToolInput = "Wejście";
    public const string EditorToolOutput = "Wyjście";
    public const string EditorToolBlock = "Blok";
    public const string EditorToolSum = "Sumator";
    public const string EditorToolBranch = "Rozgałęzienie";
    public const string EditorCanvasLabel = "Płótno schematu";

    /// <summary>Accessible name of the read-only thumbnail of a diagram.</summary>
    public const string MiniDiagramLabel = "Miniatura schematu";

    /// <summary>Accessible name of a line chart.</summary>
    public const string ChartLabel = "Wykres";

    public const string StepResponseTitle = "Odpowiedź skokowa";
    public const string StepResponseTimeAxis = "t [s]";
    public const string StepResponseOutputAxis = "y";
    public const string StepUnitSeconds = "s";
    public const string PoleZeroMapLabel = "Mapa biegunów i zer na płaszczyźnie s";
    public const string PoleZeroRealAxis = "Re";
    public const string PoleZeroImaginaryAxis = "Im";
    public const string PoleZeroPoles = "bieguny";
    public const string PoleZeroZeros = "zera";
    public const string PoleZeroPole = "biegun";
    public const string PoleZeroZero = "zero";
    public const string ImpulseResponseTitle = "Odpowiedź impulsowa";
    public const string StepModeLabel = "Rodzaj odpowiedzi";
    public const string StepModeStep = "Skok";
    public const string StepModeImpulse = "Impuls";
    public const string ImpulseDiracNote = "W t = 0 występuje jeszcze impuls Diraca o wadze {0} (człon bezpośredni).";
    public const string StepResponseDiverged = "Układ jest niestabilny: odpowiedź rośnie bez ograniczeń, więc wykres urywa się po przekroczeniu progu.";
    public const string StepMeasureFinal = "Wartość ustalona";
    public const string StepMeasureFinalShort = "y(∞)";
    public const string StepMeasureOvershoot = "Przeregulowanie";
    public const string StepMeasurePeak = "Czas maksimum";
    public const string StepMeasureRise = "Czas narastania (10–90%)";
    public const string StepMeasureSettling = "Czas ustalania (±2%)";
    public const string StepMeasureSettlingShort = "t_ust";
    public const string EditorCanvasEmpty = "Zacznij od wejścia: naciśnij U albo przeciągnij Wejście z palety. Możesz też otworzyć przykład.";
    public const string EditorCanvasEmptyOpenExample = "Otwórz przykład";
    public const string EditorContextMenuLabel = "Menu elementu";
    public const string EditorContextDelete = "Usuń";
    public const string EditorContextFlip = "Odwróć";
    public const string EditorContextSizeSmall = "Rozmiar: mały";
    public const string EditorContextSizeNormal = "Rozmiar: normalny";
    public const string EditorContextSizeLarge = "Rozmiar: duży";
    public const string EditorContextDuplicate = "Duplikuj";
    public const string EditorContextEdit = "Edytuj";
    public const string EditorContextAddSumInput = "Dodaj wejście sumatora";
    public const string ShortcutContextMenu = "Menu elementu (także prawy przycisk myszy)";
    public const string EditorFrameCounter = "{0} klatek/s";
    public const string EditorCanvasFit = "Dopasuj cały schemat do widoku";
    public const string EditorCanvasFitShort = "Dopasuj";
    public const string EditorCanvasZoomIn = "Powiększ widok";
    public const string EditorCanvasZoomOut = "Pomniejsz widok";
    public const string EditorSolutionLabel = "Rozwiązanie";
    public const string SolutionTabsLabel = "Widok rozwiązania";
    public const string SolutionTabResult = "Wynik";
    public const string SolutionTabSteps = "Krok po kroku";
    public const string SolutionTabMason = "Mason";
    public const string SolutionTabEquations = "Równania";
    public const string SolutionTabNumeric = "Liczbowo";
    public const string NumericValuesTitle = "Wartości";
    public const string NumericValueChange = "Zmień wartość";
    public const string NumericValueStaysSymbol = "zostaje symbolem";
    public const string NumericValueOk = "ustawiona";
    public const string NumericValueHint = "np. 4 albo 1/(s+1)";
    public const string NumericSliderLabel = "(suwak)";
    public const string NumericResultTitle = "Wynik po podstawieniu";
    public const string NumericFormLabel = "Postać wyniku";
    public const string NumericFormExpanded = "rozwinięta";
    public const string NumericFormFactored = "iloczynowa";
    public const string NumericNumbersLabel = "Format liczb";
    public const string NumericNumbersFractions = "ułamki";
    public const string NumericNumbersDecimals = "dziesiętne";
    public const string NumericNeedsValues = "Podaj wartości wszystkich symboli, żeby policzyć bieguny, stabilność i wykresy. Bez wartości: {0}.";
    public const string NumericPolesTitle = "Bieguny";
    public const string NumericZerosTitle = "Zera";
    public const string NumericNone = "brak";
    public const string NumericStabilityTitle = "Stabilność";
    public const string NumericGainTitle = "Wzmocnienie statyczne G(0)";
    public const string NumericGainInfinite = "nieskończone (układ całkuje)";
    public const string NumericPlotsTitle = "Wykresy";
    public const string HintButton = "Podpowiedź";
    public const string HintButtonHint = "Pokaż następny krok stopniowo: reguła, elementy, cały krok";
    public const string HintNothingToDo = "Nie ma już kroku do wykonania: schemat jest sprowadzony do jednego bloku.";
    public const string HintRule = "Reguła: {0}";
    public const string HintElements = "Elementy: {0}";
    public const string AnswerLabel = "Moja odpowiedź";
    public const string AnswerCheck = "Sprawdź odpowiedź";
    public const string VersionTabsLabel = "Wersje dokumentu";
    public const string VersionMyStep = "Mój krok";
    public const string VersionMyStepHint = "Skopiuj bieżącą wersję do nowej zakładki i przekształć ją samodzielnie";
    public const string VersionCheck = "Sprawdź";
    public const string VersionCheckHint = "Porównaj tę wersję z poprzednią zakładką";
    public const string SolutionLearningMode = "Tryb nauki (odsłaniaj kroki po jednym)";
    public const string SolutionRevealNext = "Pokaż następny krok";
    public const string SolutionLegendLabel = "Legenda: wzory bloków zastępczych";
    public const string SolutionShowLarge = "Pokaż duży ▸";
    public const string StepPlayerLabel = "Odtwarzanie kroków";
    public const string StepPlayerPrevious = "Poprzedni krok";
    public const string StepPlayerNext = "Następny krok";
    public const string StepPlayerBefore = "Przed krokiem";
    public const string StepPlayerClose = "Wróć do edycji";
    public const string StepPlayerPosition = "Krok {0} z {1}";
    public const string StepPlayerHint = "Strzałki ◀ ▶ zmieniają krok, Esc wraca do edycji.";
    public const string SolutionStepsPair = "Kroki dla pary {0}";
    public const string SolutionStepsSingular = "Dla tej pary nie ma kroków: układ jest osobliwy.";
    public const string SolutionStepCardTitle = "Krok {0} · {1}";
    public const string SolutionPairLabel = "Para wyjście/wejście";
    public const string SolutionResultSymbolic = "Wynik w symbolach bloków";
    public const string SolutionResultWithValues = "Po podstawieniu wartości";
    public const string MasonHoverHint = "Najedź na ścieżkę albo pętlę (albo przejdź do niej klawiszem Tab), żeby zobaczyć ją na schemacie.";
    public const string MasonGeneralFormula = "Wzór Masona: T = (P₁Δ₁ + P₂Δ₂ + …) / Δ";
    public const string MasonPathsTitle = "Ścieżki w przód";
    public const string MasonLoopsTitle = "Pętle";
    public const string MasonNoLoops = "Schemat nie ma pętli, więc Δ = 1.";
    public const string MasonNonTouchingTitle = "Pętle niestykające się";
    public const string MasonNoNonTouching = "Nie ma pętli, które nie stykają się ze sobą.";
    public const string MasonDeltaTitle = "Wyznacznik Δ";
    public const string MasonDeltaKTitle = "Wyznaczniki Δₖ (pętle niestykające się z daną ścieżką)";
    public const string MasonResultTitle = "Wynik";
    public const string MasonPathPrefix = "P";
    public const string MasonLoopPrefix = "L";
    public const string MasonDeltaSymbol = "Δ";
    public const string MasonSingular = "Układ osobliwy: Δ = 0.";
    public const string SolutionCramerSummary = "Wzory Cramera (macierz układu równań)";
    public const string SolutionEquationsPair = "Równania dla pary {0}";
    public const string SolutionSingular = "Układ osobliwy: Δ = 0 (pętla algebraiczna bez dynamiki), więc transmitancja nie istnieje. Sprawdź znaki w sumatorach i wartości bloków w pętli.";
    public const string SolutionIssuesTitle = "Popraw schemat, żeby go rozwiązać:";
    public const string SolutionResultVerifiedThree = "✓ Sprawdzone 3 metodami: przekształcenia schematu, wzorem Masona i równaniami (Cramer).";
    public const string SolutionCopyDiagram = "Kopiuj schemat do zgłoszenia";
    public const string SolutionCopyDiagramDone = "Schemat skopiowany. Wklej go w zgłoszeniu błędu.";
    public const string SolutionResultVerified = "Wynik sprawdzony dwiema metodami: wzorem Masona i równaniami (Cramer).";
    public const string SolutionInconsistent = "Dwie metody dały różne wyniki, więc nie pokazujemy żadnego. To błąd programu: zgłoś go i dołącz schemat (widok tekstowy, Ctrl+E).";
    public const string ShortcutSolve = "Rozwiąż schemat";
    public const string EditorSolveShortcut = "Ctrl+Enter";
    public const string EditorCollapseSolution = "Zwiń panel rozwiązania";
    public const string EditorExpandSolution = "Rozwiń panel rozwiązania";
    public const string EditorSolutionEmpty = "Narysuj schemat albo otwórz przykład, a potem kliknij „Rozwiąż”.";
    public const string EditorPanelWidthLabel = "Szerokość panelu rozwiązania";
    public const string EditorPanelWidthUnavailable = "Nie można zapamiętać szerokości panelu. Możesz zmienić ją ponownie suwakiem.";
    public const string EditorPropertiesLabel = "Właściwości";
    public const string EditorNothingSelected = "Nie zaznaczono elementu";
    public const string EditorStatusLabel = "Stan";
    public const string EditorStatusEmpty = "Dodaj element do schematu";
    public const string EditorStatusOk = "Schemat jest kompletny";
    public const string EditorScriptLabel = "Widok tekstowy (BlokScript)";
    public const string EditorScriptToggle = "Tekst";
    public const string EditorScriptToggleShortcut = "Ctrl+E";
    public const string EditorScriptToggleHint = "Pokaż schemat jako tekst BlokScript i edytuj go (Ctrl+E)";
    public const string EditorScriptClose = "Zamknij widok tekstowy";
    public const string EditorScriptHelp = "Zmiany w tekście trafiają na rysunek pół sekundy po tym, jak przestaniesz pisać. Składnia: Pomoc → BlokScript.";
    public const string EditorScriptErrorsTitle = "Tekst ma błędy, rysunek się nie zmienił:";
    public const string EditorScriptHistoryDescription = "Zmiana w widoku tekstowym";
    public const string ShortcutTextView = "Widok tekstowy";
    public const string EditorIssuesLabel = "Problemy w schemacie";
    public const string EditorIssuesCount = "Problemy: {0}";
    public const string EditorIssueSelect = "Zaznacz element, którego dotyczy problem: {0}";
    public const string EditorIssueWarning = "Uwaga";
    public const string EditorSolve = "Rozwiąż";
    public const string EditorSolveNeedsDiagram = "Najpierw narysuj schemat z wejściem i wyjściem.";
    public const string EditorSolveBlocked = "Popraw schemat, żeby go rozwiązać (błędy: {0}). {1}";
    public const string EditorSolutionTransfer = "Transmitancja";
    public const string EditorSolutionOutdated = "Schemat się zmienił: rozwiąż ponownie.";

    public const string EditorToolInputShortcut = "U";
    public const string EditorToolOutputShortcut = "Y";
    public const string EditorToolBlockShortcut = "G";
    public const string EditorToolSumShortcut = "S";
    public const string EditorToolBranchShortcut = "H";
    public const string EditorToolInputHint = "Dodaj wejście (U)";
    public const string EditorToolOutputHint = "Dodaj wyjście (Y)";
    public const string EditorToolBlockHint = "Dodaj blok (G)";
    public const string EditorToolSumHint = "Dodaj sumator (S)";
    public const string EditorToolBranchHint = "Dodaj rozgałęzienie (H)";

    // Text diagram page
    public const string TextPageTitle = "Tekst · BlokLab";
    public const string TextHeading = "Rozwiąż schemat z tekstu";
    public const string TextLead = "Wklej BlokScript, aby zobaczyć rozwiązanie metodą Masona i metodą równań.";
    public const string TextScriptLabel = "BlokScript";
    public const string TextResolve = "Rozwiąż";
    public const string TextParseErrorsTitle = "Nie można wczytać schematu";
    public const string TextTransferTitle = "Transmitancja";
    public const string TextStarterScript = "wejścia: U\nwyjścia: Y\nU -> G1 -> Y";

    // Expression page ("/wyrazenie")
    public const string ExpressionPageTitle = "Wyrażenie · BlokLab";
    public const string ExpressionHeading = "Wyrażenie";
    public const string ExpressionLead = "Wpisz transmitancję. Na bieżąco zobaczysz wzór tak, jak go wpisano, i postać uproszczoną.";
    public const string ExpressionInputLabel = "Transmitancja";
    public const string ExpressionHint = "Wpisz wzór, np. K/(Ts+1) albo 1/(s+1) + 1/(s+2). Iloczyn można pisać bez gwiazdki: 2s, G1G2.";
    public const string ExpressionExamplesLabel = "Przykłady:";
    public const string ExpressionAsTyped = "Tak jak wpisano";
    public const string ExpressionSimplified = "Postać uproszczona";
    public const string ExpressionErrorAt = "Miejsce błędu";
    public const string ExpressionDivideByZero = "Ten wzór dzieli przez zero: któryś mianownik jest równy 0. Popraw mianownik.";

    /// <summary>Formulas to try with one click on the expression page.</summary>
    public static readonly IReadOnlyList<string> ExpressionExamples =
        ["K/(Ts+1)", "1/(s+1) + 1/(s+2)", "G1G2/(1 + G1G2H1)", "ω_n^2/(s^2 + 2ζω_n s + ω_n^2)"];

    // Footer
    public const string FooterVersion = "wersja";
    public const string FooterCommit = "commit";
    public const string FooterCommitTitle = "Zobacz ten commit na GitHubie";

    // Home page ("/")
    public const string HomePageTitle = "BlokLab: schematy blokowe krok po kroku";
    public const string HomeHeading = "Schematy blokowe krok po kroku";
    public const string HomeLead =
        "Narysuj schemat blokowy, a BlokLab przekształci go krok po kroku, tak jak na zajęciach z automatyki, " +
        "i policzy transmitancję dokładnie, symbolicznie.";
    public const string HomeFeaturesHeading = "Co znajdziesz w BlokLab";
    public const string HomeFeatureSteps = "Przekształcenia schematu z nazwą reguły, wzorem i rysunkiem po każdym kroku.";
    public const string HomeFeatureCheck = "Wynik sprawdzony niezależnie: wzorem Masona i metodą równań.";
    public const string HomeFeatureBrowser = "Wszystko w przeglądarce, bez instalacji i bez serwera.";
    public const string HomeStatus = "Aplikacja jest w budowie. Edytor schematów pojawi się w kolejnych wersjach.";

    // Not found page
    public const string NotFoundPageTitle = "Nie ma takiej strony · BlokLab";
    public const string NotFoundHeading = "Nie ma takiej strony";
    public const string NotFoundText = "Sprawdź adres albo wróć na stronę główną.";
    public const string NotFoundHomeLink = "Wróć na stronę główną";

    /// <summary>Texts of the shared editor core (BlokLab.Editing), taken from the constants above.</summary>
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
        EditorHistoryEditBlockDescription = EditorHistoryEditBlockDescription,
        EditorSolveNeedsDiagram = EditorSolveNeedsDiagram,
        EditorSolveBlocked = EditorSolveBlocked,
        SolutionInconsistent = SolutionInconsistent,
        EditorHistoryEditSumDescription = EditorHistoryEditSumDescription,
        EditorHistoryFlipDescription = EditorHistoryFlipDescription,
        EditorHistoryResizeDescription = EditorHistoryResizeDescription,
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
