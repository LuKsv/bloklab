# ALG — Silnik algebry

Cel: dokładne liczby, wielomiany wielu zmiennych i funkcje wymierne zawsze w najprostszej postaci, parser wyrażeń i wyświetlanie wzorów (tekst, Unicode, LaTeX, MathML).
Dokumenty: docs/MATH.md §7, docs/ARCHITECTURE.md §3, docs/DSL.md §3 i §6.
Projekt: `src/BlokLab.Algebra`, testy: `tests/BlokLab.Algebra.Tests`. Tylko arytmetyka dokładna (bez `double`, poza krokami z kamienia M6 i późniejszymi).

- [x] **ALG-001** BigRational: reprezentacja i normalizacja — M1 — po: SET-004
  Zrób: `readonly struct BigRational` (licznik i mianownik `BigInteger`), konstruktor normalizujący (NWD, mianownik > 0, zero = 0/1), `Zero`, `One`, konwersja z `int`/`long`/`BigInteger`, `IsZero`, `IsInteger`, równość, hash, `ToString()` („3”, „-2/5”).
  Gotowe, gdy: testy: 2/4 → 1/2; 3/−6 → −1/2; 0/5 → 0; 1/2 = 2/4 (także hash); mianownik 0 → `ArgumentException`.

- [x] **ALG-002** BigRational: działania i porównania — M1 — po: ALG-001
  Zrób: operatory `+ − * /` (dzielenie przez zero → `DivideByZeroException`), minus jednoargumentowy, porównania, `IComparable<BigRational>`, `Abs`, `Sign`, `Inverse`, `Pow(int)` (także ujemny wykładnik).
  Gotowe, gdy: testy przykładowe + własnościowe (500 losowych par, stałe ziarno): przemienność, łączność, rozdzielność, (a/b)·b = a.

- [x] **ALG-003** BigRational: parsowanie i konwersje — M1 — po: ALG-002
  Zrób: `Parse`/`TryParse` dla „3”, „-2/5”, „0.25”, „0,5” (przecinek dziesiętny), znak „−”; `ToDouble()` poprawne także dla bardzo dużych liczników i mianowników (skalowanie).
  Gotowe, gdy: „0,125” → 1/8; „−3/9” → −1/3; 1/3 → 0.333…; (10^400+1)/10^400 → 1.0; „1/0”, „abc”, „” → `TryParse` zwraca false.

- [x] **ALG-004** Symbol i porządek symboli — M1 — po: SET-004
  Zrób: `Symbol` z walidacją nazwy (docs/DSL.md §3: litera łacińska lub grecka, cyfry, opcjonalnie `_indeks`), części `Letter`, `Number`, `Subscript`; stała `Symbol.S`; `SymbolOrder.Comparer` wg docs/MATH.md §7.
  Gotowe, gdy: sortowanie [s, H1, G10, K_p, G2, K, ω_n, A] → [G2, G10, H1, A, K, K_p, ω_n, s]; nazwy „Gp”, „1G”, „G_”, „” odrzucone z komunikatem po polsku.

- [x] **ALG-005** Jednomian — M1 — po: ALG-004
  Zrób: niezmienny `Monomial` (posortowane pary symbol → wykładnik > 0), `One`, mnożenie, `TryDivide`, `Degree`, `DegreeOf(Symbol)`, `Gcd` (minimum wykładników), porządek (stopień całkowity, potem leksykograficznie wg `SymbolOrder`), równość, hash.
  Gotowe, gdy: G1·G1 = G1²; G1²H1 / G1 = G1H1; G1 / H1 → brak; Gcd(G1²H1, G1H1³) = G1H1; sortowanie deterministyczne.

