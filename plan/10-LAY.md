# LAY — Układ i trasowanie

Cel: elementy i przewody rozmieszczone czytelnie (jak w zeszycie): przewody prostopadłe, sprzężenia pod torem głównym, auto-układ dla tekstu i zdjęć, porządek po przekształceniach.
Dokumenty: docs/ARCHITECTURE.md §6, docs/UX.md §3.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Diagrams.Layout`), czyste C# z testami.

- [x] **LAY-001** Geometria elementów i portów — M3 — po: MOD-002
  Zrób: `ElementGeometry`: rozmiary (docs/ARCHITECTURE.md §6), położenie portów zależnie od orientacji i strony wejścia sumatora, prostokąt otaczający, środek.
  Gotowe, gdy: testy dla każdej orientacji i każdego rodzaju elementu.

- [x] **LAY-002** Trasowanie przewodów: przypadki podstawowe — M3 — po: LAY-001
  Zrób: `WireRouter.Route(diagram, wire)` → punkty (tylko odcinki poziome i pionowe, na siatce): prosto, „Z” (poziomo-pionowo-poziomo), wejście sumatora od dołu lub góry, sprzężenie „U” (w prawo, w dół do toru, w lewo, w górę do portu).
  Gotowe, gdy: testy geometrii dla 8 typowych układów.

- [!] **LAY-003** Tory sprzężeń bez nakładania — M3 — po: LAY-002
  Blokada: test wymaga AutoLayout z LAY-006, który zależy od LAY-003; potrzebne jest rozdzielenie kroków albo nowe kryterium testu bez cyklicznej zależności.
  Zrób: przydział poziomów torów pod i nad torem głównym tak, by przewody nie leżały na sobie (pętla wewnętrzna bliżej toru głównego), deterministycznie.
  Gotowe, gdy: dla przykładów 03 i 07 (po auto-układzie) żadne dwa odcinki przewodów się nie pokrywają (test).

- [ ] **LAY-004** Omijanie elementów — M3 — po: LAY-003
  Zrób: gdy trasa przecina inny element, wybierz inny poziom toru albo objazd; limit prób; zawsze zwracaj jakąś trasę.
  Gotowe, gdy: testy z przeszkodami.

- [x] **LAY-005** Rozgałęzienia na przewodach — M3 — po: LAY-002
  Zrób: położenie kropki rozgałęzienia, wspólny odcinek do kropki, wyznaczanie punktu na przewodzie najbliższego kursorowi (dla EDI-012).
  Gotowe, gdy: testy.

- [ ] **LAY-006** Auto-układ — M3 — po: LAY-003, MOD-004
  Zrób: `AutoLayout.Arrange(diagram)`: tor główny (najdłuższa ścieżka wejście → wyjście po usunięciu krawędzi zwrotnych z DFS) w jednym rzędzie, równe odstępy; sprzężenia w rzędach poniżej (bloki odwrócone, wejścia sumatorów od dołu); ścieżki równoległe i zakłócenia powyżej; kilka wyjść; deterministycznie.
  Gotowe, gdy: przykłady 01–15 bez nakładania elementów; pozycje dla 03 i 07 zgodne z zatwierdzonym plikiem.

- [x] **LAY-007** Ramka i dopasowanie widoku — M3 — po: LAY-001
  Zrób: `Bounds(diagram)` (z przewodami), skala i przesunięcie dla „dopasuj do ekranu” i miniatur.
  Gotowe, gdy: testy.

- [ ] **LAY-008** Porządkowanie po zmianie — M4 — po: LAY-006
  Zrób: `Tidy.Resolve(diagram)`: usuń nakładanie elementów minimalnymi przesunięciami, zachowaj względny układ.
  Gotowe, gdy: testy z nachodzącymi elementami.

- [ ] **LAY-009** Rozmieszczanie wyników przekształceń — M4 — po: LAY-008
  Zrób: zasady z docs/ARCHITECTURE.md §6: nowy blok w miejscu pierwszego zastąpionego elementu, blok kompensujący w połowie odgałęzienia, przeniesiony sumator obok bloku; potem `Tidy`.
  Gotowe, gdy: testy dla każdej reguły przekształceń (wywołanie z RED-020).

- [ ] **LAY-010** Etykiety przewodów — M7 — po: LAY-002
  Zrób: położenie etykiety sygnału (np. `E`, `X1`) na najdłuższym poziomym odcinku, bez kolizji z elementami.
  Gotowe, gdy: testy.

- [ ] **LAY-011** Ręczne prowadzenie przewodów — M7 — po: LAY-004
  Zrób: punkty pośrednie ustawione przez użytkownika są zachowywane; po przesunięciu końców trasa przeliczana z ich zachowaniem.
  Gotowe, gdy: testy.
- [x] **LAY-012** Trasy sprzężeń z odwróconych bloków — M3 — po: LAY-002
  Zrób: WireRouter.Route ma prowadzić przewód wychodzący z bloku odwróconego od właściwego portu, bez trasy przez bryłę źródła.
  Gotowe, gdy: test dla ścieżki P1 → H1 (odwrócony) → S1 potwierdza wyjście od lewej strony bloku i brak przecięcia jego geometrii.
