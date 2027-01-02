// Biblioteka edycji (rekord EditorTexts).
using BlokLab.Editing;

// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

/// <summary>
/// All user-facing texts of the Windows Forms app (Polish). Forms and controls never contain literal UI strings.
/// Texts that also exist on the website have the same names and values as in <c>BlokLab.Web.Ui</c> (docs/UX.md §9.2).
/// </summary>
// Wszystkie napisy programu w jednym miejscu (okna nie mają napisów wpisanych na sztywno); grupy stałych opisane komentarzami.
public static class Ui
{
    // Application
    public const string AppName = "BlokLab";

    // Splash screen
    public const string SplashVersion = "wersja {0}";
    public const string SplashStarting = "Uruchamiam program…";
    public const string SplashReady = "Gotowe";
    public const string StartupAlgebra = "Wczytuję silnik algebry…";
    public const string StartupExample = "Rozwiązuję przykład…";
    public const string StartupFormulas = "Przygotowuję wzory…";
    public const string StartupFonts = "Wczytuję czcionki…";
    public const string StartupSettings = "Wczytuję ustawienia…";
    public const string StartupFontSample = "Zażółć gęślą jaźń";
    public const string StartupReportTitle = "BlokLab: czas startu";
    public const string StartupReportDate = "Data";
    public const string StartupReportFailed = " (nie udało się)";
    public const string StartupReportMainWindow = "Okno główne";
    public const string StartupReportTotal = "Razem";
    public const string StartupReportGoal = "Cel: mniej niż 2 s";
    public const string StartupReportMet = "osiągnięty";
    public const string StartupReportMissed = "nieosiągnięty";

    // „Coś poszło nie tak” window
    public const string ErrorHeading = "Coś poszło nie tak";
    public const string ErrorGeneral = "Program napotkał nieoczekiwany problem. Spróbuj powtórzyć ostatnią czynność; jeśli problem wraca, zamknij program i uruchom go jeszcze raz.";
    public const string ErrorMemory = "Programowi zabrakło pamięci. Zamknij inne programy albo uprość schemat i spróbuj jeszcze raz.";
    public const string ErrorAccess = "Program nie ma dostępu do pliku lub folderu. Wybierz inne miejsce zapisu albo sprawdź uprawnienia do folderu.";
    public const string ErrorFile = "Nie udało się odczytać lub zapisać pliku. Sprawdź, czy plik istnieje i czy nie jest otwarty w innym programie.";
    public const string ErrorLogSaved = "Opis problemu zapisałem w pliku: {0}";
    public const string ErrorLogFailed = "Nie udało się zapisać opisu problemu w dzienniku.";
    public const string ErrorOpenFolder = "Otwórz folder dziennika";
    public const string ErrorContinue = "Pracuj dalej";
    public const string ErrorExit = "Zamknij program";
    public const string SplashProgress = "Postęp uruchamiania";

    /// <summary>Window title when the diagram has a title (as page titles on the website: „X · BlokLab”).</summary>
    // Tytuł okna z tytułem schematu.
    public const string WindowTitleWithDiagram = "{0} · BlokLab";

    // Start screen: choice of a section (on the website: the start page "/")
    public const string SectionLaplace = "Transformata Laplace’a";
    public const string SectionLaplaceLead = "Oryginały, transformaty i równania różniczkowe krok po kroku.";
    public const string LaplaceWindowTitle = "Transformata Laplace’a · BlokLab";
    public const string LaplaceMenuTask = "&Zadanie";
    public const string LaplaceMenuExamples = "&Przykłady";
    public const string LaplaceMenuClear = "Wyczyść zadanie";
    public const string LaplaceMenuAbout = "O dziale";
    public const string LaplaceMenuCopyResult = "Kopiuj &wynik";
    public const string LaplaceMenuShortcuts = "Skróty klawiszowe";
    public const string LaplaceKeyFraction = "Ułamek z kreską (to, co stoi przed kursorem, idzie do licznika)";
    public const string LaplaceKeyPower = "Wykładnik u góry";
    public const string LaplaceKeyMove = "Kursor; w górę i w dół między licznikiem a mianownikiem";
    public const string LaplaceKeySelect = "Zaznaczanie";
    public const string LaplaceKeyWord = "Skok o słowo, usuwanie słowa";
    public const string LaplaceKeySplit = "Na początku licznika: zaznacza ułamek, drugi raz zapisuje go w jednej linii";
    public const string LaplaceKeyParenthesis = "Nawias (zamyka się sam)";
    public const string LaplaceKeyGreek = "Litera grecka, np. \\zeta → ζ, omega → ω";
    public const string LaplaceKeyClipboard = "Wytnij, kopiuj, wklej, zaznacz wszystko";
    public const string LaplaceKeyNextField = "Następne pole (warunki początkowe)";
    public const string LaplaceKeyBack = "Z pola warunku z powrotem do równania";
    public const string LaplaceKeysGreek = "\\nazwa + spacja";
    public const string LaplaceKeysSelect = "Shift+strzałki, Ctrl+A, dwuklik";
    public const string LaplaceKeysScroll = "Shift+kółko myszy";
    public const string LaplaceKeyScroll = "Przewijanie długiego równania w bok";
    public const string LaplaceResultBar = "Wynik";
    public const string LaplaceCopyResultHint = "Kopiuje wynik jako tekst, np. x(t) = e^(-t).";
    public const string LaplaceNothingToCopy = "Nie ma czego kopiować: najpierw rozwiąż równanie (Enter).";
    public const string LaplaceAboutText = "Dział „Transformata Laplace’a”: wpisujesz równanie różniczkowe liniowe o stałych współczynnikach (dowolnego rzędu) i warunki początkowe, a program rozwiązuje je krok po kroku jak na zajęciach: rozpisuje transformatę każdego elementu, wyznacza X(s), rozkłada na ułamki proste, odwraca z tablicy i sprawdza wynik. Niewiadomą funkcję oznaczasz pochodną (x′) albo zapisem x(t); każda inna litera (A, R, L, ω) jest stałym parametrem i zostaje w wyniku.";
    public const string LaplaceSolve = "Rozwiąż";
    public const string LaplaceSolveButton = "Rozwiąż (Enter)";
    public const string LaplaceSolveReady = "Rozwiązuje równanie krok po kroku (Enter).";
    public const string LaplaceSolveWhyEmpty = "Najpierw wpisz równanie.";
    public const string LaplaceSolveWhyPlace = "Najpierw uzupełnij puste miejsca w równaniu.";
    public const string LaplaceSolveWhyError = "Najpierw popraw równanie: opis błędu jest pod podglądem.";
    public const string LaplaceEquationLabel = "Równanie różniczkowe";
    public const string LaplaceEquationPlaceholder = "np. x'' + 4x' + 13x = 0   albo   L i' + R i = E";
    public const string LaplaceSyntaxHint = "/ robi ułamek z kreską, ^ wykładnik; +, −, =, przecinek i spacja na końcu mianownika lub wykładnika wychodzą z niego (w nawiasie zostają w środku), strzałki i kliknięcie przenoszą między licznikiem a mianownikiem. Niewiadoma ma pochodną (x′) albo (t); inne litery (A, R, ω) to stałe. Warunki: po przecinku, np. x(0) = 1.";
    public const string LaplaceToolboxLabel = "Przybornik";
    public const string LaplaceToolFraction = "a/b";
    public const string LaplaceToolFractionHint = "Ułamek z kreską: licznik u góry, mianownik na dole (też klawisz /, który bierze to, co stoi przed nim, do licznika).";
    public const string LaplaceToolPower = "xⁿ";
    public const string LaplaceToolPowerHint = "Wykładnik u góry (też klawisz ^); strzałka w prawo wychodzi z wykładnika.";
    public const string LaplaceToolExp = "eˣ";
    public const string LaplaceToolExpHint = "Funkcja wykładnicza e z wykładnikiem u góry, np. e^(−2t) albo e^(−at).";
    public const string LaplaceToolSin = "sin";
    public const string LaplaceToolSinHint = "Sinus: sin(ωt).";
    public const string LaplaceToolCos = "cos";
    public const string LaplaceToolCosHint = "Cosinus: cos(ωt).";
    public const string LaplaceToolSinh = "sinh";
    public const string LaplaceToolSinhHint = "Sinus hiperboliczny: sinh(at). Z klawiatury: sinh(.";
    public const string LaplaceToolCosh = "cosh";
    public const string LaplaceToolCoshHint = "Cosinus hiperboliczny: cosh(at). Z klawiatury: cosh(.";
    public const string LaplaceToolParentheses = "( )";
    public const string LaplaceToolParenthesesHint = "Nawias; zaznaczony tekst trafia do środka.";
    public const string LaplaceToolStep = "1(t)";
    public const string LaplaceToolStepHint = "Skok jednostkowy 1(t).";
    public const string LaplaceToolDerivative = "d/dt";
    public const string LaplaceToolDerivativeHint = "Pochodna w zapisie Leibniza d/dt( ); zaznaczony tekst trafia do nawiasu. Z klawiatury: d/dt albo prim '.";
    public const string LaplaceToolDelta = "δ(t)";
    public const string LaplaceToolDeltaHint = "Impuls Diraca δ(t). Z klawiatury: delta(t).";
    public const string LaplaceToolTime = "t";
    public const string LaplaceToolTimeHint = "Zmienna czasu t. Z klawiatury: t.";
    public const string LaplaceToolS = "s";
    public const string LaplaceToolSHint = "Zmienna zespolona s (w transformatach). Z klawiatury: s.";
    public const string LaplaceToolZeroPlus = "0⁺";
    public const string LaplaceToolZeroPlusHint = "Chwila 0⁺ w warunkach początkowych, np. x(0⁺) = 1. Z klawiatury: 0+.";
    public const string LaplaceToolSqrt = "√";
    public const string LaplaceToolSqrtHint = "Pierwiastek kwadratowy √( ); zaznaczony tekst trafia do środka. Z klawiatury: sqrt(.";
    public const string LaplaceToolFirst = "x′";
    public const string LaplaceToolFirstHint = "Pierwsza pochodna niewiadomej.";
    public const string LaplaceToolSecond = "x″";
    public const string LaplaceToolSecondHint = "Druga pochodna niewiadomej.";
    public const string LaplaceToolThird = "x‴";
    public const string LaplaceToolThirdHint = "Trzecia pochodna niewiadomej.";
    public const string LaplaceToolFunction = "x(t)";
    public const string LaplaceToolFunctionHint = "Niewiadoma funkcja czasu (tak oznaczasz, co jest niewiadomą).";
    public const string LaplaceToolOmega = "ω";
    public const string LaplaceToolAlpha = "α";
    public const string LaplaceToolTau = "τ";
    public const string LaplaceToolGreekHint = "Grecka litera jako parametr (stała).";
    public const string LaplaceToolGreekMore = "α β …";
    public const string LaplaceToolGreekMoreHint = "Inne litery greckie: ζ, β, γ, δ, λ, μ, φ, σ, ψ, Ω. Z klawiatury: ukośnik, nazwa i spacja, np. \\zeta → ζ, albo sama nazwa: omega → ω.";
    public const string LaplaceToolGreekLetterFormat = "{0}   (\\{1} i spacja)";
    public const string LaplacePreviewLabel = "Podgląd (tak program rozumie równanie)";
    public const string LaplaceVariablesFormat = "Niewiadoma: {0}(t). Parametry (stałe): {1}.";
    public const string LaplaceVariablesNoParametersFormat = "Niewiadoma: {0}(t). Bez parametrów: same liczby.";
    public const string LaplaceFunctionLikeParameterFormat = "{0} traktuję jako stałą. Jeśli to funkcja, zapisz {0}(t) albo {0}′ (wtedy to układ równań).";
    public const string LaplaceConditionsLabel = "Warunki początkowe";
    public const string LaplaceConditionsEmpty = "Pola warunków pojawią się po wpisaniu równania (tyle, ile wynosi jego rząd). Puste pole oznacza 0; wpisać można też parametr, np. A.";
    public const string LaplaceConditionFormat = "{0}(0⁺) =";
    public const string LaplaceEmptyPlace = "Uzupełnij puste miejsca (kwadraty z kropek) w równaniu: kliknij je i wpisz licznik, mianownik albo wykładnik.";
    public const string LaplaceConditionDefault = "0 (domyślnie)";
    public const string LaplaceConditionErrorFormat = "Warunek {0}: {1}";
    public const string LaplaceSolutionLabel = "Rozwiązanie";
    public const string LaplaceSolutionEmpty = "Tu pojawi się rozwiązanie krok po kroku. Wpisz równanie i naciśnij Enter albo wybierz zadanie z menu Przykłady.";
    public const string LaplaceStatusReady = "Wpisz równanie i warunki początkowe, potem Enter.";
    public const string LaplaceStatusOrderFormat = "Równanie rzędu {0}: uzupełnij warunki początkowe i naciśnij Enter.";
    public const string LaplaceStatusSolved = "Rozwiązane i sprawdzone.";

    // Okno „Tablica transformat” (LDZ-009): tytuł, pole wyszukiwania i kolumny.
    public const string TransformTableTitle = "Tablica transformat";
    // Pole wyszukiwania.
    public const string TransformTableSearch = "Szukaj w tablicy (np. sinus, opóźnienie, splot)";
    // Kolumna z odwołaniem.
    public const string TransformTableLabelColumn = "Poz.";
    // Kolumna z nazwą.
    public const string TransformTableNameColumn = "Nazwa";
    // Kolumna z oryginałem albo wzorem własności.
    public const string TransformTableOriginalColumn = "Oryginał f(t) / własność";
    // Kolumna z transformatą.
    public const string TransformTableTransformColumn = "Transformata F(s)";
    // Pozycja menu Pomoc.
    public const string LaplaceMenuTable = "Tablica transformat";

    // Pozycja menu Zadanie: tok metody klasycznej (LRR-011).
    public const string LaplaceSolveClassical = "Rozwiąż metodą klasyczną";
    // Pasek stanu po rozwiązaniu metodą klasyczną.
    public const string LaplaceStatusClassical = "Rozwiązane metodą klasyczną i porównane z metodą operatorową.";
    // Gdy metoda klasyczna nie obejmuje zadania ({0} to powód).
    public const string LaplaceClassicalNotAvailableFormat = "Metoda klasyczna nie obejmuje tego zadania: {0} Rozwiązanie metodą operatorową zostaje.";

