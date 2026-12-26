# LWE — Laplace: zapis zadań (język i parser)

Cel: zadanie wpisuje się tak, jak wygląda na kartce, bez nauki składni: `F(s) = 2/(s^2(3s+1))`, `1/2(dz/dt + z) = e^(-t), z(0+) = 2`, `v'' + 4v' + 4v = 0, v(0)=2, v'(0)=4`. Parser rozumie różne zwyczajowe zapisy, sam rozpoznaje rodzaj zadania i niewiadomą, a błąd opisuje po polsku z miejscem i propozycją poprawki.
Kod: `BlokLab.Engine.Laplace.Input` (bez interfejsu). Dokumenty: docs/DSL.md (nowy rozdział „Zapis zadań z Laplace’a”), docs/MATH.md §12.

- [x] **LWE-001** Składnia zapisu zadań (decyzja) — M14
  Zrób: przedstaw 3 warianty z przykładami zestawu użytkownika: A) „jak na kartce”: primy i zapis Leibniza (`x'`, `x''`, `dx/dt`, `d2x/dt2`, `d^2x/dt^2`), `e^(-t)` i `exp(-t)`, mnożenie domyślne, warunki po przecinku lub średniku; B) tylko primy i `exp()`, jawne `*`; C) zapis jak w LaTeX. Rekomendacja: A. Zapisz decyzję D24 i tabelę zapisu w docs/DSL.md.
  Gotowe, gdy: decyzja użytkownika zapisana, tabela zapisu (co wpisać → jak to wygląda) w docs/DSL.md.

- [x] **LWE-002** Tokenizer zadań — M14 — po: LWE-001
  Zrób: `TaskTokenizer`: liczby (całkowite, ułamki `1/2` jako dzielenie, dziesiętne z kropką i przecinkiem), zmienne `t`, `s`, nazwy funkcji niewiadomych (jedna litera, opcjonalnie z indeksem `x1`, `i_L`), funkcje (`e`, `exp`, `sin`, `cos`, `sinh`, `cosh`, `sqrt`), `1(t)`, `u(t)`, `δ(t)`/`delta(t)`, primy (`'`, `′`, `″`), `d/dt`, `dx/dt`, `d2x/dt2`, `d^2x/dt^2`, `0+`, `0⁺`, `0-`, potęgi `^`, `²`, `³`, nawiasy, `=`, `,`, `;`, nowa linia; każdy token z pozycją.
  Gotowe, gdy: testy każdego rodzaju tokenu i wszystkich zapisów z PDF użytkownika (pozycje w znakach).

- [x] **LWE-003** Wyrażenia funkcji czasu → `TimeExpr` — M14 — po: LWE-002, LTR-003
  Zrób: parser z pierwszeństwem działań i mnożeniem domyślnym (`2t`, `3te^(-2t)`, `t^2 e^(-t)`, `sin(3t)`, `e^(-2t)cos3t` — argument funkcji bez nawiasu do końca członu), `e^-t` jako `e^(-t)`; wynik w modelu `TimeExpr` z LTR-003; funkcje spoza modelu (np. `ln t`, `1/t`) dają komunikat „ta funkcja nie ma transformaty w tablicy”.
  Gotowe, gdy: testy (30 wyrażeń z oczekiwanym modelem, w tym niejednoznaczne: `e^-2t`, `sin 3t`, `2/3t`).

- [x] **LWE-004** Wyrażenia funkcji s — M14 — po: LWE-002
  Zrób: `F(s) = …`, `Y(s) = …` albo samo wyrażenie; reużycie `ExprParser` z mnożeniem domyślnym (`s^2(3s+1)`, `(s+2)(s-3)^2`), wynik `RationalFunction` w zmiennej s; czynnik `e^(-2s)` rozpoznany osobno (opóźnienie, LTR-017); nazwa funkcji (F, Y, X…) zachowana do wypisania wyniku (f(t), y(t), x(t)).
  Gotowe, gdy: testy (zadania 1–2 z PDF, ułamki piętrowe, opóźnienie, błąd „s w wykładniku tylko jako e^(−as)”).

- [x] **LWE-005** Równanie różniczkowe → `LinearOde` — M14 — po: LWE-003, LRR-001
  Zrób: `OdeParser`: lewa = prawa; niewiadoma rozpoznana sama (litera z pochodną albo zapisana jako `z(t)`); pochodne w każdym zapisie z LWE-001; mnożnik przed nawiasem (`1/2(dz/dt + z)`); wyrazy wymuszenia po obu stronach przeniesione na prawą (`3x' + e^(-t) + x = 4` → `3x' + x = 4 − e^(-t)`); `z(t)` i `z` znaczą to samo; wynik z zachowaniem postaci oryginalnej do pokazania w krokach.
  Gotowe, gdy: testy zadań 3–6 z PDF (model: rząd, współczynniki, wymuszenie, niewiadoma) i 20 innych zapisów.

