# LRR — Laplace: równania różniczkowe krok po kroku

Cel: liniowe równania różniczkowe o stałych współczynnikach (i ich układy) rozwiązywane metodą operatorową w toku z docs/STYL.md §2: „rozpiszemy każdy element po kolei”, równanie w s, X(s), proste części, transformata odwrotna każdej części, wynik w ramce, sprawdzenie warunków początkowych. Program dokłada pełne sprawdzenie: podstawienie wyniku do równania, metodę klasyczną i symulację.
Kod: `BlokLab.Engine.Laplace.Ode`. Dokumenty: docs/STYL.md, docs/MATH.md §12.

- [x] **LRR-001** Model równania `LinearOde` — M14 — po: LTR-003
  Zrób: niewiadoma (nazwa, np. z, x, v, y), rząd, współczynniki wymierne przy pochodnych, wymuszenie (`TimeExpr`, także pochodne wymuszenia), warunki początkowe (0⁺ lub 0⁻), postać oryginalna (do przepisania w „Dane”); rekord niezmienny.
  Gotowe, gdy: testy konstrukcji i walidacji (rząd ≥ 1, współczynnik najwyższej pochodnej ≠ 0).

- [x] **LRR-023** Porządkowanie równania jako osobny krok (model) — M14 — po: LRR-001
  Zrób: `OdeNormalization`: czy trzeba porządkować (wymuszenie po lewej, ułamkowe współczynniki), mnożnik do całkowitych współczynników, równanie uporządkowane (½(z′ + z) = e^(−t) → z′ + z = 2e^(−t); 3x′ + e^(−t) + x = 4 → 3x′ + x = 4 − e^(−t)) i krok z komentarzem („mnożę obie strony przez 2”, „wyraz bez niewiadomej przenoszę na prawą stronę”); bez zmian w `OdeSolver`.
  Gotowe, gdy: testy zadań 3–4 (równanie, mnożnik, komentarze), zadań 5–6 (krok niepotrzebny) i 6 przypadków odrzuconych (komunikat z powodem).

- [x] **LRR-024** Krok porządkowania w rozwiązaniu równania — M14 — po: LRR-023
  Zrób: `OdeSolver` wstawia krok z LRR-023 po „Dane” tylko wtedy, gdy potrzebny, i dalej liczy na równaniu uporządkowanym (bez drugiego „mnożymy obie strony” w dziedzinie s); sprawdzenie nadal podstawia wynik do równania wpisanego; testy liczby kroków dostosowane (8 albo 9).
  Gotowe, gdy: testy zadań 3–6 (kroki, numeracja, sprawdzenie) zielone.

- [x] **LRR-002** Normalizacja równania z zachowaniem toku — M14 — po: LRR-001, LRR-023, LRR-024
  Zrób: kroki tylko wtedy, gdy potrzebne: mnożenie obu stron (½(z′ + z) = e^(−t) → z′ + z = 2e^(−t), komentarz „mnożę obie strony przez 2”), przeniesienie wymuszenia na prawą stronę (zadanie 4); równania nieliniowe i o współczynnikach zmiennych — polski komunikat z powodem.
  Gotowe, gdy: testy zadań 3–4 (kroki i komentarze) i 6 przypadków odrzuconych.

- [x] **LRR-003** „Rozpiszemy każdy element po kolei” — M14 — po: LRR-002, LTR-006, LTR-025
  Zrób: osobny wiersz dla każdego składnika: ℒ[x⁽ⁿ⁾] = sⁿX(s) − sⁿ⁻¹x(0⁺) − … − x⁽ⁿ⁻¹⁾(0⁺) (wzór ogólny, podstawienie warunków z wyróżnieniem, wynik: s²V(s) − 2s − 4), ℒ[x] = X(s), transformata wymuszenia z pozycją tablicy (ℒ[e^(−t)] = 1/(s+1), ℒ[4] = 4/s).
  Gotowe, gdy: testy (zadania 3–6: wiersze identyczne z docs/STYL.md §2).

- [x] **LRR-004** Równanie w dziedzinie s i wyłączenie X(s) — M14 — po: LRR-003
  Zrób: złożenie wierszy w równanie, uporządkowanie (wyrazy z X(s) na lewo, reszta na prawo), wyłączenie X(s) przed nawias (V(s)(s² + 4s + 4) = 2s + 12), dzielenie; każdy krok z łańcuchem równości.
  Gotowe, gdy: testy zadań 3–6 (postać X(s) jak w rozwiązaniach użytkownika).