    // Zestaw zadań (LDZ-015): pozycja menu Zadanie.
    public const string LaplacePasteSet = "Wklej zestaw zadań";
    // Nagłówek listy zadań po lewej.
    public const string LaplaceSetLabel = "Zestaw zadań";
    // Przycisk pod listą.
    public const string LaplaceSolveAll = "Rozwiąż wszystkie";
    // Przycisk „Rozwiąż wszystkie” w czasie liczenia (LDZ-029).
    public const string LaplaceSolveAllCancel = "Anuluj";
    // Pasek stanu w czasie liczenia zestawu: zrobione i wszystkie.
    public const string LaplaceSolveAllProgressFormat = "Rozwiązywanie zestawu: {0} z {1}… (Anuluj przerywa)";
    // Pasek stanu po anulowaniu.
    public const string LaplaceSolveAllCancelledFormat = "Anulowano. Rozwiązane zadania: {0} z {1}; pozostałe czekają na „Rozwiąż wszystkie”.";
    // Gdy w schowku nie ma zestawu.
    public const string LaplaceSetNone = "W schowku nie ma zestawu zadań: potrzebne są co najmniej dwa zadania z numerami (1. …, 2. …).";
    // Pozycja listy ({0} numer, {1} rodzaj, {2} stan).
    public const string LaplaceSetItemFormat = "{0}. {1} — {2}";
    // Stan: rozwiązane.
    public const string LaplaceSetSolved = "rozwiązane";
    // Stan: błąd.
    public const string LaplaceSetError = "błąd zapisu";
    // Stan: jeszcze nie.
    public const string LaplaceSetWaiting = "do rozwiązania";
    // Pasek stanu po „Rozwiąż wszystkie” ({0} rozwiązane, {1} wszystkie).
    public const string LaplaceSetSolvedFormat = "Rozwiązane zadania: {0} z {1}. Strzałki w liście przechodzą między zadaniami.";
    // Rodzaj: oryginał.
    public const string LaplaceKindInverse = "oryginał";
    // Rodzaj: transformata.
    public const string LaplaceKindForward = "transformata";
    // Rodzaj: równanie.
    public const string LaplaceKindEquation = "równanie różniczkowe";
    // Rodzaj: układ.
    public const string LaplaceKindSystem = "układ równań";

    // Pliki zadań (LDZ-017): pozycja menu Plik → Nowe zadania.
    public const string LaplaceMenuNew = "&Nowe zadania";
    // Plik → Otwórz zadania.
    public const string LaplaceMenuOpen = "&Otwórz zadania…";
    // Plik → Zapisz zadania.
    public const string LaplaceMenuSave = "&Zapisz zadania";
    // Plik → Zapisz zadania jako.
    public const string LaplaceMenuSaveAs = "Zapisz zadania &jako…";
    // Filtr okien wyboru pliku.
    public const string LaplaceFileFilter = "Zadania BlokLab (*.zad)|*.zad|Wszystkie pliki|*.*";
    // Nazwa dokumentu, który nie był jeszcze zapisany.
    public const string LaplaceUntitled = "Bez nazwy";
    // Tytuł okna ({0} nazwa pliku, {1} gwiazdka przy zmianach, {2} tytuł okna).
    public const string LaplaceDocumentTitleFormat = "{0}{1} · {2}";
    // Pytanie o niezapisane zmiany.
    public const string LaplaceUnsavedQuestion = "Zadania mają niezapisane zmiany. Zapisać je przed dalszą pracą?";
    // Pytanie o kopię po awarii.
    public const string LaplaceRecoverQuestion = "Program nie został poprawnie zamknięty, a została kopia niezapisanych zadań. Przywrócić ją?";
    // Tytuł pytania o kopię.
    public const string LaplaceRecoverTitle = "Kopia zadań";
    // Gdy plik się nie otwiera ({0} ścieżka, {1} powód).
    public const string LaplaceOpenFailedFormat = "Nie udało się otworzyć pliku „{0}”: {1} Sprawdź, czy to plik zadań BlokLab (.zad).";
    // Gdy pliku nie da się zapisać ({0} ścieżka).
    public const string LaplaceSaveFailedFormat = "Nie udało się zapisać pliku „{0}”. Wybierz inny folder albo zamknij program, który go używa.";
    // Powód: pliku nie ma.
    public const string LaplaceFileMissing = "takiego pliku nie ma (mógł zostać przeniesiony albo usunięty).";
    // Powód: brak dostępu.
    public const string LaplaceFileDenied = "brak dostępu do pliku albo używa go inny program.";
    // Pasek stanu po otwarciu ({0} nazwa pliku).
    public const string LaplaceStatusOpenedFormat = "Otwarto plik „{0}”.";
    // Pasek stanu po zapisie ({0} nazwa pliku).
    public const string LaplaceStatusSavedFormat = "Zapisano plik „{0}”.";
    // PDF zestawu (LDZ-018): pozycja menu „tylko wyniki”.
    public const string LaplaceMenuSavePdfResults = "Zapisz PDF: &tylko wyniki…";
    // Tytuł strony tytułowej PDF zestawu.
    public const string LaplacePdfTitle = "Rozwiązania zestawu zadań";
    // Tytuł ściągi z samymi wynikami.
    public const string LaplacePdfResultsTitle = "Wyniki zestawu zadań";
    // Opis na stronie tytułowej ({0} nazwa zestawu, {1} liczba zadań).
    public const string LaplacePdfCoverTaskFormat = "{0} · liczba zadań: {1}";
    // Nazwa zestawu bez pliku.
    public const string LaplacePdfUntitled = "Zestaw zadań";
    // Nagłówek zadania ({0} numer).
    public const string LaplacePdfTaskFormat = "Zadanie {0}";
    // Treść zadania ({0} tekst).
    public const string LaplacePdfTaskTextFormat = "Treść: {0}";
    // Zadanie nierozwiązane ({0} powód).
    public const string LaplacePdfNotSolvedFormat = "Nie rozwiązano: {0}";
    // Oś czasu na wykresie.
    public const string LaplacePdfPlotTime = "t [s]";
    // Gdy w oknie nie ma żadnego zadania.
    public const string LaplacePdfNothing = "Nie ma zadań do zapisania w PDF. Wpisz zadanie albo wklej zestaw (Ctrl+Shift+V).";
    // Gdy brak czcionek systemu.
    public const string LaplacePdfNoFonts = "Brak czcionki Arial w systemie, więc PDF nie powstał. Zainstaluj czcionki Windows i spróbuj ponownie.";
    // Pasek stanu po zapisie PDF ({0} nazwa pliku).
    public const string LaplaceStatusPdfSavedFormat = "Zapisano PDF „{0}”.";
    // Postać wyniku (LDZ-021): podmenu Widok → Postać wyniku.
    public const string LaplaceMenuResultForm = "&Postać wyniku";
    // Postać dla biegunów zespolonych (jedyna, D28).
    public const string LaplaceResultComplexForm = "e^(σt)(A cos ωt + B sin ωt)";
    // Ułamki zwykłe.
    public const string LaplaceResultFractions = "Ułamki &zwykłe";
    // Ułamki dziesiętne.
    public const string LaplaceResultDecimals = "Ułamki &dziesiętne";
    // Bez dopisku.
    public const string LaplaceResultPlain = "&Bez dopisku";
    // Z 1(t).
    public const string LaplaceResultWithStep = "Z &1(t)";
    // Dla t ≥ 0.
    public const string LaplaceResultPositiveTime = "Dla &t ≥ 0";
    // Szczegółowość kroków (LDZ-020): napis przełącznika ({0} poziom).
    public const string LaplaceDetailFormat = "Kroki: {0}";
    // Podpowiedź przełącznika.
    public const string LaplaceDetailHint = "Ile kroków pokazać: tylko główne, jak na zajęciach albo każde przekształcenie. Wynik jest zawsze ten sam, PDF używa tego poziomu.";
    // Poziom: krótko.
    public const string LaplaceDetailBrief = "Krótko";
    // Poziom: jak na zajęciach.
    public const string LaplaceDetailNormal = "Jak na zajęciach";
    // Poziom: bardzo szczegółowo.
    public const string LaplaceDetailDetailed = "Bardzo szczegółowo";
    // Kopiowanie (LDZ-019): Edycja → Kopiuj rozwiązanie.
    public const string LaplaceMenuCopySolution = "Kopiuj &rozwiązanie";
    // Edycja → Kopiuj rozwiązanie jako LaTeX.
    public const string LaplaceMenuCopyLatex = "Kopiuj rozwiązanie jako &LaTeX";
    // Edycja → Kopiuj wykres.
    public const string LaplaceMenuCopyPlot = "Kopiuj &wykres";
    // Gdy nie ma czego kopiować.
    public const string LaplaceCopyNothing = "Najpierw rozwiąż zadanie (Enter), potem skopiuj rozwiązanie.";
    // Gdy nie ma wykresu.
    public const string LaplaceCopyPlotNothing = "Wykres jest dla równania różniczkowego albo układu równań: najpierw je rozwiąż (Enter).";
    // Pasek stanu po skopiowaniu rozwiązania.
    public const string LaplaceStatusCopiedSolution = "Skopiowano rozwiązanie: tekst i wzory MathML (Word wkleja je jako równania).";
    // Pasek stanu po skopiowaniu LaTeX.
    public const string LaplaceStatusCopiedLatex = "Skopiowano rozwiązanie w zapisie LaTeX.";
    // Pasek stanu po skopiowaniu wykresu.
    public const string LaplaceStatusCopiedPlot = "Skopiowano wykres jako obraz.";
    // Nazwa dokumentu wydruku.
    public const string LaplacePrintDocumentName = "Rozwiązania zadań BlokLab";
    // Pasek stanu po przywróceniu kopii.
    public const string LaplaceStatusRecovered = "Przywrócono kopię niezapisanych zadań. Zapisz je (Ctrl+S), żeby ich nie stracić.";
    // Rodzaj: inny albo nieznany.
    public const string LaplaceKindOther = "zadanie";

    // Okno „Wykres rozwiązania” (LDZ-011): tytuł i pozycja menu Zadanie.
    public const string SolutionPlotTitle = "Wykres rozwiązania";
    // Oś czasu.
    public const string SolutionPlotTime = "t [s]";
    // Seria dokładna.
    public const string SolutionPlotExact = "wynik dokładny";
    // Seria z symulacji.
    public const string SolutionPlotSimulated = "symulacja RK45";
    // Odczyt pod kursorem dla czytników ekranu.
    public const string SolutionPlotReadout = "Odczyt wartości";
    // Podpowiedź przed ruchem kursora.
    public const string SolutionPlotHint = "Najedź na wykres, żeby odczytać wartość.";
    // Wartość początkowa ({0} to litera, {1} wartość).
    public const string SolutionPlotInitialFormat = "{0}(0⁺) = {1:0.####}";
    // Wartość końcowa.
    public const string SolutionPlotFinalFormat = "{0}(∞) = {1:0.####}";
    // Komunikat, gdy nie ma czego rysować.
    public const string SolutionPlotNothing = "Najpierw rozwiąż równanie różniczkowe (Enter), potem otwórz wykres.";

    // Okno „Teoria” (LDZ-034): tytuł okna i pozycja menu Pomoc.
    public const string TheoryTitle = "Teoria transformaty Laplace’a";
    // Pole wyszukiwania.
    public const string TheorySearch = "Szukaj w teorii (np. residuum, splot, pochodna)";
    // Spis treści dla czytników ekranu.
    public const string TheoryContents = "Spis treści";
    // Treść rozdziału dla czytników ekranu.
    public const string TheoryChapter = "Rozdział";
    // Przycisk otwierający tablicę.
    public const string TheoryOpenTable = "Tablica transformat (F2)";
    // Nagłówek wyprowadzenia ({0} to np. W5).
    public const string TheoryDerivationFormat = "Wyprowadzenie: {0}";
    // Nagłówek przykładu.
    public const string TheoryExample = "Przykład";
    // Odnośnik przy kroku.
    public const string TheoryWhy = "dlaczego?";
    // Opis odnośnika dla czytników ekranu ({0} to tytuł rozdziału).
    public const string TheoryWhyFormat = "Dlaczego? Rozdział „{0}”";

    // Nazwy pozycji T1…T20 tablicy transformat (do wyszukiwania po nazwie).
    public static readonly IReadOnlyList<string> TransformTableNames =
    [
        "impuls Diraca (delta)", "skok jednostkowy", "rampa (funkcja liniowa)", "potęga t", "wykładnicza",
        "potęga razy wykładnicza", "sinus", "cosinus", "sinus tłumiony", "cosinus tłumiony",
        "sinus hiperboliczny", "cosinus hiperboliczny", "t razy sinus (rezonans)", "t razy cosinus (rezonans)", "skok opóźniony (opóźnienie)",
        "impuls opóźniony (opóźnienie)", "sinus minus t·cosinus (rezonans)", "sinus hiperboliczny tłumiony", "cosinus hiperboliczny tłumiony", "różnica wykładniczych (dwa bieguny)",
    ];

    // Odznaka pod wynikiem (LDZ-010): jedna metoda.
    public const string VerifiedBadgeOne = "✓ Sprawdzone 1 metodą";
    // Kilka metod ({0} to ich liczba).
    public const string VerifiedBadgeFormat = "✓ Sprawdzone {0} metodami";
    // Znak przed każdą metodą na liście.
    public const string VerifiedBadgeItem = "✓ ";

    // Karta kroku Laplace’a (LDZ-007): podpisy wierszy i przycisk rachunku pomocniczego.
    public const string LaplaceStepGeneral = "Wzór ogólny";
    // Wiersz z podstawieniem.
    public const string LaplaceStepSubstitute = "Podstawiamy";
    // Wiersz z wynikiem kroku.
    public const string LaplaceStepResult = "Wynik";
    // Przycisk rozwijający krok pomocniczy.
    public const string LaplaceShowWork = "Pokaż rachunek";
    // Przycisk zwijający krok pomocniczy.
    public const string LaplaceHideWork = "Ukryj rachunek";
    // Opis znaczka odwołania dla czytników ekranu ({0} to np. T7 albo W3).
    public const string LaplaceReferenceBadge = "Odwołanie: {0}";
    public const string LaplaceStatusOriginal = "Funkcja F(s): Enter albo „Rozwiąż” znajdzie jej oryginał f(t).";
    // Pasek stanu: układ równań ({0}: liczba równań).
    public const string LaplaceStatusSystemFormat = "Układ {0} równań: Enter albo „Rozwiąż” go rozwiąże, Shift+Enter zaczyna nową linię.";
    public const string LaplaceConditionHint = "Wartość warunku: liczba, ułamek (klawisz /) albo parametr, np. 1/2 albo E/R. Enter rozwiązuje, Tab przechodzi do następnego pola.";
    public const string LaplaceStatusConditionsMovedFormat = "Warunki przeniesione do pól: {0}. Dalej zmieniaj je w polach (Ctrl+Z cofa).";
    public const string LaplaceStatusProblem = "Popraw zadanie: opis jest pod podglądem.";
    public const string LaplaceErrorTitle = "Nie da się rozwiązać";
    public const string LaplaceExample3 = "Zad. 3:  ½(z′ + z) = e^(−t)";
    public const string LaplaceExample3Task = "½(z' + z) = e^(-t), z(0+) = 2";
    public const string LaplaceExample4 = "Zad. 4:  3x′ + e^(−t) + x = 4";
    public const string LaplaceExample4Task = "3x' + e^(-t) + x = 4, x(0+) = 1";
    public const string LaplaceExample5 = "Zad. 5:  v″ + 4v′ + 4v = 0";
    public const string LaplaceExample5Task = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";
    public const string LaplaceExample6 = "Zad. 6:  y″ + 4y′ + 13y = 0";
    public const string LaplaceExample6Task = "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0";
    public const string LaplaceExampleForced = "Ze skokiem:  x″ + 3x′ + 2x = 1(t)";
    public const string LaplaceExampleForcedTask = "x'' + 3x' + 2x = 1(t), x(0) = 0, x'(0) = 0";
    public const string LaplaceExampleThird = "Rzędu 3:  x‴ + 6x″ + 11x′ + 6x = 6";
    public const string LaplaceExampleThirdTask = "x''' + 6x'' + 11x' + 6x = 6, x(0) = 0, x'(0) = 0, x''(0) = 0";
    public const string LaplaceExampleRl = "Obwód RL:  L i′ + R i = E";
    public const string LaplaceExampleRlTask = "L i' + R i = E, i(0) = 0";
    public const string LaplaceExampleOscillator = "Oscylator:  x″ + ω²x = 0";
    public const string LaplaceExampleOscillatorTask = "x'' + ω^2 x = 0, x(0) = A, x'(0) = 0";
    public const string LaplaceExampleInertia = "Człon inercyjny:  T y′ + y = K·1(t)";
    public const string LaplaceExampleInertiaTask = "T y' + y = K 1(t), y(0) = 0";

