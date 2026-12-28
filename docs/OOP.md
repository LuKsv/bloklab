# Programowanie obiektowe w BlokLab

Ten dokument pokazuje, w którym miejscu kodu jest każde pojęcie z programowania obiektowego w C#. Wszystkie ścieżki istnieją (sprawdza to test `OopDocumentTests`). Główna wersja programu to Windows Forms (`src/BlokLab.WinForms`, decyzja D16); silnik (`Algebra`, `Engine`, `Editing`) nie zależy od interfejsu.

## 1. Klasa, obiekt, pola i właściwości

Okno główne to klasa `MainForm` ([src/BlokLab.WinForms/MainForm.cs](../src/BlokLab.WinForms/MainForm.cs)). Jej kontrolki (menu, paski, panele) są polami prywatnymi zadeklarowanymi w pliku projektanta ([src/BlokLab.WinForms/MainForm.Designer.cs](../src/BlokLab.WinForms/MainForm.Designer.cs)), a na zewnątrz widać tylko wybrane właściwości:

```csharp
public ToolStrip Toolbar => toolStrip;      // pole prywatne, właściwość tylko do odczytu
public DiagramCanvas Canvas { get; }        // ustawiana raz, w konstruktorze
```

## 2. Klasy częściowe (`partial`) i projektant formularzy

Każde okno to dwa pliki jednej klasy: wygląd w `*.Designer.cs` (metoda `InitializeComponent` tworzy kontrolki, generuje ją projektant Visual Studio), zachowanie w `*.cs`. Przykład: `LoginForm` ([LoginForm.cs](../src/BlokLab.WinForms/Accounts/LoginForm.cs) i [LoginForm.Designer.cs](../src/BlokLab.WinForms/Accounts/LoginForm.Designer.cs)). To samo mają `StartForm`, `MainForm`, `ExpressionForm` i `FormulaPreviewForm`.

## 3. Dziedziczenie

- Każde okno dziedziczy po `System.Windows.Forms.Form`, a `FlatSplitContainer` po `SplitContainer` ([FlatSplitContainer.cs](../src/BlokLab.WinForms/Controls/FlatSplitContainer.cs)).
- Elementy schematu: abstrakcyjny `Element` ([Element.cs](../src/BlokLab.Engine/Diagrams/Element.cs)) i jego następcy `InputElement`, `OutputElement`, `BlockElement`, `SumElement`, `BranchElement`:

```csharp
public sealed record BlockElement(...) : Element(Id, Name, Position)
```

Pliki: [BlockElement.cs](../src/BlokLab.Engine/Diagrams/BlockElement.cs), [SumElement.cs](../src/BlokLab.Engine/Diagrams/SumElement.cs), [InputElement.cs](../src/BlokLab.Engine/Diagrams/InputElement.cs), [OutputElement.cs](../src/BlokLab.Engine/Diagrams/OutputElement.cs), [BranchElement.cs](../src/BlokLab.Engine/Diagrams/BranchElement.cs).

- Odczyt zdjęcia (wzorzec „metoda szablonowa”): abstrakcyjna klasa `PhotoReading` ([PhotoReading.cs](../src/BlokLab.Engine/Photo/PhotoReading.cs)) ma wspólny przebieg `ReadAsync` (zapytanie, sprawdzenie zapisu, jedna poprawka), a klasy pochodne `DiagramPhotoReading` ([DiagramPhotoReading.cs](../src/BlokLab.Engine/Photo/DiagramPhotoReading.cs)) i `CircuitPhotoReading` ([CircuitPhotoReading.cs](../src/BlokLab.Engine/Photo/CircuitPhotoReading.cs)) nadpisują polecenie dla modelu i parser. Wyniki dziedziczą po abstrakcyjnym rekordzie `RecognizedScript`: `RecognizedDiagram` i `RecognizedCircuit`. To samo okno `PhotoForm` czyta schemat albo obwód, zależnie od podanego obiektu.
- Karty kroków: abstrakcyjna klasa `BorderedCard` ([BorderedCard.cs](../src/BlokLab.WinForms/Solving/BorderedCard.cs)) ma wspólny wygląd (wypełnienie, ramka w kolorze motywu, wirtualna metoda `ApplyTheme` z interfejsu `IThemed`). Dziedziczą po niej `StepCard` (krok przekształcenia schematu z miniaturą) i `LaplaceStepCard` ([LaplaceStepCard.cs](../src/BlokLab.WinForms/Solving/LaplaceStepCard.cs)): krok Laplace’a ze znaczkiem pozycji tablicy, wierszami „Wzór ogólny / Podstawiamy / Wynik” i zwijanym rachunkiem pomocniczym („Pokaż rachunek”).

