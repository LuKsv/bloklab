# Architektura BlokLab

## 1. Projekty

| Projekt | Rola | Zależy od |
|---|---|---|
| `src/BlokLab.Algebra` | dokładne liczby, wielomiany, funkcje wymierne, parser wyrażeń, drzewo wyświetlania i formatowanie (tekst, Unicode, LaTeX, MathML) | nic |
| `src/BlokLab.Engine` | model schematu, BlokScript, graf sygnałów, Mason, równania, przekształcenia, sprawdzanie kroków, układ i trasowanie, obliczenia liczbowe, model rozwiązania | Algebra |
| `src/BlokLab.Editing` | wspólny rdzeń edytora bez UI (WIN-001): `EditorState`, polecenia edycji, cofanie, `ShortcutRegistry`, `ScriptSync`, `CanvasViewState`, podświetlenia; napisy dostaje z zewnątrz (`EditorTexts`) | Engine, Algebra |
| `src/BlokLab.Web` | aplikacja Blazor WebAssembly (standalone): edytor, panel rozwiązania, zapis i udostępnianie | Editing, Engine, Algebra |
| `src/BlokLab.WinForms` | (od WIN-020) aplikacja Windows Forms na zajęcia: płótno rysowane w `OnPaint`, paleta, panel rozwiązania; tylko Windows (net10.0-windows) | Editing, Engine, Algebra |
| `src/BlokLab.Cli` | narzędzie konsolowe `bloklab`: rozwiązywanie plików `.blok` (dla testów i agentów AI) | Engine |
| `tests/BlokLab.Algebra.Tests` | testy jednostkowe i własnościowe algebry (xUnit v3) | Algebra |
| `tests/BlokLab.Engine.Tests` | testy silnika, testy wzorcowe na `examples/` | Engine |
| `tests/BlokLab.Editing.Tests` | testy rdzenia edytora | Editing |
| `tests/BlokLab.WinForms.Tests` | testy logiki Windows Forms (renderer wzorów, hit-testing, współrzędne) | WinForms |
| `tests/BlokLab.Web.Tests` | testy komponentów (bUnit) | Web |
| `tests/BlokLab.E2E` | (M7) testy end-to-end (Playwright) | Web |
| `tools/plan.cs` | narzędzie planu (`dotnet run tools/plan.cs -- next`) | nic |

**Zasada główna:** wszystko, co da się sprawdzić bez przeglądarki, jest w `Algebra` lub `Engine` i ma testy.
`Web` i `WinForms` tylko wyświetlają i obsługują interakcje; wspólna logika edytora jest w `Editing`. `Engine` nie wie nic o Blazorze, SVG, DOM ani Windows Forms.

Rozwiązanie: `BlokLab.slnx` w katalogu głównym. Wspólne ustawienia w `Directory.Build.props`, wersje pakietów w `Directory.Packages.props`.

## 2. Przestrzenie nazw

```
BlokLab.Algebra                      BigRational, Symbol, Monomial, Polynomial, RationalFunction
BlokLab.Algebra.Parsing              Expr, ExprParser, ParseError
BlokLab.Algebra.Display              MathNode, DisplayBuilder, TextFormatter, UnicodeFormatter, LatexFormatter, MathMLFormatter
BlokLab.Algebra.Numeric              UnivariatePolynomial, Complex helpers, RootFinder (M6)

BlokLab.Engine.Solutions             Solution, SolutionStep, RichText (wspólne dla wszystkich typów zadań)
BlokLab.Engine.Diagrams              Diagram, Element (+ rodzaje), Wire, PortRef, GridPoint, DiagramValidator, Naming
BlokLab.Engine.Diagrams.Script       BlokScriptParser, BlokScriptPrinter
BlokLab.Engine.Diagrams.Serialization  DiagramJson (System.Text.Json, generator źródeł)
BlokLab.Engine.Diagrams.SignalFlow   SignalFlowGraph, DiagramToGraph, MasonSolver, MasonResult
BlokLab.Engine.Diagrams.Equations    SignalEquations, CramerSolver, SubstitutionSolver
BlokLab.Engine.Diagrams.Reduction    IReductionRule, reguły, ReductionEngine, ReductionResult
BlokLab.Engine.Diagrams.Checking     EquivalenceChecker, SignalTest, StepDiagnosis
BlokLab.Engine.Diagrams.Layout       ElementGeometry, WireRouter, AutoLayout, Tidy
BlokLab.Engine.Numeric               podstawianie wartości, bieguny i zera, symulacja odpowiedzi (M6)
BlokLab.Engine.Tasks                 (M9) ITaskType i rejestr typów zadań
BlokLab.Editing                      EditorState, EditorTexts, EditorTool, ShortcutRegistry, ScriptSync, CanvasViewState, DiagramHighlight, BlockEditDraft, ExpressionPreview, SolutionState, TransferSolutions (wspólne dla Web i WinForms)
```