    // Przykłady z plików examples/laplace (LDZ-016).
    // Zestaw z zajęć.
    public const string LaplaceExampleSet = "Zestaw 1 (z zajęć)";
    // Grupa: oryginały.
    public const string LaplaceExampleOriginals = "Oryginały F(s) → f(t)";
    // Grupa: równania rzędu 1.
    public const string LaplaceExampleFirstOrder = "Równania 1. rzędu";
    // Grupa: równania rzędu 2 i wyższych.
    public const string LaplaceExampleSecondOrder = "Równania 2. rzędu i wyższych";
    // Grupa: układy.
    public const string LaplaceExampleSystems = "Układy równań";
    // Grupa: opóźnienia.
    public const string LaplaceExampleDelays = "Opóźnienia";
    // Odnośnik w pustym oknie.
    public const string LaplaceExampleSetLink = "Wczytaj przykład: Zestaw 1 (z zajęć)";
    // Pasek stanu po wczytaniu zestawu.
    public const string LaplaceStatusExampleSet = "Wczytano Zestaw 1 (z zajęć): wybierz zadanie z listy po lewej.";
    // Okno ćwiczeń działu Laplace’a (LDZ-022): pozycja menu, tytuł, poziomy, przyciski, pola i komunikaty.
    public const string LaplaceMenuPractice = "Ć&wiczenia…";
    // Tytuł okna ćwiczeń.
    public const string LaplacePracticeTitle = "Ćwiczenia: transformata Laplace’a · BlokLab";
    // Nagłówek okna ćwiczeń.
    public const string LaplacePracticeHeading = "Ćwiczenia: sprawdź mój wynik";
    // Etykieta poziomu.
    public const string LaplacePracticeLevel = "Poziom:";
    // Poziom łatwy.
    public const string LaplacePracticeEasy = "Łatwy (bieguny pojedyncze)";
    // Poziom średni.
    public const string LaplacePracticeMedium = "Średni (bieguny wielokrotne, rząd 2)";
    // Poziom trudny.
    public const string LaplacePracticeHard = "Trudny (zespolone, wymuszenie, opóźnienie)";
    // Przycisk nowego zadania.
    public const string LaplacePracticeNew = "Nowe zadanie";
    // Przycisk sprawdzenia.
    public const string LaplacePracticeCheck = "Sprawdź";
    // Przycisk rozwiązania.
    public const string LaplacePracticeSolution = "Pokaż rozwiązanie";
    // Etykieta wyniku przy oryginale.
    public const string LaplacePracticeAnswerOriginal = "Twój wynik f(t) =";
    // Etykieta wyniku przy równaniu.
    public const string LaplacePracticeAnswerEquation = "Twój wynik x(t) =";
    // Pole zadania przed pierwszym zadaniem.
    public const string LaplacePracticeEmpty = "Wybierz poziom i naciśnij „Nowe zadanie”.";
    // Sprawdzenie bez zadania.
    public const string LaplacePracticeNoTask = "Najpierw wylosuj zadanie przyciskiem „Nowe zadanie”.";
    // Poprawny po obejrzeniu rozwiązania.
    public const string LaplacePracticeSolutionShown = " Rozwiązanie było już pokazane, więc punkt się nie liczy.";
    // Licznik poprawnych.
    public const string LaplacePracticeScore = "Poprawne: {0} z {1}";
    // „Sprawdź mój krok” (LDZ-023): rodzaje kroku, pole, przycisk.
    public const string LaplacePracticeStepKind = "Rodzaj kroku";
    // X(s).
    public const string LaplacePracticeStepTransform = "X(s) po transformacie obu stron";
    // Rozkład.
    public const string LaplacePracticeStepDecomposition = "Rozkład na ułamki proste";
    // Dopełnienie.
    public const string LaplacePracticeStepSquare = "Postać po dopełnieniu do kwadratu";
    // Pole kroku.
    public const string LaplacePracticeStepBox = "Twój krok";
    // Podpowiedź w polu kroku.
    public const string LaplacePracticeStepPlaceholder = "np. X(s) = (2s + 12)/(s + 2)^2 albo 2/(s + 2) + 8/(s + 2)^2";
    // Przycisk kroku.
    public const string LaplacePracticeCheckStep = "Sprawdź krok";
    // Przycisk podpowiedzi (LDZ-024).
    public const string LaplacePracticeHint = "Podpowiedź";
    // Treść podpowiedzi z poziomem.
    public const string LaplacePracticeHintText = "Podpowiedź {0} z {1}: {2}";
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
    public const string SectionsHeading = "Wybierz dział";
    public const string SectionsLead = "BlokLab zbiera narzędzia do automatyki w działach. Wybierz dział, w którym chcesz rozwiązać zadanie.";
    public const string SectionComingSoonFormat = "{0} ({1})";
    public const string StartGreetingFormat = "Cześć, {0}";
    public const string StartRecentHeading = "Ostatnio otwarte";
    public const string StartContinue = "Kontynuuj ostatni schemat";
    public const string StartRemember = "Zawsze otwieraj ten dział";
    public const string MenuChangeSection = "Zmień dział…";
    public const string SettingsStart = "Start programu";
    public const string SettingsAlwaysSection = "Zawsze otwieraj ten dział, bez ekranu wyboru";
    public const string SettingsAlwaysSectionFormat = "Zawsze otwieraj dział „{0}”, bez ekranu wyboru";
    public const string SectionShortcutFormat = "{0} Skrót: {1}.";

    // Local accounts (D15)
    public const string AccountLoginLength = "Login ma mieć od 3 do 32 znaków.";
    public const string AccountLoginChars = "W loginie użyj liter, cyfr, znaków _ i -.";
    public const string AccountPasswordShort = "Hasło ma mieć co najmniej 6 znaków.";
    public const string AccountExists = "Konto o takim loginie już istnieje. Wybierz inny login albo zaloguj się.";
    public const string AccountWrongCredentials = "Zły login lub hasło. Sprawdź oba pola i spróbuj jeszcze raz.";
    public const string SettingsSumStyle = "Styl sumatora";
    public const string SettingsSumSigns = "znaki ±";
    public const string SettingsSumFilled = "zaczernione pole";
    public const string AccountRepeatDifferent = "Hasła się różnią. Wpisz to samo hasło w obu polach.";
    public const string AccountLoginWindowTitle = "BlokLab: logowanie";
    public const string AccountTabsLabel = "Logowanie i zakładanie konta";
    public const string AccountTabLogIn = "Zaloguj";
    public const string AccountTabCreate = "Załóż konto";
    public const string AccountLoginLabel = "Login";
    public const string AccountPasswordLabel = "Hasło";
    public const string AccountRepeatLabel = "Powtórz hasło";
    public const string AccountLogInButton = "Zaloguj się";
    public const string AccountCreateButton = "Załóż konto i zaloguj";
    public const string AccountStatusFormat = "Zalogowano: {0}";
    public const string AccountSaveFailed = "Nie udało się zapisać konta na tym komputerze. Sprawdź, czy folder AppData jest dostępny, i spróbuj jeszcze raz.";
    public const string AccountShowPassword = "Pokaż hasło";
    public const string AccountRememberLogin = "Zapamiętaj login";
    public const string AccountStrengthFormat = "Siła hasła: {0}";
    public const string PasswordWeak = "słabe";
    public const string PasswordFair = "średnie";
    public const string PasswordGood = "dobre";
    public const string PasswordStrong = "mocne";

    // Menu (Windows: the letter after & is the Alt shortcut)
    public const string MenuView = "&Widok";
    // Widok rozwiązania jak w zeszycie (LDZ-037).
    public const string LaplaceMenuNotebook = "&Zeszyt";
    // Widok rozwiązania jako karty kroków.
    public const string LaplaceMenuCards = "&Karty kroków";
    // Zeszyt: nagłówek zadania z numerem.
    public const string LaplaceNotebookTaskFormat = "Zadanie {0}";
    // Zeszyt: nagłówek zadania bez numeru.
    public const string LaplaceNotebookTask = "Zadanie";
    // Zeszyt: nagłówek uwag.
    public const string LaplaceNotebookNotes = "Uwagi";
    // Zeszyt: nagłówek sprawdzenia.
    public const string LaplaceNotebookCheck = "Sprawdzenie";
    // Zeszyt: tytuł kroku z danymi zadania.
    public const string LaplaceNotebookData = "Dane";
    // Wstęp teoretyczny: napis przełącznika w pasku stanu ({0}: poziom albo „brak”).
    public const string LaplaceTheoryDropDownFormat = "Wstęp: {0}";
    // Wstęp teoretyczny: wyłączony.
    public const string LaplaceTheoryNone = "brak";
    // Wstęp teoretyczny: napis przełącznika, gdy wstęp jest wyłączony.
    public const string LaplaceTheoryOff = "Wstęp: brak";
    // Wstęp teoretyczny: podpowiedź przełącznika.
    public const string LaplaceTheoryHint = "Wstęp teoretyczny nad rozwiązaniem: definicja, pozycje tablicy, własności i wzory użyte w rozwiązaniu";
    // Wstęp teoretyczny: pole wyboru.
    public const string LaplaceTheoryIntro = "&Dodaj wstęp teoretyczny";
    // Poziom wstępu: same wzory.
    public const string LaplaceTheoryFormulas = "Same wzory";
    // Poziom wstępu: wzory z wyjaśnieniem.
    public const string LaplaceTheoryExplained = "Wzory z wyjaśnieniem";
    // Poziom wstępu: z wyprowadzeniami.
    public const string LaplaceTheoryDerivations = "Z wyprowadzeniami";
    // Poziom wstępu: całe kompendium.
    public const string LaplaceTheoryFull = "Pełny";
    // Tytuł wstępu.
    public const string LaplaceTheoryTitle = "Wstęp teoretyczny";
    // Wstęp rozwinięty (kliknięcie zwija).
    public const string LaplaceTheoryExpanded = "▾ Wstęp teoretyczny";
    // Wstęp zwinięty (kliknięcie rozwija).
    public const string LaplaceTheoryCollapsed = "▸ Wstęp teoretyczny";
    // Okno zapisu PDF: tytuł.
    public const string LaplacePdfIntroTitle = "Wstęp teoretyczny w PDF";
    // Okno zapisu PDF: objaśnienie.
    public const string LaplacePdfIntroHint = "Gdzie wstawić wstęp teoretyczny w PDF zestawu?";
    // Okno zapisu PDF: raz na początku.
    public const string LaplacePdfIntroOnce = "&Raz na początku (wspólny dla wszystkich zadań)";
    // Okno zapisu PDF: przy każdym zadaniu.
    public const string LaplacePdfIntroEach = "&Przy każdym zadaniu";
    // Okno zapisu PDF: dalej.
    public const string LaplacePdfIntroSave = "Zapisz PDF";
    // Okno zapisu PDF: anuluj.
    public const string LaplacePdfIntroCancel = "Anuluj";

    // Formulas (on the website: MathView)
    public const string CopyAsText = "Kopiuj jako tekst";
    public const string CopyAsLatex = "Kopiuj jako LaTeX";
    public const string Copied = "Skopiowano.";
    public const string CopyFailedWindows = "Nie udało się skopiować: schowek jest zajęty przez inny program. Spróbuj jeszcze raz.";

    // Solution view (on the website: SolutionView)
    public const string SolutionResultTitle = "Wynik";
    public const string SolutionResultActions = "Działania na wyniku";
    public const string SolutionResultPdf = "Zapisz PDF…";
    public const string SolutionResultPrint = "Drukuj…";
    public const string SolutionWarningsTitle = "Ostrzeżenia";
    public const string SolutionVerifiedByTitle = "Sprawdzone";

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
    // Przykładowe wzory do wypróbowania jednym kliknięciem.
    public static readonly IReadOnlyList<string> ExpressionExamples =
        ["K/(Ts+1)", "1/(s+1) + 1/(s+2)", "G1G2/(1 + G1G2H1)", "ω_n^2/(s^2 + 2ζω_n s + ω_n^2)"];

    // Theme (on the website: the switch in the top bar)
    public const string ThemeLabel = "Motyw";
    public const string ThemeSystem = "systemowy";
    public const string ThemeLight = "jasny";
    public const string ThemeDark = "ciemny";

    // Task types window (Forms only)
    public const string MenuTasks = "Zadania…";
    public const string TasksPageTitle = "Zadania · BlokLab";
    public const string TasksHeading = "Wybierz typ zadania";
    public const string TasksLead = "Stabilność, uchyb ustalony, odpowiedź czasowa i ułamki proste: wpisz dane, a program rozwiąże zadanie krok po kroku.";
    public const string TasksInputLabel = "Dane zadania";
    public const string TasksSolve = "Rozwiąż";
    public const string TasksExample = "Wstaw przykład";

    // Menu: ćwiczenia i obwody.
    public const string MenuPractice = "Ćwiczenia…";
    public const string MenuCircuits = "Obwody…";

