# EDI — Edytor schematów

Cel: schemat z zadania przepisany szybciej niż w Simulinku: paleta z podpisami, łączenie przeciąganiem, szybki łańcuch klawiszami, przewody prowadzone same.
Dokumenty: docs/UX.md §1–3 i §7–8 (źródło prawdy dla interakcji), docs/ARCHITECTURE.md §7.
Projekt: `src/BlokLab.Web` (`Components/Canvas`, `Components/Editor`). Logika interakcji w czystym C# (testowalna), komponenty tylko wyświetlają.

- [x] **EDI-001** Płótno SVG — M3 — po: WEB-014, LAY-007
  Zrób: `DiagramCanvas`: `<svg>` z viewBox, siatka, przybliżanie kółkiem wokół kursora (25–400%), przesuwanie widoku środkowym przyciskiem albo spacją z przeciąganiem; konwersja ekran ↔ siatka w czystym C#.
  Gotowe, gdy: testy konwersji współrzędnych. Sprawdź: płynne przybliżanie i przesuwanie.

- [x] **EDI-002** Rysowanie elementów — M3 — po: EDI-001, LAY-001, ALG-027
  Zrób: komponenty: blok (prostokąt + wzór MathML w `foreignObject`; gdy blok ma wartość, nazwa nad blokiem), sumator (kółko i znaki przy wejściach), rozgałęzienie (kropka), wejście i wyjście (strzałka z nazwą); orientacja.
  Gotowe, gdy: testy bUnit znaczników. Sprawdź: schemat przykładu 07 zbudowany w kodzie testowym wygląda jak w docs/UX.md §1.

- [x] **EDI-003** Rysowanie przewodów — M3 — po: EDI-002, LAY-005
  Zrób: przewody z `WireRouter`, groty przy wejściach, kropki rozgałęzień; warstwa przewodów pod elementami.
  Gotowe, gdy: testy bUnit. Sprawdź: sprzężenia idą pod torem głównym, nie przecinają bloków.

- [x] **EDI-004** Paleta — M3 — po: EDI-002, WEB-004
  Zrób: paleta z ikonami SVG, podpisem i literą skrótu (docs/UX.md §1), podpowiedzi po najechaniu; wybrane narzędzie w `EditorState`.
  Gotowe, gdy: test bUnit. Sprawdź: każda ikona ma podpis.

- [x] **EDI-005** Wstawianie elementów — M3 — po: EDI-004, MOD-007
  Zrób: klik w paletę → podgląd elementu pod kursorem (przyciągany do siatki) → klik na płótnie wstawia; przeciągnięcie z palety i upuszczenie; Esc anuluje; nazwy z `Naming`.
  Gotowe, gdy: testy logiki wstawiania. Sprawdź: wstaw U, S, G, Y.

- [x] **EDI-006** Zaznaczanie — M3 — po: EDI-002
  Zrób: klik, Shift+klik, prostokąt zaznaczenia na pustym płótnie, Esc; wyraźny styl zaznaczenia.
  Gotowe, gdy: testy logiki zaznaczania.

- [x] **EDI-007** Przesuwanie — M3 — po: EDI-006, EDI-003
  Zrób: przeciąganie zaznaczonych elementów z przyciąganiem do siatki, przewody przeliczane na żywo, jedno przeciągnięcie = jeden wpis cofania.
  Gotowe, gdy: testy logiki. Sprawdź: przewody podążają za elementem.

- [x] **EDI-008** Usuwanie — M3 — po: EDI-006
  Zrób: Delete/Backspace usuwa zaznaczone elementy z ich przewodami (rozgałęzienie z jednym wyjściem po usunięciu znika samo).
  Gotowe, gdy: testy.

- [x] **EDI-009** Cofnij i ponów — M3 — po: EDI-007, WEB-010
  Zrób: przyciski w pasku górnym i skróty Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z; podpowiedź z opisem operacji („Cofnij: przesunięcie G1”).
  Gotowe, gdy: testy. Sprawdź: 10 operacji w przód i w tył.

- [x] **EDI-010** Łączenie portów — M3 — po: EDI-003
  Zrób: przeciąganie od portu wyjściowego (przewód „gumka”), podświetlenie poprawnych celów, upuszczenie tworzy połączenie; przeciąganie od wolnego wejścia działa w drugą stronę; złe cele z podpowiedzią.
  Gotowe, gdy: testy logiki. Sprawdź: połącz U → S1 → G1 → Y.

- [x] **EDI-011** Szybkie menu po upuszczeniu przewodu — M3 — po: EDI-010
  Zrób: przewód upuszczony w pustym miejscu otwiera menu „Blok / Sumator / Wyjście”; wybór tworzy element w tym miejscu, już połączony.
  Gotowe, gdy: testy. Sprawdź: zbuduj tor bez używania palety.

