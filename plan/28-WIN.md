# WIN — Wersja Windows Forms (na zajęcia)

Cel: drugi interfejs do tego samego silnika, zbudowany w Windows Forms (tak jak na zajęciach: formularz, kontrolki, rysowanie w `OnPaint`). Strona Blazor zostaje do udostępniania; obie wersje używają `Algebra`, `Engine` i wspólnego rdzenia edytora `BlokLab.Editing`.
Decyzja: docs/DECISIONS.md (D10). Projekt `src/BlokLab.WinForms` budujemy na Windows (net10.0-windows); logikę, którą da się sprawdzić bez okna, testujemy jak zwykle.
Kroki rozłożone na kamienie M1 i M3–M7 razem z resztą planu; od D16 wersja Forms jest główna i w obrębie kamienia kroki WIN idą przed pozostałymi.
**Projektant (D16):** każde okno ma plik `*.Designer.cs` (AGENTS.md §4), tak żeby dało się je otworzyć i edytować w Visual Studio.
**Wygląd (D11):** wersja Forms jest bliźniakiem strony i ma wyglądać nowocześnie. Każdy krok z interfejsem robi się według docs/UX.md §9 (wspólne tokeny, czcionki, ikony, napisy) i przechodzi listę kontrolną z §9.5; w odpowiedzi „Sprawdź:” zawsze zawiera porównanie z tą samą rzeczą na stronie.
**Demo w M1:** kroki WIN-020 do WIN-023 dają wcześnie działające okno „Wyrażenie” (bliźniak strony `/wyrazenie`), zanim powstanie edytor.

- [x] **WIN-001** Wspólny rdzeń edytora (BlokLab.Editing) — M3 — po: EDI-009
  Zrób: nowy projekt `src/BlokLab.Editing` (net10.0, bez UI, zależy od Engine i Algebra) z logiką, którą dziś ma `Web/State` i `Web/Services/Shortcuts`: `EditorState` (diagram, zaznaczenie, narzędzie, stos cofania), polecenia edycji, rejestr skrótów (bez JS). `Web` korzysta z tego projektu. Testy przenieś do `tests/BlokLab.Editing.Tests`. Zaktualizuj docs/ARCHITECTURE.md §1, §2, §7.
  Gotowe, gdy: Web działa jak przed zmianą (testy bUnit zielone), `Editing` nie zależy od Blazora ani Windows Forms.

- [x] **WIN-002** Podłączenie rdzenia edytora do WinForms — M3 — po: WIN-001, WIN-023
  Zrób: szkielet i CI są już z WIN-020; teraz `src/BlokLab.WinForms` dostaje referencję do `BlokLab.Editing` (stan edytora, polecenia, rejestr skrótów), okno trzyma jeden `EditorState`. Bez nowych widoków.
  Gotowe, gdy: build bez ostrzeżeń na Windows i Linuksie, CI zielone w obu zadaniach, test: okno tworzy `EditorState` i reaguje na jego zdarzenie `Changed` (bez wyświetlania).

- [x] **WIN-003** Renderer wzorów: pełna wersja — M3 — po: WIN-002, WIN-022
  Zrób: rozbudowa `MathNodeRenderer` z WIN-022 o wszystko, czego potrzebuje rozwiązanie: równania `a = b = c`, tekst w linii ze wzorami (`RichText`), wyróżnianie odwołań (kolor i podkreślenie, jak na stronie), wzory wewnątrz bloków na płótnie (dopasowanie do rozmiaru bloku), kopiowanie wzoru jako tekst i LaTeX.
  Gotowe, gdy: testy pudełek dla nowych węzłów; Sprawdź: wzory z przykładu Ogaty obok tych samych wzorów na stronie (MathML): te same proporcje, kursywa zmiennych, odstępy wokół znaków.

- [x] **WIN-004** Okno główne i menu — M3 — po: WIN-002
  Zrób: układ z docs/UX.md §1 (paleta po lewej, płótno pośrodku, rozwiązanie po prawej, pasek stanu) na `SplitContainer`ach z cienkimi, płaskimi rozdzielaczami; menu Plik/Edycja/Widok/Pomoc i pasek narzędzi z rendererem w kolorach `Theme` (docs/UX.md §9.4), ikony z `wwwroot/icons` z podpisami, przycisk „Rozwiąż” w kolorze akcentu; przełącznik motywu w menu Widok; okno pamięta rozmiar, położenie i szerokość paneli.
  Gotowe, gdy: okno zmienia rozmiar bez błędów układu i migotania, napisy z `Ui.cs`, test: każda kontrolka ma `AccessibleName`; Sprawdź: układ okna obok strony w obu motywach i przy skali 150%.

