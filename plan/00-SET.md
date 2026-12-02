# SET — Fundament

Cel: rozwiązanie .NET, projekty, testy i CI gotowe do pracy krokami GO.
Dokumenty: docs/ARCHITECTURE.md §1, docs/DEV.md, AGENTS.md §4.

- [!] **SET-001** Sprawdź środowisko — M0
  Zrób: uruchom `dotnet --version` (wymagane ≥ 10.0.100), `git --version`, `dotnet run tools/plan.cs -- check`. Jeśli brakuje .NET 10 SDK: oznacz krok `[!]`, podaj użytkownikowi link z docs/DEV.md i zatrzymaj się.
  Gotowe, gdy: wszystkie trzy polecenia działają; w odpowiedzi podajesz wersje .NET i Git.
  Blokada: brak .NET SDK (są tylko środowiska uruchomieniowe 8.0.11; Git 2.56.1 jest). Potrzebna instalacja .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0

- [ ] **SET-002** Utwórz rozwiązanie i projekty — M0 — po: SET-001
  Zrób: w katalogu głównym: `dotnet new sln -n BlokLab` (powstaje BlokLab.slnx); `dotnet new classlib` dla `src/BlokLab.Algebra` i `src/BlokLab.Engine`; `dotnet new console` dla `src/BlokLab.Cli`; `dotnet new blazorwasm -e` dla `src/BlokLab.Web` (standalone, bez przykładowych stron). Referencje jak w docs/ARCHITECTURE.md §1 (Engine → Algebra, Web → Engine + Algebra, Cli → Engine). Dodaj wszystko do slnx, usuń `Class1.cs`. Cli wypisuje „BlokLab”.
  Gotowe, gdy: `dotnet build` przechodzi; `dotnet run --project src/BlokLab.Cli` wypisuje „BlokLab”.

- [ ] **SET-003** Wspólne ustawienia kompilacji — M0 — po: SET-002
  Zrób: `Directory.Build.props` w katalogu głównym: `Nullable` enable, `ImplicitUsings` enable, `LangVersion` latest, `TreatWarningsAsErrors` true, `EnforceCodeStyleInBuild` true, `Deterministic` true, `Version` 0.1.0. Usuń powtórzenia z plików csproj. W Web i Cli: `InvariantGlobalization` true. Uwaga: `tools/plan.cs` też dziedziczy te ustawienia, ma się kompilować bez ostrzeżeń.
  Gotowe, gdy: `dotnet build` daje 0 ostrzeżeń; `dotnet run tools/plan.cs -- status` dalej działa.

- [ ] **SET-004** Projekty testów (xUnit v3) — M0 — po: SET-003
  Zrób: `Directory.Packages.props` (`ManagePackageVersionsCentrally`), aktualne stabilne wersje: `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`. Projekty `tests/BlokLab.Algebra.Tests` i `tests/BlokLab.Engine.Tests` zgodnie z dokumentacją xUnit v3 (projekt testów jest programem: `OutputType` Exe), referencje do testowanych projektów, dodane do slnx; po jednym teście „dymnym”.
  Gotowe, gdy: `dotnet test` uruchamia 2 testy i oba przechodzą.

- [ ] **SET-005** CI na GitHub Actions — M0 — po: SET-004
  Zrób: sprawdź `.github/workflows/ci.yml` (sprawdza plan, a gdy istnieje BlokLab.slnx: build i testy). Dodaj pamięć podręczną NuGet i publikowanie wyników testów (np. podsumowanie w kroku). Wypchnij zmiany i sprawdź wynik w zakładce Actions (`gh run list`, jeśli jest `gh`; inaczej poproś użytkownika o sprawdzenie).
  Gotowe, gdy: CI na main jest zielone; w README.md jest odznaka statusu CI.

- [ ] **SET-006** Styl kodu i formatowanie — M0 — po: SET-003
  Zrób: przejrzyj `.editorconfig` (już jest), dopasuj reguły do AGENTS.md §4 (przestrzenie nazw w zakresie pliku, nazwy pól `_camelCase`, `var` gdy typ widać), uruchom `dotnet format`.
  Gotowe, gdy: `dotnet format --verify-no-changes` przechodzi, build bez ostrzeżeń.