Jeden publiczny typ na plik, nazwa pliku = nazwa typu, foldery odpowiadają przestrzeniom nazw.

## 3. Algebra (szkic API)

```csharp
public readonly struct BigRational : IEquatable<BigRational>, IComparable<BigRational>
{   // zawsze skrócony, mianownik > 0
    public BigInteger Numerator { get; } public BigInteger Denominator { get; }
    public static BigRational Parse(string s);            // "3", "-2/5", "0.25", "0,5"
    // + - * / porównania, Pow(int), Abs, Sign, IsInteger, ToDouble()
}

public sealed record Symbol(string Name);                 // "G1", "H2", "K_p", "ω_n", "s"
public static class SymbolOrder { public static IComparer<Symbol> Comparer { get; } } // §7 MATH.md

public sealed class Monomial : IEquatable<Monomial>, IComparable<Monomial>   // posortowane (Symbol, wykładnik)
public sealed class Polynomial : IEquatable<Polynomial>  // rzadki: Monomial -> BigRational, bez zer
{
    public static Polynomial Zero { get; } public static Polynomial One { get; }
    public static Polynomial Constant(BigRational c); public static Polynomial Of(Symbol x);
    // + - * Pow, Evaluate, Substitute, Degree(Symbol), CoefficientsIn(Symbol), TryDivide, Content, PrimitivePart
    public static Polynomial Gcd(Polynomial a, Polynomial b);                 // wielu zmiennych (M1)
}

public sealed class RationalFunction : IEquatable<RationalFunction>
{   // zawsze skrócona; licznik i mianownik: całkowite współczynniki, razem bez wspólnego dzielnika; znak mianownika wg MATH.md §7
    public Polynomial Numerator { get; } public Polynomial Denominator { get; }
    // + - * / Pow, Inverse, Evaluate, Substitute, IsZero
    public static bool ProbablyEqual(RationalFunction a, RationalFunction b, int seed, int points = 3);
}
```

Wyrażenia wpisywane przez użytkownika: `ExprParser.Parse("K/(T*s+1)") -> Result<Expr, ParseError>`, potem `expr.ToRationalFunction()` albo `expr.ToMathNode()` (wyświetlanie tak, jak wpisano).

Wyświetlanie: `MathNode` to drzewo (liczba, symbol z indeksem, suma ze znakami, iloczyn, ułamek, potęga, nawias, równanie `a = b = c`, tekst).
`DisplayBuilder` buduje je z `Polynomial` / `RationalFunction` według konwencji z `docs/MATH.md` §7.
Formatery: `TextFormatter` (ASCII, odwracalny przez parser), `UnicodeFormatter` (`G₁G₂/(1 + G₁G₂H₁)`), `LatexFormatter`, `MathMLFormatter`.

## 4. Model schematu

```csharp
public readonly record struct GridPoint(int X, int Y);          // jednostki siatki
public enum Orientation { Right, Left, Up, Down }               // Right = sygnał płynie w prawo
public enum Sign { Plus, Minus }
public enum Side { Left, Top, Bottom, Right }

public abstract record Element(string Id, string Name, GridPoint Position);
public sealed record InputElement(...)  : Element;              // 1 wyjście
public sealed record OutputElement(...) : Element;              // 1 wejście
public sealed record BlockElement(..., string? Value, Orientation Orientation) : Element;   // Value = wyrażenie lub null
public sealed record SumElement(..., ImmutableArray<SumInput> Inputs, Orientation Orientation) : Element;
public sealed record SumInput(Sign Sign, Side Side);
public sealed record BranchElement(...) : Element;              // węzeł zaczepowy: 1 wejście, wiele przewodów z wyjścia

public readonly record struct PortRef(string ElementId, PortDirection Direction, int Index);
public sealed record Wire(string Id, PortRef From, PortRef To, ImmutableArray<GridPoint> Waypoints, string? Label);

public sealed record Diagram(...)
{   // niezmienny; każda zmiana zwraca nowy Diagram
    // ImmutableDictionary<string, Element> + ImmutableArray<string> kolejność, ImmutableDictionary<string, Wire>
    // Title, Values (parametry: nazwa -> wyrażenie), Expectations (tylko testy/CLI)
    // AddElement, RemoveElement (usuwa przewody), Connect, Disconnect, MoveElement, ReplaceElement
}
```