- [x] **WIN-005** Płótno: rysowanie schematu — M3 — po: WIN-003, WIN-004, LAY-005, MOD-006
  Zrób: kontrolka `DiagramCanvas` (podwójne buforowanie, `OnPaint`, wygładzanie krawędzi): delikatna siatka, bloki z zaokrąglonymi rogami i wzorem, sumatory ze znakami, rozgałęzienia, przewody z `WireRouter`, groty strzałek, wejście i wyjście; powiększanie i przesuwanie widoku. Pozycje i trasy z `Engine.Diagrams.Layout`, bez własnej geometrii; grubości linii, kolory i rozmiary z tokenów (docs/UX.md §9.1).
  Gotowe, gdy: przykłady z `examples/` rysują się czytelnie; testy transformacji współrzędnych (ekran ↔ siatka); Sprawdź: przykład 07 w Forms i na stronie obok siebie wygląda tak samo.

- [x] **WIN-006** Paleta i wstawianie elementów — M3 — po: WIN-005, EDI-005
  Zrób: paleta z podpisanymi ikonami (blok, sumator, rozgałęzienie, wejście, wyjście), wstawianie klikiem i przeciągnięciem z „duchem” elementu, przyciąganie do siatki, nazwy automatyczne.
  Gotowe, gdy: testy wstawiania przez `Editing`; Sprawdź: zbudowanie toru z pięciu elementów.

- [x] **WIN-007** Mysz: zaznaczanie, przesuwanie, łączenie — M3 — po: WIN-006, EDI-010
  Zrób: zaznaczanie (klik, ramka), przesuwanie, łączenie portów przeciąganiem, rozgałęzienie z przewodu, usuwanie; kursory zależne od narzędzia.
  Gotowe, gdy: testy wyszukiwania elementu pod kursorem (hit-testing); Sprawdź: połączenie dwóch bloków.

- [x] **WIN-008** Edycja bloków i sumatorów — M3 — po: WIN-007, EDI-014
  Zrób: dwuklik otwiera edycję transmitancji (z walidacją i komunikatem po polsku), edycja znaków sumatora, odwracanie elementu, panel właściwości.
  Gotowe, gdy: testy po stronie `Editing`; Sprawdź: zmiana transmitancji bloku odświeża rysunek.

- [x] **WIN-009** Skróty klawiszowe, cofnij i schowek — M3 — po: WIN-007, EDI-019, EDI-020
  Zrób: skróty z rejestru `Editing` (te same co w wersji webowej), Ctrl+Z/Y, kopiuj, wklej, duplikuj, nawigacja klawiaturą.
  Gotowe, gdy: testy mapowania klawiszy na polecenia; Sprawdź: zbudowanie toru samymi klawiszami.

- [x] **WIN-010** Panel rozwiązania: Wynik, Mason, Równania — M3 — po: WIN-003, WIN-008, STP-002, MAS-010, ROW-006, ROW-008
  Zrób: przycisk Rozwiąż, zakładki z `Solution` (tekst ze wzorami z `RichText`, kroki, wynik w postaci kanonicznej), podświetlanie odwołań na schemacie po najechaniu, komunikaty o błędnym schemacie po polsku (docs/UX.md §7).
  Gotowe, gdy: wynik dla każdego przykładu z `examples/` zgodny z `oczekiwane`; Sprawdź: rozwiązanie przykładu Ogaty.

- [x] **WIN-011** Wersja 0.1 Forms: plik .exe — M3 — po: WIN-009, WIN-010, WIN-024
  Zrób: `dotnet publish` jednoplikowy, samodzielny (self-contained, win-x64), zadanie CI wrzuca go jako artefakt, krótka sekcja w docs/DEV.md i README o uruchomieniu (z podaniem, że wymaga Windows).
  Gotowe, gdy: plik .exe uruchamia się na czystym Windows bez instalowania .NET; Sprawdź: uruchom .exe, narysuj i rozwiąż schemat.

- [x] **WIN-012** Krok po kroku z rysunkiem po każdym kroku — M4 — po: WIN-010, RED-026, RED-020
  Zrób: zakładka Krok po kroku: karta kroku (nazwa reguły, wzór ogólny → podstawienie → wynik) i miniatura schematu po zmianie (ten sam `DiagramCanvas` w trybie tylko do odczytu).
  Gotowe, gdy: kroki wszystkich przykładów się wyświetlają; Sprawdź: przykład z przeniesieniem węzła.