- [x] **LRR-005** X(s) jako suma prostych części — M14 — po: LRR-004, LTR-014
  Zrób: strategia z docs/STYL.md §2 pkt 5: rozdzielenie na część od warunków początkowych i od wymuszenia, gdy tak wyszło z przekształceń (zadanie 4: trzy składniki odwracane osobno); przepisanie licznika pod mianownik ((2s+12) = 2(s+2) + 8); dopełnienie do kwadratu z mnożnikiem ω/ω (⅔ · 3/((s+2)² + 3²)); sprowadzenie do jednego ułamka tylko wtedy, gdy upraszcza dalsze kroki.
  Gotowe, gdy: testy zadań 3–6 i 10 innych (części takie jak w rozwiązaniach użytkownika, suma równa X(s)).

- [x] **LRR-006** Transformata odwrotna każdej części — M14 — po: LRR-005, LTR-021
  Zrób: dla każdej części: tablica, gdy pasuje wprost (z numerem pozycji i własnością przesunięcia w s), inaczej metoda residuów (LTR-011/012); złożenie x(t) z części; wynik rozwinięty i zwinięty (LTR-027) w ramce.
  Gotowe, gdy: testy zadań 3–6 (wyniki z docs/STYL.md §4).

- [x] **LRR-007** Sprawdzenie warunków początkowych jak u użytkownika — M14 — po: LRR-006, LTR-004
  Zrób: blok „Sprawdzenie”: x(0⁺) z wyniku, dla rzędu ≥ 2 pochodna wyniku wypisana jawnie (z regułą iloczynu) i x′(0⁺); przy każdym „zgodne z warunkiem początkowym”; niezgodność = błąd programu (wynik ukryty).
  Gotowe, gdy: testy zadań 3–6 (treść bloku sprawdzenia).

- [x] **LRR-008** Sprawdzenie pełne: podstawienie wyniku do równania — M14 — po: LRR-007
  Zrób: x(t) podstawione do lewej strony (pochodne z LTR-004), porównanie z prawą stroną symbolicznie dla wszystkich t > 0 (tożsamość w modelu `TimeExpr`); pokazane w poziomie „Bardzo szczegółowo”, w innych jako pozycja odznaki.
  Gotowe, gdy: testy (wszystkie równania z LWZ-004 dają tożsamość; celowo zepsuty wynik jest wykryty).

- [x] **LRR-009** Druga metoda: metoda klasyczna — M14 — po: LRR-008
  Zrób: równanie charakterystyczne, pierwiastki (LAL-003), rozwiązanie ogólne jednorodnego, całka szczególna metodą przewidywań (w tym rezonans: mnożenie przez t), stałe z warunków początkowych (układ równań); wynik porównany z metodą operatorową dokładnie.
  Gotowe, gdy: testy (zgodność dla wszystkich równań z LWZ-004).

- [ ] **LRR-010** Trzecia metoda: symulacja numeryczna — M14 — po: LRR-008
  Zrób: równanie jako układ 1. rzędu, całkowanie RK45 z kontrolą błędu (tylko w `Numeric`), porównanie z wynikiem analitycznym w 200 punktach; próg 1e−8 względnie; wynik do wykresu (LDZ-011).
  Gotowe, gdy: testy (różnica < 1e−8 dla LWZ-004, próg przekroczony dla zepsutego wyniku).

- [ ] **LRR-011** Metoda klasyczna jako tok do pokazania — M14 — po: LRR-009
  Zrób: explainer metody klasycznej krok po kroku (te same zasady kroków), dostępny przyciskiem „Rozwiąż metodą klasyczną”; przydatny do porównania metod na zajęciach.
  Gotowe, gdy: testy zadań 5–6 (kroki z nazwą, wzorem i wynikiem).

- [ ] **LRR-012** Wymuszenia: skok, impuls, rampa, wykładnicze, sinusoidalne, rezonans — M14 — po: LRR-006
  Zrób: pełna obsługa i testy: 1(t), δ(t) (różnica warunków 0⁻ i 0⁺ wyjaśniona w „Uwagach”), t, e^(at), sin, cos, iloczyny z modelu; wymuszenie o częstotliwości własnej → wynik z t·sin (biegun podwójny zespolony, LTR-014).
  Gotowe, gdy: testy po 2 równania każdego rodzaju (wyniki z LWZ-004).

