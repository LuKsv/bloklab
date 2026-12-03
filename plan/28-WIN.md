# WIN — Wersja Windows Forms (na zajęcia)

Cel: drugi interfejs do tego samego silnika, zbudowany w Windows Forms (tak jak na zajęciach: formularz, kontrolki, rysowanie w `OnPaint`). Strona Blazor zostaje do udostępniania; obie wersje używają `Algebra`, `Engine` i wspólnego rdzenia edytora `BlokLab.Editing`.
Decyzja: docs/DECISIONS.md (D10). Projekt `src/BlokLab.WinForms` budujemy na Windows (net10.0-windows); logikę, którą da się sprawdzić bez okna, testujemy jak zwykle.
Kroki rozłożone na kamienie M3–M7 razem z resztą planu; kolejność wyboru: najpierw kroki edytora webowego z tego samego kamienia, potem WIN.

- [ ] **WIN-001** Wspólny rdzeń edytora (BlokLab.Editing) — M3 — po: EDI-009
  Zrób: nowy projekt `src/BlokLab.Editing` (net10.0, bez UI, zależy od Engine i Algebra) z logiką, którą dziś ma `Web/State` i `Web/Services/Shortcuts`: `EditorState` (diagram, zaznaczenie, narzędzie, stos cofania), polecenia edycji, rejestr skrótów (bez JS). `Web` korzysta z tego projektu. Testy przenieś do `tests/BlokLab.Editing.Tests`. Zaktualizuj docs/ARCHITECTURE.md §1, §2, §7.
  Gotowe, gdy: Web działa jak przed zmianą (testy bUnit zielone), `Editing` nie zależy od Blazora ani Windows Forms.

- [ ] **WIN-002** Szkielet projektu WinForms i CI na Windows — M3 — po: WIN-001
  Zrób: `src/BlokLab.WinForms` (WinExe, net10.0-windows, `UseWindowsForms`, referencje do Engine, Algebra, Editing), `tests/BlokLab.WinForms.Tests` (xUnit, net10.0-windows), napisy interfejsu tylko w `src/BlokLab.WinForms/Ui.cs`, dopisz do `BlokLab.slnx`. W `.github/workflows/ci.yml` dodaj zadanie na `windows-latest` (build i testy tych dwóch projektów); zadanie na Linuksie ma nadal działać (`EnableWindowsTargeting` albo wyłączenie projektów Windows z tamtego builda). Dopisz do AGENTS.md §4 wyjątek: kod UI Windows Forms tylko w `BlokLab.WinForms`.
  Gotowe, gdy: `dotnet build` bez ostrzeżeń na Windows i na Linuksie, CI zielone w obu zadaniach, puste okno z tytułem „BlokLab” się uruchamia.
  Sprawdź: `dotnet run --project src/BlokLab.WinForms` otwiera okno.

- [ ] **WIN-003** Renderer wzorów w GDI+ — M3 — po: WIN-002, ALG-022
  Zrób: `MathNodeRenderer` rysuje `MathNode` w `Graphics`: ułamki z kreską, indeksy dolne (G₁), nawiasy, potęgi, znaki; osobno pomiar (rozmiar) i rysowanie; skalowanie czcionki. Część czysta (układ „pudełek” wzoru) w `BlokLab.Editing` albo `Engine`, żeby dała się testować bez okna.
  Gotowe, gdy: testy pudełek (szerokość, wysokość, linia bazowa dla ułamka i indeksu); Sprawdź: okno testowe pokazuje wzór `G1G2/(1+G1G2H1)` czytelnie.

- [ ] **WIN-004** Okno główne i menu — M3 — po: WIN-002
  Zrób: układ z docs/UX.md §1 (paleta po lewej, płótno pośrodku, rozwiązanie po prawej, pasek stanu) na `SplitContainer`ach, menu Plik/Edycja/Widok/Pomoc, pasek narzędzi, ikony z podpisami.
  Gotowe, gdy: okno zmienia rozmiar bez błędów układu, napisy z `Ui.cs`; Sprawdź: układ okna.

- [ ] **WIN-005** Płótno: rysowanie schematu — M3 — po: WIN-003, WIN-004, LAY-005, MOD-006
  Zrób: kontrolka `DiagramCanvas` (podwójne buforowanie, `OnPaint`): siatka, bloki z wzorem, sumatory ze znakami, rozgałęzienia, przewody z `WireRouter`, strzałki, wejście i wyjście; powiększanie i przesuwanie widoku. Pozycje i trasy z `Engine.Diagrams.Layout`, bez własnej geometrii.
  Gotowe, gdy: przykłady z `examples/` rysują się czytelnie; testy transformacji współrzędnych (ekran ↔ siatka); Sprawdź: otwarcie przykładu z menu.

- [ ] **WIN-006** Paleta i wstawianie elementów — M3 — po: WIN-005, EDI-005
  Zrób: paleta z podpisanymi ikonami (blok, sumator, rozgałęzienie, wejście, wyjście), wstawianie klikiem i przeciągnięciem z „duchem” elementu, przyciąganie do siatki, nazwy automatyczne.
  Gotowe, gdy: testy wstawiania przez `Editing`; Sprawdź: zbudowanie toru z pięciu elementów.

