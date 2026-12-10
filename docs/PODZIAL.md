# Podział pracy: agent i użytkownik

Stan na 2026-12-10 (zmiana planów tego samego dnia): **cały kod, także okna Forms, pisze jeden agent w VS Code.** Wszystko robimy w aplikacji Windows Forms (D17); web jest zamrożony. Okna powstają w tym samym kształcie, jaki generuje projektant (`*.Designer.cs` z `InitializeComponent`, kontrolki jako pola, napisy z `Ui.cs`), więc Visual Studio otwiera je w projektancie jak własne.

## Role

| Kto | Gdzie pracuje | Za co odpowiada |
|---|---|---|
| **Agent** | Claude Code w VS Code | wszystko: logika (Algebra, Engine, Editing, Cli), okna (`src/BlokLab.WinForms`), testy, dokumenty, kroki planu (`GO`, także `GO WIN`) |
| **Użytkownik** | Visual Studio | tylko sprawdza: otwiera okna w projektancie, uruchamia program (F5), zgłasza co wygląda źle (zrzut ekranu), podejmuje decyzje, pokazuje projekt na zajęciach. Kodu w Visual Studio nie pisze. |

## Zasady

1. **Pliki edytuje tylko agent w VS Code.** Gdy użytkownik zmieni coś w projektancie, zapisuje (Ctrl+S) przed następnym `GO`; po zmianach agenta zamyka i otwiera kartę projektanta (VS pyta o przeładowanie: „Tak”).
2. **Przed pracą:** `git pull --rebase --autostash`. **Po kroku:** commit `ID: Tytuł` i `git push` (AGENTS.md §3). Dodawaj tylko swoje pliki (`git add <ścieżki>`), nie `git add -A`.
3. **Build i testy zielone przed pushem** (`dotnet build`, 0 ostrzeżeń; `dotnet test tests/BlokLab.<X>.Tests`).
4. Pliki `*.csproj.user`, `.vs/`, `bin/`, `obj/` nie trafiają do gita.
5. Zwykłe `GO` wybiera najpierw kroki WIN (okna), potem resztę.

## Co teraz (kolejka)

- **Agent:** `GO`: WIN-012 jest gotowe; dalej WIN-013 (odtwarzanie), WIN-014 (sprawdź mój krok), WIN-015..017, potem WIN-034..037 (braki względem weba), potem RED, IO, CHK.
- **Użytkownik:** F5 po każdym kroku okna, zrzut ekranu, jeśli coś nie gra.
