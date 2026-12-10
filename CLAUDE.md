# CLAUDE.md

Wszystkie zasady projektu są w AGENTS.md (wczytany niżej). Ten plik dodaje tylko uwagi dla Claude Code.

@AGENTS.md

## Claude Code
- `/go` (plik `.claude/commands/go.md`) działa jak polecenie GO z AGENTS.md §2–3; samo słowo „GO” działa tak samo.
- Przy krokach z kilkoma częściami prowadź listę zadań, żeby użytkownik widział postęp.
- Polecenia `dotnet` i `git` uruchamiaj w terminalu z katalogu repozytorium.
- Cały kod (także okna Forms) piszesz Ty w VS Code; użytkownik w Visual Studio 2026 tylko ogląda okna w projektancie i uruchamia aplikację (F5). Okna pisz w kształcie `*.Designer.cs` (docs/PODZIAL.md). Wszystko w aplikacji Forms, web jest zamrożony (D17).