- [x] **EDI-012** Rozgałęzienie z przewodu — M3 — po: EDI-010, LAY-005
  Zrób: przeciąganie zaczęte na istniejącym przewodzie wstawia węzeł zaczepowy w tym punkcie (dzieli przewód) i prowadzi nowy przewód do celu (albo szybkie menu).
  Gotowe, gdy: testy. Sprawdź: zrób sprzężenie z wyjścia Y do sumatora.

- [x] **EDI-013** Edycja bloku — M3 — po: EDI-002, MOD-008
  Zrób: dwuklik albo Enter → pole „nazwa = wartość” przy bloku, podgląd wzoru na żywo, błędy parsera z miejscem; Enter zatwierdza, Esc anuluje; sama nazwa = blok symboliczny.
  Gotowe, gdy: testy logiki. Sprawdź: wpisz `G1 = 10/(s+1)` i błędne `G2 = 1/(s+`.

- [x] **EDI-014** Edycja sumatora — M3 — po: EDI-002
  Zrób: klik w znak przełącza +/−; w panelu: liczba wejść 2–4 (usunięcie wejścia z przewodem pyta o zgodę), strona wejścia.
  Gotowe, gdy: testy. Sprawdź: zmień znak i liczbę wejść.

- [x] **EDI-015** Odwracanie elementu — M3 — po: EDI-007
  Zrób: Ctrl+I odwraca blok lub sumator (kierunek przepływu), porty i przewody się dostosowują.
  Gotowe, gdy: testy geometrii po odwróceniu.

- [x] **EDI-016** Panel właściwości — M3 — po: EDI-013, EDI-014
  Zrób: pasek dolny pokazuje pola zaznaczonego elementu (nazwa, wartość, orientacja, znaki), edycja z walidacją, zmiany jako wpisy cofania.
  Gotowe, gdy: test bUnit.

- [x] **EDI-017** Szybki łańcuch — M3 — po: EDI-010, WEB-010
  Zrób: zaznaczony element + `G` / `S` / `Y` → nowy element 8 kratek w prawo (orientacja jak poprzedni), połączony i zaznaczony; bez zaznaczenia: element w miejscu kursora; `U` wstawia wejście; jeden wpis cofania.
  Gotowe, gdy: test logiki: `U, S, G, G, Y` daje połączony tor. Sprawdź: tor w 5 klawiszach.

- [x] **EDI-018** Szybkie sprzężenie — M3 — po: EDI-017, EDI-012
  Zrób: zaznacz sygnał (przewód lub kropkę) i sumator → `H`: rozgałęzienie (jeśli trzeba), blok `H…` odwrócony pod torem, nowe wejście sumatora `−` od dołu.
  Gotowe, gdy: test logiki. Sprawdź: przykład 01 w mniej niż 10 klawiszach i kliknięciach (opisz sekwencję w odpowiedzi).

- [x] **EDI-019** Kopiuj, wklej, duplikuj — M3 — po: EDI-008, DSL-006, WEB-009
  Zrób: Ctrl+C / Ctrl+V / Ctrl+D dla zaznaczonego fragmentu (z przewodami wewnątrz), wklejanie z przesunięciem, nowe nazwy; do schowka systemowego trafia BlokScript.
  Gotowe, gdy: testy logiki. Sprawdź: zduplikuj pętlę.

- [x] **EDI-020** Klawiatura: przesuwanie i nawigacja — M3 — po: EDI-007
  Zrób: strzałki przesuwają zaznaczenie o 1 kratkę, Shift+strzałki o 5; Tab przechodzi między elementami.
  Gotowe, gdy: testy.

- [x] **EDI-021** Dopasuj widok i przybliżanie — M3 — po: EDI-001, LAY-007
  Zrób: Ctrl+0 dopasowuje widok do schematu, Ctrl++ / Ctrl+− przybliża, przyciski na płótnie.
  Gotowe, gdy: Sprawdź: duży przykład mieści się po Ctrl+0.

- [x] **EDI-022** Walidacja na płótnie — M3 — po: EDI-003, MOD-006
  Zrób: niepodłączone porty pulsują na czerwono, lista problemów w pasku dolnym, klik w problem zaznacza element; „Rozwiąż” nieaktywne przy błędach (z podpowiedzią dlaczego).
  Gotowe, gdy: test bUnit. Sprawdź: usuń przewód i zobacz komunikat.

- [x] **EDI-023** Widok tekstowy (BlokScript) — M3 — po: EDI-022, DSL-007, LAY-006
  Zrób: panel z tekstem (Ctrl+E): rysunek → tekst na żywo; tekst → rysunek po 500 ms bez pisania (pozycje elementów o tych samych nazwach zachowane, nowe układane auto-układem); błędy parsera z numerami linii.
  Gotowe, gdy: testy synchronizacji. Sprawdź: dopisz w tekście `P1 -> H2 -> -S1` i zobacz nowe sprzężenie.