- [x] **ALG-006** Wielomian: reprezentacja — M1 — po: ALG-002, ALG-005
  Zrób: rzadki, niezmienny `Polynomial` (jednomian → `BigRational`, bez zerowych współczynników, posortowany), `Zero`, `One`, `Constant`, `Of(Symbol)`, `IsZero`, `IsConstant`, `Terms`, `Variables`, równość, hash, diagnostyczne `ToString()`.
  Gotowe, gdy: testy tworzenia; kolejność dodawania wyrazów nie wpływa na równość ani hash.

- [x] **ALG-007** Wielomian: dodawanie, odejmowanie, mnożenie — M1 — po: ALG-006
  Zrób: operatory `+ − *` (także z `BigRational` i `int`), minus jednoargumentowy, `Pow(int n ≥ 0)` przez podnoszenie do kwadratu.
  Gotowe, gdy: (x+1)(x−1) = x²−1; (G1+H1)² = G1² + 2G1H1 + H1²; własnościowe (300 losowych wielomianów, stałe ziarno): rozdzielność, łączność, p − p = 0.

- [x] **ALG-008** Wielomian: wartość i podstawianie — M1 — po: ALG-007
  Zrób: `Evaluate(słownik symbol → BigRational)` (brak wartości → wyjątek z nazwą symbolu), `PartialEvaluate` (część zmiennych), `Substitute(Symbol, Polynomial)`.
  Gotowe, gdy: (G1H1 + 1) dla G1=2, H1=3 → 7; s → (s+1) w s² daje s² + 2s + 1; własnościowy: podstawienie i wartość są zgodne.

- [x] **ALG-009** Wielomian: stopnie i współczynniki względem zmiennej — M1 — po: ALG-007
  Zrób: `Degree(Symbol)`, `LeadingCoefficient(Symbol)` (wielomian pozostałych zmiennych), `CoefficientsIn(Symbol)` (od najwyższej potęgi), `FromCoefficients(Symbol, …)`, `MainVariable` (najwyższy stopień, remis wg `SymbolOrder`).
  Gotowe, gdy: testy dla 1–3 zmiennych; `FromCoefficients(x, p.CoefficientsIn(x)) == p`.

- [x] **ALG-010** Wielomian: dzielenie dokładne i pseudo-reszta — M1 — po: ALG-009
  Zrób: `TryDivideExact(a, b, out q)` dla wielu zmiennych (rekurencyjnie względem zmiennej głównej, sukces tylko przy reszcie 0), `PseudoRemainder(a, b, x)`.
  Gotowe, gdy: (x²−1)/(x−1) = x+1; (G1G2 + G1H1)/G1 = G2 + H1; x²+1 przez x+1 → false; własnościowy: (a·b)/b = a dla 200 losowych par.

- [x] **ALG-011** Wielomian: zawartość i część pierwotna — M1 — po: ALG-010
  Zrób: `NumericContent` (NWD liczników / NWW mianowników), `MonomialContent`, `PrimitivePart` (współczynniki całkowite, względnie pierwsze; znak wg reguły z docs/MATH.md §7).
  Gotowe, gdy: (2/3)x + 4/3 → zawartość 2/3, część pierwotna x + 2; zawartość jednomianowa G1²H1 + G1H1² → G1H1.

- [x] **ALG-012** NWD wielomianów jednej zmiennej — M1 — po: ALG-011
  Zrób: `Polynomial.Gcd` dla wielomianów jednej zmiennej nad Q (Euklides z częściami pierwotnymi), wynik w postaci pierwotnej.
  Gotowe, gdy: gcd((s+1)(s+2), (s+1)(s+3)) = s+1; gcd(s²+1, s+1) = 1; własnościowy: gcd(a·c, b·c) dzieli się przez c (200 przypadków).