    // Reading a diagram from a photo (WIN-045 .. WIN-047).
    public const string MenuPhoto = "Wczytaj ze &zdjęcia…";
    public const string PhotoPageTitle = "Schemat ze zdjęcia · BlokLab";
    public const string PhotoHeading = "Wczytaj schemat ze zdjęcia";
    public const string PhotoEmpty = "Przeciągnij zdjęcie tutaj albo kliknij „Wybierz zdjęcie”.";
    public const string PhotoChoose = "Wybierz zdjęcie…";
    public const string PhotoFromClipboard = "Obraz ze schowka";
    public const string PhotoImprove = "Popraw kontrast i tło";
    public const string PhotoStraighten = "Wyprostuj zdjęcie";
    public const string PhotoPreview = "Pokaż, co zostanie wysłane";
    public const string PhotoConfirmedMark = "✓ ";
    public const string PhotoConfirm = "Zatwierdź zaznaczone";
    public const string PhotoAllConfirmed = "Wszystkie niepewne miejsca zatwierdzone. Możesz rozwiązać schemat.";
    public const string PhotoUncertainBanner = "Pomarańczowe ramki z „?” to miejsca, których model nie był pewien. Sprawdź je i zatwierdź w oknie zdjęcia.";
    public const string MenuPhotoCompare = "Zdjęcie przy schemacie";
    public const string PhotoCompareOff = "Ukryj zdjęcie";
    public const string PhotoCompareOverlay = "Zdjęcie pod schematem (półprzezroczyste)";
    public const string PhotoCompareSide = "Zdjęcie obok schematu";
    public const string PhotoCompareOpacity = "Przezroczystość zdjęcia:";
    public const string PhotoCompareNone = "Nie ma zdjęcia do porównania: najpierw wczytaj schemat ze zdjęcia.";
    public const string PhotoButton = "Ze zdjęcia";
    public const string PhotoButtonTip = "Wczytaj schemat ze zdjęcia lub zrzutu ekranu (można też przeciągnąć plik na okno albo wkleić obraz Ctrl+V)";
    public const string PhotoDropNothing = "Przeciągnij plik JPG lub PNG ze zdjęciem zadania.";
    public const string PhotoPasteEmpty = "W schowku nie ma obrazu.";
    public const string PhotoFileFilter = "Zdjęcia (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
    public const string PhotoRotateLeft = "↶ Obróć w lewo";
    public const string PhotoRotateRight = "↷ Obróć w prawo";
    public const string PhotoConsent = "Zgadzam się wysłać to zdjęcie do usługi rozpoznawania (API dostawcy modelu AI) z moim kluczem. Zdjęcie wychodzi z komputera dopiero po kliknięciu „Rozpoznaj”; program nie zapisuje go poza moim komputerem.";
    public const string PhotoKeyLabel = "Klucz API (zapisany tylko na tym koncie Windows, zaszyfrowany):";
    public const string PhotoRecognize = "Rozpoznaj schemat";
    public const string PhotoCancel = "Anuluj";
    public const string PhotoOpenInEditor = "Otwórz w edytorze";
    public const string PhotoUncertainLabel = "Miejsca, których program nie był pewien (kliknij, żeby zaznaczyć element):";
    public const string PhotoStatusReady = "Wybierz zdjęcie ze schematem.";
    public const string PhotoStatusLoaded = "Zdjęcie wczytane. Sprawdź, czy schemat jest dobrze widoczny, i kliknij „Rozpoznaj schemat”. Jeśli na zdjęciu jest coś poza schematem, zaznacz myszą sam schemat (podwójne kliknięcie usuwa zaznaczenie).";
    public const string PhotoStatusWorking = "Rozpoznaję schemat… (to trwa kilkanaście sekund)";
    public const string PhotoStatusCancelled = "Anulowano rozpoznawanie.";
    public const string PhotoStatusDone = "Schemat rozpoznany i otwarty w edytorze. Sprawdź go i popraw przed rozwiązaniem.";
    public const string PhotoStatusDoneCorrected = "Schemat rozpoznany (po jednej automatycznej poprawce) i otwarty w edytorze. Sprawdź go i popraw przed rozwiązaniem.";
    public const string PhotoNeedImage = "Najpierw wybierz zdjęcie.";
    public const string PhotoNeedConsent = "Zaznacz zgodę na wysłanie zdjęcia, żeby go rozpoznać.";
    public const string PhotoNeedKey = "Wpisz klucz API, żeby rozpoznać zdjęcie. Bez niego reszta programu działa normalnie.";
    public const string PhotoBanner = "Schemat rozpoznany ze zdjęcia: sprawdź go i popraw przed rozwiązaniem. Rozpoznanie może się mylić.";
    public const string PhotoHistory = "Schemat rozpoznany ze zdjęcia";
    public const string PhotoTitle = "Schemat ze zdjęcia";
    public const string PhotoErrorMissing = "Nie ma takiego pliku. Wybierz zdjęcie JPG lub PNG.";
    public const string PhotoErrorTooBig = "Plik jest za duży (ponad 30 MB). Wybierz mniejsze zdjęcie albo przytnij je do schematu.";
    public const string PhotoErrorFormat = "Obsługiwane są tylko zdjęcia JPG i PNG. Zapisz zdjęcie w jednym z tych formatów.";
    public const string PhotoErrorUnreadable = "Nie mogę wczytać tego pliku jako zdjęcia. Wybierz plik JPG lub PNG.";
    public const string PhotoNothingToOpen = "Nie ma jeszcze rozpoznanego schematu.";
    public const string CircuitsPageTitle = "Obwody · BlokLab";
    public const string CircuitsHeading = "Dzielnik napięcia z elementów R, L, C";
    public const string CircuitsLead = "Zbuduj ramię szeregowe (Z₁) i poprzeczne (Z₂, na nim mierzysz napięcie wyjściowe). Przyciski dopisują element szeregowo (+) albo równolegle (||); wartości wpisz niżej.";
    public const string CircuitsSeriesLabel = "Ramię szeregowe Z₁:";
    public const string CircuitsShuntLabel = "Ramię poprzeczne Z₂:";
    public const string CircuitsValuesLabel = "Wartości elementów (na przykład R1 = 2); bez wartości element zostaje symbolem:";
    public const string CircuitsSolve = "Rozwiąż";
    public const string CircuitsAddSeries = "Dodaj szeregowo {0}";
    public const string CircuitsAddParallel = "Dodaj równolegle {0}";
    public const string PracticePageTitle = "Ćwiczenia · BlokLab";
    public const string PracticeHeading = "Ćwiczenia ze schematów blokowych";
    public const string PracticeLead = "Wylosuj zadanie, znajdź transmitancję od wejścia U do wyjścia Y i wpisz ją przy użyciu nazw bloków (na przykład G1/(1+G1*H1)).";
    public const string PracticeLevelLabel = "Poziom:";
    public const string PracticeLevelEasy = "Łatwy (jedna pętla)";
    public const string PracticeLevelMedium = "Średni (dwie pętle)";
    public const string PracticeLevelHard = "Trudny (pętle zazębione)";
    public const string PracticeNew = "Nowe zadanie";
    public const string PracticeCheck = "Sprawdź";
    public const string PracticeShowKey = "Pokaż klucz";
    public const string PracticeAnswerLabel = "Twoja odpowiedź: Y/U =";
    public const string PracticePictureLabel = "Schemat zadania";
    public const string PracticeScore = "Poprawne: {0} z {1}";
    public const string PracticeEmpty = "Wybierz poziom i naciśnij „Nowe zadanie”.";
    public const string PracticeNoTask = "Najpierw wylosuj zadanie przyciskiem „Nowe zadanie”.";
    public const string PracticeCorrect = "Dobrze! Transmitancja się zgadza.";
    public const string PracticeCorrectKeyShown = "Zgadza się, ale klucz był już pokazany, więc punkt nie liczy się.";
    public const string PracticeKeyTitle = "Klucz: rozwiązanie krok po kroku";
    public const string PracticeWorksheet = "Arkusz do druku…";
    public const string PracticeWorksheetHint = "Podgląd wydruku: zadania tego poziomu i osobna strona z kluczem odpowiedzi.";
    public const string WorksheetTitle = "Zestaw zadań: schematy blokowe";
    public const string WorksheetLead = "Wyznacz wskazaną transmitancję każdego schematu. Klucz odpowiedzi jest na osobnej stronie.";
    public const string WorksheetTask = "Zadanie {0}";
    public const string WorksheetQuestion = "Wyznacz transmitancję {0}/{1}.";
    public const string WorksheetKeyTitle = "Klucz odpowiedzi";
    public const string WorksheetDocumentName = "BlokLab – arkusz zadań";
    public const int WorksheetTasks = 6;
    public const string TasksErrorsTitle = "Nie można rozwiązać zadania";
    public const string TasksRecent = "(ostatnio użyty)";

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

    // Controls of the new look in the test window
    public const string PreviewControlsHeading = "Kontrolki nowego wyglądu";
    public const string PreviewAccentButton = "Rozwiąż";
    public const string PreviewDisabledButton = "Niedostępne";
    public const string PreviewCardTitle = "Schematy blokowe";
    public const string PreviewCardText = "Rysuj schemat i oglądaj rozwiązanie krok po kroku.";

    /// <summary>The diagram whose Cramer solution the test window shows (examples/07-ogata-zazebione.blok).</summary>
    // Schemat, którego rozwiązanie Cramera pokazuje okno testowe wzorów.
    public const string FormulaPreviewScript =
        "wejścia: U\nwyjścia: Y\nU -> S1 -> S2 -> G1 -> S3 -> G2 -> P1 -> G3 -> P2 -> Y\nP1 -> H1 -> +S2\nP2 -> H2 -> -S3\nP2 -> -S1";


    // Main window (WIN-004): the same words as the editor page of the website
    public const string ShortcutUndo = "Cofnij";
    public const string ShortcutRedo = "Ponów";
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
    public const string EquationMenuCut = "Wytnij";
    public const string EquationMenuSelectAll = "Zaznacz wszystko";
    public const string EquationMenuClear = "Wyczyść";
    public const string EquationPlaceMain = "równanie";
    public const string EquationPlaceNumerator = "licznik";
    public const string EquationPlaceDenominator = "mianownik";
    public const string EquationPlaceExponent = "wykładnik";
    public const string EquationCaretPlaceFormat = "Kursor: {0}. {1}";
    public const string ShortcutPaste = "Wklej";
    public const string ShortcutDuplicate = "Duplikuj";
    public const string ShortcutNextElement = "Zaznacz następny element (z Shift poprzedni)";
    public const string ShortcutCancel = "Anuluj bieżącą czynność";
    public const string ShortcutFit = "Dopasuj widok";
    public const string ShortcutZoom = "Przybliż / oddal";
    public const string ShortcutSolve = "Rozwiąż schemat";
    public const string ShortcutKeysEdit = "Enter";
    public const string ShortcutKeysFlip = "Ctrl+I";
    public const string ShortcutKeysMove = "Strzałki";
    public const string ShortcutKeysNext = "Tab";
    public const string ShortcutKeysDelete = "Delete / Backspace";
    public const string ShortcutKeysCopy = "Ctrl+C";
    public const string ShortcutKeysPaste = "Ctrl+V";
    public const string ShortcutKeysDuplicate = "Ctrl+D";
    public const string ShortcutKeysCancel = "Esc";
    public const string ShortcutKeysFit = "Ctrl+0";
    public const string ShortcutKeysZoom = "Ctrl++ / Ctrl+-";
    public const string ClipboardEmptyWindows = "Schowek jest pusty. Zaznacz fragment schematu i skopiuj go skrótem Ctrl+C.";
    public const string ClipboardWriteErrorWindows = "Nie udało się skopiować do schowka, bo używa go inny program. Spróbuj ponownie.";
    public const string EditorUndoTooltip = "Cofnij: {0} ({1})";
    public const string EditorRedoTooltip = "Ponów: {0} ({1} lub {2})";
    public const string EditorUndoUnavailable = "Nie ma operacji do cofnięcia ({0})";
    public const string EditorRedoUnavailable = "Nie ma operacji do ponowienia ({0} lub {1})";
    public const string EditorUndoShortcut = "Ctrl+Z";
    public const string EditorRedoShortcut = "Ctrl+Y";
    public const string EditorRedoShiftShortcut = "Ctrl+Shift+Z";
    public const string EditorHistoryControlsLabel = "Historia zmian";
    public const string EditorSolve = "Rozwiąż";
    public const string EditorSolveShortcut = "Ctrl+Enter";
    public const string EditorSolveNeedsDiagram = "Najpierw narysuj schemat z wejściem i wyjściem.";
    public const string EditorSolveBlocked = "Popraw schemat, żeby go rozwiązać (błędy: {0}). {1}";
    public const string SolutionInconsistent = "Dwie metody dały różne wyniki, więc nie pokazujemy żadnego. To błąd programu: zgłoś go i dołącz schemat (widok tekstowy, Ctrl+E).";
    public const string MenuExpression = "Wyrażenie";
    public const string MenuExamples = "Przykłady";
    public const string MenuAbout = "O projekcie";
    public const string MenuReportProblem = "Zgłoś problem…";
    public const string ReportFileHeader = "BlokLab: zgłoszenie problemu";
    public const string ReportFileLogHeader = "--- Dziennik błędów ---";
    public const string ReportTitle = "Zgłoś problem";
    public const string ReportLead = "Opisz, co się stało. Plik będzie miał opis, wersję programu i dziennik błędów, bez Twojego loginu i ścieżek. Schemat dołączę tylko, gdy zaznaczysz.";
    public const string ReportDescription = "Opis problemu";
    public const string ReportIncludeDiagram = "Dołącz schemat";
    public const string ReportSave = "Zapisz plik…";
    public const string ReportCancel = "Anuluj";
    public const string ReportFileFilter = "Plik tekstowy (*.txt)|*.txt";
    public const string ReportFileName = "zgloszenie-bloklab.txt";
    public const string ReportSaved = "Zapisałem zgłoszenie w pliku: {0}\nWyślij go autorowi programu.";
    public const string ReportFailed = "Nie udało się zapisać pliku. Wybierz inny folder.";
    public const string MenuWelcome = "Powitanie";
    public const string WelcomeWindowTitle = "Witaj w BlokLab";
    public const string WelcomeNext = "Dalej";
    public const string WelcomeBack = "Wstecz";
    public const string WelcomeSkip = "Pomiń";
    public const string WelcomeStart = "Zaczynamy";
    public const string WelcomeStepFormat = "{0} z {1}";
    public const string WelcomeSlide1Title = "Rysuj albo wczytaj ze zdjęcia";
    public const string WelcomeSlide1Text = "Ułóż schemat blokowy z gotowych elementów albo zrób zdjęcie zadania, a program zaproponuje schemat do poprawienia.";
    public const string WelcomeSlide2Title = "Rozwiąż krok po kroku";
    public const string WelcomeSlide2Text = "BlokLab przekształca schemat jak na zajęciach: nazwa reguły, wzór, podstawienie, wynik i rysunek po każdym kroku.";
    public const string WelcomeSlide3Title = "Zapisz pełne rozwiązanie w PDF";
    public const string WelcomeSlide3Text = "Całe rozwiązanie z rysunkami i wzorami możesz zapisać do pliku PDF, wydrukować albo oddać razem z zadaniem.";
    public const string AboutLead = "BlokLab pomaga rozwiązywać schematy blokowe z automatyki dokładnie i krok po kroku.";
    public const string AboutWindowTitle = "O projekcie";
    public const string AboutVersionFormat = "Wersja {0}";
    public const string AboutAuthorLabel = "Autor";
    public const string AboutAuthor = "Łukasz Wilk";
    public const string AboutSchoolLabel = "Uczelnia";
    public const string AboutSchool = "AGH w Krakowie";
    public const string AboutFacultyLabel = "Wydział";
    public const string AboutFaculty = "Inżynierii Mechanicznej i Robotyki";
    public const string AboutFieldLabel = "Kierunek";
    public const string AboutField = "Automatyka Przemysłowa i Robotyka";
    public const string AboutCourseLabel = "Przedmiot";
    public const string AboutCourse = "Programowanie obiektowe w C#";
    public const string AboutTeacherLabel = "Prowadzący";
    public const string AboutTeacher = "dr inż. Tymoteusz Turlej";
    public const string AboutYearLabel = "Rok akademicki";
    public const string AboutYear = "2026/2027, semestr zimowy";
    public const string AboutRepositoryLabel = "Repozytorium";
    public const string AboutRepository = "github.com/LuKsv/bloklab";
    public const string AboutRepositoryUrl = "https://github.com/LuKsv/bloklab";
    public const string AboutTechnology = "Napisany w C# 14 na .NET 10 i Windows Forms, bez bibliotek spoza .NET.";
    public const string AboutLinkFailed = "Nie udało się otworzyć przeglądarki. Kod programu jest pod adresem {0}";
    public const string AboutClose = "Zamknij";
    public const string ExpressionPageTitle = "Wyrażenie · BlokLab";
    public const string EditorPaletteLabel = "Paleta";
    public const string EditorCanvasLabel = "Płótno schematu";
    public const string EditorCanvasEmpty = "Zacznij od wejścia: naciśnij U albo przeciągnij Wejście z palety. Możesz też otworzyć przykład.";
    public const string EditorSolutionLabel = "Rozwiązanie";
    public const string EditorSolutionEmpty = "Narysuj schemat albo otwórz przykład, a potem kliknij „Rozwiąż”.";
    public const string SolutionTabResult = "Wynik";
    public const string SolutionTabSteps = "Krok po kroku";
    public const string SolutionTabMason = "Mason";
    public const string SolutionTabEquations = "Równania";
    public const string SolutionTabsLabel = "Widok rozwiązania";
    public const string SolutionPairLabel = "Para wyjście/wejście";
    public const string SolutionResultSymbolic = "Wynik w symbolach bloków";
    public const string SolutionResultWithValues = "Po podstawieniu wartości";
    public const string SolutionSingular = "Układ osobliwy: Δ = 0 (pętla algebraiczna bez dynamiki), więc transmitancja nie istnieje. Sprawdź znaki w sumatorach i wartości bloków w pętli.";
    public const string SolutionResultVerified = "Wynik sprawdzony dwiema metodami: wzorem Masona i równaniami (Cramer).";
    /// <summary>Heading of one step card.</summary>
    public const string SolutionStepCardTitle = "Krok {0} · {1}";