## 4. Interfejsy i polimorfizm

- `IReductionRule` ([IReductionRule.cs](../src/BlokLab.Engine/Diagrams/Reduction/IReductionRule.cs)) opisuje jedną regułę przekształcenia schematu: `FindMatches` i `Apply`. Implementują ją osobne klasy: [SeriesRule](../src/BlokLab.Engine/Diagrams/Reduction/SeriesRule.cs), [ParallelRule](../src/BlokLab.Engine/Diagrams/Reduction/ParallelRule.cs), [FeedbackRule](../src/BlokLab.Engine/Diagrams/Reduction/FeedbackRule.cs) i inne. `ReductionEngine` ([ReductionEngine.cs](../src/BlokLab.Engine/Diagrams/Reduction/ReductionEngine.cs)) wywołuje je przez interfejs, nie wie, która reguła to która (polimorfizm).
- `IThemed` ([IThemed.cs](../src/BlokLab.WinForms/Theming/IThemed.cs)): kontrolka, która sama maluje się według motywu; `Theme.Apply` wywołuje `ApplyTheme` każdej takiej kontrolki.
- `IUiTimer` ([IUiTimer.cs](../src/BlokLab.WinForms/Controls/IUiTimer.cs)): zegar okna. W programie to `FormsUiTimer` ([FormsUiTimer.cs](../src/BlokLab.WinForms/Controls/FormsUiTimer.cs)), w testach zegar ręczny; `DelayedRefresh` ([DelayedRefresh.cs](../src/BlokLab.WinForms/Controls/DelayedRefresh.cs)) odświeża podgląd równania 150 ms po ostatnim klawiszu i nie wie, który zegar dostał (wstrzykiwanie zależności przez konstruktor).

## 5. Enkapsulacja

- Stan edytora (schemat, zaznaczenie, historia cofania) jest w `EditorState` ([EditorState.cs](../src/BlokLab.Editing/EditorState.cs)); okno i płótno zmieniają go tylko przez metody (`Undo`, `Redo`, `Load`, `SetTool`).
- `AccountStore` ([AccountStore.cs](../src/BlokLab.WinForms/Accounts/AccountStore.cs)) ukrywa zapis kont i haszowanie haseł; na zewnątrz są `Create`, `LogIn`, `LastLogin`.
- `LoginForm` ma pola prywatne (`_store`, `_palette`), a publiczne tylko `LoggedInLogin`, `TryLogIn()` i `TryCreate()`.

## 6. Zdarzenia i delegaty

- `EditorState.Changed` (zdarzenie typu `EventHandler`); okno główne zapisuje się na nie i odświeża tytuł, przyciski cofania i pasek stanu.
- Kliknięcia w kontrolki są podpięte w projektancie: `newMenuItem.Click += newMenuItem_Click;` ([MainForm.Designer.cs](../src/BlokLab.WinForms/MainForm.Designer.cs)).
- Wyrażenia lambda jako delegaty: `new FlatSplitContainer(p => p.Surface, p => p.Bg)`.

## 7. Rekordy niezmienne i kolekcje generyczne

`Diagram` ([Diagram.cs](../src/BlokLab.Engine/Diagrams/Diagram.cs)) i elementy to rekordy niezmienne: każda zmiana zwraca nowy obiekt (`with`). Kolekcje są generyczne: `ImmutableArray<Element>`, `Dictionary<string, Element>`, `ValueList<T>` ([ValueList.cs](../src/BlokLab.Algebra/ValueList.cs)) z równością po zawartości.

## 8. Własne kontrolki

Płótno ze schematem `DiagramCanvas` ([DiagramCanvas.cs](../src/BlokLab.WinForms/Canvas/DiagramCanvas.cs)) i przycisk palety `PaletteTool` ([PaletteTool.cs](../src/BlokLab.WinForms/Controls/PaletteTool.cs)) rysują się same w `OnPaint` (GDI+). W projektancie okna głównego płótno jest tworzone w kodzie, bo potrzebuje stanu edytora.

## 9. Diagram klas (uproszczony)

```mermaid
classDiagram
    class Form
    class MainForm {
        +Toolbar
        +Canvas
        +Solve() bool
    }
    class LoginForm {
        +LoggedInLogin
        +TryLogIn() bool
        +TryCreate() bool
    }
    class EditorState {
        +Changed event
        +Undo()
        +Redo()
    }
    class Element {
        <<abstract>>
        +Id
        +Name
        +Position
    }
    class IReductionRule {
        <<interface>>
        +FindMatches()
        +Apply()
    }
    Form <|-- MainForm
    Form <|-- LoginForm
    MainForm --> EditorState
    EditorState --> Diagram
    Diagram o-- Element
    Element <|-- BlockElement
    Element <|-- SumElement
    Element <|-- InputElement
    Element <|-- OutputElement
    Element <|-- BranchElement
    IReductionRule <|.. SeriesRule
    IReductionRule <|.. ParallelRule
    IReductionRule <|.. FeedbackRule
```

