# RLC — Obwody elektryczne → transmitancja

Cel: transmitancja prostych obwodów RLC (dzielnik impedancji, potencjały węzłowe) krok po kroku.
Kroki rozpisane wstępnie; przed startem kamienia M12 agent może je doprecyzować.

- [x] **RLC-001** Impedancje operatorowe — M12 — po: ALG-015, ZAD-001
  Zrób: R, sL, 1/(sC), połączenia szeregowe i równoległe, dzielnik napięcia krok po kroku.
  Gotowe, gdy: testy dla obwodów RC, RL, RLC.

- [x] **RLC-002** Edytor prostych obwodów — M12 — po: RLC-001, EDI-003, RLC-005
  Zrób: elementy R, L, C, źródło, masa, punkty pomiaru; ponowne użycie płótna.
  Gotowe, gdy: Sprawdź: obwód RLC drabinkowy.

- [x] **RLC-003** Metoda potencjałów węzłowych — M12 — po: RLC-002, ROW-004
  Zrób: równania węzłowe, Cramer, transmitancja U_wy/U_we.
  Gotowe, gdy: zgodność z metodą impedancji dla obwodów drabinkowych.

- [x] **RLC-004** Testy wzorcowe — M12 — po: RLC-003
  Zrób: 8 obwodów z wynikami policzonymi niezależnie.
  Gotowe, gdy: testy zielone.

- [x] **RLC-005** Zapis tekstowy obwodu i typ zadania „Obwody RLC” — M12 — po: RLC-001, ZAD-002
  Zrób: zapis dzielnika (`szeregowo: R1 + L1`, `poprzecznie: R2 || C1`, wartości `R1 = 2`; `||` wiąże mocniej niż `+`), parser z polskimi komunikatami i typ zadania w rejestrze (okno „Zadania” dostaje go bez kodu okna).
  Gotowe, gdy: testy (przykład się rozwiązuje, 8 obwodów z wynikiem policzonym ręcznie, błędne dane dają polski komunikat).