    /// <summary>Heading of the steps of one input and output, when there are several.</summary>
    // Nagłówek kroków dla jednej pary wejście–wyjście.
    public const string SolutionStepsPair = "Kroki dla pary {0}";

    /// <summary>Shown instead of the steps for a singular system.</summary>
    // Zamiast kroków: układ osobliwy.
    public const string SolutionStepsSingular = "Dla tej pary nie ma kroków: układ jest osobliwy.";

    /// <summary>Shown instead of the steps when a step of the reduction failed its check; the result comes from Mason and the equations.</summary>
    // Zamiast kroków: krok przekształceń nie przeszedł sprawdzenia.
    public const string SolutionStepsCheckFailed = "Kroków przekształceń nie pokazujemy: jeden z nich nie przeszedł automatycznego sprawdzenia (to błąd programu, zgłoś schemat). Wynik jest poprawny: zgodnie dały go wzór Masona i równania.";

    /// <summary>Name of the list with the formulas of the substitute blocks.</summary>
    // Nazwa listy wzorów bloków zastępczych.
    public const string SolutionLegendLabel = "Legenda: wzory bloków zastępczych";

    /// <summary>Name of the strip with the versions of the document above the canvas.</summary>
    // Nazwa paska wersji dokumentu.
    public const string VersionBarLabel = "Wersje i sprawdzanie kroków";

    /// <summary>Name of the group of version tabs.</summary>
    // Nazwa grupy zakładek wersji.
    public const string VersionTabsLabel = "Wersje dokumentu";

    /// <summary>Button that copies the current version into a new tab to transform by hand.</summary>
    // Przycisk „Mój krok”.
    public const string VersionMyStep = "Mój krok";

    /// <summary>Tooltip of "Mój krok".</summary>
    // Podpowiedź przycisku „Mój krok”.
    public const string VersionMyStepHint = "Skopiuj bieżącą wersję do nowej zakładki i przekształć ją samodzielnie";

    /// <summary>Button that checks the version against the previous one.</summary>
    // Przycisk „Sprawdź”.
    public const string VersionCheck = "Sprawdź";

    /// <summary>Tooltip of "Sprawdź".</summary>
    // Podpowiedź przycisku „Sprawdź”.
    public const string VersionCheckHint = "Porównaj tę wersję z poprzednią zakładką";

    /// <summary>Button that shows the next step level by level.</summary>
    // Przycisk „Podpowiedź”.
    public const string HintButton = "Podpowiedź";

    /// <summary>Tooltip of "Podpowiedź".</summary>
    // Podpowiedź przycisku „Podpowiedź”.
    public const string HintButtonHint = "Pokaż następny krok stopniowo: reguła, elementy, cały krok";

    /// <summary>Shown when no step is left.</summary>
    // Brak kroku do wykonania.
    public const string HintNothingToDo = "Nie ma już kroku do wykonania: schemat jest sprowadzony do jednego bloku.";

    /// <summary>The rule of the hinted step.</summary>
    // Reguła podpowiadanego kroku.
    public const string HintRule = "Reguła: {0}";

    /// <summary>The elements of the hinted step.</summary>
    // Elementy podpowiadanego kroku.
    public const string HintElements = "Elementy: {0}";

    /// <summary>Verdict: the step is correct.</summary>
    // Werdykt: krok poprawny.
    public const string StepCheckOk = "✓ {0}";

    /// <summary>Verdict: the step is wrong.</summary>
    // Werdykt: krok błędny.
    public const string StepCheckBad = "✗ {0}";

    /// <summary>Label of the field with the student's final answer; {0} is the output and input pair.</summary>
    // Pole odpowiedzi studenta.
    public const string AnswerLabel = "Moja odpowiedź";

    /// <summary>Button that checks the student's final answer.</summary>
    // Przycisk sprawdzenia odpowiedzi i napisy badania stabilności.
    public const string AnswerCheck = "Sprawdź odpowiedź";
    // Badanie stabilności.
    public const string StudyStability = "Zbadaj stabilność";
    public const string StudyStabilityHint = "Bierze mianownik wyniku (z wartościami bloków) i otwiera okno Zadania z kryterium Routha i Hurwitza. Parametr bez wartości zostaje literą, więc dostaniesz warunek na niego.";

    /// <summary>Name of the playback of the steps on the canvas.</summary>
    // Nazwa odtwarzania kroków na płótnie.
    public const string StepPlayerLabel = "Odtwarzanie kroków";

    /// <summary>Accessible name of the button to the previous step.</summary>
    // Przycisk: poprzedni krok (nazwa dla czytnika ekranu).
    public const string StepPlayerPrevious = "Poprzedni krok";

    /// <summary>Accessible name of the button to the next step.</summary>
    // Przycisk: następny krok (nazwa dla czytnika ekranu).
    public const string StepPlayerNext = "Następny krok";

    /// <summary>Text of the button to the previous step.</summary>
    // Tekst przycisku poprzedniego kroku.
    public const string StepPlayerPreviousText = "◀";

    /// <summary>Text of the button to the next step.</summary>
    // Tekst przycisku następnego kroku.
    public const string StepPlayerNextText = "▶";

    /// <summary>Switch that shows the diagram before the step.</summary>
    // Przełącznik: schemat przed krokiem.
    public const string StepPlayerBefore = "Przed krokiem";

    /// <summary>Button that leaves the playback.</summary>
    // Przycisk wyjścia z odtwarzania.
    public const string StepPlayerClose = "Wróć do edycji";

    /// <summary>Position in the playback: step number, number of steps, title of the step.</summary>
    // Pozycja w odtwarzaniu.
    public const string StepPlayerPositionTitle = "Krok {0} z {1}: {2}";

    /// <summary>Hint under the picture of the playback.</summary>
    // Podpowiedź pod rysunkiem oraz przyciski odtwarzania i prędkości.
    public const string StepPlayerHint = "Strzałki ◀ ▶ zmieniają krok, Esc wraca do edycji.";
    // Odtwarzanie automatyczne i prędkość.
    public const string StepPlayerPlay = "▶ Odtwarzaj";
    public const string StepPlayerPause = "⏸ Pauza";
    public const string StepPlayerPlayName = "Odtwarzaj kroki po kolei";
    public const string StepPlayerPauseName = "Zatrzymaj odtwarzanie";
    public const string StepPlayerSpeedFormat = "Prędkość: {0}";
    public const string StepPlayerSpeedName = "Zmień prędkość odtwarzania";
    public const string StepSpeedSlow = "wolno";
    public const string StepSpeedNormal = "normalnie";
    public const string StepSpeedFast = "szybko";

    /// <summary>Accessible name of the "Pokaż duży rysunek" button of step {0}.</summary>
    // Nazwa przycisku dużego rysunku kroku.
    public const string StepShowLargeFor = "Pokaż duży rysunek kroku {0}";

    /// <summary>Button of a step card that plays the solution from that step.</summary>
    // Przycisk dużego rysunku, wzory kroku, karty Masona i panel właściwości edytora.
    public const string StepShowLarge = "Pokaż duży rysunek";
    // Wzór ogólny i podstawienie w karcie kroku.
    public const string StepFormulaGeneral = "Wzór ogólny";
    public const string StepFormulaHere = "Dla tego schematu";

    /// <summary>Name of the picture of the diagram in a step card.</summary>
    // Nazwa miniatury schematu w karcie kroku i dalsze napisy rozwiązania, edytora i narzędzi.
    public const string MiniDiagramLabel = "Miniatura schematu";
    // Rozwiązanie z równań i ostrzeżenia.
    public const string SolutionEquationsPair = "Równania dla pary {0}";
    public const string SolutionCramerSummary = "Wzory Cramera (macierz układu równań)";
    public const string EditorSolutionOutdated = "Schemat się zmienił: rozwiąż ponownie.";
    public const string SolutionIssuesTitle = "Popraw schemat, żeby go rozwiązać:";
    public const string EditorSolutionTransfer = "Transmitancja";
    public const string SolutionPairName = "{0}/{1}";
    public const string SolutionTransferName = "{0} {1}";
    // Karta wzoru Masona: ścieżki, pętle, wyznacznik.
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
    public const string MasonSingular = "Układ osobliwy: Δ = 0.";
    public const string MasonDeltaSymbol = "Δ";
    public const string MasonPathPrefix = "P";
    public const string MasonLoopPrefix = "L";
    // Panel właściwości edytora.
    public const string EditorIssueSelect = "Zaznacz element, którego dotyczy problem: {0}";
    public const string EditorPropertiesLabel = "Właściwości";
    public const string EditorNothingSelected = "Nie zaznaczono elementu";
    public const string EditorBlockEditLabel = "Nazwa i wartość bloku";
    public const string EditorBlockEditPreview = "Podgląd wzoru";
    // Sumator: liczba i strony wejść, znaki.
    public const string EditorSumInputCountLabel = "Liczba wejść";
    public const string EditorSumInputSideLabel = "Strona wejścia {0}";
    public const string EditorSumSideLeft = "Lewo";
    public const string EditorSumSideRight = "Prawo";
    public const string EditorSumSideTop = "Góra";
    public const string EditorSumSideBottom = "Dół";
    public const string EditorSumRemoveInputConfirm = "Usunięcie wejścia odłączy podłączony przewód. Czy kontynuować?";
    public const string EditorConfirm = "Potwierdź";
    public const string EditorCancel = "Anuluj";
    public const string EditorSumToggleSign = "Zmień znak wejścia {0} z {1}";
    // Nazwa, wartość i kierunek elementu.
    public const string EditorElementNameLabel = "Nazwa";
    public const string EditorBlockValueLabel = "Wartość";
    public const string EditorElementOrientationLabel = "Kierunek";
    public const string EditorOrientationRight = "W prawo";
    public const string EditorOrientationLeft = "W lewo";
    public const string EditorOrientationUp = "W górę";
    public const string EditorOrientationDown = "W dół";
    // Menu kontekstowe: odwróć, rozmiar.
    public const string EditorContextFlip = "Odwróć";
    public const string EditorContextSizeSmall = "Rozmiar: mały";
    public const string EditorContextSizeNormal = "Rozmiar: normalny";
    public const string EditorContextSizeLarge = "Rozmiar: duży";
    // Pasek stanu schematu.
    public const string EditorStatusLabel = "Stan";
    public const string EditorStatusEmpty = "Dodaj element do schematu";
    public const string EditorStatusOk = "Schemat jest kompletny";
    public const string EditorIssuesCount = "Problemy: {0}";
    // Nazwy narzędzi.
    public const string EditorToolInput = "Wejście";
    public const string EditorToolOutput = "Wyjście";
    public const string EditorToolBlock = "Blok";
    public const string EditorToolSum = "Sumator";
    public const string EditorToolBranch = "Rozgałęzienie";
    // Skróty klawiszowe narzędzi.
    public const string EditorToolInputShortcut = "U";
    public const string EditorToolOutputShortcut = "Y";
    public const string EditorToolBlockShortcut = "G";
    public const string EditorToolSumShortcut = "S";
    public const string EditorToolBranchShortcut = "H";
    // Podpowiedzi narzędzi.
    public const string EditorToolInputHint = "Dodaj wejście (U)";
    public const string EditorToolOutputHint = "Dodaj wyjście (Y)";
    public const string EditorToolBlockHint = "Dodaj blok (G)";
    public const string EditorToolSumHint = "Dodaj sumator (S)";
    public const string EditorToolBranchHint = "Dodaj rozgałęzienie (H)";

    // Main window: Windows only (docs/UX.md §9.3)
    public const string MenuFile = "&Plik";
    public const string MenuEdit = "&Edycja";
    public const string MenuHelpWindows = "Pomo&c";
    public const string MenuNew = "&Nowy schemat";
    public const string MenuExit = "Za&kończ";
    public const string MenuSolutionPanel = "Panel &rozwiązania";
    public const string MenuSolutionFullScreen = "Rozwiązanie na pełnym &ekranie";
    public const string SolutionFullScreenOn = "Rozwiązanie na pełnym ekranie. Esc lub F11 wraca do rysunku.";
    public const string SolutionFullScreenOff = "Wróciłem do rysunku.";
    public const string MenuBarLabel = "Menu";
    public const string ToolbarLabel = "Pasek narzędzi";
    public const string StatusBarLabel = "Pasek stanu";
    public const string WindowLayoutLabel = "Układ okna";
    public const string StatusLine = "{0}: {1}";

