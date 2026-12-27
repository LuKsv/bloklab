# Słownik pojęć (PL ↔ EN ↔ kod)

| Po polsku (UI, dokumenty) | Po angielsku | W kodzie |
|---|---|---|
| schemat blokowy | block diagram | `Diagram` |
| element schematu | element | `Element` |
| blok | block | `BlockElement` |
| transmitancja (operatorowa) | transfer function | `RationalFunction` (wartość), `Value` (tekst wyrażenia) |
| transmitancja zastępcza / wypadkowa | equivalent / overall transfer function | wynik solvera |
| węzeł sumacyjny, sumator | summing junction / summing point | `SumElement` |
| wejście sumatora, znak | summing input, sign | `SumInput`, `Sign` |
| węzeł zaczepowy, rozgałęzienie | pickoff / takeoff / branch point | `BranchElement` |
| odgałęzienie | branch (one outgoing wire of a branch point) | `Wire` z `BranchElement` |
| wejście (sygnał zadany) | input (reference) | `InputElement` |
| zakłócenie | disturbance | `InputElement` (np. `Z`) |
| wyjście | output | `OutputElement` |
| uchyb | error signal | wyjście wewnętrzne (np. `E`) |
| przewód, połączenie | wire, connection | `Wire` |
| port wejściowy / wyjściowy | input / output port | `PortRef` |
| połączenie szeregowe | series connection | reguła `series` |
| połączenie równoległe | parallel connection | reguła `parallel` |
| sprzężenie zwrotne (ujemne / dodatnie) | (negative / positive) feedback | reguła `feedback` |
| tor główny | forward path (of a loop) | |
| tor sprzężenia zwrotnego | feedback path | |
| przeniesienie węzła przed / za blok | moving a point ahead of / past a block | reguły `branch-before-block`, `branch-after-block`, `sum-after-block`, `sum-before-block` |
| blok kompensujący | compensating block | |
| pętle zazębione | interlocked (overlapping) loops | |
| graf przepływu sygnałów | signal-flow graph | `SignalFlowGraph` |
| ścieżka (w przód) | forward path | `MasonResult.Paths` |
| pętla | loop | `MasonResult.Loops` |
| pętle niestykające się | non-touching loops | |
| wyznacznik grafu Δ | graph determinant | `MasonResult.Delta` |
| wzór Masona | Mason's gain formula | `MasonSolver` |
| metoda równań / podstawiania | equation / substitution method | `SubstitutionSolver` |
| wzory Cramera | Cramer's rule | `CramerSolver` |
| zasada superpozycji | superposition principle | |
| biegun, zero | pole, zero | |
| odpowiedź skokowa / impulsowa | step / impulse response | |
| przeregulowanie | overshoot | |
| czas ustalania | settling time | |
| stabilność | stability | |
| kryterium Routha (–Hurwitza) | Routh(–Hurwitz) criterion | (M9) |
| uchyb ustalony | steady-state error | (M10) |
| charakterystyki częstotliwościowe (Bode, Nyquist) | frequency response (Bode, Nyquist) | (M11) |
| równania stanu | state-space equations | (M12) |
| krok rozwiązania | solution step | `SolutionStep` |
| kamień milowy | milestone | `M0`…`M12` w planie |

## Dział Laplace’a i edytor wzorów

| Po polsku (UI, dokumenty) | Po angielsku | W kodzie |
|---|---|---|
| równanie różniczkowe (liniowe, o stałych współczynnikach) | linear ODE with constant coefficients | `LinearOde` ([LinearOde.cs](../src/BlokLab.Engine/Laplace/Equations/LinearOde.cs)) |
| zadanie: równanie z warunkami | task | `OdeTask` |
| warunki początkowe | initial conditions | `OdeTask.Conditions` |
| niewiadoma funkcja | unknown function | `LinearOde.Unknown` |
| parametr (stała literowa) | parameter | `LinearOde.Parameters` |
| wymuszenie (prawa strona) | forcing | `LinearOde.Forcing` |
| skok opóźniony, impuls | delayed step, impulse | `ShiftedInput` |
| odczytanie równania | parsing | `OdeParser` ([OdeParser.cs](../src/BlokLab.Engine/Laplace/Equations/OdeParser.cs)) |
| rozwiązanie równania | solving | `OdeSolver` ([OdeSolver.cs](../src/BlokLab.Engine/Laplace/Equations/OdeSolver.cs)), `OdeSolution` |
| edytor wzorów | equation editor | `EquationEditor` ([EquationEditor.cs](../src/BlokLab.WinForms/Formulas/EquationEditor.cs)) |
| wzór w edytorze (dokument) | equation document | `EquationDocument` ([EquationDocument.cs](../src/BlokLab.Editing/Equations/EquationDocument.cs)) |
| element wzoru: znak, ułamek, potęga | node: symbol, fraction, power | `EquationNode`, `EquationSymbol`, `EquationFraction`, `EquationPower` |
| wiersz wzoru (licznik, mianownik, wykładnik) | row | `EquationRow` |
| kursor, zaznaczenie | caret, selection | `EquationCaret`, `EquationSelection` |
| okno działu Laplace’a | Laplace window | `LaplaceForm` ([LaplaceForm.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.cs)) |
| oryginał (funkcja czasu f(t)) | original, time function | `TimeExpr` ([TimeExpr.cs](../src/BlokLab.Engine/Laplace/Time/TimeExpr.cs)) |
| transformata (Laplace’a) F(s) | Laplace transform | `RationalFunction` w zmiennej s; `ForwardTransform`, `PropertyTransform` |
| znajdź oryginał (transformata odwrotna) | inverse transform | `OriginalExplainer` ([OriginalExplainer.cs](../src/BlokLab.Engine/Laplace/Inverse/OriginalExplainer.cs)), `SFunctionTask` |
| warunek początkowy (w 0⁺ albo 0⁻) | initial condition | `OdeTask.Conditions`, `ConditionInstant` |
| residuum, metoda residuów | residue, residue method | `ResidueInverse` ([ResidueInverse.cs](../src/BlokLab.Engine/Laplace/Inverse/ResidueInverse.cs)), `ResiduePole` |
| ułamki proste (rozkład na) | partial fractions | `PartialFractionsExplainer`, `CompletingSquare`, `FractionPart` |
| rodzaj zadania | task kind | `LaplaceTaskKind`, `TaskClassifier` |
| zestaw zadań, zadanie zestawu | task set, set task | `TaskSetParser`, `SetTask` |
| plik zadań `.zad` | task file | `TaskFileFormat`, `TaskFile`, `FileTask` |
| problem zapisu (błąd z propozycją poprawki) | notation problem | `TaskProblem`, `TaskDiagnostics` |
| tekst kanoniczny zadania | canonical task text | `TaskPrinter` |
