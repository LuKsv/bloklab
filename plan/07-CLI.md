# CLI — Narzędzie konsolowe `bloklab`

Cel: rozwiązywanie plików `.blok` z terminala. Przydaje się do testów, CI i agentom AI (sprawdzenie silnika bez przeglądarki).
Projekt: `src/BlokLab.Cli` (bez zewnętrznych bibliotek do argumentów).

- [!] **CLI-001** Szkielet i polecenie check — M2 — po: SET-002, DSL-005
  Zrób: `bloklab help`, `bloklab version`, `bloklab check <plik>` (parsowanie + walidacja, błędy z liniami); kod wyjścia 0/1.
  Gotowe, gdy: `dotnet run --project src/BlokLab.Cli -- check examples/01-pojedyncza-petla.blok` → „OK”; plik z błędem → lista błędów i kod 1.
  Blokada: wymagany przykład kończy się błędem parsera „Y nie jest zadeklarowanym wyjściem” mimo deklaracji wyjścia Y; potrzebna diagnoza rozbieżności parsera przed wdrożeniem CLI.

- [ ] **CLI-002** Polecenie solve (Mason) — M2 — po: CLI-001, MAS-010, STP-003
  Zrób: `bloklab solve <plik> [--para Y/U] [--format unicode|text|latex] [--szczegoly]`: transmitancje dla wszystkich par lub wybranej; z `--szczegoly` pełny opis metody Masona; wynik po podstawieniu wartości, gdy są.
  Gotowe, gdy: `solve examples/07-ogata-zazebione.blok` daje wynik zgodny z oczekiwaniem; format `text` wczytuje się parserem wyrażeń.

- [ ] **CLI-003** solve --metoda rownania — M2 — po: CLI-002, ROW-006
  Zrób: `--metoda mason|rownania|cramer` wybiera opis rozwiązania.
  Gotowe, gdy: dla przykładu 06 wszystkie trzy metody dają ten sam wynik.

- [ ] **CLI-004** solve --kroki (przekształcenia) — M4 — po: CLI-002, RED-026
  Zrób: `--metoda przeksztalcenia` wypisuje kroki przekształceń (tekst z `SolutionTextWriter`).
  Gotowe, gdy: przykład 07 wypisuje komplet kroków zakończonych poprawnym wynikiem.

- [ ] **CLI-005** Polecenie test — M2 — po: CLI-002, EX-002
  Zrób: `bloklab test <folder>`: dla każdego `.blok` sprawdza wszystkie `oczekiwane` (Mason i Cramer), podsumowanie „15/15 OK”, kod 1 przy błędzie; dodaj ten krok do CI.
  Gotowe, gdy: `bloklab test examples` → wszystko OK; krok w `.github/workflows/ci.yml`.
