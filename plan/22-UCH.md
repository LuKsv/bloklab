# UCH — Uchyb ustalony

Cel: uchyb ustalony dla typowych wymuszeń i zakłóceń, krok po kroku (typ układu, stałe uchybowe, twierdzenie o wartości końcowej).
Kroki rozpisane wstępnie; przed startem kamienia M10 agent może je doprecyzować.

- [x] **UCH-001** Typ układu i stałe uchybowe — M10 — po: NUM-002, ZAD-001
  Zrób: liczba całkowań w torze otwartym, stałe Kp, Kv, Ka z wzorami granic.
  Gotowe, gdy: testy dla układów typu 0, 1, 2.

- [x] **UCH-002** Uchyb ustalony dla skoku, rampy i paraboli — M10 — po: UCH-001, MAS-008
  Zrób: dla sprzężenia jednostkowego ze stałych uchybowych; ogólnie z E/U (wyjście wewnętrzne) i twierdzenia o wartości końcowej (z warunkiem stabilności).
  Gotowe, gdy: testy zgodności obu dróg.

- [ ] **UCH-003** Uchyb od zakłócenia — M10 — po: UCH-002
  Zrób: E/Z dla zakłóceń skokowych, wpływ miejsca zakłócenia i całkowania w regulatorze.
  Gotowe, gdy: testy na przykładzie 14.

- [ ] **UCH-004** Interfejs i testy wzorcowe — M10 — po: UCH-003, ZAD-002
  Zrób: typ zadania „Uchyb ustalony” (ze schematu albo z transmitancji), 8 zadań wzorcowych.
  Gotowe, gdy: testy zielone, test bUnit.
