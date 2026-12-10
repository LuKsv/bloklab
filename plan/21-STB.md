# STB — Stabilność (kryterium Routha i Hurwitza)

Cel: badanie stabilności krok po kroku: tablica Routha z przypadkami szczególnymi, warunki na parametr K, kryterium Hurwitza.
Kroki rozpisane wstępnie; przed startem kamienia M9 agent może je doprecyzować (AGENTS.md §6).

- [x] **STB-001** Wejście: wielomian charakterystyczny — M9 — po: ZAD-001, ALG-019
  Zrób: pole wielomianu (także z parametrem, np. `s^3 + 2s^2 + Ks + 1`) albo „weź mianownik z wyniku schematu”; walidacja.
  Gotowe, gdy: testy wejścia.

- [ ] **STB-002** Tablica Routha — M9 — po: STB-001, ALG-015
  Zrób: budowa tablicy dokładnie (elementy jako funkcje wymierne parametru), każdy wiersz jako krok z wzorem na element.
  Gotowe, gdy: 5 tablic z podręcznikowym wynikiem policzonym niezależnie.

- [ ] **STB-003** Zero w pierwszej kolumnie — M9 — po: STB-002
  Zrób: metoda ε (zastąpienie zera małą dodatnią liczbą ε, granica ε → 0+), opis w kroku.
  Gotowe, gdy: testy.

- [ ] **STB-004** Wiersz zerowy — M9 — po: STB-002
  Zrób: wielomian pomocniczy, jego pochodna jako nowy wiersz, informacja o pierwiastkach symetrycznych.
  Gotowe, gdy: testy.

- [ ] **STB-005** Liczba pierwiastków w prawej półpłaszczyźnie — M9 — po: STB-003, STB-004
  Zrób: zmiany znaku w pierwszej kolumnie → liczba pierwiastków z Re > 0, werdykt z uzasadnieniem.
  Gotowe, gdy: zgodność z pierwiastkami numerycznymi (ALG-031) dla 50 losowych wielomianów.

- [ ] **STB-006** Warunki na parametr K — M9 — po: STB-005
  Zrób: nierówności „pierwsza kolumna > 0” jako nierówności wymierne w K, rozwiązanie dokładne dla stopnia ≤ 2, numeryczne w pozostałych; wynik jako przedział lub suma przedziałów K.
  Gotowe, gdy: testy podręcznikowe (np. 0 < K < 6 dla s³ + 3s² + 2s + K).

- [ ] **STB-007** Kryterium Hurwitza — M9 — po: STB-001, ROW-004
  Zrób: macierz Hurwitza i minory główne krok po kroku, warunki na K.
  Gotowe, gdy: zgodność z Routhem dla 20 przypadków.

- [ ] **STB-008** Interfejs tablicy i kroków — M9 — po: STB-005, ZAD-002
  Zrób: tablica z wyróżnioną pierwszą kolumną i zmianami znaku, kroki w `SolutionView`.
  Gotowe, gdy: test bUnit.

- [ ] **STB-009** Testy wzorcowe stabilności — M9 — po: STB-006
  Zrób: 10 zadań z wynikami policzonymi niezależnie, w tym przypadki szczególne.
  Gotowe, gdy: testy zielone.

- [ ] **STB-010** „Zbadaj stabilność” ze schematu — M9 — po: STB-008, NUM-002
  Zrób: przycisk w panelu rozwiązania przenosi mianownik wyniku (po podstawieniu) do badania stabilności.
  Gotowe, gdy: Sprawdź: przykład 12 z parametrem K_p jako symbolem daje warunek na K_p.
