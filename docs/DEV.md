# Środowisko programisty

## 1. Wymagane
- **.NET 10 SDK** (10.0.100 lub nowszy): https://dotnet.microsoft.com/download/dotnet/10.0 (sprawdzenie: `dotnet --version`).
- **Git** (sprawdzenie: `git --version`).
- **VS Code** z rozszerzeniem **C# Dev Kit** (albo Visual Studio 2026 / Rider).
- Agent AI do pracy krokami „GO”: GitHub Copilot (tryb Agent), Codex albo Claude Code.

## 2. Pierwsze uruchomienie
```
git clone https://github.com/LuKsv/bloklab.git
cd bloklab
dotnet run tools/plan.cs -- status     # postęp planu
dotnet build                           # od kroku SET-002 (gdy powstanie rozwiązanie)
dotnet test
```
Aplikacja (od kamienia M3):
```
dotnet watch --project src/BlokLab.Web     # otwiera przeglądarkę, odświeża po zmianach
```
Narzędzie konsolowe (od kamienia M2):
```
dotnet run --project src/BlokLab.Cli -- solve examples/07-ogata-zazebione.blok
```

## 3. Praca z agentem AI
1. Otwórz folder repozytorium w VS Code.
2. Otwórz czat agenta:
   - **Copilot**: okno Chat, tryb **Agent**. Instrukcje z `AGENTS.md` i `.github/copilot-instructions.md` wczytują się same (ustawienie `chat.useAgentsMdFile` jest w `.vscode/settings.json`). Możesz też wpisać `/go`.
   - **Codex** (rozszerzenie lub CLI): czyta `AGENTS.md` automatycznie.
   - **Claude Code**: czyta `CLAUDE.md` (który wczytuje `AGENTS.md`); możesz wpisać `/go`.
3. Wpisz **GO**. Agent zrobi jeden krok, uruchomi testy, zrobi commit i napisze, co dalej.
4. Pozostałe polecenia (`GO 3`, `GO EDI`, `STATUS`, `PLAN`, `SPRAWDŹ`, `NAPRAW`, `POMYSŁ: …`) są opisane w `AGENTS.md` §2.

Agent będzie prosił o zgodę na uruchamianie poleceń w terminalu (`dotnet build`, `dotnet test`, `git commit`). Możesz zezwalać za każdym razem albo dodać je do automatycznie dozwolonych w ustawieniach swojego agenta.
Jeśli agent działa w piaskownicy bez internetu (np. Codex), pierwsze `dotnet restore` może wymagać Twojej zgody na dostęp do sieci (pobranie pakietów NuGet).

## 3a. Wersja Windows Forms (od kroków WIN)
Wymaga Windows i .NET 10 SDK. Uruchomienie: `dotnet run --project src/BlokLab.WinForms`. Okno testowe ze wzorami (do porównania ze stroną): `dotnet run --project src/BlokLab.WinForms -- --wzory`. Na Linuksie/macOS projekty `*.WinForms*` tylko się kompilują (`EnableWindowsTargeting`), a `dotnet test` pomija ich testy; uruchamia je zadanie CI `windows`. Plik .exe (jeden, samodzielny, bez instalowania .NET; tylko Windows 64-bit): `dotnet publish src/BlokLab.WinForms -c Release -r win-x64 -o publish`, wynik `publish/BlokLab.WinForms.exe`; to samo robi zadanie CI `windows` i wrzuca plik jako artefakt „BlokLab-Forms-win-x64”. Ikona okna i pliku .exe (`src/BlokLab.WinForms/app.ico`) powstaje z logo strony: `powershell -File tools/winforms-icon.ps1` (po zmianie logo wygeneruj ją ponownie).

## 4. Przydatne polecenia
| Polecenie | Co robi |
|---|---|
| `dotnet run tools/plan.cs -- next` | następny krok planu |
| `dotnet run tools/plan.cs -- next --n 10` | kolejka 10 kroków |
| `dotnet run tools/plan.cs -- status` | postęp |
| `dotnet run tools/plan.cs -- check` | spójność planu |
| `dotnet run tools/comments.cs -- check src/BlokLab.Algebra` | linie kodu bez komentarza po polsku (D29) |
| `dotnet run tools/comments.cs -- same src/BlokLab.WinForms` | czy po dopisaniu komentarzy biblioteki są bajt w bajt takie jak w HEAD (kod się nie zmienił) |
| `dotnet test --filter "Category!=Perf"` | testy bez wydajnościowych |
| `dotnet format` | formatowanie kodu wg `.editorconfig` |
