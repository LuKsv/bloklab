# MOD — Model schematu

Cel: niezmienny model schematu blokowego z walidacją, nazwami i zapisem do JSON.
Dokumenty: docs/ARCHITECTURE.md §4, docs/MATH.md §1, docs/GLOSSARY.md.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Diagrams`), testy: `tests/BlokLab.Engine.Tests`.

- [x] **MOD-001** Typy podstawowe — M2 — po: SET-004
  Zrób: `GridPoint`, `Orientation` (+ `Flip()`), `Sign`, `Side`, `PortDirection`, `PortRef` wg docs/ARCHITECTURE.md §4.
  Gotowe, gdy: testy równości, hash i `Flip()`.

- [x] **MOD-002** Elementy schematu — M2 — po: MOD-001, ALG-004
  Zrób: rekordy `Element` (Id, Name, Position) i rodzaje: `InputElement`, `OutputElement`, `BlockElement` (Value: tekst wyrażenia lub null, Orientation), `SumElement` (lista `SumInput(Sign, Side)`, Orientation), `BranchElement`; metoda `Ports()` (porty wejściowe i wyjściowe danego rodzaju).
  Gotowe, gdy: testy portów dla każdego rodzaju.

- [x] **MOD-003** Przewody i Diagram — M2 — po: MOD-002
  Zrób: `Wire`, niezmienny `Diagram` (elementy w kolejności dodania, przewody, `Title`, `Values` dla parametrów, `Expectations`); metody `AddElement`, `RemoveElement` (z przewodami), `Connect` (port istnieje, wejście wolne, z wyjścia najwyżej jeden przewód poza `BranchElement`), `Disconnect`, `MoveElement`, `ReplaceElement`, `Rename` (unikalność, reguły nazw); Id `e1, e2…`, `w1, w2…`; błędy jako `DiagramException` z komunikatem po polsku.
  Gotowe, gdy: przykład 01 zbudowany przez API; błędne połączenia odrzucone z czytelnym komunikatem.

- [x] **MOD-004** Zapytania o połączenia — M2 — po: MOD-003
  Zrób: `IncomingWire(PortRef)`, `OutgoingWires(PortRef)`, `SignalSource(elementId, inputIndex)` (przechodzi przez rozgałęzienia do elementu, który wytwarza sygnał), `Successors`, `Predecessors`, `FindByName`.
  Gotowe, gdy: testy na przykładach 01 i 07 zbudowanych w C#.

- [x] **MOD-005** Budowniczy schematów do testów — M2 — po: MOD-004
  Zrób: `DiagramBuilder` (płynny): `.Input("U").Sum("S1").Block("G1")…`, `.Connect("H1", "S1", Sign.Minus)`, automatyczne rozgałęzienie, gdy element wysyła sygnał do kilku celów.
  Gotowe, gdy: przykłady 01, 06 i 07 zbudowane builderem są strukturalnie identyczne z wersją z MOD-003.

- [x] **MOD-006** Walidacja schematu — M2 — po: MOD-004, ALG-019
  Zrób: `DiagramValidator.Validate` → lista `Issue` (kod, waga Błąd/Ostrzeżenie, Id elementów, komunikat po polsku w stylu docs/UX.md §7): brak wejścia, brak wyjścia, niepodłączone wejście elementu, nieużyte wyjście bloku (ostrzeżenie), rozgałęzienie bez wyjść, powtórzona nazwa, zła nazwa, błędna wartość bloku (z pozycją błędu), sumator bez wejść.
  Gotowe, gdy: test dla każdego kodu problemu; poprawne przykłady nie mają problemów.

- [x] **MOD-007** Nazwy automatyczne — M2 — po: MOD-003
  Zrób: `Naming`: następna nazwa dla rodzaju = największy użyty numer + 1 (`G…`, `H…` dla bloków odwróconych, `S…`, `P…`, `G_z…` dla bloków zastępczych), pierwsze wejście `U`, potem `Z`, `Z2`…, pierwsze wyjście `Y`, potem `Y2`…
  Gotowe, gdy: testy (G1, G3 → G4; brak bloków → G1; nazwy zastępcze nie kolidują z nazwami użytkownika).

- [x] **MOD-008** Wartości bloków i parametrów — M2 — po: MOD-006
  Zrób: `BlockValues`: parsowanie wartości bloków i parametrów do `RationalFunction` (pamięć podręczna po tekście), lista symboli bez wartości, podstawianie parametrów do wartości bloków.
  Gotowe, gdy: testy na schematach jak w przykładach 09, 12 i 13.

- [x] **MOD-009** Normalizacja rozgałęzień — M2 — po: MOD-004
  Zrób: `Diagram.NormalizeBranches()`: jeśli wyjście elementu innego niż rozgałęzienie ma kilka przewodów (np. dane z JSON), wstaw `BranchElement`; rozgałęzienie zasilane wprost z innego rozgałęzienia scal z nim.
  Gotowe, gdy: testy obu przypadków; transmitancje bez zmian (sprawdzisz w MAS, tu: struktura).

- [x] **MOD-010** Zapis JSON — M2 — po: MOD-003
  Zrób: `DiagramJson` (System.Text.Json z generatorem źródeł `JsonSerializerContext`): `{ "format": "bloklab-diagram", "version": 1, … }`, rodzaj elementu jako dyskryminator, przewody, pozycje, wartości, parametry; odczyt sprawdza format i wersję (czytelny błąd).
  Gotowe, gdy: round-trip dla schematów z testów; test zgodności z plikiem wzorcowym `tests/BlokLab.Engine.Tests/Approved/diagram-v1.json`.

- [x] **MOD-011** Opis formatu pliku — M2 — po: MOD-010
  Zrób: `docs/FORMAT.md`: pola, przykład, zasady wersjonowania i migracji.
  Gotowe, gdy: przykład z dokumentu wczytuje się w teście.

- [x] **MOD-012** Klucz strukturalny schematu — M4 — po: MOD-004, ALG-022
  Zrób: `Diagram.StructuralKey()`: napis niezależny od Id, nazw, pozycji i kolejności elementów; liczą się rodzaje, połączenia, znaki i transmitancje bloków (postać kanoniczna). Do wykrywania powtórzonych stanów w przeszukiwaniu przekształceń.
  Gotowe, gdy: schematy różniące się tylko Id, nazwami lub pozycjami mają ten sam klucz; zmiana znaku albo połączenia daje inny klucz.

- [ ] **MOD-013** Superpozycja: jedno wejście — M4 — po: MOD-004
  Zrób: `Diagram.WithOnlyInput(name)`: usuń pozostałe wejścia, ich przewody i odpowiadające wejścia sumatorów, potem elementy, które straciły zasilanie; zwróć opis zmian (do kroku „Przyjmujemy Z = 0”).
  Gotowe, gdy: przykłady 06 i 14 dla każdego wejścia.

- [ ] **MOD-014** Wybór wyjścia — M4 — po: MOD-004
  Zrób: `Diagram.WithOnlyOutput(name)` (usuń inne wyjścia i elementy, które nie wpływają na wybrane wyjście) oraz `Diagram.WithOutputAt(signal, name)` (nowe wyjście na dowolnym sygnale, z rozgałęzieniem).
  Gotowe, gdy: przykład 02 (wyjście E) i 14 (Y oraz E).

- [x] **MOD-015** Parametry zależne od parametrów — M2 — po: MOD-008
  Zrób: `BlockValues.Resolve` podstawia tylko jeden poziom: dla `G1 = K/(s+1)`, `K = 2*T`, `T = 3` wynik to `2T/(s+1)` zamiast `6/(s+1)`. Podstawiaj do końca; zależność w kółko (`K = T`, `T = K`) → komunikat po polsku.
  Gotowe, gdy: test dla dwóch i trzech poziomów oraz dla zależności w kółko.

- [x] **MOD-016** Odporny odczyt JSON — M2 — po: MOD-010, MOD-009
  Zrób: `DiagramJson.Deserialize` zgłasza każdy błąd pliku jako `FormatException` z komunikatem po polsku (dziś pusty element `null` daje `NullReferenceException`, a powtórzone Id albo przewód do nieistniejącego elementu dają `DiagramException`); po odczycie `NormalizeBranches()` (plik może mieć kilka przewodów z wyjścia bloku).
  Gotowe, gdy: testy: `null` w listach, powtórzone Id, przewód do brakującego elementu, zła nazwa parametru, kilka przewodów z jednego wyjścia; round-trip przykładów bez zmian.
