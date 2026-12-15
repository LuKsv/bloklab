# ELE — Układy elektryczne: edytor i dział w Forms

Cel: schemat elektryczny rysuje się szybko i czytelnie (jak schematy blokowe: podpisane ikony, skróty, przewody prowadzone same, zasady D20/D22), a rozwiązanie pokazuje rysunek przy każdym kroku: obwód przed przełączeniem, w chwili 0⁺, schemat operatorowy, wyróżnione oczko lub węzeł.
Kod: `BlokLab.Editing` (stan edytora obwodu, bez interfejsu) i `BlokLab.WinForms` (okno, płótno). Dokumenty: docs/CIRCUITS.md, docs/UX.md, docs/STYL.md.

- [ ] **ELE-001** Symbole elementów elektrycznych — M15 — po: ELM-003
  Zrób: `CircuitSymbols` rysowane w GDI+ (i w PDF): rezystor (prostokąt), cewka (łuki), kondensator, źródło napięcia (okrąg ze strzałką), źródło prądu (okrąg z podwójną strzałką), źródła sterowane (romb), łącznik z oznaczeniem t = 0 i kierunkiem, masa, wzmacniacz operacyjny, punkt pomiaru; wersje pozioma/pionowa, jasny/ciemny/wysoki kontrast.
  Gotowe, gdy: testy (wymiary, zaczepy na siatce) i migawki symboli zatwierdzone przez użytkownika.

- [ ] **ELE-002** Okno działu `ElectricalForm` — M15 — po: ELE-001, LDZ-002
  Zrób: okno dziedziczące po `SectionShell` (projektant): paleta elementów po lewej, płótno, panel rozwiązania; karta „Układy elektryczne” na ekranie startowym otwiera okno.
  Gotowe, gdy: testy (karta otwiera okno, nazwy dostępności). Sprawdź: pusty dział.

- [ ] **ELE-003** Stan edytora obwodu — M15 — po: ELE-002
  Zrób: `CircuitEditorState` w `BlokLab.Editing`: wstawianie, przesuwanie, obracanie (R / Ctrl+R), odbicie, usuwanie, zaznaczanie prostokątem, kopiuj/wklej, cofnij/ponów (historia niezmiennych modeli), zdarzenie zmian.
  Gotowe, gdy: testy każdej operacji i historii.

- [ ] **ELE-004** Płótno obwodu — M15 — po: ELE-003
  Zrób: `CircuitCanvas` (własna kontrolka, `OnPaint`): siatka, symbole, przeciąganie z palety, przyciąganie zaczepów, powiększanie i przesuwanie widoku (jak `DiagramCanvas`), podświetlenie elementu pod kursorem.
  Gotowe, gdy: testy (trafianie w elementy i zaczepy, przeliczenie współrzędnych przy powiększeniu). Sprawdź: narysuj obwód RC.

- [ ] **ELE-005** Przewody i węzły — M15 — po: ELE-004
  Zrób: przewód ciągnięty z zaczepu, prowadzony ortogonalnie, kropka węzła tam, gdzie łączą się ≥ 3 przewody, brak kropki przy skrzyżowaniu bez połączenia; zasady D20 i D22: przewód nie leży na przewodzie ani nie przechodzi przez symbol, skrzyżowania tylko pod kątem prostym; test w stylu `StepWireOverlapTests` dla wszystkich obwodów wzorcowych.
  Gotowe, gdy: testy (węzły z grafu zgodne z rysunkiem, brak nakładania przewodów).

- [ ] **ELE-006** Etykiety i wartości — M15 — po: ELE-005, ELM-006
  Zrób: nazwa i wartość przy symbolu (R1 = 10 Ω), edycja w miejscu (dwuklik lub F2), automatyczna numeracja (R1, R2…), etykiety nie nachodzą na przewody i symbole (przesunięcie automatyczne).
  Gotowe, gdy: testy (numeracja, kolizje etykiet).

- [ ] **ELE-007** Panel właściwości elementu — M15 — po: ELE-006
  Zrób: typ źródła (stałe, skok, sinus, f(t) w zapisie z LWE), wartość z jednostką, warunek początkowy (i_L(0), u_C(0)), chwila i kierunek przełączenia łącznika, wartość symboliczna lub liczbowa; zmiany od razu na schemacie.
  Gotowe, gdy: testy (każda właściwość zmienia model).

- [ ] **ELE-008** Szybkie rysowanie — M15 — po: ELE-005
  Zrób: skróty: R, L, C, V (źródło napięcia), I (prądu), S (łącznik), G (masa), W (przewód), Spacja obraca element trzymany myszą; paleta z podpisanymi ikonami i skrótami; wstawianie elementu „w przewód” (rozcina przewód).
  Gotowe, gdy: testy skrótów i wstawiania w przewód.

- [ ] **ELE-009** Strzałki napięć i prądów — M15 — po: ELE-006
  Zrób: domyślne zwroty (odbiornikowe), rysowanie strzałek u i i przy elementach, zmiana zwrotu kliknięciem; zwroty trafiają do modelu i do równań.
  Gotowe, gdy: testy (zmiana zwrotu zmienia znak wyniku).

- [ ] **ELE-010** Szukane wielkości — M15 — po: ELE-009
  Zrób: zaznaczenie „szukane”: u_C(t), i_L(t), prąd gałęzi, napięcie między węzłami, transmitancja U₂/U₁ (dwa punkty pomiaru); lista szukanych w panelu; rozwiązanie liczy tylko je (i pośrednie).
  Gotowe, gdy: testy (wybór szukanych zmienia wynik).

