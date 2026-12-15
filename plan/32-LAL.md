# LAL — Laplace: liczby i wzory dokładne

Cel: wyniki dokładne także tam, gdzie pierwiastki mianownika nie są wymierne (s² + 2s − 1 → s = −1 ± √2, s² + 2s + 3 → ω = √2), oraz wzory, które wyglądają jak w zeszycie: pierwiastki, funkcje, pochodne, warunki x(0⁺), wyróżnienia.
Kod: `BlokLab.Algebra` (bez `double` w części dokładnej). Dokumenty: docs/MATH.md §7 i §12.

- [x] **LAL-001** Liczby a + b√d — M14
  Zrób: `QuadraticSurd` (a, b wymierne, d bez kwadratów, d ≠ 1): dodawanie, odejmowanie, mnożenie, dzielenie (sprzężenie), potęga całkowita, porównanie z liczbą wymierną i znak (dokładnie), uproszczenie √(k²·m) = k√m, równość strukturalna; działania na różnych d zwracają błąd z opisem.
  Gotowe, gdy: testy działań i praw ciała (łączność, rozdzielność) na losowych danych ze stałym ziarnem.

- [x] **LAL-002** Liczby zespolone o częściach a + b√d — M14 — po: LAL-001
  Zrób: `ExactComplex` (re, im typu `QuadraticSurd`): działania, sprzężenie, moduł² (dokładnie), argument tylko numerycznie (z oznaczeniem przybliżenia); potrzebne do residuów w biegunach zespolonych (LTR-015).
  Gotowe, gdy: testy działań i (−2 + 3j)(−2 − 3j) = 13.

- [x] **LAL-003** Pierwiastki trójmianu kwadratowego dokładnie — M14 — po: LAL-002
  Zrób: `QuadraticRoots.Of(a, b, c)`: Δ, √Δ uproszczony, dwa pierwiastki rzeczywiste (wymierne lub z √), podwójny, zespolone (σ ± jω, ω może być z √); wraz z krokiem „Δ = b² − 4ac = …” do pokazania.
  Gotowe, gdy: testy (s²+4s+13, s²+4s+4, s²+2s−1, s²+2s+3, 3s²+s, współczynniki ułamkowe).

- [x] **LAL-004** Rozkład mianownika na czynniki — M14 — po: LAL-003
  Zrób: rozszerz `FactoredPolynomial` o: wyciągnięcie współczynnika wiodącego i postać „jak w zbiorze” (3s+1 = 3(s + 1/3)), czynniki kwadratowe rozłożone dalej przez LAL-003, gdy mają pierwiastki rzeczywiste niewymierne; czynniki stopnia 4 bez pierwiastków wymiernych sprawdzane na rozkład na dwa trójmiany wymierne (np. s⁴ + 4 = (s² − 2s + 2)(s² + 2s + 2)); gdy rozkładu dokładnego nie ma, wynik „przybliżony” z jawną flagą (LTR-018).
  Gotowe, gdy: testy (wszystkie mianowniki z zestawu, s⁴+4, s³+s+1 → przybliżony z flagą).

- [x] **LAL-005** Wielomiany i funkcje wymierne nad Q(√d) — M14 — po: LAL-004
  Zrób: wartość wielomianu i funkcji wymiernej w punkcie z `QuadraticSurd`/`ExactComplex` (dla residuów), pochodna wielomianu i funkcji wymiernej (dla biegunów wielokrotnych) z pokazaniem wzoru (f/g)′ = (f′g − fg′)/g².
  Gotowe, gdy: testy wartości i pochodnych na przykładach z zestawu.

- [x] **LAL-006** Nowe węzły wzoru — M14
  Zrób: w `MathNode`: `Root` (√ z opcjonalnym stopniem), `Function` (sin, cos, sinh, cosh, exp, ℒ, ℒ⁻¹ z argumentem w nawiasie lub bez), `Derivative` (prim: x′, x″, x‴ oraz Leibniz: dx/dt, d²x/dt²), `Evaluated` (x(0⁺), x′(0⁺), F(s)|ₛ₌₋₂), `Step` (1(t), 1(t − τ)), `Delta` (δ(t)), `Highlight` (fragment z rodzajem wyróżnienia: nowy / zastąpiony / uwaga), `Cancel` (przekreślenie skracanego czynnika, jak w rozwiązaniach użytkownika), `Limit` (lim pod spodem s → sₖ), `Boxed` (wynik w ramce); obsługa w `TextFormatter`, `UnicodeFormatter`, `LatexFormatter`, `MathMLFormatter`.
  Gotowe, gdy: testy formatowania każdego węzła we wszystkich formatach.

- [x] **LAL-007** Łańcuch równości wyrównany do „=” — M14 — po: LAL-006
  Zrób: `MathNode.AlignedChain` (lista wierszy, każdy: lewa strona opcjonalna, „=” i prawa strona; wiersze wyrównane do znaku „=”), obsługa w formatterach (LaTeX `aligned`, MathML `mtable`); w `DisplayBuilder` pomocnik do budowania łańcucha z kroków.
  Gotowe, gdy: testy formatowania i budowania łańcucha.

- [x] **LAL-008** Rysowanie nowych węzłów w Forms i w PDF — M14 — po: LAL-007
  Zrób: `MathNodeRenderer` (GDI, okno) i `MathPdfLayout` (PDF): pierwiastek z kreską nad całym argumentem, pochodne Leibniza jako ułamek, indeks 0⁺, przekreślenie ukośną kreską, lim z indeksem pod spodem, ramka wyniku, wyrównanie łańcucha, wyróżnienia (kolor z palety, w wysokim kontraście podkreślenie); te same odstępy w oknie i PDF.
  Gotowe, gdy: testy układu (wymiary pudełek, wyrównanie „=” w kolumnie, kolor wyróżnienia) i migawka wzoru z każdym węzłem.

- [ ] **LAL-009** Usuwanie niewymierności i ładne ułamki — M14 — po: LAL-001, LAL-006
  Zrób: wyświetlanie liczb z √ w postaci szkolnej: 1/√2 → √2/2, (1 + √2)/(2 − √2) uproszczone, ułamek z minusem przed kreską, współczynniki 1 i −1 pomijane przy funkcjach (e^(−t), nie 1·e^(−1·t)).
  Gotowe, gdy: testy formatowania 20 przypadków.

- [ ] **LAL-010** Testy własności liczb dokładnych — M14 — po: LAL-005
  Zrób: testy losowe (ziarno): pierwiastki trójmianu spełniają równanie dokładnie, rozkład mnoży się z powrotem do wielomianu, wartość funkcji w surdzie zgadza się z przybliżeniem double z dokładnością 1e−12.
  Gotowe, gdy: 2000 przypadków zielonych, przy błędzie wypisane ziarno i najmniejszy przypadek.
