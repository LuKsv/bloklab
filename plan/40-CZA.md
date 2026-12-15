# CZA — Charakterystyki czasowe (dział w Forms)

Cel: dział „Charakterystyki czasowe”: odpowiedź skokowa i impulsowa członów i układów liczona analitycznie w stylu docs/STYL.md (silnik działu Laplace’a), parametry odpowiedzi krok po kroku, galeria członów podstawowych, odczyt parametrów z wykresu.
Kod: `BlokLab.Engine.Laplace`, `BlokLab.Engine.Numeric`, okno w `BlokLab.WinForms`. Dokumenty: docs/MATH.md §12, docs/STYL.md.

- [ ] **CZA-001** Okno działu `TimeResponseForm` — M17 — po: LDZ-002
  Zrób: okno na `SectionShell` (projektant): pole transmitancji G(s) (zapis z LWE-004, podgląd na żywo), wybór wejścia (skok, impuls, rampa, dowolne f(t)), panel rozwiązania i wykres; karta „Charakterystyki czasowe” otwiera okno.
  Gotowe, gdy: testy (otwieranie, nazwy dostępności). Sprawdź: G(s) = 1/(s+1).

- [ ] **CZA-002** Odpowiedź skokowa i impulsowa krok po kroku — M17 — po: CZA-001, LTR-021
  Zrób: Y(s) = G(s)·U(s) (pozycja tablicy dla U(s)), ℒ⁻¹ metodą z docs/STYL.md, wynik w ramce, sprawdzenie: twierdzenia o wartości początkowej i końcowej, symulacja; reużycie `AnalyticResponse` rozbudowanego o nowy explainer.
  Gotowe, gdy: testy 10 transmitancji (wyniki niezależne).

- [ ] **CZA-003** Galeria członów podstawowych — M17 — po: CZA-002
  Zrób: człony: proporcjonalny, inercyjny 1. rzędu, całkujący (idealny i rzeczywisty), różniczkujący (idealny i rzeczywisty), inercyjny 2. rzędu, oscylacyjny, opóźniający; dla każdego wzór G(s), odpowiedź skokowa i impulsowa (wzór i wykres), parametry na wykresie, suwaki parametrów.
  Gotowe, gdy: testy (wzory odpowiedzi zgodne z silnikiem dla każdego członu).

- [ ] **CZA-004** Parametry odpowiedzi skokowej — M17 — po: CZA-002
  Zrób: wartość ustalona, czas narastania (10–90%), czas szczytowy, przeregulowanie, czas ustalania (2% i 5%), liczba oscylacji; dla 2. rzędu ze wzorów (ζ, ωₙ) krok po kroku, ogólnie numerycznie z `StepMeasures`; zgodność obu dróg.
  Gotowe, gdy: testy 8 układów (wzór = numeryka z dokładnością 1e−6).

- [ ] **CZA-005** Odczyt parametrów z wykresu (zadanie odwrotne) — M17 — po: CZA-004
  Zrób: zadanie „z wykresu odpowiedzi skokowej wyznacz K i T” (oraz ζ, ωₙ z przeregulowania i okresu): użytkownik podaje odczytane wartości lub wskazuje punkty na wykresie, program liczy parametry krok po kroku.
  Gotowe, gdy: testy (parametry odtworzone z wykresów członów z galerii).

- [ ] **CZA-006** Wykres interaktywny — M17 — po: CZA-002
  Zrób: kursor z odczytem wartości, zaznaczenie parametrów (linie pomocnicze 2% i 5%, przeregulowanie), kilka odpowiedzi na jednym wykresie (porównanie), eksport obrazu.
  Gotowe, gdy: testy (odczyt w punkcie, linie pomocnicze).

- [ ] **CZA-007** Uchyb ustalony w dziale — M17 — po: CZA-002
  Zrób: zadanie „uchyb ustalony układu zamkniętego” (reużycie `SteadyStateExplainer`, UCH) z krokami w stylu działu.
  Gotowe, gdy: testy 6 zadań.

- [ ] **CZA-008** Przykłady, zapis, PDF — M17 — po: CZA-004, LDZ-018
  Zrób: przykłady (człony i układy), zapis zadania w `.zad`, PDF z krokami i wykresami.
  Gotowe, gdy: testy round-trip i PDF.

- [ ] **CZA-009** Zadania wzorcowe — M17 — po: CZA-004
  Zrób: `examples/czasowe/*.zad`: 20 zadań (odpowiedzi, parametry, odczyt z wykresu) z wynikami dwiema metodami.
  Gotowe, gdy: 20 zadań zielonych.

- [ ] **CZA-010** Wygląd, dostępność, migawki, dokumentacja — M17 — po: CZA-008
  Zrób: motywy, DPI, klawiatura, czytnik ekranu (opis wykresu słowami: wartość ustalona, przeregulowanie); migawki; docs/UX.md §15.
  Gotowe, gdy: testy i wzorce migawek zatwierdzone przez użytkownika.