- [ ] **ELE-011** Widok tekstowy obwodu — M15 — po: ELE-003, ELM-005
  Zrób: panel z zapisem `.obw` zsynchronizowanym z rysunkiem w obie strony (Ctrl+E), błędy zapisu po polsku w panelu.
  Gotowe, gdy: testy synchronizacji (rysunek → tekst → rysunek).

- [ ] **ELE-012** Automatyczny układ obwodu z tekstu — M15 — po: ELE-011, ELE-005
  Zrób: `CircuitLayout`: źródło po lewej, masa na dole, gałęzie poprzeczne pionowo, drabinka i mostek rozpoznawane; spełnia D20/D22; używany po wklejeniu tekstu, po rozpoznaniu zdjęcia i dla rysunków w krokach.
  Gotowe, gdy: testy (wszystkie wzorce ELM-026 bez nakładania przewodów i symboli).

- [ ] **ELE-013** Rozwiązanie z rysunkami w krokach — M15 — po: ELE-012, ELM-024
  Zrób: „Rozwiąż” (Ctrl+Enter): kroki z ELM-024, przy krokach zmieniających obwód rysunek generowany (obwód dla t < 0 z cewką jako zwarciem, schemat operatorowy ze źródłami wewnętrznymi, podobwód superpozycji, schemat zastępczy Thevenina); wyróżnione oczko lub węzeł kolorem; wzory jak w dziale Laplace’a (`LaplaceStepCard`).
  Gotowe, gdy: testy (każdy krok z rysunkiem ma poprawny obwód, D20/D22 zachowane). Sprawdź: przełączenie w obwodzie RLC.

- [ ] **ELE-014** Wykresy przebiegów — M15 — po: ELE-013
  Zrób: zakładka „Wykres”: i(t), u(t) szukanych, analitycznie i z symulacji, oznaczenie t = 0, τ i wartości ustalonej; kilka przebiegów na jednym wykresie z legendą.
  Gotowe, gdy: testy (zakres, zgodność punktów).

- [ ] **ELE-015** Przykłady, zapis, ostatnio otwierane — M15 — po: ELE-013, ELM-026
  Zrób: Plik → Przykłady (grupy z ELM-026), Nowy / Otwórz / Zapisz (`.obw` z położeniem elementów), autozapis, pytanie o niezapisane zmiany.
  Gotowe, gdy: testy round-trip z położeniem i otwierania każdego przykładu.

- [ ] **ELE-016** PDF z rozwiązaniem obwodu — M15 — po: ELE-015, LDZ-018
  Zrób: PDF jak w dziale Laplace’a: treść z rysunkiem obwodu, kroki z rysunkami, wynik, wykres; kopiowanie i druk.
  Gotowe, gdy: testy (sekcje, rysunki, liczba stron). Sprawdź: PDF obwodu RLC.

- [ ] **ELE-017** Ćwiczenia, sprawdź mój krok i wynik — M15 — po: ELE-013, ELM-025
  Zrób: generator obwodów (RC, RL, RLC z łącznikiem, „ładne” wartości), pole na wynik studenta i wyniki pośrednie (i_L(0⁺), schemat operatorowy w zapisie tekstowym, I(s)), diagnoza z ELM-025, podpowiedzi.
  Gotowe, gdy: testy (równoważne wyniki uznane, wstrzyknięte błędy rozpoznane).

- [ ] **ELE-018** Zdjęcie schematu elektrycznego → obwód (AI) — M15 — po: ELE-012, WIN-046
  Zrób: polecenie dla modelu z przykładami w zapisie `.obw`, wynik przez `CircuitLayout` na płótno, niepewne elementy wyróżnione do poprawienia; atrapa AI w testach.
  Gotowe, gdy: test na atrapie (rozpoznany obwód na płótnie, błędy po polsku). Sprawdź: zdjęcie zadania z obwodem.

- [ ] **ELE-019** Wygląd, dostępność, migawki — M15 — po: ELE-013
  Zrób: motywy, wysoki kontrast, DPI, klawiatura (przechodzenie po elementach Tab, przesuwanie strzałkami), czytnik ekranu (opis obwodu słowami: „R1 między węzłami 1 i 2…”); migawki okna z rozwiązanym obwodem.
  Gotowe, gdy: testy i wzorce migawek zatwierdzone przez użytkownika.

- [ ] **ELE-020** Wydajność płótna — M15 — po: ELE-012
  Zrób: obwód 60 elementów: przeciąganie płynne (rysowanie < 8 ms), układ automatyczny < 200 ms.
  Gotowe, gdy: testy czasu.

- [ ] **ELE-021** Dokumentacja działu — M15 — po: ELE-016
  Zrób: docs/UX.md §13 „Dział Układy elektryczne” (makieta, skróty, interakcje), docs/OOP.md (hierarchia `CircuitElement`, `CircuitCanvas`, `ElectricalForm`), docs/GLOSSARY.md (pojęcia obwodów).
  Gotowe, gdy: test istnienia wskazanych klas.

- [ ] **ELE-022** Przegląd działu z użytkownikiem (wymaga użytkownika) — M15 — po: ELE-016, ELE-017
  Zrób: użytkownik rozwiązuje swoje zadania z obwodów (najlepiej z rozwiązaniami odręcznymi jak w dziale Laplace’a, do uzupełnienia docs/STYL.md); uwagi do plan/INBOX.md i nowe kroki.
  Gotowe, gdy: uwagi zapisane w plan/INBOX.md.