- [x] **ALG-013** NWD wielomianów wielu zmiennych — M1 — po: ALG-012
  Zrób: algorytm rekurencyjny z pierwotnym ciągiem reszt (zmienna główna, zawartości współczynników przez rekurencję, pseudo-reszty), szybkie ścieżki (stała, jednomian, wspólny jednomian). Opis algorytmu w komentarzu.
  Gotowe, gdy: gcd(G1G2 + G1H1, G1G3) = G1; gcd((1 + G1H1)(G2 + H2), (1 + G1H1)G3) = 1 + G1H1; własnościowy jak w ALG-012 dla 2–4 zmiennych; test Perf: 10 zmiennych, stopień ≤ 3, < 50 ms.

- [x] **ALG-014** Funkcja wymierna: postać kanoniczna — M1 — po: ALG-013
  Zrób: `RationalFunction` (licznik i mianownik `Polynomial`), normalizacja: skrócenie przez NWD, mianownik o całkowitych, względnie pierwszych współczynnikach i znaku wg docs/MATH.md §7; `Zero`, `One`, `FromPolynomial`, `Of(Symbol)`; mianownik zerowy → wyjątek.
  Gotowe, gdy: (2G1)/(4G1H1) → 1/(2H1); (s²−1)/(s−1) → s+1; −1/(−s) → 1/s; G1/(1 − G1H1) zostaje w tej postaci (dodatni wyraz wolny); równość po normalizacji.

- [x] **ALG-015** Funkcja wymierna: działania — M1 — po: ALG-014
  Zrób: `+ − * /` (dzielenie przez zero → wyjątek), `Negate`, `Inverse`, `Pow(int)` (także ujemny), działania z `Polynomial`, `BigRational`, `int`; przy dodawaniu wspólny mianownik przez NWW.
  Gotowe, gdy: 1/(s+1) + 1/(s+2) = (2s+3)/(s²+3s+2); G·(1 + G·H)⁻¹ = G/(1 + GH); własnościowe: (a/b)·(b/a) = 1, a + b − b = a (200 przypadków).

- [x] **ALG-016** Funkcja wymierna: wartość, podstawianie, równoważność — M1 — po: ALG-015, ALG-008
  Zrób: `Evaluate` (dokładnie; zerowy mianownik → wyjątek), `Substitute(Symbol, RationalFunction)`, `SubstituteAll`, `IsEquivalent` (dokładnie: N1·D2 − N2·D1 = 0), `ProbablyEqual(a, b, seed, points)` (losowe ułamki, pomija punkty zerujące mianowniki).
  Gotowe, gdy: podstawienie G1 = 1/(s+1), G2 = 2/s do G1G2/(1 + G1G2) daje 2/(s² + s + 2); `ProbablyEqual` zgodne z `IsEquivalent` na 300 losowych parach.

- [x] **ALG-017** Wyrażenia: drzewo Expr — M1 — po: ALG-015
  Zrób: rekordy `Expr` (Number, Symbol, Add, Sub, Mul z flagą „domyślne”, Div, Neg, Pow) z pozycją w tekście, `ToRationalFunction()`, `Symbols()`.
  Gotowe, gdy: ręcznie zbudowane drzewa dają poprawne funkcje wymierne; ujemny wykładnik działa.

- [x] **ALG-018** Wyrażenia: tokenizer — M1 — po: ALG-017
  Zrób: liczby (kropka lub przecinek między cyframi), symbole wg reguł nazw (`Gp` → `G`, `p`), operatory `+ - * / ^` i Unicode (`−`, `·`, `×`, `²`, `³`), nawiasy; `ParseError(int Position, string Message)` po polsku.
  Gotowe, gdy: testy tokenów dla 20 napisów, w tym „2s”, „G1G2”, „Ts”, „ω_n²”, „0,5s”, „K_p”.