- [x] **WIN-013** Odtwarzanie kroków — M4 — po: WIN-012
  Zrób: Poprzedni/Następny/Odtwórz, schemat użytkownika zmienia się na płótnie krok po kroku, powrót do własnego schematu.
  Gotowe, gdy: testy modelu odtwarzania; Sprawdź: odtworzenie rozwiązania.

- [x] **WIN-014** Sprawdź mój krok w Forms — M5 — po: WIN-013, CHK-005
  Zrób: tryb „Mój krok” i przycisk Sprawdź na płótnie, diagnoza błędu i podpowiedzi z `Checking`.
  Gotowe, gdy: testy po stronie `Editing`; Sprawdź: poprawny i błędny krok.

- [x] **WIN-015** Liczby i wykresy w GDI+ — M6 — po: WIN-013, NUM-008, NUM-010
  Zrób: zakładka Liczbowo: wartości parametrów, bieguny i zera (mapa), odpowiedź skokowa z miarami, wykresy rysowane w `OnPaint`.
  Gotowe, gdy: testy przeliczania współrzędnych wykresu; Sprawdź: wykres odpowiedzi skokowej dla przykładu.

- [x] **WIN-016** Zapis i odczyt plików — M7 — po: WIN-011, MOD-010, DSL-007
  Zrób: Plik: Nowy, Otwórz, Zapisz, Zapisz jako (`.json` i `.blok`), autozapis, ostatnio otwierane, pytanie o niezapisane zmiany.
  Gotowe, gdy: testy zapisu i odczytu; Sprawdź: zapis, zamknięcie, otwarcie.

- [x] **WIN-017** Eksport rysunku i schowek — M7 — po: WIN-005, WIN-016
  Zrób: eksport schematu do PNG i SVG, kopiowanie rysunku i rozwiązania do schowka (do Worda).
  Gotowe, gdy: testy generatora SVG; Sprawdź: wklejenie do Worda.

- [x] **WIN-018** Druk rozwiązania — M7 — po: WIN-012
  Zrób: podgląd wydruku i druk rozwiązania ze schematami (`PrintDocument`).
  Gotowe, gdy: Sprawdź: podgląd wydruku rozwiązania przykładu.

- [!] **WIN-019** Wydanie wersji Forms — M7 — po: WIN-016, WIN-017
  Zrób: wydanie na GitHub Releases (archiwum z .exe i przykładami), numer wersji w oknie „O programie”, wpis w CHANGELOG.md.
  Gotowe, gdy: Sprawdź: pobranie wydania i uruchomienie na czystym Windows.
  Blokada: wydanie na GitHub Releases i sprawdzenie na czystym Windows robi użytkownik; krok wróci do kolejki po jego decyzji.

- [x] **WIN-020** Szkielet projektu WinForms i CI na Windows — M1 — po: SET-004
  Zrób: `src/BlokLab.WinForms` (WinExe, net10.0-windows, `UseWindowsForms`, `PerMonitorV2`, referencje do Engine i Algebra), `tests/BlokLab.WinForms.Tests` (xUnit v3, net10.0-windows), napisy tylko w `src/BlokLab.WinForms/Ui.cs`, dopisz do `BlokLab.slnx`. W `.github/workflows/ci.yml` dodaj zadanie na `windows-latest` (build i testy tych dwóch projektów); zadanie na Linuksie ma nadal działać (`EnableWindowsTargeting` albo wyłączenie projektów Windows z tamtego builda). Ikona aplikacji z logo strony.
  Gotowe, gdy: `dotnet build` bez ostrzeżeń na Windows i na Linuksie, `dotnet test` zielone, CI zielone w obu zadaniach, okno z tytułem „BlokLab” się uruchamia.
  Sprawdź: `dotnet run --project src/BlokLab.WinForms` otwiera okno z logo.

- [x] **WIN-021** Motyw bliźniaczy ze stroną — M1 — po: WIN-020, WEB-003
  Zrób: `Theme.cs` z tokenami z docs/UX.md §9.1 (jasny i ciemny), `Theme.Apply(Control)` dla całego drzewa kontrolek, renderer `ToolStrip`/`MenuStrip` w kolorach motywu, motyw domyślnie według ustawienia Windows; płaskie przyciski i pola tekstowe (docs/UX.md §9.4).
  Gotowe, gdy: test czyta `src/BlokLab.Web/wwwroot/css/app.css` i sprawdza, że każdy token ma w `Theme.cs` tę samą wartość w obu motywach; test kontrastu ≥ 4,5:1 dla par tekst/tło. Sprawdź: przełączenie motywu w oknie i na stronie: te same kolory.