- [ ] **LRR-013** Wymuszenia opóźnione i przedziałami — M14 — po: LRR-012, LTR-017
  Zrób: prawa strona z 1(t − τ) lub przedziałami: X(s) z czynnikiem e^(−sτ), odwrotna z opóźnieniem; wynik przedziałami („dla 0 ≤ t < τ”, „dla t ≥ τ”) i na wykresie.
  Gotowe, gdy: testy 4 równań (impuls prostokątny, włączenie po czasie).

- [ ] **LRR-014** Pochodne wymuszenia po prawej stronie — M14 — po: LRR-012
  Zrób: równania typu x″ + 3x′ + 2x = u′ + u: transformata prawej strony z warunkami u(0⁺) (dla 1(t) wyjaśnienie w „Uwagach”), wynik i sprawdzenie.
  Gotowe, gdy: testy 3 równań.

- [ ] **LRR-015** Układy równań różniczkowych — M14 — po: LRR-006, LWE-007
  Zrób: każde równanie „rozpisane po kolei”, układ algebraiczny w s zapisany macierzowo, rozwiązanie wzorami Cramera (`RationalMatrix`, wyznaczniki krok po kroku) albo podstawianiem (mniejszy rachunek), odwrotne dla każdej niewiadomej, sprawdzenie każdego równania.
  Gotowe, gdy: testy układów 2×2 i 3×3 z LWZ-004.

- [ ] **LRR-016** Równania całkowo-różniczkowe — M14 — po: LRR-006
  Zrób: składnik ∫₀ᵗ x(τ)dτ → X(s)/s (własność W6), także w obwodach (LRR-018); wynik i sprawdzenie (pochodna równania).
  Gotowe, gdy: testy 3 równań.

- [ ] **LRR-017** Charakter rozwiązania — M14 — po: LRR-009
  Zrób: w „Uwagach” opis: bieguny → przebieg aperiodyczny / krytyczny / oscylacyjny tłumiony / nietłumiony / niestabilny, stała czasowa, ω i ζ dla 2. rzędu, składowa przejściowa i ustalona (wartość ustalona z twierdzenia o wartości końcowej, gdy stosowalne).
  Gotowe, gdy: testy opisu dla zadań 3–6 i 6 innych.

- [x] **LRR-018** Transmitancja z równania — M14 — po: LRR-004
  Zrób: przy zerowych warunkach G(s) = X(s)/U(s) z równania z ogólnym wymuszeniem u(t); przekazanie do innych działów zaplanujemy razem z nimi (tu tylko silnik i test).
  Gotowe, gdy: testy 6 równań (G(s) zgodna z ręcznym rachunkiem).

- [ ] **LRR-019** Explainer równania różniczkowego — M14 — po: LRR-007, LRR-008, LRR-009, LRR-010
  Zrób: `OdeExplainer` → `Solution` w kolejności docs/STYL.md §2 (Dane, Rozpiszemy każdy element po kolei, Równanie w s, X(s), Proste części, Transformata odwrotna, Wynik, Uwagi, Sprawdzenie) + odznaka trzech metod; poziomy szczegółowości.
  Gotowe, gdy: testy zadań 3–6 (kolejność i nazwy bloków, wyniki) i wszystkich z LWZ-004.

- [ ] **LRR-020** Równania wyższych rzędów i limity — M14 — po: LRR-019
  Zrób: rząd 3–6 (bieguny mieszane), limity czasu jak LTR-024, komunikaty po polsku przy przekroczeniu.
  Gotowe, gdy: testy 4 równań rzędu 3–4 i testy limitów.

- [ ] **LRR-021** Typowe błędy studentów: wykrywanie — M14 — po: LRR-019
  Zrób: `MistakeDiagnosis`: zgubiony warunek początkowy, zły znak przy x(0⁺), s·x(0⁺) zamienione z x′(0⁺), brak mnożnika przy transformacie stałej (4 zamiast 4/s), zły znak bieguna (e^(2t) zamiast e^(−2t)), pominięte 1/(n−1)!, zgubiony czynnik wyciągnięty przed ℒ⁻¹, błąd w dopełnieniu do kwadratu; każdy błąd: rozpoznanie z porównania wyniku studenta z wynikami „zepsutymi” w znany sposób; opis błędów w docs/MATH.md §12.
  Gotowe, gdy: testy (każdy błąd wstrzyknięty w zadania 1–6 jest rozpoznany i opisany po polsku).

- [ ] **LRR-022** Wydajność — M14 — po: LRR-020
  Zrób: równanie do rzędu 6 z sprawdzeniami < 500 ms, układ 3×3 < 1 s; symulacja z limitem kroków.
  Gotowe, gdy: testy czasu.