- [x] **ALG-019** Wyrażenia: parser — M1 — po: ALG-018
  Zrób: `ExprParser.Parse(text)` → wynik albo lista błędów. Gramatyka: `suma := iloczyn ((+|−) iloczyn)*`, `iloczyn := unarny ((*|/) unarny)*`, `unarny := (−|+) unarny | sąsiedztwo`, `sąsiedztwo := potęga potęga*` (mnożenie domyślne wiąże mocniej niż `/`, więc `1/2s` = 1/(2s)), `potęga := atom (^ wykładnik)?` (wykładnik: liczba całkowita ze znakiem, także w nawiasie), `atom := liczba | symbol | (suma)`. Błędy z pozycją: brak nawiasu, nieoczekiwany znak, wykładnik niecałkowity, puste wyrażenie.
  Gotowe, gdy: ≥ 40 testów: `1/2s`, `K/(T*s+1)`, `-s^2` (= −(s²)), `(s+1)(s+2)`, `s^-1`, `ω_n^2/(s^2+2ζω_n s+ω_n^2)`, błędne „1/(s+”, „s^1.5”, „2++”, „)”.

- [x] **ALG-020** Drzewo wyświetlania MathNode — M1 — po: ALG-004
  Zrób: rekordy `MathNode`: Number (wartość + styl), Symbol (litera + indeks), Sum (wyrazy ze znakami), Product (czynniki), Fraction, Power, Group (nawias), Equation (a = b = c), Text, Row; pomocnicze metody budowania.
  Gotowe, gdy: testy budowy i równości strukturalnej.

- [x] **ALG-021** Wielomian → MathNode — M1 — po: ALG-020, ALG-009
  Zrób: `DisplayBuilder.FromPolynomial` wg docs/MATH.md §7: symbolicznie stała, potem rosnący stopień, porządek symboli; z `s`: malejące potęgi s, współczynnik-suma w nawiasie (`(T1 + T2)s`); współczynnik ±1 pomijany, minusy jako odejmowanie.
  Gotowe, gdy: 1 + G2H2 + G1G2H1 (z nieuporządkowanego wejścia), s³ + 3s² + 2s + 5, Ts + 1, (T1 + T2)s + 1, 1 − G1G2H1.

- [x] **ALG-022** Funkcja wymierna → MathNode — M1 — po: ALG-021, ALG-014
  Zrób: `DisplayBuilder.FromRational`: ułamek; mianownik 1 → sam licznik; ujemny licznik → minus przed ułamkiem; mianownik „1 + …”.
  Gotowe, gdy: 15 przypadków, w tym G1/(1 − G1H1), −H1/(1 + G1G2H1), 2/(s² + s + 2), (G1 + G2)/(1 + G1H1 + G2H1).

- [x] **ALG-023** Wyrażenie użytkownika → MathNode — M1 — po: ALG-020, ALG-019
  Zrób: wyświetlanie wartości bloku tak, jak ją wpisano (bez upraszczania): ułamki, potęgi, indeksy; nawiasy wokół całego licznika lub mianownika ułamka usuwane.
  Gotowe, gdy: struktura drzewa dla 15 wyrażeń, np. `1/(s+2)`, `K/(Ts+1)`, `10/(s(s+1))`.

- [x] **ALG-024** Formatowanie tekstowe (ASCII) — M1 — po: ALG-022, ALG-023
  Zrób: `TextFormatter.Format(MathNode)` → `G1*G2/(1 + G1*G2*H1)`, `s^2 + 2*s + 4`, `K_p`; wynik zawsze da się wczytać parserem ALG-019.
  Gotowe, gdy: round-trip na 200 losowych funkcjach wymiernych: Parse(Format(f)) ≡ f.

- [x] **ALG-025** Formatowanie Unicode — M1 — po: ALG-024
  Zrób: `UnicodeFormatter` → `G₁G₂/(1 + G₁G₂H₁)`, `s² + 2s + 4`, „−” zamiast „-”, indeksy i potęgi znakami Unicode (gdy brak znaku: `_` / `^`).
  Gotowe, gdy: 15 przypadków.