- [x] **WIN-022** Renderer wzorów w GDI+ (pierwsza wersja) — M1 — po: WIN-020, ALG-027
  Zrób: `MathNodeRenderer` rysuje `MathNode` w `Graphics` czcionką `Cambria Math`: ułamki z kreską, indeksy dolne (G₁), potęgi, nawiasy dopasowane do wysokości, znaki z odstępami jak w MathML, kursywa zmiennych; osobno pomiar (układ „pudełek”: szerokość, wysokość, linia bazowa) i rysowanie; skalowanie z DPI. Układ pudełek w czystym C# (bez okna), żeby dał się testować.
  Gotowe, gdy: testy pudełek (ułamek, indeks, potęga, nawiasy, zagnieżdżony ułamek). Sprawdź: okno testowe pokazuje `G1G2/(1+G1G2H1)` i `ω_n^2/(s^2+2ζω_n s+ω_n^2)` czytelnie, obok tych samych wzorów na stronie.

- [x] **WIN-023** Demo: okno „Wyrażenie” — M1 — po: WIN-021, WIN-022, WEB-006
  Zrób: bliźniak strony `/wyrazenie` w Forms: pole tekstowe, na żywo wzór tak, jak wpisano, i postać uproszczona (renderer z WIN-022), błąd parsera z zaznaczeniem miejsca w polu i komunikatem po polsku; te same napisy co na stronie (wspólne stałe w `Ui.cs` o tych samych nazwach, test porównuje ich wartości). Przycisk „Kopiuj” (tekst i LaTeX).
  Gotowe, gdy: test logiki okna bez wyświetlania (wpisanie „1/(s+1) + 1/(s+2)” daje (2s + 3)/(s² + 3s + 2), błędne wejście daje komunikat i pozycję); lista kontrolna docs/UX.md §9.5.
  Sprawdź: `dotnet run --project src/BlokLab.WinForms`, wpisz `K/(Ts+1)` i błędne `1/(s+`, porównaj ze stroną `/wyrazenie` w obu motywach.

- [x] **WIN-025** Przegląd bliźniaczy przy skali ekranu tego komputera i poprawki — M3 — po: WIN-010
  Zrób: zrzuty Forms i strony obok siebie dla przykładów 01 i 07 (Ogata) w obu motywach przy natywnej skali ekranu (100% albo 125%), poprawki znalezionych niezgodności (kolory, napisy, wzory, ucinanie treści), zrzuty Forms w `docs/img/winforms/` i w README.
  Gotowe, gdy: punkty 1 i 3 listy §9.5 odhaczone dla tej skali (wpis w commicie), testy zielone. Sprawdź: porównaj zrzuty z README ze stroną.

- [!] **WIN-026** Skala 150% i 200% oraz przeniesienie okna między monitorami (wymaga użytkownika) — M3 — po: WIN-025
  Zrób: przegląd okna przy 150% i 200% na prawdziwym monitorze (ustawienia ekranu Windows) i po przeciągnięciu okna na monitor z inną skalą; poprawki (czcionki ustawione wprost, menu, paski narzędzi i stanu mają rosnąć razem z resztą okna), zrzuty 150/200% w `docs/img/winforms/`.
  Gotowe, gdy: punkty 2, 4 i 5 listy §9.5 odhaczone (wpis w commicie). Sprawdź: uruchom okno przy 150% i 200%.
  Blokada: ten komputer ma ekran 125%; zmiana skali symulowana komunikatem WM_DPICHANGED zostawia menu, paski i nagłówki z czcionką ustawioną wprost w starym rozmiarze, a tego nie da się odróżnić od prawdziwego działania bez monitora 150%/200%. Potrzebne: uruchomienie okna przez użytkownika przy 150% i 200% (Ustawienia → Ekran → Skala) i zrzuty albo opis, co się rozjeżdża.

