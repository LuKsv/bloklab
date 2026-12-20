# Testy w BlokLab

Program liczy rzeczy, które student odda na kolokwium, więc testy są ważniejsze niż w zwykłej aplikacji.

## 1. Rodzaje testów

| Rodzaj | Gdzie | Co sprawdza |
|---|---|---|
| Jednostkowe | `tests/BlokLab.Algebra.Tests`, `tests/BlokLab.Engine.Tests` | pojedyncze klasy i reguły |
| Wzorcowe (golden) | `examples/*.blok` + test w `BlokLab.Engine.Tests` | wyniki klasycznych zadań (linie `oczekiwane`) |
| Własnościowe | jak wyżej, z generatorem losowych danych o stałym ziarnie | prawa algebry, Mason = równania, każdy krok zachowuje transmitancję |
| Zatwierdzone teksty (snapshot) | `tests/**/Approved/*.txt` | dokładna treść kroków dla kluczowych przykładów |
| Komponentów | `tests/BlokLab.Web.Tests` (bUnit) | komponenty Blazora bez przeglądarki |
| End-to-end | `tests/BlokLab.E2E` (Playwright, M7) | prawdziwa przeglądarka: narysuj, rozwiąż, sprawdź wynik |
| Wydajności | testy z cechą `[Trait("Category", "Perf")]` | limity czasu dla dużych schematów (w Release) |

Uruchamianie:
```
dotnet test                                   # wszystko
dotnet test --filter "Category!=Perf"        # bez testów wydajności
dotnet run --project src/BlokLab.Cli -- test examples   # same przykłady (od kroku CLI-005)
```

Testy Windows Forms zawsze z limitem czasu: zawieszony test kończy przebieg po 90 s zamiast blokować go bez końca, a w `TestResults/` zostaje zrzut i plik `Sequence_*.xml` z testami, które wtedy trwały:
```
dotnet test tests/BlokLab.WinForms.Tests --blame-hang-timeout 90s
```
Pełny przebieg trwa około 2 minut (ok. 1450 testów). Testy WinForms działają w wątkach MTA, więc okna nie rejestrują w nich przeciągania plików (`DropSupport`): rejestracja OLE poza wątkiem STA trwała sekundy i potrafiła zawiesić test. Testy mierzące czas albo liczące uchwyty całego procesu należą do kolekcji `TimingCollection` (bez równoległości).

## 2. Zasady
1. Każdy krok planu, który dodaje logikę, dodaje też testy w tym samym commicie.
2. **Linii `oczekiwane` w `examples/` i plików w `Approved/` nie wolno zmieniać, żeby test przeszedł.** Jeśli agent uważa, że wzorzec jest błędny, zatrzymuje się i pokazuje użytkownikowi dowód (dwie niezależne metody). Zmianę zatwierdza użytkownik.
3. Nie wolno wyłączać ani pomijać testów (`Skip`), żeby zazielenić build, bez zgody użytkownika.
4. Losowość tylko z jawnym ziarnem; test własnościowy przy błędzie wypisuje ziarno i najmniejszy znaleziony przypadek.
5. Porównujemy funkcje wymierne (równoważność), a nie napisy. Wyjątek: testy formatowania i zatwierdzone teksty.
6. Nazwy testów po angielsku: `Metoda_Sytuacja_Oczekiwanie`, np. `Multiply_TwoBinomials_ExpandsCorrectly`.
7. Testy są szybkie: cały zestaw (bez Perf) poniżej 30 s.

## 3. Dodawanie przykładu wzorcowego
1. Zapisz schemat w `examples/NN-nazwa.blok` (składnia: `docs/DSL.md`).
2. Dodaj `tytuł:` i komentarz `# źródło: …` (podręcznik, kolokwium, własny).
3. Dodaj linie `oczekiwane` **policzone niezależnie** (np. ręcznie i drugą metodą). Nigdy nie wpisuj jako wzorca tego, co policzył sam BlokLab.
4. Uruchom testy. Jeśli test nie przechodzi, najpierw sprawdź wzorzec dwiema metodami, potem szukaj błędu w programie.

## 4. Zatwierdzone teksty (snapshot)
Dla kilku kluczowych przykładów zapisujemy pełny tekst rozwiązania krok po kroku (`Approved/NN-nazwa.steps.txt`).
Test porównuje bieżący wynik z plikiem. Gdy wynik się zmieni, test zapisuje `*.received.txt` obok i nie przechodzi.
Użytkownik ogląda różnicę i sam podmienia plik, jeśli nowa wersja jest lepsza.

### Migawki okien (obrazy)
Okna Windows Forms porównujemy z obrazami `tests/BlokLab.WinForms.Tests/Approved/*.png` (`SnapshotAssert`).
Piksel jest „inny”, gdy w drugim obrazie w odległości najwyżej 1 piksela nie ma piksela tego samego koloru (każdy kanał ±16), w obie strony; obraz pasuje, gdy innych pikseli jest najwyżej 1,5%.
Dzięki temu wygładzanie czcionek (ClearType z kolorowymi brzegami albo szare wygładzanie, brzeg litery o piksel dalej) nie psuje testu, a zmieniony kolor albo element przesunięty o więcej niż piksel tak.
Test `FontSmoothing_DoesNotChangeTheVerdict` rysuje ten sam tekst przez GDI z jakością ClearType i z szarym wygładzaniem i sprawdza, że porównanie uznaje je za równe, a tekst w innym kolorze za różny.
Nowe obrazy zapisuje się tylko za zgodą użytkownika: `BLOKLAB_UPDATE_SNAPSHOTS=1`.

## 5. Dział Laplace’a i edytor wzorów

| Co | Gdzie | Jak |
|---|---|---|
| Czytanie równań | [OdeParserTests.cs](../tests/BlokLab.Engine.Tests/Laplace/OdeParserTests.cs), [TaskTokenizerTests.cs](../tests/BlokLab.Engine.Tests/Laplace/TaskTokenizerTests.cs) | zapisy „jak na kartce” (docs/DSL.md §10) i komunikaty po polsku |
| Rozwiązywanie | [OdeSolverTests.cs](../tests/BlokLab.Engine.Tests/Laplace/OdeSolverTests.cs) | wynik dokładny; druga metoda: całkowanie liczbowe (RK4) tego samego równania |
| Test zbiorczy | [OdeCorpusTests.cs](../tests/BlokLab.Engine.Tests/Laplace/OdeCorpusTests.cs) + [OdeCorpus.txt](../tests/BlokLab.Engine.Tests/Laplace/OdeCorpus.txt) | ~150 równań: rozwiązane sprawdzane podstawieniem do równania i warunków, odrzucone mają komunikat |
| Model wzoru | [EquationDocumentTests.cs](../tests/BlokLab.Editing.Tests/Equations/EquationDocumentTests.cs) i sąsiednie | pisanie jak w Wordzie: ułamki, wykładniki, nawiasy, cofanie |
| Edytor ↔ parser | [EquationTypingPropertyTests.cs](../tests/BlokLab.Editing.Tests/Equations/EquationTypingPropertyTests.cs) | test losowy (stałe ziarno, 2000 równań): wpisane znak po znaku czyta się jak tekst wprost |
| Kontrolka i okno | [Formulas/](../tests/BlokLab.WinForms.Tests/Formulas/), [Laplace/](../tests/BlokLab.WinForms.Tests/Laplace/) | układ wzoru z udawaną czcionką `FakeMathFont` (`IMathFont`), okno bez pokazywania |
