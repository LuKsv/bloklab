# MEM — Układy mechaniczne: model i silnik

Cel: trzeci dział. Układy z masami, sprężynami i tłumikami (ruch postępowy i obrotowy, przekładnie) rozwiązywane krok po kroku: uwolnienie ciał i siły, równania ruchu (Newton, sprawdzenie metodą Lagrange’a), transformata Laplace’a w stylu docs/STYL.md, transmitancja i odpowiedź czasowa, analogia elektryczna jako trzecie sprawdzenie.
Kod: `BlokLab.Engine.Mechanics`. Dokumenty: docs/MECHANICS.md (powstaje w MEM-001), docs/STYL.md.

- [ ] **MEM-001** docs/MECHANICS.md: elementy, znaki, metody — M16
  Zrób: elementy (masa m, sprężyna k, tłumik b, siła F(t), ostoja; obrotowe: moment bezwładności J, sprężyna skrętna, tłumik obrotowy, moment M(t); przekładnia zębata), konwencje (dodatni zwrot przemieszczeń, siły sprężyny k(x₁ − x₂)), metody i kolejność kroków (uwolnienie → siły → równania → transformata → rozwiązanie → sprawdzenie), typowe błędy.
  Gotowe, gdy: dokument zatwierdzony przez użytkownika.

- [ ] **MEM-002** Zakres działu w pierwszej wersji (decyzja) — M16 — po: MEM-001
  Zrób: warianty: A) ruch postępowy w jednej osi + obrotowy + przekładnie (rekomendacja), B) A + dźwignie i wahadło zlinearyzowane, C) B + silnik prądu stałego jako układ elektromechaniczny; kroki MEM-014…015 zależą od wyboru. Zapisz D27.
  Gotowe, gdy: decyzja zapisana.

- [ ] **MEM-003** Model układu mechanicznego — M16 — po: MEM-001
  Zrób: niezmienny `MechanicalSystem`: ciała (masy lub bryły obrotowe) z przemieszczeniem (x₁, θ₁), połączenia (sprężyna/tłumik między dwoma ciałami albo ciałem i ostoją), siły i momenty zewnętrzne (f(t) z modelu `TimeExpr`), warunki początkowe położeń i prędkości, wartości symboliczne lub liczbowe; hierarchia elementów (polimorfizm: każdy element zwraca swój wkład siły).
  Gotowe, gdy: testy budowy i wkładów sił.

- [ ] **MEM-004** Walidacja układu — M16 — po: MEM-003
  Zrób: ciało bez połączeń i bez siły, połączenie ostoja–ostoja, ruch obrotowy połączony z postępowym bez przekładni, brak mas (układ bezinercyjny — notatka); komunikaty po polsku.
  Gotowe, gdy: testy każdego przypadku.

- [ ] **MEM-005** Zapis tekstowy `.mech` — M16 — po: MEM-003
  Zrób: linie „masa m1 2kg”, „sprężyna k1 m1 ostoja 50N/m”, „tłumik b1 m1 m2 4Ns/m”, „siła F m1 skok 10N”, warunki „x1(0)=0,1m”; parser z polskimi komunikatami, round-trip.
  Gotowe, gdy: testy (15 układów, round-trip, 10 błędów).

- [ ] **MEM-006** Uwolnienie ciał i siły — M16 — po: MEM-004
  Zrób: dla każdego ciała lista sił z kierunkiem i wzorem (−k₁x₁, −k₂(x₁ − x₂), −b·ẋ₁, F(t), −m·ẍ₁ jako siła bezwładności w ujęciu d’Alemberta); dane do rysunku ciała uwolnionego (MEE-007).
  Gotowe, gdy: testy sił dla 10 układów.

- [ ] **MEM-007** Równania ruchu metodą Newtona — M16 — po: MEM-006
  Zrób: Σ F = m·ẍ dla każdego ciała krok po kroku (siły z MEM-006 podstawione), uporządkowanie do postaci m·ẍ + b·ẋ + k·x = …; wynik jako układ `LinearOde` (LRR-001).
  Gotowe, gdy: testy (równania 10 układów zgodne z ręcznym rachunkiem).

- [ ] **MEM-008** Druga metoda: równania Lagrange’a — M16 — po: MEM-007
  Zrób: energia kinetyczna T, potencjalna V, funkcja dyssypacji D, równania d/dt(∂T/∂q̇) − ∂T/∂q + ∂D/∂q̇ + ∂V/∂q = Q; wynik porównany z Newtonem (identyczne równania).
  Gotowe, gdy: testy zgodności dla wszystkich wzorców MEM-018.