Zasady modelu:
- Wejście bloku, sumatora, rozgałęzienia i wyjścia ma dokładnie jeden przewód.
- Z wyjścia elementu wychodzi najwyżej jeden przewód, **z wyjątkiem** `BranchElement` (dowolnie wiele). Edytor i parser same wstawiają rozgałęzienie, gdy użytkownik rozgałęzia sygnał.
- `Id` jest stabilne (np. `e7`) i nie zmienia się przy edycji nazwy. `Name` widzi użytkownik (`G1`, `S1`, `P1`, `U`).
- Nazwy elementów spełniają reguły symboli (litera, cyfry, opcjonalnie `_indeks`), są unikalne, `s` jest zarezerwowane.

`DiagramValidator.Validate(diagram)` zwraca listę problemów (`Issue`: kod, waga, elementy, komunikat po polsku). Rozwiązywać można tylko schemat bez błędów.

## 5. Rozwiązywanie

```
Diagram ──> DiagramValidator
        ──> DiagramToGraph ──> SignalFlowGraph ──> MasonSolver      ──> MasonResult   ─┐
                                               └─> CramerSolver /                       ├─> Solution (kroki) ─> UI / CLI
                                                   SubstitutionSolver ─> EquationsResult ┤
        ──> ReductionEngine (reguły + przeszukiwanie) ──────────────> ReductionResult ─┘
```

- `MasonSolver.Solve(graph, input, output) -> MasonResult` (ścieżki, pętle, zbiory pętli niestykających, Δ, Δk, wynik). Pętle: algorytm Johnsona, ścieżki: DFS, wszystko w stałej kolejności.
- Wzmocnienia gałęzi to iloczyny atomów (nazw bloków) ze znakiem; wartości bloków podstawiamy na końcu (`Values`).
- `CramerSolver`: wyznaczniki metodą Bareissa bez ułamków (dzielenie dokładne wielomianów).
- `ReductionEngine.Solve(diagram, input, output, options) -> ReductionResult` (lista `ReductionStep`, wynik, czy użyto awaryjnego Masona). Reguły implementują:

```csharp
public interface IReductionRule
{
    string Id { get; }                       // "series", "parallel", "feedback", "branch-before-block", ...
    string Title { get; }                    // po polsku, z docs/MATH.md
    IEnumerable<RuleMatch> FindMatches(ReductionState state);   // w stałej kolejności
    ReductionStep Apply(ReductionState state, RuleMatch match);
}
```

- Po każdym kroku `ReductionEngine` sprawdza równoważność (MATH.md §9). W trybie Debug i w testach: dokładnie.
- `Solution` / `SolutionStep` / `RichText` są wspólne dla wszystkich typów zadań. `RichText` to segmenty: tekst, wzór (`MathNode`), odwołanie do elementów (podświetlanie na rysunku po najechaniu).

## 6. Układ i trasowanie (Layout)

- Geometria elementów w jednostkach siatki (1 jednostka = 10 px przy powiększeniu 100%): blok 6×4, sumator Ø2, rozgałęzienie = punkt, wejście/wyjście 3×2. Porty zależą od orientacji.
- `WireRouter` prowadzi przewody prostopadle (odcinki poziome i pionowe): prosto, w „Z”, w „U” dla sprzężeń (pod spodem) i ścieżek równoległych (nad). Tory sprzężeń dostają osobne poziomy, żeby się nie nakładały.
- `AutoLayout` (dla BlokScript, zdjęć i porządkowania): tor główny w jednym rzędzie od lewej do prawej, sprzężenia w rzędach poniżej (bloki odwrócone), ścieżki równoległe i zakłócenia powyżej.
- Po przekształceniu: nowy blok stoi w miejscu pierwszego zastąpionego elementu, blok kompensujący w połowie odgałęzienia, `Tidy` usuwa nakładanie przy minimalnych przesunięciach. Użytkownik ma widzieć **swój** schemat zmieniający się krok po kroku.

## 7. Aplikacja webowa

```
src/BlokLab.Web/
  Program.cs, App.razor, _Imports.razor
  Layout/MainLayout.razor                  pasek górny, układ edytor | rozwiązanie
  Pages/EditorPage.razor ("/"), ExamplesPage.razor ("/przyklady"), HelpPage.razor ("/pomoc"), AboutPage.razor ("/o-projekcie")
  Components/Canvas/    DiagramCanvas, ElementView, WireView, PortView, SelectionBox, GhostElement
  Components/Editor/    Palette, Toolbar, PropertiesPanel, StatusBar, ScriptView, ShortcutsHelp
  Components/Solution/  SolutionPanel, ResultView, StepCard, MathView, RichTextView, MiniDiagram, Playback
  Components/Charts/    LineChart, PoleZeroMap
  State/                DiagramCheck, AppSettings  (czyste C#, testowalne; EditorState, SolutionState i TransferSolutions są w BlokLab.Editing)
  Services/             BrowserApi (jedyne miejsce z IJSRuntime), Shortcuts (nakładka JS na ShortcutRegistry z Editing), Storage
  Ui.cs                 wszystkie napisy interfejsu (po polsku)
  wwwroot/              index.html, css/app.css, js/interop.js
```