    /// <summary>Joins the last two items of a list: „warunki początkowe i podstawienie do równania”.</summary>
    // Spójnik ostatnich dwóch elementów listy („i”) i opisy historii.
    public const string ListLastSeparator = " i ";
    // Opisy zmian w historii.
    public const string EditorHistoryNewDescription = "Nowy schemat";
    public const string EditorHistoryOpenExample = "Otwórz przykład: {0}";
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
    public const string EditorHistoryEditBlockDescription = "Edytuj blok {0}";
    public const string EditorHistoryEditSumDescription = "Edytuj sumator {0}";
    public const string EditorHistoryFlipDescription = "Odwróć: {0}";
    public const string EditorHistoryResizeDescription = "Rozmiar: {0}";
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
    // Napisy dla wspólnej logiki edytora (rekord z projektu Editing), przepisane ze stałych powyżej.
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

    // Numbers and plots (the Liczbowo tab); the same texts as on the website.
    public const string ChartLabel = "Wykres";
    public const string StepResponseTitle = "Odpowiedź skokowa";
    public const string StepResponseTimeAxis = "t [s]";
    public const string StepResponseOutputAxis = "y";
    public const string StepUnitSeconds = "s";
    public const string BodeTitle = "Charakterystyka częstotliwościowa (wykres Bodego)";
    public const string NyquistTitle = "Wykres Nyquista";
    public const string NyquistRealAxis = "Re G(jω)";
    public const string NyquistImaginaryAxis = "Im G(jω)";
    public const string NyquistPositive = "ω > 0";
    public const string NyquistNegative = "ω < 0";
    public const string NyquistMinusOne = "−1";
    public const string NyquistCount = "Okrążeń punktu −1 zgodnie z ruchem wskazówek: N = {0}; bieguny toru otwartego w prawej półpłaszczyźnie: P = {1}; bieguny układu zamkniętego tam: Z = N + P = {2}. {3}";
    public const string NyquistStable = "Układ zamknięty jest stabilny.";
    public const string NyquistUnstable = "Układ zamknięty jest niestabilny.";
    public const string NyquistOnPoint = "Krzywa przechodzi przez punkt −1: układ jest na granicy stabilności, kryterium nie podaje liczby okrążeń.";
    public const string BodeZeroDb = "0 dB";
    public const string BodeMinus180 = "−180°";
    public const string BodeGainCrossover = "ωc = {0}";
    public const string BodePhaseCrossover = "ωπ = {0}";
    public const string BodeFrequencyAxis = "ω [rad/s]";
    public const string BodeMagnitudeAxis = "|G| [dB]";
    public const string BodeMagnitudeName = "moduł [dB]";
    public const string BodePhaseAxis = "faza [°]";
    public const string BodePhaseName = "faza [°]";
    public const string ComparisonTitle = "Odpowiedź skokowa: analitycznie i z symulacji";
    public const string ComparisonAnalytic = "analitycznie y(t)";
    public const string ComparisonSimulated = "symulacja";
    public const string ComparisonMaxDifference = "Największa różnica obu odpowiedzi: {0} (dla t = {1} s).";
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
    public const string SolutionTabNumeric = "Liczbowo";
    public const string NumericValuesTitle = "Wartości";
    public const string NumericValueChange = "Zmień wartość";
    public const string NumericValueStaysSymbol = "zostaje symbolem";
    public const string NumericValueOk = "ustawiona";
    public const string NumericValueHint = "np. 4 albo 1/(s+1)";
    public const string NumericSliderLabel = "(suwak)";
    public const string NumericValueName = "{0} =";
    public const string NumericValueSliderName = "{0} (suwak)";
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

    // Printing the solution.
    public const string PrintTitle = "BlokLab: rozwiązanie schematu blokowego";
    public const string PrintDiagram = "Schemat";
    public const string PrintTransfer = "Transmitancja {0}";
    public const string PrintMethodReduction = "Sposób 1: przekształcenia schematu";
    public const string PrintMethodMason = "Sposób 2: wzór Masona";
    public const string PrintMethodEquations = "Sposób 3: równania sygnałów";
    public const string MenuPrint = "Drukuj…";
    public const string MenuPrintPreview = "Podgląd wydruku…";
    public const string MenuSavePdf = "Zapisz rozwiązanie jako &PDF…";
    public const string PdfCoverTitle = "Rozwiązanie zadania";
    public const string PdfCoverResult = "Wynik";
    public const string PdfCoverFooter = "Data: {0} · wygenerowano w BlokLab {1}";
    public const string PdfTitle = "Zapis rozwiązania do PDF";
    public const string PdfFilter = "Dokument PDF (*.pdf)|*.pdf";
    public const string PdfSaved = "Zapisano rozwiązanie w pliku PDF.";
    public const string PdfFailed = "Nie udało się zapisać pliku PDF. Sprawdź, czy plik nie jest otwarty w innym programie i czy masz prawo zapisu w tym miejscu.";
    public const string PrintNothing = "Nie ma czego drukować: najpierw rozwiąż schemat (przycisk Rozwiąż).";
    public const string PrintDocumentName = "Rozwiązanie BlokLab";
    public const string PrintPreviewTitle = "Podgląd wydruku rozwiązania";
    public const string PrintPageNumber = "Strona {0} z {1}";

    // The text view and the „Tekst” window.
    public const string EditorScriptLabel = "Widok tekstowy (BlokScript)";
    public const string EditorScriptToggle = "Tekst";
    public const string EditorScriptToggleShortcut = "Ctrl+E";
    public const string EditorScriptToggleHint = "Pokaż schemat jako tekst BlokScript i edytuj go (Ctrl+E)";
    public const string EditorScriptClose = "Zamknij widok tekstowy";
    public const string EditorScriptHelp = "Zmiany w tekście trafiają na rysunek pół sekundy po tym, jak przestaniesz pisać. Składnia: Pomoc → BlokScript.";
    public const string EditorScriptErrorsTitle = "Tekst ma błędy, rysunek się nie zmienił:";
    public const string EditorScriptHistoryDescription = "Zmiana w widoku tekstowym";
    public const string ShortcutTextView = "Widok tekstowy";
    public const string MenuScriptView = "Widok tekstowy (BlokScript)";
    public const string EditorScriptCloseText = "×";

    // The shortcut help window.
    public const string ShortcutHelp = "Pomoc skrótów";
    public const string ShortcutHelpKey = "?";
    public const string ShortcutHelpTitle = "Skróty klawiszowe";
    public const string ShortcutHelpButtonHint = "Pokaż listę skrótów klawiszowych (?)";
    public const string ShortcutHelpClose = "Zamknij";
    public const string ShortcutHelpNote = "Skróty nie działają, gdy kursor jest w polu tekstowym. Skróty płótna działają, gdy płótno ma fokus (kliknij je).";
    public const string ShortcutHelpSearch = "Szukaj skrótu";
    public const string ShortcutHelpKeysColumn = "Klawisze";
    public const string ShortcutHelpActionColumn = "Czynność";
    public const string ShortcutGroupElements = "Elementy";
    public const string ShortcutGroupEditing = "Edycja";
    public const string ShortcutGroupView = "Widok";
    public const string ShortcutGroupSolving = "Rozwiązanie";
    public const string ShortcutGroupHelp = "Pomoc";

    // Learning mode and the badge of agreeing methods.
    public const string SolutionLearningMode = "Tryb nauki (odsłaniaj kroki po jednym)";
    public const string SolutionRevealNext = "Pokaż następny krok";
    public const string SolutionResultVerifiedThree = "✓ Sprawdzone 3 metodami: przekształcenia schematu, wzorem Masona i równaniami (Cramer).";

    // The settings window (WIN-037).
    public const string MenuSettings = "Ustawienia";
    public const string SettingsHeading = "Ustawienia";
    public const string SettingsSeparator = "Separator dziesiętny";
    public const string SettingsSeparatorComma = "przecinek (0,5)";
    public const string SettingsSeparatorDot = "kropka (0.5)";
    public const string SettingsNumbers = "Liczby w rozwiązaniu";
    public const string SettingsGrid = "Siatka na płótnie";
    public const string SettingsGridShow = "pokaż siatkę";
    public const string SettingsAnimations = "Animacje";
    public const string SettingsAnimationsOn = "animuj przejścia";
    public const string SettingsReset = "Przywróć domyślne";
    public const string SettingsSumFilledHint = "Koło podzielone na ćwiartki; przy wejściu ujemnym zaczernione pole (bez znaków + i −).";
    public const string SettingsClose = "Zamknij";

    // Files: open, save, recent files and the autosave (WIN-016).
    public const string MenuOpen = "&Otwórz…";
    public const string MenuSave = "&Zapisz";
    public const string ToastsLabel = "Komunikaty";
    public const string ToolNew = "Nowy";
    public const string ToolOpen = "Otwórz";
    public const string ToolSave = "Zapisz";
    public const string ToolNewTip = "Nowy schemat (Ctrl+N)";
    public const string ToolOpenTip = "Otwórz schemat z pliku (Ctrl+O)";
    public const string ToolSaveTip = "Zapisz schemat (Ctrl+S)";
    public const string MenuSaveAs = "Zapisz &jako…";
    public const string MenuRecent = "Ostatnio otwierane";
    public const string MenuRecentEmpty = "(brak)";
    public const string FileFilter = "Schematy BlokLab (*.json)|*.json|Tekst BlokScript (*.blok)|*.blok|Wszystkie pliki|*.*";
    public const string FileOpenTitle = "Otwórz schemat";
    public const string FileSaveTitle = "Zapisz schemat";
    public const string FileScriptErrors = "Plik BlokScript ma błąd: {0}";
    public const string FileWrongFormat = "To nie jest plik schematu BlokLab. Wybierz plik .json zapisany w BlokLab albo tekst .blok.";
    public const string FileCannotRead = "Nie udało się odczytać pliku. Sprawdź, czy istnieje i czy nie jest otwarty w innym programie.";
    public const string FileCannotWrite = "Nie udało się zapisać pliku. Wybierz inny folder albo sprawdź, czy dysk nie jest pełny.";
    public const string FileOpened = "Otwarto: {0}";
    public const string FileSaved = "Zapisano: {0}";
    public const string FileHistoryOpen = "Otwórz plik: {0}";
    public const string FileUnsavedQuestion = "Schemat ma niezapisane zmiany. Zapisać je przed dalszą pracą?";
    public const string FileUnsavedTitle = "Niezapisane zmiany";
    public const string AutosaveRestored = "Przywrócono ostatni schemat";
    public const string WindowTitleWithFile = "{0} · {1}";

    // Export of the picture and the solution (WIN-017).
    public const string MenuExport = "&Eksportuj rysunek…";
    public const string MenuCopyPicture = "Kopiuj &rysunek";
    public const string MenuCopySolution = "Kopiuj ro&związanie";
    public const string ExportTitle = "Eksportuj rysunek";
    public const string ExportFilter = "Obraz PNG (*.png)|*.png|Rysunek SVG (*.svg)|*.svg";
    public const string ExportNothing = "Nie ma czego kopiować ani eksportować: narysuj schemat albo go rozwiąż.";