- [ ] **MEM-009** Transformata równań i transmitancje — M16 — po: MEM-007, LRR-015
  Zrób: „rozpiszemy każdy element po kolei” dla każdego równania (warunki zerowe lub zadane), układ w s, Cramer, X(s)/F(s) dla wybranych wejść i wyjść; postać do schematów blokowych.
  Gotowe, gdy: testy (transmitancje 10 układów, m.in. dwie masy i trzy sprężyny).

- [ ] **MEM-010** Ruch obrotowy i przekładnie — M16 — po: MEM-007
  Zrób: Σ M = J·θ̈; przekładnia o przełożeniu i: sprowadzenie momentów bezwładności, sztywności i tłumienia na jeden wał (J′ = J·i²) jako krok, zależność kątów i momentów.
  Gotowe, gdy: testy 6 układów z przekładnią.

- [ ] **MEM-011** Odpowiedź czasowa — M16 — po: MEM-009, LRR-019
  Zrób: x(t) na skok, impuls lub zadane warunki przez `OdeExplainer` (styl z docs/STYL.md), interpretacja: ωₙ = √(k/m), ζ = b/(2√(km)), przeregulowanie, położenie ustalone F/k.
  Gotowe, gdy: testy 8 układów (wyniki i parametry).

- [ ] **MEM-012** Analogia elektryczna jako sprawdzenie — M16 — po: MEM-009, ELM-019
  Zrób: układ mechaniczny → obwód analogiczny (siła–napięcie: m → L, b → R, k → 1/C; siła–prąd jako opcja), transmitancja obwodu z ELM-019 równa mechanicznej; rysunek obwodu analogicznego (dane do ELE-012).
  Gotowe, gdy: testy (zgodność transmitancji dla wszystkich wzorców).

- [ ] **MEM-013** Równania stanu układu mechanicznego — M16 — po: MEM-009
  Zrób: zmienne stanu (położenia i prędkości), macierze A, B, C, D krok po kroku, zgodność transmitancji; przekazanie do `StateSpaceModel`.
  Gotowe, gdy: testy 6 układów.

- [ ] **MEM-014** Silnik prądu stałego (gdy D27 = C) — M16 — po: MEM-002, MEM-010, ELM-016
  Zrób: równanie obwodu twornika i ruchu wału ze stałymi kₑ, kₘ, transmitancje ω(s)/U(s) i θ(s)/U(s) krok po kroku, uproszczenie przy L ≈ 0.
  Gotowe, gdy: testy (zgodność z wzorem podręcznikowym).

- [ ] **MEM-015** Dźwignie i wahadło zlinearyzowane (gdy D27 ≥ B) — M16 — po: MEM-002, MEM-010
  Zrób: dźwignia (przełożenie ramion), wahadło: równanie, linearyzacja sin θ ≈ θ z komentarzem o zakresie, częstotliwość drgań.
  Gotowe, gdy: testy 4 układów.

- [ ] **MEM-016** Explainer układu mechanicznego — M16 — po: MEM-008, MEM-011, MEM-012
  Zrób: `MechanicsExplainer` → `Solution`: Dane, Uwolnienie ciał (rysunki), Równania ruchu, Transformata (rozpiszemy każdy element po kolei), Transmitancja lub X(s), Transformata odwrotna, Wynik, Uwagi (ωₙ, ζ), Sprawdzenie (Lagrange, analogia, symulacja).
  Gotowe, gdy: testy (bloki i wyniki dla wzorców).

- [ ] **MEM-017** Typowe błędy — M16 — po: MEM-016
  Zrób: diagnoza: zły znak siły sprężyny między masami, siła liczona dwa razy, pominięty tłumik do ostoi, zła przekładnia (i zamiast i²); opis w docs/MECHANICS.md.
  Gotowe, gdy: testy (wstrzyknięte błędy rozpoznane).

- [ ] **MEM-018** 30 układów wzorcowych — M16 — po: MEM-016
  Zrób: `examples/mechanika/*.mech` z `oczekiwane:`: jedna masa, dwie masy, trzy masy, zawieszenie samochodu ćwiartkowe, układy obrotowe, przekładnie; wyniki dwiema metodami.
  Gotowe, gdy: 30 układów zielonych.

- [ ] **MEM-019** Wydajność — M16 — po: MEM-018
  Zrób: układ do 10 ciał z trzema sprawdzeniami < 1 s.
  Gotowe, gdy: testy czasu.