- Stan: `EditorState` (z `BlokLab.Editing`) trzyma bieżący `Diagram`, zaznaczenie, narzędzie i stosy cofania (lista niezmiennych diagramów). Komponenty subskrybują zdarzenie `Changed`. Napisy (opisy w historii, komunikaty) dostaje jako `EditorTexts` zbudowane w `Ui.cs` i zarejestrowane w `Program.cs`.
- Renderowanie: SVG. Elementy i przewody w osobnych warstwach, `@key` po `Id`, `ShouldRender` tam, gdzie się da: przeciąganie ma działać płynnie (60 kl./s przy 40 elementach).
- Wzory: MathML generowany w C# (`MathMLFormatter`), wstawiany jako `MarkupString`. W blokach na rysunku: `foreignObject` z MathML.
- JavaScript tylko w `wwwroot/js/interop.js` (moduł ES) i tylko przez `BrowserApi`: wymiary elementów, przechwytywanie wskaźnika, schowek, pobieranie pliku, `localStorage`. Żadnych bibliotek JS (wykresy i wzory robimy sami).
- JSON: `System.Text.Json` z generatorem źródeł (`JsonSerializerContext`), bo aplikacja jest przycinana (trimming).
- `InvariantGlobalization` włączone; liczby formatujemy sami (przecinek dziesiętny w UI wg ustawień).

## 8. Determinizm i wydajność
- Nigdy nie wyprowadzamy wyników w kolejności `Dictionary`/`HashSet`. Sortujemy po stabilnym kluczu (`Id`, porządek symboli, pozycja na torze głównym).
- Losowość tylko z jawnym ziarnem (`new Random(seed)`).
- Typowe zadanie (do 30 elementów) rozwiązane w < 1 s w przeglądarce. Algorytmy wykładnicze (pętle, przeszukiwanie przeniesień) mają limity i testy wydajności.

## 9. Rozszerzanie: nowe typy zadań (M9+)
Każdy typ zadania (`ITaskType`: id, nazwa, ikona, trasa, komponent wejścia, solver) zwraca `Solution` z krokami. Panel rozwiązania, wzory, eksport i udostępnianie są wspólne. Opis w `docs/NEW_TASK_TYPE.md` (powstaje w kroku ZAD-004).

## 10. Programowanie obiektowe
Gdzie w kodzie są klasy, dziedziczenie, interfejsy, polimorfizm, enkapsulacja i zdarzenia: docs/OOP.md.

## 11. Dział Laplace’a i edytor wzorów
Przepływ: student wpisuje równanie w `EquationEditor` (WinForms), który zmienia `EquationDocument` (Editing). `ToText()` daje tekst, który czyta `OdeParser` (Engine), a `OdeSolver` zwraca `OdeSolution` z `Solution` (kroki jak w innych działach). Okno `LaplaceForm` pokazuje kroki tym samym panelem rozwiązania.

| Warstwa | Przestrzeń nazw | Typy | Pliki |
|---|---|---|---|
| Zapis zadania | `BlokLab.Engine.Laplace.Notation` | `TaskTokenizer`, `TaskSFunctionParser`, `TypedEquation` | [Notation/](../src/BlokLab.Engine/Laplace/Notation/) |
| Równania | `BlokLab.Engine.Laplace.Equations` | `OdeParser`, `LinearOde`, `OdeTask`, `OdeSolver`, `OdeSolution`, `ShiftedOdeSolver`, `Surds` | [Equations/](../src/BlokLab.Engine/Laplace/Equations/) |
| Model wzoru | `BlokLab.Editing.Equations` | `EquationDocument`, `EquationNode` → `EquationSymbol` / `EquationFraction` / `EquationPower`, `EquationRow`, `EquationCaret`, `EquationSelection` | [Equations/](../src/BlokLab.Editing/Equations/) |
| Kontrolka i okno | `BlokLab.WinForms.Formulas`, `BlokLab.WinForms.Laplace` | `EquationEditor`, `MathLayout`, `IMathFont`, `LaplaceForm` | [EquationEditor.cs](../src/BlokLab.WinForms/Formulas/EquationEditor.cs), [LaplaceForm.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.cs) |

Składnia równań „jak na kartce”: docs/DSL.md §10 (D24). Pierwiastki niewymierne liczone dokładnie z √ (D26). Programowanie obiektowe w tym dziale: docs/OOP.md §11.