- [ ] **WIN-007** Mysz: zaznaczanie, przesuwanie, łączenie — M3 — po: WIN-006, EDI-010
  Zrób: zaznaczanie (klik, ramka), przesuwanie, łączenie portów przeciąganiem, rozgałęzienie z przewodu, usuwanie; kursory zależne od narzędzia.
  Gotowe, gdy: testy wyszukiwania elementu pod kursorem (hit-testing); Sprawdź: połączenie dwóch bloków.

- [ ] **WIN-008** Edycja bloków i sumatorów — M3 — po: WIN-007, EDI-014
  Zrób: dwuklik otwiera edycję transmitancji (z walidacją i komunikatem po polsku), edycja znaków sumatora, odwracanie elementu, panel właściwości.
  Gotowe, gdy: testy po stronie `Editing`; Sprawdź: zmiana transmitancji bloku odświeża rysunek.

- [ ] **WIN-009** Skróty klawiszowe, cofnij i schowek — M3 — po: WIN-007, EDI-019, EDI-020
  Zrób: skróty z rejestru `Editing` (te same co w wersji webowej), Ctrl+Z/Y, kopiuj, wklej, duplikuj, nawigacja klawiaturą.
  Gotowe, gdy: testy mapowania klawiszy na polecenia; Sprawdź: zbudowanie toru samymi klawiszami.

- [ ] **WIN-010** Panel rozwiązania: Wynik, Mason, Równania — M3 — po: WIN-003, WIN-008, STP-002, MAS-010, ROW-006, ROW-008
  Zrób: przycisk Rozwiąż, zakładki z `Solution` (tekst ze wzorami z `RichText`, kroki, wynik w postaci kanonicznej), podświetlanie odwołań na schemacie po najechaniu, komunikaty o błędnym schemacie po polsku (docs/UX.md §7).
  Gotowe, gdy: wynik dla każdego przykładu z `examples/` zgodny z `oczekiwane`; Sprawdź: rozwiązanie przykładu Ogaty.

- [ ] **WIN-011** Wersja 0.1 Forms: plik .exe — M3 — po: WIN-009, WIN-010
  Zrób: `dotnet publish` jednoplikowy, samodzielny (self-contained, win-x64), zadanie CI wrzuca go jako artefakt, krótka sekcja w docs/DEV.md i README o uruchomieniu (z podaniem, że wymaga Windows).
  Gotowe, gdy: plik .exe uruchamia się na czystym Windows bez instalowania .NET; Sprawdź: uruchom .exe, narysuj i rozwiąż schemat.

- [ ] **WIN-012** Krok po kroku z rysunkiem po każdym kroku — M4 — po: WIN-011, RED-026, RED-020
  Zrób: zakładka Krok po kroku: karta kroku (nazwa reguły, wzór ogólny → podstawienie → wynik) i miniatura schematu po zmianie (ten sam `DiagramCanvas` w trybie tylko do odczytu).
  Gotowe, gdy: kroki wszystkich przykładów się wyświetlają; Sprawdź: przykład z przeniesieniem węzła.

- [ ] **WIN-013** Odtwarzanie kroków — M4 — po: WIN-012
  Zrób: Poprzedni/Następny/Odtwórz, schemat użytkownika zmienia się na płótnie krok po kroku, powrót do własnego schematu.
  Gotowe, gdy: testy modelu odtwarzania; Sprawdź: odtworzenie rozwiązania.

- [ ] **WIN-014** Sprawdź mój krok w Forms — M5 — po: WIN-013, CHK-005
  Zrób: tryb „Mój krok” i przycisk Sprawdź na płótnie, diagnoza błędu i podpowiedzi z `Checking`.
  Gotowe, gdy: testy po stronie `Editing`; Sprawdź: poprawny i błędny krok.

- [ ] **WIN-015** Liczby i wykresy w GDI+ — M6 — po: WIN-013, NUM-008, NUM-010
  Zrób: zakładka Liczbowo: wartości parametrów, bieguny i zera (mapa), odpowiedź skokowa z miarami, wykresy rysowane w `OnPaint`.
  Gotowe, gdy: testy przeliczania współrzędnych wykresu; Sprawdź: wykres odpowiedzi skokowej dla przykładu.

- [ ] **WIN-016** Zapis i odczyt plików — M7 — po: WIN-011, MOD-010, DSL-007
  Zrób: Plik: Nowy, Otwórz, Zapisz, Zapisz jako (`.json` i `.blok`), autozapis, ostatnio otwierane, pytanie o niezapisane zmiany.
  Gotowe, gdy: testy zapisu i odczytu; Sprawdź: zapis, zamknięcie, otwarcie.

- [ ] **WIN-017** Eksport rysunku i schowek — M7 — po: WIN-005, WIN-016
  Zrób: eksport schematu do PNG i SVG, kopiowanie rysunku i rozwiązania do schowka (do Worda).
  Gotowe, gdy: testy generatora SVG; Sprawdź: wklejenie do Worda.

- [ ] **WIN-018** Druk rozwiązania — M7 — po: WIN-012
  Zrób: podgląd wydruku i druk rozwiązania ze schematami (`PrintDocument`).
  Gotowe, gdy: Sprawdź: podgląd wydruku rozwiązania przykładu.

- [ ] **WIN-019** Wydanie wersji Forms — M7 — po: WIN-016, WIN-017
  Zrób: wydanie na GitHub Releases (archiwum z .exe i przykładami), numer wersji w oknie „O programie”, wpis w CHANGELOG.md.
  Gotowe, gdy: Sprawdź: pobranie wydania i uruchomienie na czystym Windows.
