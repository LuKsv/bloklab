# Instrukcje dla GitHub Copilot (BlokLab)

**Najpierw przeczytaj cały plik `AGENTS.md` w katalogu głównym repozytorium.** To główna instrukcja projektu; poniżej tylko skrót.

- Projekt: BlokLab, aplikacja w C# (.NET 10, Blazor WebAssembly) do rozwiązywania schematów blokowych krok po kroku, dokładnie (symbolicznie). Rozmawiaj z użytkownikiem po polsku.
- Gdy użytkownik napisze **GO** (także „go”, „dalej”, `/go`): wykonaj protokół GO z AGENTS.md §3:
  1. `git status` (cudze niezacommitowane zmiany: zapytaj); czerwony build: najpierw napraw.
  2. `dotnet run tools/plan.cs -- next` → następny krok (ID, plik, treść).
  3. Przeczytaj krok i wskazane dokumenty w `docs/`.
  4. Zrób dokładnie ten krok: kod + testy.
  5. `dotnet build` (0 ostrzeżeń) i `dotnet test` (zielone).
  6. Zmień `- [ ]` na `- [x]` przy kroku w `plan/…`.
  7. `git add -A`, `git commit -m "ID: tytuł kroku"`, `git push` (jeśli jest zdalne repozytorium).
  8. Krótki raport (co zrobione, testy, co sprawdzić, następny krok) i stop.
- Inne polecenia: `GO 3`, `GO <KATEGORIA>`, `GO <ID>`, `STATUS`, `PLAN`, `SPRAWDŹ`, `NAPRAW`, `POMYSŁ: …` (AGENTS.md §2).
- Najważniejsze zasady: matematyka dokładna (bez `double` w części symbolicznej), model niezmienny, wyniki deterministyczne, napisy interfejsu po polsku w `Ui.cs`, kod i komentarze po angielsku, żadnych nowych pakietów NuGet bez zgody, nie zmieniaj linii `oczekiwane` w `examples/`.