- [ ] **WIN-024** Szlif wyglądu wersji 0.1 (przegląd bliźniaczy) — M3 — po: WIN-010, WIN-025, WIN-026
  Zrób: przegląd całego okna według docs/UX.md §9.5: zrzuty Forms i strony obok siebie dla przykładów 01, 07 i Ogaty (oba motywy, skala 100/150/200%), poprawki niezgodności (kolory, odstępy, ikony, napisy, wzory), migotanie, kolejność fokusu, puste stany z docs/UX.md §6. Zapisz zrzuty w `docs/img/winforms/` i dodaj je do README.
  Gotowe, gdy: lista kontrolna §9.5 odhaczona dla każdego widoku (wpis w commicie), testy zgodności motywu i napisów zielone. Sprawdź: porównaj zrzuty z README ze stroną.

- [x] **WIN-027** Konta lokalne (model i zapis) — M7 — po: WIN-020
  Zrób: `Accounts/AccountStore` w `BlokLab.WinForms`: konta zapisane lokalnie w `%AppData%\BlokLab\accounts.json` (login, sól, skrót hasła PBKDF2-SHA256 z ≥ 100 000 iteracji, data utworzenia), tworzenie konta (login 3–32 znaki: litery, cyfry, `_`, `-`; hasło ≥ 6 znaków), logowanie, błędy po polsku (D15). Hasło nigdy nie jest zapisane jawnie ani wypisywane; porównanie skrótów w stałym czasie; uszkodzony plik daje pustą listę, a nie wyjątek.
  Gotowe, gdy: testy (utworzenie, duplikat loginu bez względu na wielkość liter, złe hasło, zła długość, zapis i odczyt, uszkodzony plik, brak jawnego hasła w pliku).

- [x] **WIN-028** Ekran startowy: wybór działu (projektant formularzy) — M7 — po: WIN-021
  Zrób: formularz `StartForm` z plikiem `StartForm.Designer.cs` (`InitializeComponent` jak z projektanta Visual Studio, tak żeby dało się go edytować przeciąganiem kontrolek): kafelki „Schematy blokowe”, „Układy mechaniczne”, „Układy elektryczne”, „Charakterystyki czasowe i częstotliwościowe” (te same nazwy i napisy co na stronie `/`; niedostępne działy z napisem „wkrótce”). Wybór „Schematy blokowe” otwiera `MainForm`. Motyw (WIN-021) stosowany w kodzie, nie w pliku projektanta.
  Gotowe, gdy: test (kafelki, napisy równe napisom strony, niedostępne działy nieaktywne, wybór bloków zwraca właściwy dział). Sprawdź: w Visual Studio `StartForm.cs` otwiera się w projektancie.

- [x] **WIN-029** Okno logowania i zakładania konta (projektant formularzy) — M7 — po: WIN-027, WIN-028
  Zrób: formularz `LoginForm` z plikiem `LoginForm.Designer.cs`: zakładki „Zaloguj” i „Załóż konto”, pola login, hasło, powtórz hasło, komunikaty błędów po polsku obok pól, Enter zatwierdza, ostatni login podpowiadany. `Program.Main`: `LoginForm` → `StartForm` → `MainForm`; zalogowany użytkownik widoczny w pasku stanu okna głównego.
  Gotowe, gdy: testy logiki okna bez wyświetlania (założenie konta, logowanie, błędne hasło, powtórzone hasło inne niż hasło); lista kontrolna docs/UX.md §9.5. Sprawdź: uruchom okno, załóż konto, zaloguj się, wybierz „Schematy blokowe”.

- [x] **WIN-030** Okno główne w projektancie (MainForm.Designer.cs) — M7 — po: WIN-029
  Zrób: przepisz budowanie `MainForm` z kodu na `MainForm.Designer.cs` (`InitializeComponent`): menu, paski narzędzi, panele i podział okna, listę elementów, okno właściwości, zakładki rozwiązania, pasek stanu; płótno `DiagramCanvas` i panele rysowane w kodzie zostają kontrolkami umieszczonymi w projektancie. Napisy tylko z `Ui.cs`, motyw (WIN-021) stosowany w kodzie. Zachowanie i skróty bez zmian; właściwości publiczne spoza projektanta z `[DesignerSerializationVisibility(Hidden)]`.
  Gotowe, gdy: wszystkie testy WinForms zielone bez zmian oczekiwań, `MainForm.cs` nie tworzy kontrolek (tylko zachowanie), brak literałów tekstu w kodzie. Sprawdź: w Visual Studio `MainForm.cs` otwiera się w projektancie, a F5 pokazuje to samo okno co przed zmianą.