    // Okno działu „Układy elektryczne” (ELE-009).
    // Tytuł okna.
    public const string ElectricalTitle = "BlokLab · Układy elektryczne";
    // Etykieta pola zapisu.
    public const string ElectricalScriptLabel = "Obwód (zapis tekstowy)";
    // Menu Widok: pokazanie ukrytego zapisu tekstowego.
    public const string ElectricalScriptView = "&Zapis tekstowy";
    // Podpowiedź pod polem.
    public const string ElectricalHint = "Element: nazwa i dwa węzły (0 to masa), np. „e 1 0”, „R 1 2”, „C 2 0”. Dalej: „e(t) = …”, „wyjście: uC”, „uC(0) = 0”.";
    // Przycisk.
    public const string ElectricalSolve = "Rozwiąż (Ctrl+Enter)";
    // Nagłówek panelu kroków.
    public const string ElectricalSolution = "Rozwiązanie";
    // Pusty panel.
    public const string ElectricalEmpty = "Tu pojawi się rozwiązanie krok po kroku. Wpisz obwód i naciśnij Ctrl+Enter albo wybierz zadanie z menu Przykłady.";
    // Stan: gotowe.
    public const string ElectricalReady = "Wpisz obwód albo wybierz przykład.";
    // Stan: rozwiązane.
    public const string ElectricalSolved = "Rozwiązane: kroki są w panelu po prawej.";
    // Stan: błąd.
    public const string ElectricalFailed = "Popraw zapis obwodu: opis błędu jest w panelu po prawej.";
    // Płótno obwodu.
    public const string ElectricalCanvas = "Rysunek obwodu";
    // Puste płótno.
    public const string ElectricalCanvasEmpty = "Tu pojawi się rysunek obwodu, gdy zapis będzie poprawny.";
    // Słowo linii wyboru w zapisie obwodu.
    public const string ElectricalAskKeyword = "policz";
    // Słowa wyboru w zapisie (równanie, transmitancja, odpowiedź, stan).
    public const string ElectricalAskWords = "równanie,transmitancja,odpowiedź,stan";
    // Przykład: zadanie 2.
    public const string ElectricalExample2 = "Zadanie 2: RC, napięcie kondensatora";
    // Przykład: zadanie 3.
    public const string ElectricalExample3 = "Zadanie 3: CR, napięcie rezystora";
    // Przykład: zadanie 4.
    public const string ElectricalExample4 = "Zadanie 4: LR, napięcia rezystora i cewki";
    // Przykład: zadanie 5.
    public const string ElectricalExample5 = "Zadanie 5: RLC, transmitancja i równania stanu";
    // Zapis zadania 2.
    public const string ElectricalExample2Task = "e 1 0\r\nR 1 2\r\nC 2 0\r\ne(t) = u0*(1 - e^(-t/(R*C)))\r\nwyjście: uC\r\nuC(0) = 0\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Zapis zadania 3.
    public const string ElectricalExample3Task = "e 1 0\r\nC 1 2\r\nR 2 0\r\ne(t) = u0*e^(-t/(R*C))\r\nwyjście: uR\r\nuC(0) = 0\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Zapis zadania 4.
    public const string ElectricalExample4Task = "e 1 0\r\nL 1 2\r\nR 2 0\r\ne(t) = 5\r\nwyjście: uR\r\niL(0) = 0\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Zapis zadania 5.
    public const string ElectricalExample5Task = "e 1 0\r\nC 1 2\r\nR 2 3\r\nL 3 0\r\nwyjście: uR\r\npolicz: transmitancja, stan\r\n";
    // Przykład dodatkowy 1: RL: napięcie cewki.
    public const string ElectricalExample6 = "RL: napięcie cewki";
    // Zapis przykładu dodatkowego 1.
    public const string ElectricalExample6Task = "e 1 0\r\nR 1 2\r\nL 2 0\r\ne(t) = 5\r\nwyjście: uL\r\niL(0) = 0\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Przykład dodatkowy 2: RL: prąd w obwodzie.
    public const string ElectricalExample7 = "RL: prąd w obwodzie";
    // Zapis przykładu dodatkowego 2.
    public const string ElectricalExample7Task = "e 1 0\r\nR 1 2\r\nL 2 0\r\nwyjście: i(L)\r\npolicz: równanie, transmitancja\r\n";
    // Przykład dodatkowy 3: RLC szeregowy: napięcie kondensatora.
    public const string ElectricalExample8 = "RLC szeregowy: napięcie kondensatora";
    // Zapis przykładu dodatkowego 3.
    public const string ElectricalExample8Task = "e 1 0\r\nR 1 2 3\r\nL 2 3 1\r\nC 3 0 1/2\r\ne(t) = 1\r\nwyjście: uC\r\nuC(0) = 0\r\niL(0) = 0\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Przykład dodatkowy 4: RLC szeregowy: napięcie cewki.
    public const string ElectricalExample9 = "RLC szeregowy: napięcie cewki";
    // Zapis przykładu dodatkowego 4.
    public const string ElectricalExample9Task = "e 1 0\r\nR 1 2\r\nC 2 3\r\nL 3 0\r\nwyjście: uL\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład dodatkowy 5: RLC równoległy za rezystorem.
    public const string ElectricalExample10 = "RLC równoległy za rezystorem";
    // Zapis przykładu dodatkowego 5.
    public const string ElectricalExample10Task = "e 1 0\r\nR 1 2\r\nL 2 0\r\nC 2 0\r\nwyjście: uC\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład dodatkowy 6: Źródło prądu i równoległe RC.
    public const string ElectricalExample11 = "Źródło prądu i równoległe RC";
    // Zapis przykładu dodatkowego 6.
    public const string ElectricalExample11Task = "j 1 0\r\nR 1 0\r\nC 1 0\r\nwyjście: uC\r\npolicz: równanie, transmitancja\r\n";
    // Przykład dodatkowy 7: Dzielnik rezystorów z kondensatorem.
    public const string ElectricalExample12 = "Dzielnik rezystorów z kondensatorem";
    // Zapis przykładu dodatkowego 7.
    public const string ElectricalExample12Task = "e 1 0\r\nR1 1 2\r\nR2 2 0\r\nC 2 0\r\nwyjście: uC\r\npolicz: równanie, transmitancja\r\n";
    // Przykład dodatkowy 8: Drabinka RC dwóch ogniw.
    public const string ElectricalExample13 = "Drabinka RC dwóch ogniw";
    // Zapis przykładu dodatkowego 8.
    public const string ElectricalExample13Task = "e 1 0\r\nR1 1 2\r\nC1 2 0\r\nR2 2 3\r\nC2 3 0\r\nwyjście: uC2\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład dodatkowy 9: Mostek RC: napięcie przekątnej.
    public const string ElectricalExample14 = "Mostek RC: napięcie przekątnej";
    // Zapis przykładu dodatkowego 9.
    public const string ElectricalExample14Task = "e 1 0\r\nR1 1 2\r\nR2 1 3\r\nC1 2 0\r\nC2 3 0\r\nwyjście: u(2,3)\r\npolicz: transmitancja\r\n";
    // Przykład dodatkowy 10: RC z liczbami: skok jednostkowy.
    public const string ElectricalExample15 = "RC z liczbami: skok jednostkowy";
    // Zapis przykładu dodatkowego 10.
    public const string ElectricalExample15Task = "e 1 0\r\nR 1 2 2\r\nC 2 0 1/2\r\ne(t) = 1\r\nwyjście: uC\r\nuC(0) = 0\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Tytuł okna zdjęcia obwodu.
    public const string ElectricalPhotoTitle = "Obwód ze zdjęcia";
    // Przycisk rozpoznania obwodu.
    public const string ElectricalPhotoRecognize = "Rozpoznaj obwód";
    // Pozycja menu „Plik”: zdjęcie zadania z obwodem.
    public const string ElectricalPhotoMenu = "Obwód ze zdjęcia…";
    // Stan po wczytaniu rozpoznanego obwodu (bez miejsc niepewnych).
    public const string ElectricalPhotoLoaded = "Wczytano obwód ze zdjęcia. Sprawdź rysunek z oryginałem i popraw go przed rozwiązaniem.";
    // Stan po wczytaniu z miejscami niepewnymi; {0}: nazwy elementów.
    public const string ElectricalPhotoUncertainFormat = "Wczytano obwód ze zdjęcia. Model nie był pewien: {0}. Te elementy są zaznaczone; sprawdź je i popraw przed rozwiązaniem.";
    // Powitanie działu (LDZ-026): slajd 1.
    public const string LaplaceWelcome1Title = "Wpisz zadanie jak na kartce";
    // Treść slajdu 1.
    public const string LaplaceWelcome1Text = "Wpisz równanie z warunkami, np. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0, albo funkcję F(s) = 2/(s^2(3s+1)), i naciśnij Enter. Cały zestaw wklejasz przez Ctrl+Shift+V, a zdjęcie kartki wczytujesz przez Plik → Zadania z obrazu.";
    // Slajd 2.
    public const string LaplaceWelcome2Title = "Czytaj kroki jak na zajęciach";
    // Treść slajdu 2.
    public const string LaplaceWelcome2Text = "Każdy krok ma nazwę, wzór ogólny, podstawienie i wynik. Wynik w ramce jest sprawdzony drugą metodą. Na pasku stanu wybierzesz, ile kroków pokazać: krótko, jak na zajęciach albo bardzo szczegółowo.";
    // Slajd 3.
    public const string LaplaceWelcome3Title = "Ćwicz i zapisuj";
    // Treść slajdu 3.
    public const string LaplaceWelcome3Text = "W menu Przykłady są zadania z zestawu. Zadania zapiszesz w pliku .zad (Ctrl+S), rozwiązania w PDF, a F4 pokaże wykres rozwiązania. Skróty klawiszowe zobaczysz pod F1.";
    // Pomoc → Jak zapisywać zadania.
    public const string LaplaceMenuNotation = "Jak &zapisywać zadania";
    // Tytuł okna z tabelą zapisu.
    public const string LaplaceNotationTitle = "Jak zapisywać zadania";
    // Nagłówki kolumn tabeli zapisu.
    public const string LaplaceNotationColumnTyped = "Co wpisać";
    public const string LaplaceNotationColumnMeaning = "Znaczenie";
    public const string LaplaceNotationColumnShown = "Jak wygląda";
    // Przycisk zamknięcia.
    public const string LaplaceNotationClose = "Zamknij";

    /// <summary>The table of the notation of tasks (docs/DSL.md §10, D24): what to type, what it means, how it looks.</summary>
    // Wiersze tabeli zapisu.
    public static readonly IReadOnlyList<(string Typed, string Meaning, string Shown)> LaplaceNotationRows =
    [
        ("x', x'', x'''", "pochodna 1., 2., 3. rzędu", "x′, x″, x‴"),
        ("x^(4)", "pochodna 4. i wyższego rzędu", "x⁽⁴⁾"),
        ("dx/dt, d2x/dt2, d^2x/dt^2", "pochodna według zapisu Leibniza", "dx/dt, d²x/dt²"),
        ("d/dt x, d^2/dt^2 x", "operator d/dt przed funkcją", "dx/dt, d²x/dt²"),
        ("x'(0), x'(0+), x'(0-)", "warunek początkowy w 0 (bez znaku jak 0⁺)", "x′(0⁺), x′(0⁻)"),
        ("e^(-t), e^-t, exp(-t)", "funkcja wykładnicza", "e^(−t)"),
        ("sin(2t), sin 2t, cos(3t), sinh t", "funkcje z argumentem liniowym", "sin 2t, cos 3t"),
        ("3x, 2s(s+1), t e^(-t)", "mnożenie domyślne (też z *)", "3x, 2s(s + 1)"),
        ("1/(3s+1), 2/(s^2(3s+1))", "ułamek, potęga ^", "ułamek piętrowy"),
        ("1(t), u(t), h(t), 1(t-2)", "skok jednostkowy (też opóźniony)", "1(t − 2)"),
        ("delta(t), δ(t), delta(t-1)", "impuls Diraca", "δ(t − 1)"),
        ("pi, sqrt(2), 1/2, 0.5", "liczby: ułamek zwykły albo dziesiętny", "π, √2, ½"),
        ("x(0)=1, x'(0)=0", "warunki początkowe po przecinku lub średniku", "x(0) = 1, x′(0) = 0"),
        ("x'+3x=e^(-t)", "równanie: lewa i prawa strona wokół =", "x′ + 3x = e^(−t)"),
        ("x' = y; y' = -x", "układ równań: równania po średniku", "x′ = y, y′ = −x"),
        ("∫x dt, ∫₀ᵗ x(τ)dτ", "całka w równaniu całkowo-różniczkowym", "∫ x dt"),
        ("L{f(t)}, L^-1{F(s)}", "transformata i transformata odwrotna", "ℒ[f(t)], ℒ⁻¹[F(s)]"),
        ("f*g", "splot dwóch funkcji czasu", "f ∗ g"),
    ];
    // Zadania ze zdjęcia (LDZ-025): tytuł okna.
    public const string LaplacePhotoTitle = "Zadania ze zdjęcia";
    // Przycisk rozpoznania zadań.
    public const string LaplacePhotoRecognize = "Rozpoznaj zadania";
    // Pozycja menu „Plik”.
    public const string LaplacePhotoMenu = "Zadania z &obrazu…";
    // Stan po wczytaniu (bez niepewnych miejsc).
    public const string LaplacePhotoLoaded = "Wczytano zadania ze zdjęcia. Porównaj je z kartką i popraw przed rozwiązaniem.";
    // Stan z niepewnymi zadaniami ({0} numery).
    public const string LaplacePhotoUncertainFormat = "Wczytano zadania ze zdjęcia. Model nie był pewien zadań: {0}. Są oznaczone na liście; sprawdź je z kartką i popraw.";
    // Znacznik niepewnego zadania na liście.
    public const string LaplaceSetUncertain = " (sprawdź z kartką)";
    // Pasek elementów obwodu.
    public const string ElectricalToolbar = "Elementy obwodu";
    // Narzędzie zaznaczania.
    public const string ElectricalToolSelect = "Zaznacz";
    // Narzędzie rezystora.
    public const string ElectricalToolResistor = "Rezystor";
    // Narzędzie cewki.
    public const string ElectricalToolInductor = "Cewka";
    // Narzędzie kondensatora.
    public const string ElectricalToolCapacitor = "Kondensator";
    // Narzędzie źródła napięcia.
    public const string ElectricalToolVoltageSource = "Źródło napięcia";
    // Narzędzie źródła prądu.
    public const string ElectricalToolCurrentSource = "Źródło prądu";
    // Narzędzie masy.
    public const string ElectricalToolGround = "Masa";
    // Narzędzie przewodu.
    public const string ElectricalToolWire = "Przewód";
    // Podpowiedź narzędzia: nazwa i klawisz.
    public const string ElectricalToolTipFormat = "{0} (klawisz {1})";
    // Pomoc płótna obwodu.
    public const string ElectricalCanvasHelp = "Wybierz element na pasku (R, L, C, E, J, G) i kliknij płótno. Przeciągnij od końcówki do końcówki, żeby poprowadzić przewód. Spacja obraca, Delete usuwa, przeciągnięcie po pustym miejscu zaznacza.";
    // Menu: obrót zaznaczonych elementów obwodu.
    public const string ElectricalRotate = "Obróć zaznaczone";
    // Klawisz obrotu.
    public const string ElectricalRotateKeys = "Spacja";
    // Menu: usunięcie zaznaczenia na rysunku obwodu.
    public const string ElectricalDelete = "Usuń zaznaczone";
    // Klawisz usunięcia.
    public const string ElectricalDeleteKeys = "Delete";
    // Okno wartości: tytuł.
    public const string ElectricalValueTitle = "Wartość elementu";
    // Okno wymuszenia: tytuł.
    public const string ElectricalForcingTitle = "Wymuszenie źródła";
    // Okno warunku początkowego: tytuł.
    public const string ElectricalInitialTitle = "Warunek początkowy";
    // Okno wartości: pytanie (nazwa, jednostka).
    public const string ElectricalValuePromptFormat = "Wartość elementu {0} (nieobowiązkowa): liczba i jednostka z listy ({1}, np. 10 albo 4,7) albo symbol (np. {0}, 2*{0}); puste pole zostawia symbol {0}.";
    // Okno wymuszenia: pytanie (nazwa).
    public const string ElectricalForcingPromptFormat = "Wymuszenie {0}(t): wzór funkcji czasu, np. 5, u0*e^(-t/(R*C)), sin(2*t). Puste pole usuwa wymuszenie.";
    // Okno warunku: pytanie (wielkość).
    public const string ElectricalInitialPromptFormat = "Warunek początkowy {0}(0): liczba albo symbol. Puste pole oznacza zero.";
    // Okno wartości: podgląd pustego pola.
    public const string ElectricalValueEmpty = "Pole jest puste.";
    // Jednostka w oknie wartości (ELE-021).
    public const string ElectricalValueUnit = "Jednostka";
    // Pusta wartość: zostaje symbol.
    public const string ElectricalValueSymbolFormat = "Bez liczby: w rozwiązaniu zostaje symbol {0}.";
    // Przycisk „Ustaw”.
    public const string ElectricalValueOk = "Ustaw";
    // Przycisk „Anuluj”.
    public const string ElectricalValueCancel = "Anuluj";
    // Okno wartości wszystkich elementów przed „Rozwiąż”: tytuł.
    public const string ElectricalValuesTitle = "Wartości elementów";
    // Okno wartości: objaśnienie nad tabelą.
    public const string ElectricalValuesHint = "Wartości są nieobowiązkowe: wpisz liczbę i wybierz jednostkę (np. 4,7 i kΩ). Puste pole zostawia w rozwiązaniu symbol elementu (np. C1).";
    // Okno wartości: zły tekst w wierszu (nazwa, opis).
    public const string ElectricalValuesErrorFormat = "{0}: {1}";
    // Okno wartości: przycisk „Rozwiąż”.
    public const string ElectricalValuesSolve = "Rozwiąż";
    // Okno wymuszenia: zły wzór (tekst, opis).
    public const string ElectricalForcingErrorFormat = "Nie rozumiem wzoru „{0}”: {1}";
    // Okno warunku: zła wartość.
    public const string ElectricalInitialErrorFormat = "Nie rozumiem wartości „{0}”. Wpisz liczbę (0, 1/2, -3) albo symbol (u0).";
    // Menu elementu: napięcie wyjściowe.
    public const string ElectricalMenuOutputVoltage = "Napięcie wyjściowe";
    // Menu elementu: prąd wyjściowy.
    public const string ElectricalMenuOutputCurrent = "Prąd wyjściowy";
    // Menu elementu: wartość.
    public const string ElectricalMenuValue = "Wartość…";
    // Menu elementu: wymuszenie.
    public const string ElectricalMenuForcing = "Wymuszenie…";
    // Menu elementu: warunek początkowy.
    public const string ElectricalMenuInitial = "Warunek początkowy…";
    // Menu elementu: obrót.
    public const string ElectricalMenuRotate = "Obróć (Spacja)";
    // Menu elementu: usunięcie.
    public const string ElectricalMenuDelete = "Usuń (Delete)";
    // Rysunek obwodu w kroku rozwiązania.
    public const string ElectricalStepPicture = "Rysunek obwodu do kroku";
    // Wykres odpowiedzi obwodu: tytuł.
    public const string ElectricalPlotTitle = "Wykres odpowiedzi dla wartości liczbowych";
    // Wykres odpowiedzi obwodu: podpowiedź.
    public const string ElectricalPlotHint = "Wpisz wartości parametrów: wykres odświeża się po każdej zmianie.";
    // Wykres odpowiedzi obwodu: oś czasu.
    public const string ElectricalPlotTime = "t [s]";
    // Wykres odpowiedzi obwodu: brak parametrów.
    public const string ElectricalPlotNoParameters = "Odpowiedź nie ma parametrów: wykres od razu dla tych liczb.";
    // Wykres odpowiedzi obwodu: nazwa pola (parametr).
    public const string ElectricalPlotFieldFormat = "Wartość {0}";
    // Wykres odpowiedzi obwodu: nazwa opisu błędu.
    public const string ElectricalPlotErrorName = "Błąd wartości parametru";
    // PDF obwodu: tytuł dokumentu.
    public const string ElectricalPdfTitle = "Obwód elektryczny: rozwiązanie";
    // PDF obwodu: brak rozwiązania.
    public const string ElectricalPdfNothing = "Najpierw rozwiąż zadanie (Ctrl+Enter), potem zapisz PDF.";

