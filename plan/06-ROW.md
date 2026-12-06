# ROW — Metoda równań (podstawianie i Cramer)

Cel: druga, niezależna metoda rozwiązania (kontrola Masona) i rozwiązanie „zeszytowe” przez podstawianie.
Dokumenty: docs/MATH.md §5 i §9.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Diagrams.Equations`).

- [x] **ROW-001** Równania sygnałów — M2 — po: MAS-002
  Zrób: `SignalEquations.Build(diagram)` wg docs/MATH.md §5: niewiadome to sygnały za sumatorami i sygnały wyjść; łańcuchy bloków wstawiamy jako iloczyny. Nazwy: wyjście po nazwie (także gdy leży wprost za sumatorem), etykieta przewodu, inaczej `E1, E2…` w kolejności toru głównego.
  Gotowe, gdy: przykład 06: E1 = U − H1·Y, E2 = G1·E1 + Z, Y = G2·E2; przykład 04: E1 = U − G1H1·E1, E2 = G1·E1 − H2·Y, Y = G2·E2.

- [x] **ROW-002** Wyświetlanie równań — M2 — po: ROW-001, ALG-022
  Zrób: równania jako `MathNode.Equation` w stylu zeszytowym (iloczyny bez kropek).
  Gotowe, gdy: testy Unicode dla przykładów 01 i 06.

- [x] **ROW-003** Układ macierzowy — M2 — po: ROW-001, ALG-015
  Zrób: `(I − A)·x = b·u` dla wybranego wejścia, macierz funkcji wymiernych (w praktyce wielomianów atomów).
  Gotowe, gdy: przykład 01 zgodny z rachunkiem ręcznym zapisanym w teście.

- [x] **ROW-004** Wyznacznik metodą Bareissa — M2 — po: ROW-003, ALG-010
  Zrób: wyznacznik macierzy wielomianów bez ułamków (dzielenie dokładne z ALG-010), wybór niezerowego elementu głównego (zamiana wierszy ze zmianą znaku).
  Gotowe, gdy: zgodność z rozwinięciem Laplace’a dla losowych macierzy n ≤ 5; det(I − A) = Δ z Masona dla wszystkich przykładów.

- [x] **ROW-005** Wzory Cramera — M2 — po: ROW-004
  Zrób: `CramerSolver.Solve(diagram, input, output)`: x_wy = det(M_k)/det(M), wynik skrócony.
  Gotowe, gdy: wszystkie oczekiwania z `examples/` zgodne także tą metodą.

- [x] **ROW-006** Metoda podstawiania krok po kroku — M2 — po: ROW-002, ROW-005, STP-002
  Zrób: `SubstitutionSolver` → `Solution`: eliminacja sygnałów pośrednich w kolejności z docs/MATH.md §5; w każdym kroku: co podstawiamy, wynik po uproszczeniu; na końcu Y = T·U.
  Gotowe, gdy: wynik zgodny z Masonem dla wszystkich przykładów; zatwierdzone teksty dla przykładów 01 i 06.

- [x] **ROW-007** Macierze w wyświetlaniu — M2 — po: ROW-005, ALG-027
  Zrób: `MathNode.Matrix` (+ formatery: MathML `mtable`, LaTeX `pmatrix`, Unicode w wierszach) i krok „Wzory Cramera” w rozwiązaniu dla układów ≤ 6 równań.
  Gotowe, gdy: testy formatowania macierzy 2×2 i 3×3.

- [ ] **ROW-008** Kontrola krzyżowa — M2 — po: ROW-005, MAS-007
  Zrób: `CrossCheck.Verify(diagram)`: Mason i Cramer dla wszystkich par; niezgodność → `InternalConsistencyException` z oboma wynikami (to błąd programu, nie użytkownika).
  Gotowe, gdy: testy na przykładach; celowo zepsuty wynik zostaje wykryty.

- [x] **ROW-009** Równania: wspólne źródło wyjść i etykiety przewodów — M2 — po: ROW-001, ROW-005
  Zrób: popraw `SignalEquations`: (1) dwa wyjścia z jednego sygnału (`U -> G1 -> P1 -> Y`, `P1 -> W`) dają równania `Y = W`, `W = Y` i fałszywy „układ osobliwy”, a za sumatorem wyjątek o powtórzonej nazwie; (2) etykieta przewodu za blokiem albo za wejściem tworzy sygnał bez równania, więc Cramer i podstawianie zwracają 0.
  Gotowe, gdy: oba przypadki zgodne z Masonem; test na 500 losowych schematach z dwoma wyjściami (stałe ziarno): Cramer = podstawianie = Mason.
