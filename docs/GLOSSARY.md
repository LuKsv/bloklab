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