- [x] **WIN-031** Pozostałe okna w projektancie — M7 — po: WIN-030
  Zrób: `ExpressionForm` i `FormulaPreviewForm` (oraz każde inne okno lub okno dialogowe w `BlokLab.WinForms`) dostają `*.Designer.cs` według AGENTS.md §4; wspólne okna dialogowe (ustawienia, o programie) jako osobne formularze, jeśli ich jeszcze nie ma.
  Gotowe, gdy: każda klasa `Form` w projekcie ma plik `*.Designer.cs` (test przeszukuje projekt), testy zielone.

- [x] **WIN-032** Dokument OOP: gdzie w kodzie jest programowanie obiektowe — M7 — po: WIN-031
  Zrób: `docs/OOP.md` po polsku: dziedziczenie (`Element` → `BlockElement`, `SumElement`, …), interfejsy (`IReductionRule`), polimorfizm, enkapsulacja (okna z polami prywatnymi i metodami publicznymi), zdarzenia i delegaty, klasy częściowe (`*.Designer.cs`), rekordy niezmienne, kolekcje generyczne; dla każdego pojęcia 1–2 krótkie fragmenty z odnośnikiem do pliku i diagram klas (Mermaid) okna głównego i modelu schematu. Dopisz do docs/ARCHITECTURE.md odnośnik do tego dokumentu.
  Gotowe, gdy: każdy wskazany plik i typ istnieje (test sprawdza ścieżki z dokumentu), odnośnik w ARCHITECTURE.md i README.

- [x] **WIN-033** Styl sumatora „zaczernione pole” w wersji Forms — M7 — po: EDI-032, WIN-030
  Zrób: ten sam wybór stylu sumatora co na stronie (Ustawienia → Styl sumatora): w oknie głównym menu Widok → Styl sumatora (znaki ± / zaczernione pole), zapamiętywany w `WindowSettings`; `DiagramCanvas` rysuje sumator jako koło z przekątnymi (ćwiartki) i zaczernionym polem przy każdym wejściu ujemnym, bez Σ i znaków; napisy z `Ui.cs` (te same nazwy co na stronie).
  Gotowe, gdy: testy (rysowanie obu stylów w bitmapie: różne piksele, zapis i odczyt ustawienia, napisy równe napisom strony). Sprawdź: Widok → Styl sumatora → zaczernione pole zmienia rysunek sumatorów na płótnie.

- [x] **WIN-034** Widok tekstowy BlokScript i strona „Tekst” w Forms — M7 — po: WIN-030
  Zrób: odpowiednik EDI-023 i WEB-007: panel lub okno z tekstem BlokScript zsynchronizowanym ze schematem (edycja tekstu zmienia schemat, błędy po polsku z zaznaczeniem miejsca, `ScriptSync` z `BlokLab.Editing`) oraz wczytanie samego tekstu zadania i rozwiązanie go bez rysowania.
  Gotowe, gdy: testy (zmiana tekstu zmienia schemat i odwrotnie, błąd składni pokazuje miejsce, jedno cofnięcie). Sprawdź: wklej BlokScript przykładu i rozwiąż.

- [x] **WIN-035** Pomoc skrótów klawiszowych w Forms — M7 — po: WIN-030
  Zrób: odpowiednik EDI-024: okno „Skróty” (menu Pomoc i klawisz `?`) z listą z `ShortcutRegistry` w grupach (elementy, edycja, widok, rozwiązywanie), te same opisy co na stronie.
  Gotowe, gdy: test (lista równa rejestrowi, grupy, otwarcie klawiszem). Sprawdź: Pomoc → Skróty.

- [x] **WIN-036** Tryb nauki i znaczek zgodności metod w Forms — M7 — po: WIN-012
  Zrób: odpowiedniki SOL-013 i SOL-014: w panelu rozwiązania znaczek „sprawdzone 3 metodami” (lista metod) i tryb nauki (`LearningMode` z `BlokLab.Editing`: ukrywanie wyniku, podpowiedzi), przełącznik w menu Widok.
  Gotowe, gdy: testy (znaczek dla przykładów, tryb nauki ukrywa i odkrywa wynik, napisy z Ui.cs jak na stronie). Sprawdź: włącz tryb nauki i rozwiąż przykład.

- [x] **WIN-037** Ustawienia w Forms: siatka, separator dziesiętny, ułamki lub liczby dziesiętne — M7 — po: WIN-030
  Zrób: okno „Ustawienia” (formularz w projektancie, Plik → Ustawienia) z tymi samymi opcjami co strona (WEB-017): motyw, styl sumatora, separator dziesiętny, ułamki lub dziesiętne, siatka; zapis w `WindowSettings`; płótno i rozwiązanie stosują ustawienia od razu.
  Gotowe, gdy: testy (zapis i odczyt, siatka znika z płótna, separator zmienia liczby w rozwiązaniu, napisy równe napisom strony). Sprawdź: zmień ustawienia i zobacz efekt.

