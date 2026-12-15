# CZE — Charakterystyki częstotliwościowe (dział w Forms)

Cel: dział „Charakterystyki częstotliwościowe”: Bode (asymptoty krok po kroku i przebieg dokładny), Nyquist, zapasy stabilności, galeria członów, odczyt z wykresu. Silnik jest w `BlokLab.Engine.Frequency` (BOD); ta kategoria to okno działu i brakujące tryby zadań.
Dokumenty: docs/MATH.md, docs/STYL.md.

- [ ] **CZE-001** Okno działu `FrequencyForm` — M17 — po: LDZ-002
  Zrób: okno na `SectionShell` (projektant): pole G(s) z podglądem, wybór charakterystyki (Bode, Nyquist, obie), panel rozwiązania i wykresy; karta „Charakterystyki częstotliwościowe” otwiera okno.
  Gotowe, gdy: testy (otwieranie, nazwy dostępności).

- [ ] **CZE-002** Bode krok po kroku w oknie — M17 — po: CZE-001
  Zrób: `BodeAsymptotesExplainer` w kartach kroków działu (G(jω), rozkład na człony, częstotliwości załamania, nachylenia, faza), wykres asymptot i przebiegu dokładnego na jednej osi logarytmicznej (`LogarithmicAxis`).
  Gotowe, gdy: testy 8 transmitancji (asymptoty zgodne z silnikiem). Sprawdź: G(s) = 10/(s(s+1)(s+10)).

- [ ] **CZE-003** Nyquist w oknie — M17 — po: CZE-001
  Zrób: wykres Nyquista (`NyquistPlot`) z punktem (−1, j0), strzałkami kierunku wzrostu ω, charakterystycznymi punktami (ω = 0, ∞, przecięcia osi) wyliczonymi krok po kroku.
  Gotowe, gdy: testy punktów charakterystycznych dla 6 transmitancji.

- [ ] **CZE-004** Zapasy stabilności i kryterium Nyquista — M17 — po: CZE-002, CZE-003
  Zrób: zapas modułu i fazy krok po kroku (`StabilityMarginsExplainer`), zaznaczone na wykresach; wniosek o stabilności układu zamkniętego z kryterium Nyquista, zgodny z Routhem (STB).
  Gotowe, gdy: testy 8 układów (zgodność z Routhem).

- [ ] **CZE-005** Galeria członów — M17 — po: CZE-002
  Zrób: człony podstawowe (jak CZA-003) z charakterystykami Bode i Nyquista, suwaki parametrów.
  Gotowe, gdy: testy wzorów dla każdego członu.

- [ ] **CZE-006** Identyfikacja z charakterystyki Bode — M17 — po: CZE-002
  Zrób: zadanie odwrotne: z asymptot (nachylenia, częstotliwości załamania, poziom) wyznacz G(s) krok po kroku.
  Gotowe, gdy: testy (G(s) odtworzone z asymptot 6 transmitancji).

- [ ] **CZE-007** Przykłady, zapis, PDF, wzorce — M17 — po: CZE-004, LDZ-018
  Zrób: przykłady, zapis `.zad`, PDF z wykresami w skali logarytmicznej, `examples/czestotliwosciowe/*.zad` (15 zadań z wynikami dwiema metodami).
  Gotowe, gdy: testy round-trip, PDF i 15 wzorców zielonych.

- [ ] **CZE-008** Wygląd, dostępność, migawki, dokumentacja — M17 — po: CZE-007
  Zrób: motywy, DPI, klawiatura, czytnik ekranu; migawki; docs/UX.md §16.
  Gotowe, gdy: testy i wzorce migawek zatwierdzone przez użytkownika.