## 10. Start i wygląd (UX)

- Ekran powitalny `SplashForm` ([SplashForm.cs](../src/BlokLab.WinForms/Start/SplashForm.cs)) rysuje znak `BrandMark` ([BrandMark.cs](../src/BlokLab.WinForms/Theming/BrandMark.cs)); etapy uruchamiania wykonuje `StartupRunner`.
- Ekran działów `StartForm` ([StartForm.cs](../src/BlokLab.WinForms/Start/StartForm.cs)) buduje karty `SectionCard` ([SectionCard.cs](../src/BlokLab.WinForms/Controls/SectionCard.cs)) z rejestru `SectionRegistry` ([SectionRegistry.cs](../src/BlokLab.WinForms/Start/SectionRegistry.cs)); dział to interfejs `ISection` (polimorfizm: każdy dział otwiera inne okno).
- Animacje: klasa `Animator` ([Animator.cs](../src/BlokLab.WinForms/Animation/Animator.cs)) dostaje warunek `Func<bool>` (wstrzyknięta zależność), więc testy sterują nią bez czekania.

## 11. Dział Laplace’a i edytor wzorów

Dobry przykład na zajęcia: model drzewa z dziedziczeniem, osobno od kontrolki, która go rysuje.

- **Dziedziczenie i polimorfizm w modelu wzoru.** Klasa abstrakcyjna `EquationNode` ([EquationNode.cs](../src/BlokLab.Editing/Equations/EquationNode.cs)) to jeden element wiersza wzoru. Ma metody abstrakcyjne `WriteText` (zapis dla parsera) i `WritePlain` (zapis jak na kartce) oraz właściwość `Rows` (miejsca wewnątrz). Dziedziczą po niej:
  - `EquationSymbol` ([EquationSymbol.cs](../src/BlokLab.Editing/Equations/EquationSymbol.cs)): jeden znak, bez miejsc w środku;
  - `EquationFraction` ([EquationFraction.cs](../src/BlokLab.Editing/Equations/EquationFraction.cs)): licznik i mianownik;
  - `EquationPower` ([EquationPower.cs](../src/BlokLab.Editing/Equations/EquationPower.cs)): wykładnik.

  Wiersz `EquationRow` ([EquationRow.cs](../src/BlokLab.Editing/Equations/EquationRow.cs)) trzyma listę elementów, więc ułamek w wykładniku w ułamku to zwykłe drzewo. Kod, który zapisuje wzór, woła `WriteText` i nie sprawdza, jakiego rodzaju jest element.
- **Enkapsulacja.** `EquationDocument` ([EquationDocument.cs](../src/BlokLab.Editing/Equations/EquationDocument.cs)) to cały wzór z kursorem `EquationCaret` ([EquationCaret.cs](../src/BlokLab.Editing/Equations/EquationCaret.cs)), zaznaczeniem `EquationSelection` ([EquationSelection.cs](../src/BlokLab.Editing/Equations/EquationSelection.cs)) i historią cofania. Z zewnątrz są tylko operacje (`Type`, `Backspace`, `MoveRight`, `Undo`) i zdarzenie `Changed`; listy cofania i miejsca wpisane z klawiatury są prywatne. Model nie zna Windows Forms (projekt Editing), więc testuje się go bez okien.
- **Własna kontrolka.** `EquationEditor` ([EquationEditor.cs](../src/BlokLab.WinForms/Formulas/EquationEditor.cs)) dziedziczy po `Control`, rysuje wzór w `OnPaint`, a klawisze i mysz zamienia na operacje dokumentu (`OnKeyDown`, `OnKeyPress`, `OnMouseDown`). Implementuje `IThemed`, jak inne kontrolki.
- **Interfejs jako zależność.** Układ wzoru `MathLayout` ([MathLayout.cs](../src/BlokLab.WinForms/Formulas/MathLayout.cs)) mierzy tekst przez interfejs `IMathFont` ([IMathFont.cs](../src/BlokLab.WinForms/Formulas/IMathFont.cs)). W programie to `GdiMathFont` ([GdiMathFont.cs](../src/BlokLab.WinForms/Formulas/GdiMathFont.cs)), a w testach udawana czcionka o stałych szerokościach (`FakeMathFont`).
- **Okno działu.** `LaplaceForm` ([LaplaceForm.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.cs)) dziedziczy po `SectionShell` ([SectionShell.cs](../src/BlokLab.WinForms/SectionShell.cs)), wspólnym oknie działów z menu i paskiem stanu, oraz implementuje `ISettingsHost`. Okno powstaje w projektancie (`LaplaceForm.Designer.cs`).
- **Silnik.** Równanie czyta `OdeParser` ([OdeParser.cs](../src/BlokLab.Engine/Laplace/Equations/OdeParser.cs)), a rozwiązuje `OdeSolver` ([OdeSolver.cs](../src/BlokLab.Engine/Laplace/Equations/OdeSolver.cs)), krok po kroku, dokładnie, na ułamkach.

