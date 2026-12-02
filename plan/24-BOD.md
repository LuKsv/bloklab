# BOD — Charakterystyki częstotliwościowe

Cel: wykresy Bodego (dokładne i asymptotyczne krok po kroku), zapasy stabilności, wykres Nyquista.
Kroki rozpisane wstępnie; przed startem kamienia M11 agent może je doprecyzować.

- [ ] **BOD-001** Odpowiedź częstotliwościowa — M11 — po: NUM-003
  Zrób: G(jω) dla siatki logarytmicznej ω (zakres z biegunów i zer), moduł w dB i faza w stopniach z rozwijaniem fazy.
  Gotowe, gdy: testy dla członów elementarnych.

- [ ] **BOD-002** Wykres Bodego — M11 — po: BOD-001, NUM-007
  Zrób: dwa wykresy (moduł, faza) z osią logarytmiczną, kursor z odczytem.
  Gotowe, gdy: testy osi logarytmicznej; Sprawdź: 1/(s(s+1)).

- [ ] **BOD-003** Charakterystyki asymptotyczne krok po kroku — M11 — po: BOD-001, ALG-032
  Zrób: rozkład na człony elementarne, częstotliwości załamania, nachylenia, suma asymptot.
  Gotowe, gdy: 6 zadań wzorcowych.

- [ ] **BOD-004** Zapasy stabilności — M11 — po: BOD-002
  Zrób: zapas modułu i fazy, pulsacje odcięcia, zaznaczenie na wykresie.
  Gotowe, gdy: testy.

- [ ] **BOD-005** Wykres Nyquista — M11 — po: BOD-001, NUM-007
  Zrób: wykres G(jω) dla ω od −∞ do ∞, punkt (−1, 0), liczba okrążeń.
  Gotowe, gdy: testy liczby okrążeń.

- [ ] **BOD-006** Interfejs i testy wzorcowe — M11 — po: BOD-004, BOD-005, ZAD-002
  Zrób: typ zadania „Charakterystyki częstotliwościowe”, 8 zadań wzorcowych.
  Gotowe, gdy: testy zielone, test bUnit.
