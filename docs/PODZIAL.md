# Podział pracy: dwa agenci i użytkownik

Stan na 2026-12-10: wszystko robimy w aplikacji Windows Forms (D17); web jest zamrożony. Postęp: 255 z 354 kroków. Silnik (`Algebra`, `Engine`, `Editing`) działa i ma testy. Okna `LoginForm`, `StartForm`, `MainForm`, `ExpressionForm` i `FormulaPreviewForm` mają pliki `*.Designer.cs`; `MainForm` otwiera się w projektancie Visual Studio.

## Role

| Kto | Gdzie pracuje | Za co odpowiada | Pliki |
|---|---|---|---|
| **Agent L** (logika) | Claude Code w VS Code | silnik i logika bez okna: reguły przekształceń (RED), zapis i odczyt plików, eksport (IO), sprawdzanie kroków (CHK), liczby (NUM), testy | `src/BlokLab.Algebra`, `Engine`, `Editing`, `Cli`, `tests/` (poza WinForms), `examples/`, `docs/MATH.md` |
| **Agent O** (okna) | Claude Code w Visual Studio | wygląd i zachowanie okien Forms: projektant (`*.Designer.cs`), układ, kolory, skróty, okna dialogowe, kroki WIN | `src/BlokLab.WinForms`, `tests/BlokLab.WinForms.Tests`, `docs/UX.md` |
| **Użytkownik** | Visual Studio, F5 | otwiera okna w projektancie, uruchamia program, zgłasza co wygląda źle (zrzut ekranu), podejmuje decyzje (`(decyzja)` w planie), pokazuje projekt na zajęciach | |

## Zasady, żeby się nie psuć nawzajem

1. **Każdy rusza tylko swoje pliki** (tabela wyżej). Wspólne pliki (`plan/*.md`, `docs/DECISIONS.md`, `AGENTS.md`) edytuje tylko ten, kto robi dany krok, i tylko linie tego kroku.
2. **Przed pracą:** `git pull --rebase`. **Po kroku:** commit `ID: Tytuł` i `git push` (AGENTS.md §3). Jeśli push się nie uda przez cudzy commit: `git pull --rebase` i jeszcze raz.
3. **Kroki:** Agent O bierze kroki kategorii WIN (`GO WIN`). Zwykłe `GO` wybiera najpierw WIN, więc Agent L zawsze podaje kategorię: `GO RED`, `GO IO`, `GO CHK` itd.
4. **Krok z logiką i oknem naraz** (np. eksport): Agent L robi logikę w `Engine`/`Editing` z testami i wypycha; dopisuje krok WIN dla okna; Agent O go bierze.
5. **Build i testy zielone przed pushem** (`dotnet build`, 0 ostrzeżeń; `dotnet test tests/BlokLab.<X>.Tests`).
6. **Obaj pracujemy w tym samym folderze**, więc nigdy `git add -A`: dodawaj tylko swoje pliki (`git add <ścieżki>`), a przed `git pull` użyj `git pull --rebase --autostash` (cudze niezacommitowane zmiany nie mogą ginąć ani wpadać do cudzego commita).
7. Pliki `*.csproj.user`, `.vs/`, `bin/`, `obj/` nie trafiają do gita.

## Co teraz (kolejka)

- **Agent O:** (1) sprawdzić w projektancie wszystkie 5 okien i poprawić to, co się nie otwiera lub wygląda krzywo; (2) `GO WIN`: WIN-012 (krok po kroku z rysunkiem), WIN-013 (odtwarzanie), WIN-014 (sprawdź mój krok), WIN-015, WIN-016, WIN-017.
- **Agent L:** `GO RED` (RED-028 i dalej), potem logika zapisu (IO-001 do IO-003), eksport (IO-005 do IO-007). Kroki weba (IO-004 link do udostępnienia) pomija i pyta użytkownika.
- **Użytkownik:** F5 po każdym kroku okna, zrzut ekranu, jeśli coś nie gra.