- **Klasa częściowa podzielona tematami.** `LaplaceForm` to jedna klasa w kilku plikach (`partial`): projektant, logika okna, pliki zadań ([LaplaceForm.Files.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.Files.cs)), kopiowanie i druk ([LaplaceForm.Copy.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.Copy.cs)), zdjęcie i pomoc ([LaplaceForm.Photo.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.Photo.cs)), liczenie zestawu w tle ([LaplaceForm.Background.cs](../src/BlokLab.WinForms/Laplace/LaplaceForm.Background.cs)). Każdy plik ma jeden temat, a pola są wspólne.
- **Pole wpisywania zadania.** Zadanie wpisuje się w `EquationEditor` (opisany wyżej); w planie nazywał się roboczo `TaskInputBox`. Kroki pokazuje `LaplaceStepCard` ([LaplaceStepCard.cs](../src/BlokLab.WinForms/Solving/LaplaceStepCard.cs)), dziedziczący po `BorderedCard`.
- **Rozpoznawanie zadania ze zdjęcia (polimorfizm).** Klasa bazowa `PhotoReading` ([PhotoReading.cs](../src/BlokLab.Engine/Photo/PhotoReading.cs)) opisuje jeden rodzaj odczytu zdjęcia przez AI: instrukcję dla modelu i odczyt odpowiedzi. `TaskPhotoReading` ([TaskPhotoReading.cs](../src/BlokLab.Engine/Photo/TaskPhotoReading.cs)) czyta zadania Laplace’a, a `CircuitPhotoReading` obwody; to samo okno `PhotoForm` dostaje obiekt odczytu i nie sprawdza jego rodzaju. Model AI jest za interfejsem `IDiagramRecognizer`, więc testy podstawiają udawany model. W planie ta rola nazywała się roboczo `ITaskRecognizer`.
- **Enkapsulacja pliku zadań.** `TaskDocument` ([TaskDocument.cs](../src/BlokLab.WinForms/Files/TaskDocument.cs)) pamięta ścieżkę i to, czy są niezapisane zmiany, i z tego składa tytuł okna; `TaskAutosave` ([TaskAutosave.cs](../src/BlokLab.WinForms/Files/TaskAutosave.cs)) robi kopię zapasową. Okno woła tylko ich metody (`Change`, `Reset`, `Save`).
- **Zdarzenia i praca w tle.** `SolveAllAsync` liczy zestaw na innym wątku, a po każdym zadaniu zgłasza zdarzenie `SetTaskSolved` na wątku okna; „Anuluj” przerywa liczenie przez `CancellationToken`.
- **Zapis mówiony wzoru.** `SpokenFormatter` ([SpokenFormatter.cs](../src/BlokLab.Algebra/Display/SpokenFormatter.cs)) zamienia drzewo wzoru `MathNode` na słowa dla czytnika ekranu; każdy rodzaj węzła ma swój przypadek w wyrażeniu `switch`, tak jak w pozostałych formaterach (tekst, Unicode, LaTeX, MathML).

## 12. Komentarze przy każdej linii

Każda linia kodu w `src/` (bez wersji webowej) ma nad sobą komentarz `//` po polsku (decyzja D29), więc na obronie każdą linię da się wyjaśnić bez szukania w dokumentacji. Komentarze XML `///` nad typami i metodami zostały po angielsku. W plikach `*.Designer.cs` komentarz opisuje kontrolkę albo grupę jej ustawień.

Sprawdza to narzędzie `tools/comments.cs`: `dotnet run tools/comments.cs -- check src/BlokLab.Algebra src/BlokLab.Editing src/BlokLab.Engine src/BlokLab.WinForms src/BlokLab.Cli` wypisuje linie bez komentarza (powinno być 0), a `dotnet run tools/comments.cs -- same src/BlokLab.Engine` sprawdza, że dopisanie komentarzy nie zmieniło skompilowanego programu.

Uwaga: projektant Visual Studio przy zapisie okna pisze `InitializeComponent` od nowa i usuwa z niego komentarze. Po zmianie okna w projektancie trzeba je dopisać ponownie (`check` pokaże, gdzie).
