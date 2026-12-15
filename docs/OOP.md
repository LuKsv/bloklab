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

## 4. Interfejsy i polimorfizm

- `IReductionRule` ([IReductionRule.cs](../src/BlokLab.Engine/Diagrams/Reduction/IReductionRule.cs)) opisuje jedną regułę przekształcenia schematu: `FindMatches` i `Apply`. Implementują ją osobne klasy: [SeriesRule](../src/BlokLab.Engine/Diagrams/Reduction/SeriesRule.cs), [ParallelRule](../src/BlokLab.Engine/Diagrams/Reduction/ParallelRule.cs), [FeedbackRule](../src/BlokLab.Engine/Diagrams/Reduction/FeedbackRule.cs) i inne. `ReductionEngine` ([ReductionEngine.cs](../src/BlokLab.Engine/Diagrams/Reduction/ReductionEngine.cs)) wywołuje je przez interfejs, nie wie, która reguła to która (polimorfizm).
- `IThemed` ([IThemed.cs](../src/BlokLab.WinForms/Theming/IThemed.cs)): kontrolka, która sama maluje się według motywu; `Theme.Apply` wywołuje `ApplyTheme` każdej takiej kontrolki.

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
