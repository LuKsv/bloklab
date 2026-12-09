# CHK — Sprawdź mój krok

Cel: student sam przekształca schemat, a program mówi, czy krok jest poprawny, a jeśli nie, gdzie jest błąd i co poprawić. To odróżnia BlokLab od „dawania gotowców”.
Dokumenty: docs/MATH.md §3 (test sygnałów), §10 (typowe błędy), docs/UX.md §5.

- [x] **CHK-001** Porównanie dwóch schematów — M5 — po: MAS-008, ALG-016
  Zrób: `EquivalenceChecker.Compare(a, b)`: dla par wejście/wyjście o tych samych nazwach: równoważne albo nie (z obiema transmitancjami); wejścia i wyjścia tylko w jednym schemacie jako informacja.
  Gotowe, gdy: testy na parach poprawnych i błędnych.

- [x] **CHK-002** Test sygnałów — M5 — po: CHK-001
  Zrób: dla elementów obecnych w obu wersjach (to samo Id) porównaj transmitancję od każdego wejścia do sygnału na wyjściu elementu; lista zmienionych sygnałów i „pierwszy” zmieniony wzdłuż przepływu.
  Gotowe, gdy: przesunięte odgałęzienie bez kompensacji wskazuje właściwy sygnał.

- [x] **CHK-003** Diagnoza typowych błędów — M5 — po: CHK-002, RED-014
  Zrób: rozpoznaj operację (różnica schematów: przesunięte odgałęzienie lub wejście sumatora względem bloku, połączone bloki, zamienione sumatory) i sprawdź warianty poprawki (brak kompensacji, `G` zamiast `1/G`, zły znak); jeśli któryś przywraca równoważność, podaj go jako podpowiedź (docs/MATH.md §10).
  Gotowe, gdy: testy dla każdego błędu z docs/MATH.md §10 (1–3).

- [x] **CHK-004** Wersje dokumentu — M5 — po: WEB-008, MOD-010
  Zrób: `Document` z listą wersji (Zadanie, Krok 1, …), aktywna wersja w `EditorState`, cofanie w obrębie wersji; wersje w zapisie JSON (pole opcjonalne, stare pliki dalej się wczytują).
  Gotowe, gdy: testy stanu i zapisu.

- [x] **CHK-005** Interfejs: Mój krok i Sprawdź — M5 — po: CHK-004, CHK-003, SOL-006
  Zrób: zakładki wersji nad płótnem, przycisk „Mój krok” (kopia bieżącej wersji), „Sprawdź” (porównanie z poprzednią wersją): ✓ albo ✗ z podświetleniem pierwszego zmienionego sygnału i podpowiedzią.
  Gotowe, gdy: test bUnit. Sprawdź: w przykładzie 11 przenieś odgałęzienie bez bloku `1/G3` i zobacz podpowiedź.

- [x] **CHK-006** Sprawdzenie odpowiedzi końcowej — M5 — po: CHK-001, ALG-019
  Zrób: pole „Moja odpowiedź: Y/U = …”: każda równoważna postać jest dobra; przy błędzie osobne porównanie liczników i mianowników (Δ) i wskazówka (np. brak iloczynu pętli niestykających się).
  Gotowe, gdy: testy dla poprawnej odpowiedzi w innej postaci i dla 3 typowych błędów.

- [ ] **CHK-007** Podpowiedzi stopniowane — M5 — po: RED-019, SOL-014
  Zrób: przycisk „Podpowiedź”: poziom 1 nazwa reguły, poziom 2 elementy, poziom 3 cały krok (z RED).
  Gotowe, gdy: test bUnit.

- [ ] **CHK-008** Scenariusze testowe — M5 — po: CHK-003
  Zrób: 20 scenariuszy (dobre i złe kroki w przykładach 03, 07, 11) z oczekiwanymi diagnozami.
  Gotowe, gdy: wszystkie przechodzą.