- [x] **ALG-026** Formatowanie LaTeX — M1 — po: ALG-024
  Zrób: `LatexFormatter` → `\frac{G_{1} G_{2}}{1 + G_{1} G_{2} H_{1}}`, greckie litery (`\omega_{n}`), `\cdot` tylko między liczbami.
  Gotowe, gdy: 15 przypadków (porównanie napisów).

- [x] **ALG-027** Formatowanie MathML — M1 — po: ALG-024
  Zrób: `MathMLFormatter` → `<math display="block">` lub inline, `mfrac`, `msub`, `msup`, `mi`, `mn`, `mo`; poprawne escapowanie; tylko elementy MathML Core.
  Gotowe, gdy: wynik parsuje się jako XML (`XDocument`); struktura poprawna dla 10 przypadków.

- [x] **ALG-028** Testy wydajności algebry — M1 — po: ALG-016
  Zrób: testy `[Trait("Category", "Perf")]`: normalizacja wyniku Masona dla 10 pętli (Δ ok. 30 wyrazów) < 100 ms (Release); 1000 działań na funkcjach wymiernych 3 zmiennych < 500 ms.
  Gotowe, gdy: testy przechodzą w Release; jeśli nie, profil i poprawka (opis w commicie).

- [x] **ALG-029** Dokumentacja API algebry — M1 — po: ALG-027
  Zrób: komentarze XML dla publicznych typów i metod `BlokLab.Algebra` (`GenerateDocumentationFile` w tym projekcie), `src/BlokLab.Algebra/README.md` z przykładami użycia.
  Gotowe, gdy: build bez ostrzeżeń (brak komentarza = błąd kompilacji).

- [x] **ALG-030** Wielomian jednej zmiennej (gęsty) — M6 — po: ALG-016
  Zrób: `UnivariatePolynomial` (współczynniki od najwyższej potęgi), konwersja z `Polynomial` w `s`, schemat Hornera (dla `BigRational` i `Complex`), pochodna, sprowadzenie do całkowitych współczynników.
  Gotowe, gdy: testy wartości i pochodnej.

- [x] **ALG-031** Pierwiastki wielomianu — M6 — po: ALG-030
  Zrób: `RootFinder.Roots`: najpierw pierwiastki wymierne dokładnie (twierdzenie o pierwiastkach wymiernych), resztę metodą Abertha–Ehrlicha; krotności; pary sprzężone; sortowanie (część rzeczywista, potem urojona).
  Gotowe, gdy: s² + 2s + 5 → −1 ± 2j; (s+1)³ → −1 (×3); s⁴ − 1; losowe wielomiany stopnia ≤ 8 o znanych pierwiastkach (błąd < 1e−9).

- [x] **ALG-032** Postać iloczynowa — M6 — po: ALG-031
  Zrób: rozkład na czynniki nad Q: liniowe z pierwiastków wymiernych (z krotnością), reszta jako wielomian bez pierwiastków wymiernych; `MathNode` iloczynu: s(s + 1)(s + 2), (s + 1)²(s² + 2s + 5).
  Gotowe, gdy: 10 przypadków.

- [x] **ALG-033** Liczby: ułamki albo dziesiętne — M6 — po: ALG-022
  Zrób: opcja `NumberStyle` (ułamek / dziesiętny z n cyframi, przecinek albo kropka) we wszystkich formaterach.
  Gotowe, gdy: 1/2 → „0,5” w trybie dziesiętnym z przecinkiem; 1/3 → „0,333”; testy.

- [x] **ALG-034** Rozkład na ułamki proste — M10 — po: ALG-032
  Zrób: dla funkcji wymiernej w `s`: część całkowita (dzielenie wielomianów), bieguny rzeczywiste (także wielokrotne) i pary zespolone ((As + B)/(s² + as + b)); dokładnie przy pierwiastkach wymiernych, w przeciwnym razie przybliżenie.
  Gotowe, gdy: 10 przypadków z podręcznikowymi wynikami (policzonymi niezależnie).
