# MAS — Graf przepływu sygnałów i wzór Masona

Cel: dokładna transmitancja dowolnego schematu wzorem Masona, z opisem krok po kroku.
Dokumenty: docs/MATH.md §4 i §6, docs/ARCHITECTURE.md §5.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Diagrams.SignalFlow`).

- [x] **MAS-001** Struktura grafu przepływu sygnałów — M2 — po: MOD-004, ALG-005
  Zrób: niezmienny `SignalFlowGraph`: węzły (Id, nazwa, rodzaj: źródło / wewnętrzny / ujście, odwołanie do elementu schematu), gałęzie (od, do, wzmocnienie = znak × `Monomial` atomów, czyli nazw bloków), listy sąsiedztwa w stałej kolejności.
  Gotowe, gdy: testy budowy ręcznej.

- [x] **MAS-002** Schemat → graf — M2 — po: MAS-001
  Zrób: `DiagramToGraph.Build(diagram, input, output)` wg docs/MATH.md §4.1 (rozgałęzienie = ten sam węzeł co jego źródło, ujście z gałęzią 1); mapa węzłów i gałęzi na elementy i przewody schematu (do podświetlania).
  Gotowe, gdy: przykład 01: węzły U, S1, G1, H1, ujście; gałęzie U→S1 (1), S1→G1 (G1), G1→H1 (H1), H1→S1 (−1), G1→ujście (1).

- [x] **MAS-003** Ścieżki w przód — M2 — po: MAS-002
  Zrób: przeszukiwanie w głąb ścieżek prostych od źródła do ujścia, stała kolejność, limit (np. 10 000 ścieżek) z czytelnym komunikatem.
  Gotowe, gdy: przykład 10 → 2 ścieżki (G1G2, G3); przykład 15 → 2 ścieżki (G1G2G3, G4).

- [x] **MAS-004** Pętle — M2 — po: MAS-002
  Zrób: algorytm Johnsona (cykle proste), każda pętla dokładnie raz, stała kolejność, limit.
  Gotowe, gdy: przykład 07 → 3 pętle; 04 → 2; pełny graf skierowany na 5 węzłach → 84 cykle.

- [x] **MAS-005** Pętle niestykające się — M2 — po: MAS-004
  Zrób: relacja stykania (wspólny węzeł, maski bitowe), wszystkie zbiory k pętli parami niestykających się (k = 2, 3, …), przeszukiwanie z nawrotami w stałej kolejności.
  Gotowe, gdy: przykład 04 → 1 para; graf z 3 niezależnymi pętlami → 3 pary i 1 trójka.

- [x] **MAS-006** Wyznacznik Δ i Δk — M2 — po: MAS-005, ALG-015
  Zrób: Δ jako wielomian atomów i jako lista wyrazów do wyświetlania (−ΣL, +ΣLiLj…); Δk dla każdej ścieżki (tylko pętle niestykające się ze ścieżką).
  Gotowe, gdy: przykład 15: Δ1 = 1, Δ2 = 1 + G2H1; przykład 04: Δ = 1 + G1H1 + G2H2 + G1G2H1H2.

- [x] **MAS-007** Wzór Masona — M2 — po: MAS-006, MAS-003
  Zrób: `MasonSolver.Solve(diagram, input, output)` → `MasonResult` (Paths, Loops, NonTouching, Delta, DeltaK, Result jako `RationalFunction` atomów), wynik skrócony.
  Gotowe, gdy: wynik zgodny z docs/MATH.md §4.4 dla przykładu 07 (test na schemacie z buildera albo z pliku).

- [x] **MAS-008** Wiele wejść i wyjść, przypadki brzegowe — M2 — po: MAS-007
  Zrób: wszystkie pary wejście → wyjście; brak ścieżki → 0 z wyjaśnieniem; Δ ≡ 0 → wynik „układ osobliwy” z komunikatem; pętla bez bloków; wejście połączone wprost z wyjściem.
  Gotowe, gdy: testy przypadków brzegowych; przykłady 06 i 14 (wszystkie pary).

- [x] **MAS-009** Podstawienie wartości — M2 — po: MAS-007, MOD-008
  Zrób: wynik w atomach → podstawienie wartości bloków i parametrów → funkcja wymierna w `s`; bloki i parametry bez wartości zostają symbolami.
  Gotowe, gdy: liczbowe oczekiwania z przykładów 09, 12, 13 zgodne.

- [x] **MAS-010** Opis rozwiązania metodą Masona — M2 — po: MAS-008, STP-002, ALG-022
  Zrób: `MasonExplainer` → `Solution` z krokami: „Ścieżki w przód” (np. P1 = G1G2G3, droga U → S1 → G1 → …), „Pętle”, „Pętle niestykające się”, „Wyznacznik Δ”, „Δk”, „Wynik” (przed i po podstawieniu wartości); odwołania `Ref` do elementów.
  Gotowe, gdy: zatwierdzone teksty dla przykładów 07 i 15 (pokaż je użytkownikowi).

- [x] **MAS-011** Test własnościowy: Mason = Cramer — M2 — po: MAS-007, ROW-005, EX-005
  Zrób: 500 losowych schematów z generatora (stałe ziarno): wynik Masona równoważny wynikowi Cramera dla każdej pary wejście → wyjście.
  Gotowe, gdy: test przechodzi; przy błędzie wypisuje ziarno i schemat w BlokScript.

- [x] **MAS-012** Wydajność Masona — M2 — po: MAS-007
  Zrób: test Perf: schemat z 12 pętlami i 4 ścieżkami < 200 ms (Release).
  Gotowe, gdy: test przechodzi (jeśli nie: maski bitowe, pamięć podręczna, opis w commicie).

- [x] **MAS-013** Powtórzony wzór w opisie Masona (wymaga użytkownika) — M2 — po: MAS-010
  Zrób: gdy bloki nie mają wartości, krok „Wynik” w `MasonExplainer` wypisuje ten sam wzór dwa razy (widać w `Approved/mason-07.txt`). Wzór po podstawieniu pokazuj tylko wtedy, gdy się różni. Zmianę zatwierdzonych tekstów akceptuje użytkownik.
  Gotowe, gdy: bez wartości jest jeden wzór, z wartościami dwa; użytkownik zaakceptował nowe teksty.