    // Okno działu mechanicznego: tytuł.
    public const string MechanicalTitle = "BlokLab · Układy mechaniczne";
    // Okno działu mechanicznego: przycisk rozwiązania.
    public const string MechanicalSolve = "Rozwiąż (Ctrl+Enter)";
    // Okno działu mechanicznego: nagłówek kroków.
    public const string MechanicalSolution = "Rozwiązanie";
    // Okno działu mechanicznego: pusty panel kroków.
    public const string MechanicalEmpty = "Tu pojawi się rozwiązanie krok po kroku. Wpisz układ i naciśnij Ctrl+Enter albo wybierz zadanie z menu Przykłady.";
    // Okno działu mechanicznego: stan początkowy.
    public const string MechanicalReady = "Wpisz układ albo wybierz przykład.";
    // Okno działu mechanicznego: rozwiązane.
    public const string MechanicalSolved = "Rozwiązane: kroki są w panelu po prawej.";
    // Okno działu mechanicznego: błąd zapisu.
    public const string MechanicalFailed = "Popraw zapis układu: opis błędu jest w panelu po prawej.";
    // Okno działu mechanicznego: podpis pola zapisu.
    public const string MechanicalScriptLabel = "Zapis układu";
    // Okno działu mechanicznego: podpowiedź zapisu.
    public const string MechanicalHint = "Elementy: „k 0 h” (sprężyna od ściany 0 do punktu h), „b h 0” (tłumik), „m h” (masa w punkcie h). Wejście: „wejście: x”, „wejście: v(u)” albo „wejście: F(h)”. Wyjście: „wyjście: h”, „v(h)”, „φ(y, l)”, „F(k)”. Wymuszenie: „x(t) = 2*t”.";
    // Okno działu mechanicznego: nazwa płótna.
    public const string MechanicalCanvasName = "Rysunek układu mechanicznego";
    // Okno działu mechanicznego: puste płótno.
    public const string MechanicalCanvasEmpty = "Tu pojawi się rysunek układu, gdy zapis będzie poprawny.";
    // Okno działu mechanicznego: nazwa wykresu odpowiedzi.
    public const string MechanicalPlot = "Wykres odpowiedzi";
    // PDF układu mechanicznego: tytuł dokumentu.
    public const string MechanicalPdfTitle = "Układ mechaniczny: rozwiązanie";
    // PDF układu mechanicznego: brak rozwiązania.
    public const string MechanicalPdfNothing = "Najpierw rozwiąż zadanie (Ctrl+Enter), potem zapisz PDF.";
    // Przykład mechaniczny 1: nazwa w menu.
    public const string MechanicalExample1 = "Zadanie 18: masa między dwiema sprężynami";
    // Przykład mechaniczny 1: zapis zadania.
    public const string MechanicalExample1Task = "k1 h1 h2 k\r\nk2 h2 0 k\r\nm h2\r\nwejście: h1\r\nwyjście: h2\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład mechaniczny 2: nazwa w menu.
    public const string MechanicalExample2 = "Zadanie 18: odpowiedź na skok przy k/m = 2";
    // Przykład mechaniczny 2: zapis zadania.
    public const string MechanicalExample2Task = "k1 h1 h2 k\r\nk2 h2 0 k\r\nm h2\r\nk = 2\r\nm = 1\r\nwejście: h1\r\nh1(t) = h0\r\nwyjście: h2\r\npolicz: transmitancja, odpowiedź\r\n";
    // Przykład mechaniczny 3: nazwa w menu.
    public const string MechanicalExample3 = "Zestaw, zadanie 1: sprężyna i tłumik";
    // Przykład mechaniczny 3: zapis zadania.
    public const string MechanicalExample3Task = "k x y\r\nb y 0\r\nwejście: x\r\nx(t) = x0*e^(-k*t/b)\r\nwyjście: y\r\npolicz: równanie, transmitancja, odpowiedź, stan\r\n";
    // Przykład mechaniczny 4: nazwa w menu.
    public const string MechanicalExample4 = "Zestaw, zadanie 6: pręt z tłumikiem i sprężyną";
    // Przykład mechaniczny 4: zapis zadania.
    public const string MechanicalExample4Task = "k x y\r\nb y 0\r\nwejście: x\r\nwyjście: φ(y, l)\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład mechaniczny 5: nazwa w menu.
    public const string MechanicalExample5 = "Zadanie 15 cd.: siła na masie";
    // Przykład mechaniczny 5: zapis zadania.
    public const string MechanicalExample5Task = "k1 h 0 k\r\nk2 h 0 k\r\nb h 0\r\nm h\r\nwejście: F(h)\r\nwyjście: h\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład mechaniczny 6: nazwa w menu.
    public const string MechanicalExample6 = "Zadanie 3: dwie masy";
    // Przykład mechaniczny 6: zapis zadania.
    public const string MechanicalExample6Task = "k h1 h2\r\nb h1 0\r\nm1 h1\r\nm2 h2\r\nwejście: F(h2)\r\nwyjście: h1, h2\r\npolicz: transmitancja, stan\r\n";
    // Przykład mechaniczny 7: nazwa w menu.
    public const string MechanicalExample7 = "Kolokwium nr 2, zadanie 1: pręt i siła sprężyny";
    // Przykład mechaniczny 7: zapis zadania.
    public const string MechanicalExample7Task = "b x y\r\nk 0 y\r\nk = 3\r\nb = 12\r\nl = 2\r\nwejście: x\r\nx(t) = 2*t\r\nwyjście: φ(y, l), F(k)\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Przykład mechaniczny 8: nazwa w menu.
    public const string MechanicalExample8 = "Kolokwium nr 2, zadanie 2: wózek z prędkością na wejściu";
    // Przykład mechaniczny 8: zapis zadania.
    public const string MechanicalExample8Task = "b1 u h b\r\nb2 h 0 b\r\nm h\r\nwejście: v(u)\r\nv(t) = 2*e^(-t/2)\r\nwyjście: v(h)\r\npolicz: równanie, transmitancja, odpowiedź, stan\r\n";
    // Przykład mechaniczny 9: nazwa w menu.
    public const string MechanicalExample9 = "Zadanie 3 (TMS): masa, dwa tłumiki i sprężyna";
    // Przykład mechaniczny 9: zapis zadania.
    public const string MechanicalExample9Task = "k h 0\r\nb1 h 0 2*b\r\nb2 h 0 b\r\nm h\r\nwejście: F(h)\r\nwyjście: h\r\npolicz: równanie, transmitancja, stan\r\n";
    // Przykład mechaniczny 10: nazwa w menu.
    public const string MechanicalExample10 = "Zestaw, zadanie 7: pojazd z oporem ruchu";
    // Przykład mechaniczny 10: zapis zadania.
    public const string MechanicalExample10Task = "b h 0\r\nm h\r\nwejście: F(h)\r\nF(t) = F0*(1 - e^(-b*t/m))\r\nwyjście: v(h)\r\npolicz: równanie, transmitancja, odpowiedź\r\n";
    // Pasek elementów działu mechanicznego: nazwa dostępna.
    public const string MechanicalTools = "Elementy układu";
    // Przycisk: masa.
    public const string MechanicalToolMass = "Masa";
    // Przycisk: sprężyna.
    public const string MechanicalToolSpring = "Sprężyna";
    // Przycisk: tłumik.
    public const string MechanicalToolDamper = "Tłumik";
    // Przycisk: wejście.
    public const string MechanicalToolInput = "Wejście";
    // Przycisk: wyjście.
    public const string MechanicalToolOutput = "Wyjście";
    // Podpowiedź przycisku masy.
    public const string MechanicalToolMassTip = "Wstaw masę w punkcie (kg)";
    // Podpowiedź przycisku sprężyny.
    public const string MechanicalToolSpringTip = "Wstaw sprężynę między dwa punkty (N/m)";
    // Podpowiedź przycisku tłumika.
    public const string MechanicalToolDamperTip = "Wstaw tłumik między dwa punkty (N·s/m)";
    // Podpowiedź przycisku wejścia.
    public const string MechanicalToolInputTip = "Ustaw wejście: zadane przemieszczenie, prędkość albo siła";
    // Podpowiedź przycisku wyjścia.
    public const string MechanicalToolOutputTip = "Ustaw wyjście: przemieszczenie, prędkość, kąt albo siła w elemencie";
    // Okno elementu: tytuł.
    public const string MechanicalPartTitle = "Element układu";
    // Okno elementu: pytanie o masę.
    public const string MechanicalPartMassPrompt = "Nowa masa {0}: wybierz punkt, w którym leży, i podaj wartość.";
    // Okno elementu: pytanie o sprężynę.
    public const string MechanicalPartSpringPrompt = "Nowa sprężyna {0}: wybierz jej końce (0 to ściana albo podłoże) i podaj sztywność.";
    // Okno elementu: pytanie o tłumik.
    public const string MechanicalPartDamperPrompt = "Nowy tłumik {0}: wybierz jego końce (0 to ściana albo podłoże) i podaj współczynnik tłumienia.";
    // Okno elementu: pytanie o wejście.
    public const string MechanicalPartInputPrompt = "Wejście układu: wybierz rodzaj i punkt.";
    // Okno elementu: pytanie o wyjście.
    public const string MechanicalPartOutputPrompt = "Wyjście układu: wybierz rodzaj i punkt albo element (dla kąta podaj ramię).";
    // Okno elementu: pytanie o nową wartość.
    public const string MechanicalPartValuePrompt = "Nowa wartość elementu {0}.";
    // Okno elementu: rodzaj.
    public const string MechanicalPartKind = "Rodzaj";
    // Okno elementu: punkt.
    public const string MechanicalPartPoint = "Punkt (np. h1; nowa nazwa tworzy nowy punkt)";
    // Okno elementu: pierwszy koniec.
    public const string MechanicalPartFirst = "Pierwszy koniec";
    // Okno elementu: drugi koniec.
    public const string MechanicalPartSecond = "Drugi koniec";
    // Okno elementu: element (dla siły).
    public const string MechanicalPartTarget = "Punkt albo element (dla siły: sprężyna lub tłumik)";
    // Okno elementu: wartość z jednostką.
    public const string MechanicalPartValueFormat = "Wartość [{0}] (puste pole: symbol {1})";
    // Okno elementu: ramię kąta.
    public const string MechanicalPartArm = "Ramię (tylko dla kąta), np. l";
    // Okno elementu: „Ustaw”.
    public const string MechanicalPartOk = "Ustaw";
    // Okno elementu: „Anuluj”.
    public const string MechanicalPartCancel = "Anuluj";
    // Jednostka masy.
    public const string MechanicalUnitMass = "kg";
    // Jednostka sztywności.
    public const string MechanicalUnitSpring = "N/m";
    // Jednostka tłumienia.
    public const string MechanicalUnitDamper = "N·s/m";
    // Rodzaj wejścia: przemieszczenie.
    public const string MechanicalInputDisplacement = "zadane przemieszczenie x(t)";
    // Rodzaj wejścia: prędkość.
    public const string MechanicalInputVelocity = "zadana prędkość v(t)";
    // Rodzaj wejścia: siła.
    public const string MechanicalInputForce = "siła F(t) przyłożona w punkcie";
    // Rodzaj wyjścia: przemieszczenie.
    public const string MechanicalOutputDisplacement = "przemieszczenie punktu";
    // Rodzaj wyjścia: prędkość.
    public const string MechanicalOutputVelocity = "prędkość punktu";
    // Rodzaj wyjścia: kąt.
    public const string MechanicalOutputAngle = "kąt pręta (przemieszczenie / ramię)";
    // Rodzaj wyjścia: siła.
    public const string MechanicalOutputForce = "siła w sprężynie albo tłumiku";
    // Błąd: brak punktu.
    public const string MechanicalPartNoPoint = "Wybierz punkt z listy albo wpisz jego nazwę, np. h1.";
    // Błąd: zła nazwa punktu.
    public const string MechanicalPartBadPointFormat = "„{0}” nie może być nazwą punktu. Wpisz literę z numerem, np. h1, albo 0 dla ściany.";
    // Błąd: te same końce.
    public const string MechanicalPartSamePoints = "Końce elementu muszą być w różnych punktach.";
    // Błąd: zła wartość.
    public const string MechanicalPartBadValueFormat = "Nie rozumiem wartości „{0}”. Wpisz liczbę albo wzór z symbolami, np. 3, 1/2 albo k/2.";
    // Błąd: brak ramienia.
    public const string MechanicalPartNoArm = "Dla kąta podaj ramię pręta, np. l albo 2.";
    // Błąd: siła w nieznanym elemencie.
    public const string MechanicalPartNoTargetFormat = "W układzie nie ma sprężyny ani tłumika „{0}”.";
    // Menu elementu na rysunku: zmiana wartości.
    public const string MechanicalMenuValue = "Zmień &wartość…";
    // Menu elementu na rysunku: usunięcie.
    public const string MechanicalMenuDelete = "&Usuń element";
    // Pasek stanu: element dodany.
    public const string MechanicalAddedFormat = "Dodano {0}. Zapis i rysunek są zmienione.";
    // Pasek stanu: wartość zmieniona.
    public const string MechanicalValueChangedFormat = "Zmieniono wartość {0}.";
    // Pasek stanu: element usunięty.
    public const string MechanicalRemovedFormat = "Usunięto {0}.";
    // Pasek stanu: zapis z błędem po zmianie.
    public const string MechanicalNotationProblemFormat = "Zapis jeszcze nie jest kompletny: {0}";
}