- [x] **LWE-006** Warunki początkowe — M14 — po: LWE-005
  Zrób: `z(0)=2`, `z(0+)=2`, `z(0⁺)=2`, `x'(0)=4`, `dv(0+)/dt = 4`, `dv/dt(0)=4`, `v'(0⁺) = 4`; sprawdzenie liczby warunków względem rzędu: brakujące przyjęte jako 0 z wyraźną notatką w rozwiązaniu („nie podano y′(0⁺), przyjmuję 0”); nadmiarowe i sprzeczne — błąd po polsku; `0-` zachowane (różnica przy δ, LRR-012).
  Gotowe, gdy: testy wszystkich zapisów i komunikatów.

- [x] **LWE-007** Układy równań — M14 — po: LWE-006
  Zrób: kilka równań w osobnych liniach lub po średniku, wspólne warunki początkowe; niewiadome rozpoznane ze wszystkich równań; liczba równań = liczba niewiadomych, inaczej komunikat.
  Gotowe, gdy: testy (układ 2×2 i 3×3, błąd liczby równań).

- [x] **LWE-008** Rozpoznanie rodzaju zadania — M14 — po: LWE-005, LWE-004
  Zrób: `TaskClassifier`: `F(s) = …` → oryginał; `f(t) = …` lub wyrażenie z t → transformata; równanie z pochodną → równanie różniczkowe; kilka równań → układ; `f*g`, `splot` → splot; słowa z nagłówka zestawu („Znaleźć oryginał”, „Rozwiązać równania”) wzmacniają wybór; niejednoznaczność → pytanie z wyborem w oknie (zwracana lista kandydatów).
  Gotowe, gdy: testy (wszystkie zadania z PDF rozpoznane, 10 niejednoznacznych przypadków zwraca kandydatów).

- [ ] **LWE-009** Zestaw zadań z jednego tekstu — M14 — po: LWE-008
  Zrób: podział tekstu na zadania po numerach (`1.`, `2)`, `Zad. 3`), nagłówki rodzaju dotyczą kolejnych zadań do następnego nagłówka, tekst w nawiasach i wielokropki („… (1)”) pomijane; każde zadanie z numerem z oryginału i zakresem w tekście.
  Gotowe, gdy: test tekstu przepisanego z PDF użytkownika (6 zadań z właściwymi rodzajami) i zestawów z pustymi liniami.

- [ ] **LWE-010** Komunikaty błędów z propozycją poprawki — M14 — po: LWE-005
  Zrób: każdy błąd: co jest nie tak, gdzie (zakres znaków), jak poprawić; propozycje: brakujący nawias, `e-t` → „czy chodziło o e^(−t)?”, `x''+4x'+4=0` → „brakuje x przy 4?”, nieznana funkcja, dwie niewiadome w jednym równaniu, równanie nieliniowe (`x·x'`, `x^2`, `sin x`) → „metoda Laplace’a działa dla równań liniowych o stałych współczynnikach”, współczynnik z t (`t·x'`) → to samo; nigdy „parse error”.
  Gotowe, gdy: testy 25 błędnych zapisów (komunikat, zakres, propozycja).

- [ ] **LWE-011** Ładny zapis zadania i round-trip — M14 — po: LWE-007
  Zrób: `TaskPrinter`: model → `MathNode` (ułamki pochodnych d²v/dt² albo primy — według zapisu użytkownika) i → tekst kanoniczny; własność: `parse(print(m)) == m`.
  Gotowe, gdy: testy własności na 200 losowych modelach (stałe ziarno, przy błędzie ziarno i najmniejszy przypadek).

- [ ] **LWE-012** Zestaw użytkownika jako wzorzec zapisu — M14 — po: LWE-009
  Zrób: plik `examples/laplace/zestaw-1.zad` z sześcioma zadaniami z PDF użytkownika w zapisie „jak na kartce”, oraz te same zadania w trzech innych zapisach (primy, Leibniz, `exp`); służy też jako przykłady dla AI (LDZ-025).
  Gotowe, gdy: test (wszystkie zapisy dają identyczne modele).

- [ ] **LWE-013** Format pliku `.zad` — M14 — po: LWE-009
  Zrób: plik tekstowy UTF-8: linia `# BlokLab zadania 1`, tytuł, zadania w zapisie użytkownika, opcjonalne linie `oczekiwane: …` (jak w `.blok`) i ustawienia (`postać: sin-cos`); odczyt odporny na stare wersje (pole wersji, migracja).
  Gotowe, gdy: testy round-trip, wersji i błędnego pliku (polski komunikat).

- [ ] **LWE-014** Testy losowe parsera — M14 — po: LWE-010
  Zrób: losowe napisy z alfabetu zadań i losowe mutacje poprawnych zadań: parser nigdy nie rzuca wyjątku, zawsze zwraca model albo polski komunikat z zakresem w granicach tekstu; czas < 10 ms na zadanie.
  Gotowe, gdy: 10 000 przypadków ze stałym ziarnem zielone.

- [ ] **LWE-015** Dokumentacja zapisu — M14 — po: LWE-013
  Zrób: docs/DSL.md „Zapis zadań z Laplace’a”: tabela zapisów, przykłady z zestawu, komunikaty błędów; docs/GLOSSARY.md: oryginał, transformata, warunek początkowy, residuum, ułamki proste (PL ↔ EN ↔ kod).
  Gotowe, gdy: przykłady z dokumentu przechodzą przez parser (test czyta bloki kodu z docs/DSL.md).