- [x] **WIN-038** Wykres odpowiedzi analitycznej i symulowanej w Forms — M10 — po: LAP-005, WIN-012
  Zrób: panel w oknie rozwiązania z wykresem y(t) z `ResponseComparison` (analityczna i symulowana na jednym wykresie, dwie linie, podpisane osie, legenda) oraz napisem z maksymalną różnicą; własna kontrolka rysowana w `OnPaint`.
  Gotowe, gdy: testy (dane wykresu, napis z różnicą, komunikat przy braku odpowiedzi). Sprawdź: rozwiąż układ drugiego rzędu i zobacz dwa wykresy.

- [x] **WIN-039** Okno „Zadania” z typami zadań w Forms — M10 — po: ZAD-005, WIN-012
  Zrób: odpowiednik ZAD-002, STB-008, UCH-004 i LAP w Forms: okno z kafelkami typów z `TaskTypeRegistry` (nazwa, opis, przykład; ostatnio użyty na górze), polem wejścia, przyciskiem „Rozwiąż” i rozwiązaniem w `SolutionContent`; wejście z menu Plik → Zadania.
  Gotowe, gdy: testy (kafelki równe rejestrowi, przykład każdego typu rozwiązuje się, błąd wejścia po polsku, ostatni typ pamiętany). Sprawdź: wybierz „Stabilność” i rozwiąż przykład.

- [x] **WIN-040** Tryb ćwiczeń w Forms — M12 — po: GEN-002, WIN-039
  Zrób: odpowiednik strony z GEN-002: okno „Ćwiczenia” (Widok → Ćwiczenia…) z listą poziomów, „Nowe zadanie” (schemat w płótnie tylko do odczytu), polem na odpowiedź, „Sprawdź” (werdykt i podpowiedź z `PracticeSession`), „Pokaż klucz” (kroki z `Key`) i licznikiem poprawnych.
  Gotowe, gdy: testy okna (nowe zadanie pokazuje schemat, poprawna odpowiedź zwiększa licznik, zły wpis daje polski komunikat, klucz wyłącza punkt). Sprawdź: rozwiąż po jednym zadaniu z każdego poziomu.

- [x] **WIN-041** Edytor obwodów w Forms — M12 — po: RLC-005, WIN-039
  Zrób: odpowiednik RLC-002 w Forms: okno „Obwody” (Widok → Obwody…) z polami na ramię szeregowe i poprzeczne, przyciskami dodającymi R, L, C szeregowo (+) lub równolegle (||) z automatycznymi nazwami (R1, R2, …) i wartością domyślną w polu wartości, przyciskiem „Rozwiąż” (dzielnik krok po kroku, `CircuitParser`).
  Gotowe, gdy: testy okna (przyciski dopisują kolejne nazwy w obu ramionach, wynik zgadza się z ręcznym, błędny zapis daje polski komunikat). Sprawdź: zbuduj drabinkę RLC i porównaj z wynikiem policzonym na kartce.

- [x] **WIN-042** Zapis rozwiązania do PDF w Forms — M8 — po: WIN-017
  Zrób: Plik → „Zapisz rozwiązanie jako PDF…”: strony z `SolutionPrintDocument`/`PrintLayout` (te same co w podglądzie wydruku) zapisane do jednego pliku PDF własnym, małym zapisem PDF (strony jako obrazy JPEG, bez pakietów NuGet i bez drukarki „Microsoft Print to PDF”); nazwa pliku z tytułu schematu; komunikat po polsku, gdy nie ma rozwiązania.
  Gotowe, gdy: testy (plik zaczyna się od %PDF, liczba stron zgodna z podglądem, tabela odsyłaczy poprawna, polskie znaki w tytule). Sprawdź: otwórz PDF w przeglądarce lub czytniku.

