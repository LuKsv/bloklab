# LAP — Transformata Laplace’a i odpowiedzi czasowe

Cel: odpowiedź czasowa y(t) liczona analitycznie krok po kroku (ułamki proste, tablica transformat), porównana z symulacją.
Kroki rozpisane wstępnie; przed startem kamienia M10 agent może je doprecyzować.

- [x] **LAP-001** Ułamki proste krok po kroku — M10 — po: ALG-034, ZAD-001
  Zrób: rozkład z pokazaniem metody (zasłanianie, porównanie współczynników, bieguny wielokrotne).
  Gotowe, gdy: 10 przypadków z wynikami policzonymi niezależnie.

- [x] **LAP-002** Tabela transformat odwrotnych — M10 — po: LAP-001
  Zrób: składniki: stała, e^(−at), t^n e^(−at), e^(−at)sin, e^(−at)cos; dopasowanie wyrazów rozkładu do tabeli.
  Gotowe, gdy: testy każdej pozycji tabeli.

- [x] **LAP-003** Odpowiedź y(t) analitycznie — M10 — po: LAP-002
  Zrób: Y(s) = G(s)·U(s) dla skoku, impulsu, rampy; rozkład; y(t) jako `MathNode`.
  Gotowe, gdy: testy dla układów pierwszego i drugiego rzędu.

- [ ] **LAP-004** Twierdzenia o wartości początkowej i końcowej — M10 — po: LAP-003
  Zrób: wartości y(0+) i y(∞) z warunkami stosowalności.
  Gotowe, gdy: testy.

- [ ] **LAP-005** Porównanie z symulacją — M10 — po: LAP-003, NUM-006
  Zrób: wykres y(t) analitycznego i symulowanego na jednym wykresie, maksymalna różnica.
  Gotowe, gdy: różnica < 1e−6 dla przykładów testowych.

- [ ] **LAP-006** Interfejs i testy wzorcowe — M10 — po: LAP-004, ZAD-002
  Zrób: typ zadania „Odpowiedź czasowa”, 8 zadań wzorcowych.
  Gotowe, gdy: testy zielone, test bUnit.
