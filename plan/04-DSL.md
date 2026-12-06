# DSL — BlokScript (zapis tekstowy schematu)

Cel: parser i drukarka plików `.blok` dokładnie wg specyfikacji.
Dokumenty: docs/DSL.md (źródło prawdy), examples/*.blok.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Diagrams.Script`).

- [x] **DSL-001** Tokenizer BlokScript — M2 — po: MOD-003, ALG-018
  Zrób: linie i instrukcje (`;`), komentarze `#`, słowa kluczowe we wszystkich wariantach (docs/DSL.md §4), nazwy, strzałki `->` i `→`, znaki, `[wyrażenie]` (z zagnieżdżonymi nawiasami), `=`, `@`, liczby; pozycje (linia, kolumna).
  Gotowe, gdy: tokeny dla wszystkich plików z `examples/` bez błędów; testy przypadków brzegowych.

- [x] **DSL-002** Parser: tytuł i deklaracje — M2 — po: DSL-001
  Zrób: `tytuł:`, `wejścia:`, `wyjścia:`, `sumatory:`, `węzły:`, `bloki:` (z wariantami), sprawdzanie nazw.
  Gotowe, gdy: testy deklaracji i błędów (zła nazwa, powtórzona deklaracja).

- [x] **DSL-003** Parser: łańcuchy połączeń — M2 — po: DSL-002, MOD-007
  Zrób: rodzaje elementów wg docs/DSL.md §3, łańcuchy, znaki przy sumatorach, kolejność wejść sumatora, bloki anonimowe `[…]` (nazwa z `Naming`), automatyczne rozgałęzienia, gdy element jest źródłem kilka razy (tworzone po wczytaniu wszystkich łańcuchów, w kolejności pierwszego użycia źródła, nazwa z `Naming`).
  Gotowe, gdy: przykłady 01–15 dają schematy; w 02-uchyb powstaje rozgałęzienie P2 z wyjściami do G1 i E; w 13 bloki G1, G2, G3.

- [x] **DSL-004** Parser: wartości i oczekiwania — M2 — po: DSL-003, MOD-008
  Zrób: `nazwa = wyrażenie` (blok albo parametr), `oczekiwane Y/U = …` zapisane w `Diagram.Expectations` (z informacją: symbolicznie czy liczbowo wg docs/DSL.md §6).
  Gotowe, gdy: wszystkie oczekiwania z `examples/` wczytane; zły wybór pary (np. `Y/Q` bez wejścia Q) daje błąd.

- [x] **DSL-005** Komunikaty błędów — M2 — po: DSL-004
  Zrób: wszystkie błędy z docs/DSL.md §8 (i inne wykryte), zbierane razem, z linią i kolumną; na końcu walidacja `DiagramValidator`.
  Gotowe, gdy: ≥ 15 testów z dokładną treścią komunikatu.

- [x] **DSL-006** Drukarka BlokScript — M2 — po: DSL-004
  Zrób: `BlokScriptPrinter.Print(diagram)` wg docs/DSL.md §9, deterministycznie.
  Gotowe, gdy: Parse(Print(d)) jest strukturalnie równe d dla wszystkich przykładów.

- [ ] **DSL-007** Pozycje i orientacja w tekście — M3 — po: DSL-006, LAY-001
  Zrób: `@Nazwa x,y [odwrócony]` w parserze i drukarce (drukarka dopisuje pozycje, gdy schemat je ma).
  Gotowe, gdy: round-trip z pozycjami i orientacją.

- [!] **DSL-008** Dokumentacja zgodna z kodem — M2 — po: DSL-005
  Zrób: przejrzyj docs/DSL.md, zapisz rozbieżności; zmianę zasad języka uzgodnij z użytkownikiem; przykłady z dokumentu przenieś do testów.
  Gotowe, gdy: każdy przykład z docs/DSL.md wczytuje się w teście.
  Blokada: docs/DSL.md §§4, 7 zawiera składnię @Nazwa x,y i odwrócony, lecz jej implementacja jest zaplanowana w DSL-007 po LAY-001; DSL-008 wymaga testu każdego przykładu z dokumentacji. Potrzebna decyzja, czy przenieść DSL-007 przed DSL-008, czy odłożyć ten przykład/wymóg.

- [ ] **DSL-009** Drukarka: łańcuchy i stały tekst — M3 — po: DSL-006
  Zrób: `BlokScriptPrinter` wypisuje dziś każde połączenie w osobnej linii, a docs/DSL.md §9 wymaga łańcucha toru głównego, potem sprzężeń. Do tego tekst ustala się dopiero po drugim przejściu: `Print(Parse(Print(d))) ≠ Print(d)` w około połowie losowych schematów (parser tworzy elementy w kolejności pierwszego użycia w łańcuchach, a drukarka deklaruje je w kolejności schematu). Widok „Tekst” w edytorze (synchronizacja w obie strony) potrzebuje stałego tekstu.
  Gotowe, gdy: przykłady drukują się łańcuchami jak w docs/DSL.md §1; test na 500 losowych schematach: `Print(Parse(Print(d))) == Print(d)` i transmitancje bez zmian.