- [!] **WIN-043** PDF z pełnym rozwiązaniem w stylu zadań użytkownika (wymaga użytkownika) — M8 — po: WIN-042
  Blokada: potrzebne 3 wzorcowe PDF-y rozwiązań schematów blokowych od użytkownika (styl zadań z Laplace’a jest już w docs/STYL.md).
  Zrób: układ PDF jak w przykładowych rozwiązaniach od użytkownika (kolejność, nagłówki, sposób zapisu wzorów i rysunków), wszystkie transmitancje i wszystkie trzy sposoby (przekształcenia, Mason, równania) z rysunkiem po każdym kroku; opcje: tylko wynik, bez rysunków, jedna strona na sposób.
  Gotowe, gdy: wzorcowe PDF-y użytkownika (3 sztuki w docs/wzory/, za zgodą) odtworzone dla tych samych zadań; test zgodności struktury (nagłówki i liczba kroków). Blokada do czasu dostarczenia wzorców.

- [x] **WIN-044** Interfejs kroków albo tylko PDF (decyzja) — M7
  Zrób: przedstaw opcje: (A) tylko PDF z pełnym rozwiązaniem, a panel kroków w oknie uproszczony do wyniku; (B) zostaje panel kroków, dopracowany (większe rysunki, nawigacja klawiszami, kolory zmian) i PDF obok; (C) najpierw PDF (WIN-042, WIN-043), po obejrzeniu go decyzja o panelu. Rekomendacja: C. Po wyborze wpis w docs/DECISIONS.md i dopisanie kroków wykonawczych.
  Gotowe, gdy: decyzja zapisana.

- [x] **WIN-045** Wczytanie zdjęcia zadania w Forms — M8 — po: WIN-016
  Zrób: Plik → „Wczytaj ze zdjęcia…”: wybór pliku (JPG/PNG), podgląd, obrót o 90°, zmniejszenie do 1600 px i zapis JPEG (System.Drawing), zgoda użytkownika przed pierwszym wysłaniem (tekst z FOT-009).
  Gotowe, gdy: testy (rozmiar wyniku, obrót, odmowa zgody nic nie wysyła). Sprawdź: zdjęcie z telefonu trafia do podglądu.

- [x] **WIN-046** Rozpoznanie schematu przez AI w Forms — M8 — po: WIN-045, FOT-001, FOT-004
  Zrób: klient API wybranego dostawcy (`HttpClient`, klucz zapisany tylko na koncie Windows użytkownika, chroniony DPAPI, nigdy w repozytorium), polecenie z FOT-004, obsługa błędów, limitów i anulowania; odpowiedź to BlokScript.
  Gotowe, gdy: testy z atrapą HTTP (poprawna odpowiedź, błędna, limit, anulowanie, brak klucza).

- [x] **WIN-047** Ekran sprawdzenia rozpoznanego schematu w Forms — M8 — po: WIN-046, LAY-006
  Zrób: wynik jako nowy, edytowalny schemat (auto-układ); przy błędach składni jedna automatyczna prośba o poprawkę z komunikatami parsera; zdjęcie obok schematu, lista niepewnych miejsc (`# niepewne: …`) zaznaczonych na płótnie, baner „Sprawdź i popraw przed rozwiązaniem”. Użytkownik poprawia zwykłym edytorem, program nic nie zmienia po cichu.
  Gotowe, gdy: testy z przygotowanymi odpowiedziami (poprawną i błędną). Sprawdź: na 3 zdjęciach od użytkownika.

- [ ] **WIN-048** Od zdjęcia do PDF jednym przepływem — M8 — po: WIN-047, WIN-043
  Zrób: kreator „Zdjęcie → schemat → popraw → Rozwiąż → PDF”: po poprawieniu schematu przycisk „Rozwiąż i zapisz PDF”; zapis rozpoznanego schematu jako `.blok` obok PDF.
  Gotowe, gdy: test przepływu na atrapie AI; Sprawdź: całość na zdjęciu zadania od użytkownika.

- [x] **WIN-049** Test czasu zestawu Laplace’a odporny na pełne `dotnet test` — M12 — po: WIN-040
  Zrób: `LaplacePerformanceTests.ASetOf20Tasks_IsSolvedInTheBackgroundWithinFiveSeconds` pada przy pełnym `dotnet test` na 4 rdzeniach (np. 17,4 s przy limicie 15 s), bo równolegle liczą się cztery projekty testów; sam przechodzi w 5 s. Mierzyć czas pracy wątku liczącego (albo zadania na zestaw), a nie zegar ścienny, albo uruchamiać testy czasu osobno (`Category=Perf`) — bez podnoszenia limitu.
  Gotowe, gdy: pełne `dotnet test` zielone 5 razy z rzędu, a test nadal wykrywa 3-krotne spowolnienie liczenia zestawu.
