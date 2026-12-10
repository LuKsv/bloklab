# STP — Model rozwiązania krok po kroku

Cel: wspólny model rozwiązania (kroki, tekst ze wzorami, odwołania do elementów) dla wszystkich metod i przyszłych typów zadań.
Dokumenty: docs/ARCHITECTURE.md §5, docs/UX.md §4.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Solutions`).

- [x] **STP-001** Tekst ze wzorami (RichText) — M2 — po: ALG-020
  Zrób: `RichText` (segmenty: Text, Math(MathNode, w linii / blokowo), Ref(Id elementów, etykieta), Strong), budowniczy, `ToPlainText()` (Unicode).
  Gotowe, gdy: testy budowania i tekstu.

- [x] **STP-002** Solution i SolutionStep — M2 — po: STP-001
  Zrób: niezmienne `Solution` (Title, Method, Steps, Result: MathNode, Warnings, VerifiedBy: lista metod zgodnych) i `SolutionStep` (Number, Title, RuleId, Body: RichText, Formulas, Snapshot: obiekt np. Diagram, Highlights: dodane/usunięte/zmienione Id).
  Gotowe, gdy: testy tworzenia.

- [x] **STP-003** Tekstowy zapis rozwiązania — M2 — po: STP-002, ALG-025
  Zrób: `SolutionTextWriter` → czytelny tekst Unicode z numeracją kroków (dla CLI i testów zatwierdzonych tekstów z docs/TESTING.md §4).
  Gotowe, gdy: test zatwierdzonego tekstu dla rozwiązania zbudowanego ręcznie.

- [x] **STP-004** Eksport Markdown i LaTeX — M7 — po: STP-003, ALG-026
  Zrób: `SolutionMarkdownWriter` (nagłówki kroków, wzory `$$…$$`) i `SolutionLatexWriter` (fragment dokumentu, `align*`).
  Gotowe, gdy: testy zatwierdzonych tekstów.