- [x] **EDI-024** Pomoc skrótów — M3 — po: WEB-010
  Zrób: `?` otwiera okno z listą skrótów (z rejestru `Shortcuts`, pogrupowane jak w docs/UX.md §2).
  Gotowe, gdy: test bUnit.

- [x] **EDI-025** Pusty stan i pierwsze kroki — M3 — po: EDI-004, WEB-013
  Zrób: pusta kanwa pokazuje wskazówkę z docs/UX.md §6 i przycisk „Otwórz przykład”; wskazówka znika po wstawieniu elementu.
  Gotowe, gdy: test bUnit.

- [x] **EDI-026** Wydajność płótna — M3 — po: EDI-007
  Zrób: pomiar (licznik klatek w trybie Debug); `@key`, `ShouldRender`, osobna warstwa przewodów, przeliczanie tylko dotkniętych przewodów, ograniczenie zdarzeń ruchu wskaźnika do jednego na klatkę.
  Gotowe, gdy: przeciąganie przy 40 elementach bez widocznych zacięć (opisz pomiar w odpowiedzi).

- [x] **EDI-027** Menu kontekstowe — M3 — po: EDI-016
  Zrób: prawy przycisk: Usuń, Odwróć, Duplikuj, Edytuj, Dodaj wejście sumatora; z klawiatury: klawisz menu.
  Gotowe, gdy: test bUnit.

- [x] **EDI-028** Przewody: zaznaczanie i usuwanie — M3 — po: EDI-008
  Zrób: klik w przewód zaznacza go (szerszy niewidoczny obszar trafienia), Delete usuwa.
  Gotowe, gdy: testy.

- [x] **EDI-029** Uporządkuj schemat — M3 — po: LAY-006, EDI-009
  Zrób: przycisk „Uporządkuj” uruchamia auto-układ, jedna operacja cofania.
  Gotowe, gdy: Sprawdź: bałagan z rozrzuconymi elementami zamienia się w czytelny schemat.

- [!] **EDI-030** Obsługa dotyku — M7 — po: EDI-007
  Blokada: krok da się sprawdzić tylko na tablecie lub w emulacji dotyku w przeglądarce (wymaga użytkownika); bez tego zmiany w obsłudze wskaźnika płótna (DiagramCanvas.razor) mogłyby zepsuć mysz. Potrzeba: urządzenia z ekranem dotykowym albo zgody na zrobienie kroku bez sprawdzenia.
  Zrób: przesuwanie i szczypanie, stuknięcie = umieść, przytrzymanie = menu kontekstowe.
  Gotowe, gdy: Sprawdź: na tablecie lub w emulacji dotyku.

- [ ] **EDI-031** Linie pomocnicze przy przeciąganiu — M7 — po: EDI-007
  Zrób: wyrównanie środków z sąsiednimi elementami w poziomie i pionie z widoczną linią pomocniczą.
  Gotowe, gdy: testy logiki przyciągania.

- [ ] **EDI-032** Styl sumatora z polskich podręczników — M7 — po: WEB-017, EDI-002
  Zrób: ustawienie „zaczernione pole” rysuje sumator jako koło podzielone na ćwiartki z zaczernionym polem przy wejściu ujemnym.
  Gotowe, gdy: test bUnit obu stylów.

- [ ] **EDI-033** Etykiety sygnałów — M7 — po: EDI-028, LAY-010
  Zrób: nazwa sygnału na przewodzie (np. `E`), edycja dwuklikiem; etykiety używane w metodzie równań (ROW-001).
  Gotowe, gdy: testy.

- [ ] **EDI-034** Dostępność edytora — M7 — po: EDI-023, QA-006
  Zrób: etykiety ARIA, widoczny fokus, obsługa całego edytora z klawiatury, opis schematu dla czytnika ekranu (lista elementów i połączeń).
  Gotowe, gdy: audyt axe (QA-006) bez błędów krytycznych w edytorze.

- [ ] **EDI-035** Ręczne prowadzenie przewodów — M7 — po: LAY-011, EDI-028
  Zrób: przeciąganie odcinka przewodu zmienia jego przebieg (punkty pośrednie), dwuklik przywraca trasę automatyczną.
  Gotowe, gdy: testy logiki.

- [x] **EDI-036** Rozmiar elementu (prawy przycisk) — M3 — po: EDI-027, MOD-010
  Zrób: opcja „Rozmiar” w menu kontekstowym bloku (Mały / Normalny / Duży) w stronie i w Windows Forms; rozmiar jest polem modelu (ElementGeometry, trasowanie, JSON, BlokScript, kopiowanie), domyślnie Normalny; wymiary parzyste, żeby porty leżały na kropkach.
  Gotowe, gdy: rozmiar przeżywa zapis i odczyt oraz kopiuj/wklej; przewody dochodzą do portów po zmianie rozmiaru; testy w Engine, Editing, Web i WinForms. (Dopisane na prośbę użytkownika 2026-12-10.)
