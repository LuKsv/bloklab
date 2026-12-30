# RED — Przekształcenia krok po kroku

Cel: serce programu. Schemat użytkownika przekształcany tak, jak na zajęciach: proste redukcje, przenoszenie węzłów tylko gdy trzeba, każdy krok z rysunkiem, wzorem i automatyczną kontrolą.
Dokumenty: docs/MATH.md §2, §3, §8, §9 (źródło prawdy), docs/ARCHITECTURE.md §5–6.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Diagrams.Reduction`).
Każda reguła: osobna klasa, testy „przed/po” na małych schematach i kontrola, że transmitancja się nie zmienia.

- [x] **RED-001** Model przekształceń — M4 — po: MOD-012, STP-002, MAS-007
  Zrób: `ReductionState` (Diagram, transmitancje bloków w atomach oryginalnych bloków, licznik nazw `G_z…`), `IReductionRule`, `RuleMatch`, `ReductionStep` (reguła, elementy, schemat przed i po, wzory, opis, wyróżnienia) wg docs/ARCHITECTURE.md §5.
  Gotowe, gdy: testy tworzenia stanu z przykładu 01.

- [x] **RED-002** Porządkowanie — M4 — po: RED-001
  Zrób: usuń sumator z jednym wejściem `+`, blok o transmitancji 1, rozgałęzienie z jednym wyjściem; sumator z jednym wejściem `−` wg docs/MATH.md §8.2 (przeniesienie znaku albo blok −1); połącz sąsiednie rozgałęzienia. Wywoływane po każdej regule, zmiany należą do tego samego kroku.
  Gotowe, gdy: test dla każdego przypadku; transmitancja zachowana.

- [x] **RED-003** Reguła: połączenie szeregowe — M4 — po: RED-002
  Zrób: blok → blok, gdy wyjście pierwszego idzie tylko do drugiego; nowy blok `G_zN = G_a·G_b`; wzór ogólny i podstawienie.
  Gotowe, gdy: testy (2 i 3 bloki w szeregu, w pętli i poza nią).

- [x] **RED-004** Reguła: połączenie równoległe — M4 — po: RED-003
  Zrób: rozgałęzienie z odgałęzieniami, które przez pojedyncze bloki albo same przewody (wzmocnienie 1) trafiają do tego samego sumatora; nowy blok σ1·A + σ2·B (+ …) wchodzi do sumatora ze znakiem `+`.
  Gotowe, gdy: testy: dwie i trzy gałęzie, gałąź bez bloku, różne znaki.

- [x] **RED-005** Reguła: sprzężenie zwrotne — M4 — po: RED-003
  Zrób: wszystkie warianty z docs/MATH.md §2.3: tor sprzężenia z blokiem albo bez, pusty tor główny, znak ±, sumator z innymi wejściami, rozgałęzienie z innymi wyjściami; wzór ogólny → podstawienie → wynik uproszczony.
  Gotowe, gdy: testy każdego wariantu.

- [x] **RED-006** Reguła: połączenie sumatorów — M4 — po: RED-002
  Zrób: sumator, którego wyjście idzie tylko do drugiego sumatora, łączymy z nim (reguła 3.6); znaki zachowane.
  Gotowe, gdy: testy.

- [x] **RED-007** Sterownik zachłanny — M4 — po: RED-004, RED-005, RED-006
  Zrób: `ReductionEngine`: porządkowanie i redukcje proste wg priorytetu z docs/MATH.md §8.3, aż zostanie jeden blok albo nic nie pasuje; stała kolejność dopasowań.
  Gotowe, gdy: przykład 01 i 03 kończą się jednym blokiem.

- [x] **RED-008** Kontrola po każdym kroku — M4 — po: RED-007, ALG-016
  Zrób: po każdym kroku porównanie transmitancji wejście → wyjście (Mason) przed i po: w aplikacji `ProbablyEqual`, w testach i trybie Debug dokładnie; niezgodność → wyjątek z nazwą reguły (błąd programu).
  Gotowe, gdy: test z celowo zepsutą regułą wykrywa błąd.

- [x] **RED-009** Superpozycja i wybór wyjścia — M4 — po: RED-007, MOD-013, MOD-014
  Zrób: przed redukcją: krok 0 „Przyjmujemy Z = 0 (zasada superpozycji)” z rysunkiem; wyjście wewnętrzne (np. E) i usunięcie pozostałych wyjść.
  Gotowe, gdy: przykład 06 (Y/U i Y/Z) i 14 (wszystkie cztery pary).

- [x] **RED-010** Testy redukcji prostych — M4 — po: RED-009, EX-003
  Zrób: test na plikach przykładów.
  Gotowe, gdy: przykłady 01, 02, 03, 04, 05, 06, 08, 09, 12, 13, 14 kończą się bez przenoszenia węzłów, wynik ≡ oczekiwanie (wszystkie pary).

- [x] **RED-011** Reguła: odgałęzienie przed blok — M4 — po: RED-002
  Zrób: reguła 3.1 dla pojedynczego odgałęzienia; blok kompensujący `G`; nowe rozgałęzienie albo dołączenie do istniejącego przed blokiem.
  Gotowe, gdy: testy przed/po + transmitancja zachowana.

- [x] **RED-012** Reguła: odgałęzienie za blok — M4 — po: RED-011
  Zrób: reguła 3.2; blok kompensujący `1/G`.
  Gotowe, gdy: testy przed/po + transmitancja zachowana.

- [x] **RED-013** Reguła: wejście sumatora za blok — M4 — po: RED-002
  Zrób: reguła 3.3 dla pojedynczego wejścia; kompensacja `G` na tym wejściu; nowy sumator za blokiem albo dołączenie do istniejącego.
  Gotowe, gdy: testy przed/po + transmitancja zachowana.

- [x] **RED-014** Reguła: wejście sumatora przed blok — M4 — po: RED-013
  Zrób: reguła 3.4; kompensacja `1/G`.
  Gotowe, gdy: testy przed/po + transmitancja zachowana.

- [x] **RED-015** Reguły: zamiana sumatorów i rozgałęzień — M4 — po: RED-006
  Zrób: reguły 3.5 i 3.7 (zamiana kolejności sąsiednich sumatorów, zamiana i łączenie rozgałęzień).
  Gotowe, gdy: testy.

- [x] **RED-016** Przeszukiwanie przeniesień — M4 — po: RED-007, RED-011, RED-012, RED-013, RED-014, RED-015
  Zrób: gdy sterownik zachłanny utknie: przeszukiwanie „najpierw najlepszy” po sekwencjach co najwyżej 3 przeniesień (po każdym redukcje proste) z kryteriami z docs/MATH.md §8.4; powtórzone stany wykrywane kluczem `StructuralKey`; limit 20 000 stanów i 2 s; remisy rozstrzygane deterministycznie.
  Gotowe, gdy: przykłady 07, 10, 11, 15 kończą się, wynik ≡ oczekiwanie; 07 i 11 z jednym przeniesieniem i bez bloków `1/G`.

- [x] **RED-017** Awaryjnie: wynik metodą Masona — M4 — po: RED-016
  Zrób: gdy przeszukiwanie przekroczy limit: wynik z Masona i komunikat z docs/MATH.md §8.6; kroki wykonane do tego miejsca zostają pokazane.
  Gotowe, gdy: test z bardzo małym limitem wymusza ścieżkę awaryjną.

- [x] **RED-018** Testy pętli zazębionych — M4 — po: RED-016, EX-003
  Zrób: test na plikach przykładów 07, 10, 11, 15 (wszystkie pary), każdy krok sprawdzony dokładnie.
  Gotowe, gdy: testy przechodzą bez ścieżki awaryjnej.

- [x] **RED-019** Opisy kroków — M4 — po: RED-016, STP-002
  Zrób: szablony opisów po polsku dla każdej reguły (nazwa z docs/MATH.md, elementy jako `Ref`, wzór ogólny, podstawienie, wynik), np. „Bloki G_z1 i H1 tworzą pętlę ujemnego sprzężenia zwrotnego.”
  Gotowe, gdy: zatwierdzony tekst kroków przykładu 07 (pokaż użytkownikowi).

- [x] **RED-020** Rozmieszczenie po krokach — M4 — po: RED-016, LAY-009
  Zrób: każdy krok ustawia pozycje nowych elementów wg LAY-009, schemat po kroku jest czytelny (bez nakładania).
  Gotowe, gdy: testy: brak nakładania elementów we wszystkich krokach przykładów 01–15.

- [x] **RED-021** Ostatni krok: postać wyniku — M4 — po: RED-019
  Zrób: blok wypadkowy upraszczany do postaci z docs/MATH.md §7 z pokazaniem mnożenia licznika i mianownika przez wspólny mianownik.
  Gotowe, gdy: przykład 07 kończy się wzorem identycznym jak oczekiwanie (także porządek wyrazów).

- [x] **RED-022** Reguła zaawansowana: odgałęzienie przez sumator — M4 — po: RED-016
  Zrób: reguła 3.8 w obu kierunkach; używana tylko wtedy, gdy przeszukiwanie bez niej nie znajdzie rozwiązania.
  Gotowe, gdy: testy przed/po; reguła jest etapem silnika, używanym tylko po nieudanym przeszukiwaniu (zmienione za zgodą użytkownika: żaden znaleziony schemat jej nie wymaga).

- [x] **RED-023** Opcje przekształceń — M4 — po: RED-016
  Zrób: `ReductionOptions` (unikaj `1/G`: tak/nie, maksymalna liczba przeniesień, limit czasu, reguła 3.8 tak/nie); domyślne wg docs/MATH.md §8.
  Gotowe, gdy: testy pokazujące wpływ opcji na wybraną drogę.

- [x] **RED-024** Test własnościowy przekształceń — M4 — po: RED-016, EX-005
  Zrób: 300 losowych schematów (stałe ziarno): redukcja kończy się (albo ścieżka awaryjna), każdy krok zachowuje transmitancję, wynik ≡ Mason.
  Gotowe, gdy: test przechodzi; przy błędzie wypisuje ziarno i schemat w BlokScript.

- [x] **RED-025** Wydajność przekształceń — M4 — po: RED-016
  Zrób: test Perf: schemat z 25 elementami i 3 parami zazębionych pętli < 300 ms (Release).
  Gotowe, gdy: test przechodzi.

- [x] **RED-026** Rozwiązanie z przekształceń — M4 — po: RED-019, RED-009
  Zrób: `ReductionSolution`: składa `Solution` dla każdej pary wejście → wyjście (krok 0, kroki, wynik, migawki schematów do miniatur, wyróżnienia).
  Gotowe, gdy: test dla przykładu 14 (cztery rozwiązania).

- [x] **RED-027** Długie wyrażenia w blokach — M4 — po: RED-019
  Zrób: gdy wyrażenie bloku zastępczego jest długie, w bloku tylko nazwa (`G_z3`), a wzór w legendzie pod rysunkiem kroku.
  Gotowe, gdy: test progu długości; Sprawdź: przykład 15.

- [x] **RED-028** Sprzężenie niejednostkowe → jednostkowe — M7 — po: RED-016
  Zrób: opcjonalny krok przekształcający pętlę z H na pętlę jednostkową z blokiem 1/H przed nią (używany w zadaniach o uchybie).
  Gotowe, gdy: testy przed/po + transmitancja zachowana.

- [x] **RED-029** Zasada: żaden przewód nie leży na innym przewodzie — M7 — po: RED-028
  Zrób: router poprawia trasy, które leżą na innych przewodach albo przechodzą przez elementy (szukanie po siatce); nowy element nie ląduje na węźle zaczepowym; zasada w AGENTS.md, docs/UX.md i D20.
  Gotowe, gdy: test `StepWireOverlapTests` przechodzi dla przykładów 01–32 przed i po każdym kroku.

- [x] **RED-030** Przewody w krokach się nie krzyżują — M7 — po: RED-029
  Zrób: router omija cudze przewody (naprawa tras, gdy się krzyżują); każdy krok jest rysowany w tym z dwóch układów (obecny albo `AutoLayout`), który ma mniej skrzyżowań (`CrossingFreeLayout`, opcja `ClearerLayout`, włączona w `ReductionSolution`); zasada w AGENTS.md, docs/UX.md i D22.
  Gotowe, gdy: test `StepCrossingTests` przechodzi (przykłady 01–32, razem najwyżej 3 nieuniknione skrzyżowania), a zatwierdzone kroki się nie zmieniły.

- [ ] **RED-031** Kroki redukcji niezależne od szybkości komputera — M7 — po: RED-030
  Zrób: `TransferSearch` przerywa szukanie po `TimeLimitMilliseconds` (domyślnie 2 s), więc pod obciążeniem ten sam schemat dostaje inne kroki (test `StepSpineLayoutTests` czasem pada na `22-kolokwium-b-sumator-w-sprzezeniu.blok`); o wyniku ma decydować tylko `MaxStates`, czas jako bezpiecznik wyraźnie większy (jak GEN-004).
  Gotowe, gdy: pełne `dotnet test` zielone 5 razy z rzędu; test: te same kroki przy równoległym liczeniu 20 kopii.
