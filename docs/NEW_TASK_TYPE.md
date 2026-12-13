# Jak dodać nowy typ zadania

Typ zadania to jedna klasa w `src/BlokLab.Engine/Tasks/`, która mówi, jak się nazywa i jak zamienia wpisany tekst na rozwiązania krok po kroku. Okno „Zadania” (Widok → Zadania…), panel rozwiązania, wzory, kopiowanie i komunikaty błędów są wspólne, więc nowy typ **nie wymaga żadnego kodu okna**: wystarczy go wpisać do rejestru.

Wzorce w kodzie: `BlockDiagramTaskType` (schemat blokowy), `StabilityTaskType`, `SteadyStateTaskType`, `ResponseTaskType`, `PartialFractionsTaskType`.

## 1. Kontrakt: `ITaskType`

Plik `src/BlokLab.Engine/Tasks/ITaskType.cs`. Typ podaje sześć właściwości i metodę:

| Członek | Znaczenie | Przykład z typu „schemat blokowy” |
|---|---|---|
| `Id` | stały identyfikator, małymi literami, bez spacji (zapisywany w plikach i linkach) | `"schemat"` |
| `Name` | nazwa na kafelku (po polsku) | `"Schemat blokowy"` |
| `Description` | jedno zdanie o tym, co typ rozwiązuje | „Transmitancja układu ze schematu blokowego: wzór Masona i równania sygnałów.” |
| `IconName` | nazwa ikony (plik zestawu ikon bez rozszerzenia) | `"block"` |
| `Route` | trasa strony typu w wersji webowej (zamrożonej), zaczyna się od `/` | `"/"` |
| `Example` | przykładowe dane we własnym formacie typu; przycisk „Wstaw przykład” i test go używają | `"wejścia: U\nwyjścia: Y\n\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n"` |
| `Solve(string input)` | rozwiązuje zadanie; błędy w tekście wracają jako komunikaty, **nigdy jako wyjątek** | patrz niżej |

`Solve` zwraca `TaskResult`:

- sukces: `new TaskResult(solutions)`, gdzie `solutions` to lista `Solution` (tytuł, metoda, ponumerowane kroki z wzorami, wynik, ostrzeżenia, „sprawdzone metodami”);
- porażka: `TaskResult.Failure(komunikaty)`, co najmniej jeden komunikat po polsku mówiący, co poprawić (docs/UX.md §7; bez słów „null”, „exception”, „parse error”).

Typ „schemat blokowy” robi to tak (skrót z `BlockDiagramTaskType.Solve`):

```csharp
BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(input);
if (parsed.Diagram is not Diagram diagram)
{
    return TaskResult.Failure(parsed.Errors.Select(error => $"Wiersz {error.Line}: {error.Message}"));
}

CrossCheck.Verify(diagram);
List<Solution> solutions = [];
foreach (MasonResult result in MasonSolver.SolveAll(diagram))
{
    solutions.Add(MasonExplainer.Explain(diagram, result));
    solutions.Add(CramerExplainer.Explain(diagram, result.InputName, result.OutputName));
}

return new TaskResult(solutions);
```

Typy, których wejściem jest funkcja zmiennej s, czytają ją wspólnym `TaskInput.Function(input, out error)` (`TaskInput.cs`), który zamienia błąd składni na polski komunikat (przykład: `PartialFractionsTaskType`).

## 2. Kroki

1. **Silnik najpierw.** Logika (matematyka, wyjaśnienia kroków) idzie do `BlokLab.Engine` albo `BlokLab.Algebra`, nie do typu zadania. Typ ma być cienką warstwą: czyta wejście, wywołuje solver, zwraca `Solution`. Zasady z AGENTS.md §4 obowiązują: matematyka dokładna (`BigRational`, bez `double` poza `Engine/Numeric`), model niezmienny, wynik deterministyczny.
2. **Każdy wynik sprawdź drugą metodą** (priorytet 1 projektu) i wpisz ją w `Solution.VerifiedBy`, np. „kryterium Routha” i „kryterium Hurwitza” w `StabilityTaskType`.
3. **Klasa typu**: nowy plik `src/BlokLab.Engine/Tasks/NazwaTaskType.cs` (jeden publiczny typ na plik, `sealed`, komentarze XML przy publicznych członkach, napisy dla studenta po polsku).
4. **Rejestr**: dopisz instancję do `TaskTypeRegistry.Default` w `TaskTypeRegistry.cs`. Kolejność na liście to kolejność domyślna kafelków (ostatnio użyty typ jest w oknie i tak pierwszy). Rejestr sam odrzuci pusty lub zduplikowany `Id` albo `Id` z wielką literą.
5. **Testy** (w tym samym commicie, `tests/BlokLab.Engine.Tests/Tasks/`):
   - przykład typu się rozwiązuje (`EveryTypesExample_Solves` w `NewTaskTypesTests` sprawdza to dla wszystkich typów w rejestrze automatycznie);
   - **zaktualizuj** `Registry_ListsAllTypesWithUniqueIds` w `NewTaskTypesTests` (lista identyfikatorów);
   - zadania wzorcowe z wynikiem policzonym ręcznie (wzór: `SteadyStateWorkedTasksTests`: dane, wynik z kartki, obie drogi zgodne);
   - błędne wejście: puste, z literówką, z parametrem tam, gdzie go nie wolno; wynik to `Succeeded == false` i polski komunikat, nigdy wyjątek (wzór: `Fractions_BadInput_NeverThrows`).
6. **Okno Forms.** Kafelek, przycisk „Wstaw przykład”, „Rozwiąż” i lista rozwiązań powstają same z rejestru (`TasksForm`). Dopisz tylko test okna w `tests/BlokLab.WinForms.Tests/Pages/TasksFormTests.cs`, jeśli typ ma coś szczególnego; test `EveryTypeSolvesItsOwnExample` obejmie go od razu.
7. **Plan.** Kroki typu zadania mają własną kategorię w `plan/` (np. `21-STB.md`, `22-UCH.md`). Po zmianie planu: `dotnet run tools/plan.cs -- check`.

## 3. Lista kontrolna przed commitem

- [ ] `Id` małymi literami, bez spacji, unikalny.
- [ ] `Example` rozwiązuje się bez błędu.
- [ ] Błędne dane dają polski komunikat, nie wyjątek.
- [ ] Wynik ma `VerifiedBy` z drugą metodą (albo jawne ostrzeżenie, dlaczego jej nie ma).
- [ ] Typ jest w `TaskTypeRegistry.Default`, a test `Registry_ListsAllTypesWithUniqueIds` zaktualizowany.
- [ ] Zadania wzorcowe mają wynik policzony ręcznie, nie skopiowany z programu.
- [ ] `dotnet build` bez ostrzeżeń i `dotnet test` zielony.
