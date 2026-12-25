// Biblioteki: kolekcje niezmienne, algebra, model obwodu i funkcje czasu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>
/// The editor of a circuit sketch (ELE-016), without any window: placing parts from the tool bar, moving, turning, joining
/// terminals with a wire that runs at right angles, deleting, selecting with a rectangle, undo and redo. After every change it
/// raises <see cref="Changed"/>; <see cref="Text"/> is then the new text notation, and <see cref="LoadText"/> goes the other way.
/// </summary>
// Edytor szkicu obwodu: operacje, zaznaczenie, historia zmian.
public sealed class CircuitEditor
{
    /// <summary>The step of the grid: every element sits on it.</summary>
    // Krok siatki.
    public const int Grid = 10;

    /// <summary>How far from a terminal or a wire a click still hits it.</summary>
    // Tolerancja trafienia.
    public const int Tolerance = 8;

    // Największa liczba zmian do cofnięcia.
    private const int HistoryLimit = 200;

    // Szkice do cofnięcia (ostatni na końcu).
    private readonly List<CircuitSketch> _undo = [];

    // Szkice do ponowienia.
    private readonly List<CircuitSketch> _redo = [];

    /// <summary>The editor of an empty sketch.</summary>
    // Edytor pustego szkicu.
    public CircuitEditor()
        : this(CircuitSketch.Empty)
    {
    }

    /// <summary>The editor of the given sketch.</summary>
    // Edytor podanego szkicu.
    public CircuitEditor(CircuitSketch sketch)
    {
        // Szkic musi być podany.
        ArgumentNullException.ThrowIfNull(sketch);
        // Bieżący szkic.
        Sketch = sketch;
    }

    /// <summary>Raised after every change of the sketch (also undo, redo and loading the text).</summary>
    // Zdarzenie po każdej zmianie szkicu.
    public event EventHandler? Changed;

    /// <summary>The current sketch.</summary>
    // Bieżący szkic.
    public CircuitSketch Sketch { get; private set; }

    /// <summary>The selected elements (names).</summary>
    // Zaznaczone elementy.
    public ImmutableSortedSet<string> SelectedElements { get; private set; } = [];

    /// <summary>The selected wires (ids).</summary>
    // Zaznaczone przewody.
    public ImmutableSortedSet<int> SelectedWires { get; private set; } = [];

    /// <summary>True when there is a change to undo.</summary>
    // Czy jest co cofnąć.
    public bool CanUndo => _undo.Count > 0;

    /// <summary>True when there is a change to redo.</summary>
    // Czy jest co ponowić.
    public bool CanRedo => _redo.Count > 0;

    /// <summary>The text notation of the sketch (ELE-003).</summary>
    // Zapis tekstowy szkicu.
    public string Text => CircuitScript.Print(Sketch.ToTask());

    /// <summary>The point snapped to the grid.</summary>
    // Punkt dociągnięty do siatki.
    public static LayoutPoint Snap(LayoutPoint point) => new(SnapValue(point.X), SnapValue(point.Y));

    /// <summary>The name a new part of the kind gets: the letter and the next free number (R1, R2, …, e1, G1).</summary>
    // Następna wolna nazwa rodzaju.
    public string NextName(EditorPartKind kind)
    {
        // Litera rodzaju.
        string letter = Letter(kind);
        // Pierwszy wolny numer.
        int number = 1;
        // Szukamy wolnej nazwy.
        while (Sketch.Find(letter + number) is not null)
        {
            // Następny.
            number++;
        }

        // Nazwa.
        return letter + number;
    }

    /// <summary>Places a new element of the kind at the point (snapped to the grid) and selects it; returns its name.</summary>
    // Wstawia nowy element i go zaznacza.
    public string Place(EditorPartKind kind, LayoutPoint at)
    {
        // Nazwa.
        string name = NextName(kind);
        // Środek na siatce.
        LayoutPoint center = Snap(at);
        // Element: źródła pionowo z „+” u góry, reszta poziomo.
        SketchElement element = kind switch
        {
            // Rezystor.
            EditorPartKind.Resistor => new SketchPart(new ResistorPart(name, 1, 2), center, 0),
            // Cewka.
            EditorPartKind.Inductor => new SketchPart(new InductorPart(name, 1, 2), center, 0),
            // Kondensator.
            EditorPartKind.Capacitor => new SketchPart(new CapacitorPart(name, 1, 2), center, 0),
            // Źródło napięcia.
            EditorPartKind.VoltageSource => new SketchPart(new VoltageSourcePart(name, 1, 2), center, 1),
            // Źródło prądu.
            EditorPartKind.CurrentSource => new SketchPart(new CurrentSourcePart(name, 1, 2), center, 1),
            // Masa.
            _ => new SketchGround(name, center),
        };
        // Nowy szkic.
        Commit(Sketch with { Elements = Sketch.Elements.Add(element) });
        // Zaznaczamy nowy element.
        Select([name], []);
        // Nazwa.
        return name;
    }

    /// <summary>Selects exactly the given elements and wires.</summary>
    // Zaznacza podane elementy i przewody.
    public void Select(IEnumerable<string> elements, IEnumerable<int> wires)
    {
        // Elementy, które są.
        SelectedElements = [.. elements.Where(name => Sketch.Find(name) is not null)];
        // Przewody, które są.
        SelectedWires = [.. wires.Where(id => Sketch.Wires.Any(wire => wire.Id == id))];
    }

    /// <summary>Selects what lies inside the rectangle: elements by their centre, wires by both ends.</summary>
    // Zaznaczenie prostokątem.
    public void SelectIn(LayoutPoint corner, LayoutPoint other)
    {
        // Granice prostokąta.
        (int left, int right, int top, int bottom) = (Math.Min(corner.X, other.X), Math.Max(corner.X, other.X), Math.Min(corner.Y, other.Y), Math.Max(corner.Y, other.Y));
        // Czy punkt jest w środku.
        bool Inside(LayoutPoint point) => point.X >= left && point.X <= right && point.Y >= top && point.Y <= bottom;
        // Elementy i przewody w prostokącie.
        Select(Sketch.Elements.Where(element => Inside(element.Center)).Select(element => element.Name), Sketch.Wires.Where(wire => Inside(wire.From) && Inside(wire.To)).Select(wire => wire.Id));
    }

    /// <summary>Moves the selection by the step (snapped to the grid); the wires on the moved terminals follow at right angles.</summary>
    // Przesuwa zaznaczenie; przewody idą za końcówkami.
    public void MoveSelection(int dx, int dy)
    {
        // Krok na siatce.
        (dx, dy) = (SnapValue(dx), SnapValue(dy));
        // Nic do przesunięcia.
        if ((dx == 0 && dy == 0) || (SelectedElements.IsEmpty && SelectedWires.IsEmpty))
        {
            // Koniec.
            return;
        }

        // Przesunięte elementy.
        SketchElement[] moved = [.. Sketch.Elements.Where(element => SelectedElements.Contains(element.Name))];
        // Zmiana położeń końcówek: stare → nowe.
        Dictionary<LayoutPoint, LayoutPoint> shift = moved.SelectMany(element => element.Terminals).Distinct().ToDictionary(point => point, point => new LayoutPoint(point.X + dx, point.Y + dy));
        // Nowe elementy.
        ImmutableArray<SketchElement> elements = [.. Sketch.Elements.Select(element => SelectedElements.Contains(element.Name) ? element.MovedBy(dx, dy) : element)];
        // Szkic z nowymi elementami (do omijania ciał przez przewody).
        CircuitSketch next = Sketch with { Elements = elements };
        // Przewody: zaznaczone całe, inne końcami na końcówkach.
        List<SketchWire> wires = [];
        // Następny numer przewodu.
        int id = Sketch.NextWireId;
        // Każdy przewód.
        foreach (SketchWire wire in Sketch.Wires)
        {
            // Zaznaczony przewód jedzie cały.
            if (SelectedWires.Contains(wire.Id))
            {
                // Przesunięty.
                wires.Add(wire with { From = new(wire.From.X + dx, wire.From.Y + dy), To = new(wire.To.X + dx, wire.To.Y + dy) });
                // Dalej.
                continue;
            }

            // Nowe końce.
            LayoutPoint from = shift.GetValueOrDefault(wire.From, wire.From);
            // Drugi koniec.
            LayoutPoint to = shift.GetValueOrDefault(wire.To, wire.To);
            // Dalej prosty: zostaje jednym odcinkiem.
            if (from.X == to.X || from.Y == to.Y)
            {
                // Odcinek.
                wires.Add(wire with { From = from, To = to });
                // Dalej.
                continue;
            }

            // Inaczej dwa odcinki pod kątem prostym.
            LayoutPoint corner = Corner(next, from, to);
            // Pierwszy odcinek.
            wires.Add(wire with { From = from, To = corner });
            // Drugi odcinek.
            wires.Add(new SketchWire(id++, corner, to));
        }

        // Zmiana.
        Commit(next with { Wires = [.. wires.Where(wire => wire.From != wire.To)] });
    }

    /// <summary>Turns the selected elements a quarter clockwise; the wires on their terminals follow.</summary>
    // Obraca zaznaczone elementy o ćwierć obrotu.
    public void RotateSelection()
    {
        // Zaznaczone części obwodu (masa się nie obraca).
        SketchElement[] turned = [.. Sketch.Elements.Where(element => SelectedElements.Contains(element.Name) && element is SketchPart)];
        // Nic do obrotu.
        if (turned.Length == 0)
        {
            // Koniec.
            return;
        }

        // Stare → nowe położenia końcówek.
        Dictionary<LayoutPoint, LayoutPoint> shift = [];
        // Każdy element.
        foreach (SketchElement element in turned)
        {
            // Po obrocie.
            SketchElement after = element.Turned();
            // Każda końcówka.
            for (int pin = 0; pin < element.Terminals.Length; pin++)
            {
                // Przeniesienie końcówki.
                shift.TryAdd(element.Terminals[pin], after.Terminals[pin]);
            }
        }

        // Nowe elementy.
        CircuitSketch next = Sketch with { Elements = [.. Sketch.Elements.Select(element => turned.Contains(element) ? element.Turned() : element)] };
        // Przewody idą za końcówkami.
        Commit(next with { Wires = Follow(next, shift) });
    }

    /// <summary>Joins two terminals with a wire at right angles (one or two pieces, around the bodies); false when it can't.</summary>
    // Łączy dwie końcówki przewodem pod kątem prostym.
    public bool Connect(SketchTerminal from, SketchTerminal to)
    {
        // Oba końce muszą istnieć i być różne.
        if (Sketch.PointOf(from) is not { } start || Sketch.PointOf(to) is not { } end || start == end)
        {
            // Nie da się.
            return false;
        }

        // Już połączone: nic do zrobienia.
        ImmutableDictionary<SketchTerminal, int> nodes = Sketch.Nodes();
        // Ten sam węzeł przez przewody.
        if (nodes[from] == nodes[to] && Sketch.Wires.Any(wire => wire.Contains(start)) && Sketch.Wires.Any(wire => wire.Contains(end)))
        {
            // Bez zmian.
            return false;
        }

        // Przewód.
        Commit(Sketch with { Wires = Sketch.Wires.AddRange(Route(Sketch, start, end)) });
        // Zrobione.
        return true;
    }

    /// <summary>Joins a terminal to any point (an end of a wire or a point on a wire) with a wire at right angles.</summary>
    // Łączy końcówkę z dowolnym punktem siatki.
    public bool ConnectTo(SketchTerminal from, LayoutPoint point)
    {
        // Początek.
        if (Sketch.PointOf(from) is not { } start)
        {
            // Nie ma końcówki.
            return false;
        }

        // Koniec na siatce.
        LayoutPoint end = Snap(point);
        // Ten sam punkt.
        if (start == end)
        {
            // Nic.
            return false;
        }

        // Przewód.
        Commit(Sketch with { Wires = Sketch.Wires.AddRange(Route(Sketch, start, end)) });
        // Zrobione.
        return true;
    }

    /// <summary>Deletes the selection; the wires stay unless they are selected.</summary>
    // Usuwa zaznaczenie.
    public void DeleteSelection()
    {
        // Nic nie zaznaczono.
        if (SelectedElements.IsEmpty && SelectedWires.IsEmpty)
        {
            // Koniec.
            return;
        }

        // Szkic bez zaznaczonych.
        Commit(Sketch with
        {
            // Elementy, które zostają.
            Elements = [.. Sketch.Elements.Where(element => !SelectedElements.Contains(element.Name))],
            // Przewody, które zostają.
            Wires = [.. Sketch.Wires.Where(wire => !SelectedWires.Contains(wire.Id))],
        });
        // Zaznaczenie puste.
        Select([], []);
    }

    /// <summary>Sets the output (the arrow of the output voltage or current).</summary>
    // Ustawia wyjście.
    public void SetOutput(CircuitOutput? output) => Commit(Sketch with { Output = output, OutputNodes = null });

    /// <summary>Sets the value of a resistor, an inductor or a capacitor; false for another element.</summary>
    // Ustawia wartość elementu biernego.
    public bool SetValue(string name, RationalFunction value)
    {
        // Wartość musi być podana i niezerowa.
        ArgumentNullException.ThrowIfNull(value);
        // Element bierny o tej nazwie.
        if (Sketch.Find(name) is not SketchPart { Part: PassivePart passive } part || value.IsZero)
        {
            // Nie da się.
            return false;
        }

        // Nowy szkic z nową wartością.
        Commit(Replace(part, part with { Part = passive with { Value = value } }));
        // Zrobione.
        return true;
    }

    /// <summary>Sets the forcing of a source (null removes it); the source becomes the input and „odpowiedź” is asked.</summary>
    // Ustawia wymuszenie źródła.
    public bool SetForcing(string name, TimeExpr? forcing)
    {
        // Źródło o tej nazwie.
        if (Sketch.Find(name) is not SketchPart { Part: VoltageSourcePart or CurrentSourcePart })
        {
            // Nie da się.
            return false;
        }

        // Pytania: z wymuszeniem także odpowiedź.
        CircuitQuestion questions = forcing is null ? Sketch.Questions & ~CircuitQuestion.Response : Sketch.Questions | CircuitQuestion.Response;
        // Wejście: to źródło, gdy jest więcej źródeł.
        string? input = Sketch.Parts.Count(part => part.Part is VoltageSourcePart or CurrentSourcePart) > 1 ? name : Sketch.Input;
        // Nowy szkic.
        Commit(Sketch with { Forcing = forcing, Questions = questions, Input = input });
        // Zrobione.
        return true;
    }

    /// <summary>Sets the initial value of a capacitor (u_C(0)) or an inductor (i_L(0)); null removes it.</summary>
    // Ustawia warunek początkowy.
    public bool SetInitialValue(string name, RationalFunction? value)
    {
        // Kondensator albo cewka.
        if (Sketch.Find(name) is not SketchPart { Part: CapacitorPart or InductorPart })
        {
            // Nie da się.
            return false;
        }

        // Nowe warunki.
        Commit(Sketch with { InitialValues = value is null ? Sketch.InitialValues.Remove(name) : Sketch.InitialValues.SetItem(name, value) });
        // Zrobione.
        return true;
    }

    /// <summary>Undoes the last change.</summary>
    // Cofa ostatnią zmianę.
    public void Undo()
    {
        // Nic do cofnięcia.
        if (_undo.Count == 0)
        {
            // Koniec.
            return;
        }

        // Bieżący do ponowienia.
        _redo.Add(Sketch);
        // Poprzedni.
        Show(Pop(_undo));
    }

    /// <summary>Redoes the last undone change.</summary>
    // Ponawia cofniętą zmianę.
    public void Redo()
    {
        // Nic do ponowienia.
        if (_redo.Count == 0)
        {
            // Koniec.
            return;
        }

        // Bieżący do cofnięcia.
        _undo.Add(Sketch);
        // Następny.
        Show(Pop(_redo));
    }

    /// <summary>Reads the text notation: a correct text gives a new sketch (laid out anew, undoable); otherwise the mistakes.</summary>
    // Wczytuje zapis tekstowy.
    public ImmutableArray<CircuitScriptError> LoadText(string text)
    {
        // Odczyt.
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        // Poprawny zapis.
        if (task is not null)
        {
            // Nowy szkic.
            Commit(CircuitSketch.Of(task));
            // Bez zaznaczenia.
            Select([], []);
        }

        // Błędy (puste, gdy się udało).
        return errors;
    }

    /// <summary>The terminal near the point, or null.</summary>
    // Końcówka przy punkcie.
    public SketchTerminal? TerminalAt(LayoutPoint point)
    {
        // Każdy element od ostatniego (na wierzchu).
        foreach (SketchElement element in Sketch.Elements.Reverse())
        {
            // Każda końcówka.
            for (int pin = 0; pin < element.Terminals.Length; pin++)
            {
                // Blisko.
                if (Math.Abs(element.Terminals[pin].X - point.X) + Math.Abs(element.Terminals[pin].Y - point.Y) <= Tolerance)
                {
                    // Trafiona.
                    return new SketchTerminal(element.Name, pin);
                }
            }
        }

        // Brak.
        return null;
    }

    /// <summary>The element whose body is under the point, or null.</summary>
    // Element pod punktem.
    public string? ElementAt(LayoutPoint point) => Sketch.Elements.Reverse().FirstOrDefault(element => element.Covers(point))?.Name;

    /// <summary>The wire near the point, or null.</summary>
    // Przewód przy punkcie.
    public int? WireAt(LayoutPoint point) => Sketch.Wires.Where(wire => wire.DistanceTo(point) <= Tolerance).OrderBy(wire => wire.DistanceTo(point)).Select(wire => (int?)wire.Id).FirstOrDefault();

    /// <summary>The wire between two points: one piece, or two at right angles around the bodies of the sketch.</summary>
    // Przewód między punktami: jeden albo dwa odcinki.
    public static ImmutableArray<SketchWire> Route(CircuitSketch sketch, LayoutPoint start, LayoutPoint end)
    {
        // Szkic musi być podany.
        ArgumentNullException.ThrowIfNull(sketch);
        // Numer pierwszego odcinka.
        int id = sketch.NextWireId;
        // Prosto.
        if (start.X == end.X || start.Y == end.Y)
        {
            // Jeden odcinek.
            return [new SketchWire(id, start, end)];
        }

        // Narożnik.
        LayoutPoint corner = Corner(sketch, start, end);
        // Dwa odcinki.
        return [new SketchWire(id, start, corner), new SketchWire(id + 1, corner, end)];
    }

    // Narożnik przewodu: ten, przy którym mniej odcinków przechodzi przez ciała i leży na przewodach.
    private static LayoutPoint Corner(CircuitSketch sketch, LayoutPoint start, LayoutPoint end)
    {
        // Najpierw poziomo, potem pionowo.
        LayoutPoint first = new(end.X, start.Y);
        // Najpierw pionowo, potem poziomo.
        LayoutPoint second = new(start.X, end.Y);
        // Lepszy z dwóch.
        return Cost(sketch, start, first, end) <= Cost(sketch, start, second, end) ? first : second;
    }

    // Kara drogi: przejścia przez ciała (dużo) i odcinki leżące na przewodach.
    private static int Cost(CircuitSketch sketch, LayoutPoint start, LayoutPoint corner, LayoutPoint end)
    {
        // Oba odcinki.
        (LayoutPoint From, LayoutPoint To)[] pieces = [(start, corner), (corner, end)];
        // Przejścia przez ciała.
        int bodies = pieces.Sum(piece => sketch.Elements.Count(element => element.IsCrossedBy(piece.From, piece.To)));
        // Odcinki na przewodach (wspólny kawałek tej samej linii).
        int overlaps = pieces.Sum(piece => sketch.Wires.Count(wire => Overlaps(wire, piece.From, piece.To)));
        // Kara.
        return (bodies * 10) + overlaps;
    }

    // Czy odcinek leży na przewodzie (współliniowo, ze wspólnym kawałkiem).
    private static bool Overlaps(SketchWire wire, LayoutPoint from, LayoutPoint to)
    {
        // Oba poziome na tej samej wysokości.
        if (wire.From.Y == wire.To.Y && from.Y == to.Y && wire.From.Y == from.Y)
        {
            // Wspólny kawałek x.
            return Math.Max(Math.Min(wire.From.X, wire.To.X), Math.Min(from.X, to.X)) < Math.Min(Math.Max(wire.From.X, wire.To.X), Math.Max(from.X, to.X));
        }

        // Oba pionowe na tym samym x: wspólny kawałek y.
        return wire.From.X == wire.To.X && from.X == to.X && wire.From.X == from.X
            // Wspólny kawałek.
            && Math.Max(Math.Min(wire.From.Y, wire.To.Y), Math.Min(from.Y, to.Y)) < Math.Min(Math.Max(wire.From.Y, wire.To.Y), Math.Max(from.Y, to.Y));
    }

    // Przewody po przeniesieniu końcówek: końce idą za końcówkami, ukośne dzielimy na dwa.
    private static ImmutableArray<SketchWire> Follow(CircuitSketch sketch, Dictionary<LayoutPoint, LayoutPoint> shift)
    {
        // Wynik.
        List<SketchWire> wires = [];
        // Następny numer.
        int id = sketch.NextWireId;
        // Każdy przewód.
        foreach (SketchWire wire in sketch.Wires)
        {
            // Nowe końce.
            LayoutPoint from = shift.GetValueOrDefault(wire.From, wire.From);
            // Drugi koniec.
            LayoutPoint to = shift.GetValueOrDefault(wire.To, wire.To);
            // Prosty.
            if (from.X == to.X || from.Y == to.Y)
            {
                // Bez zmian kształtu.
                wires.Add(wire with { From = from, To = to });
                // Dalej.
                continue;
            }

            // Narożnik.
            LayoutPoint corner = Corner(sketch, from, to);
            // Pierwszy odcinek.
            wires.Add(wire with { From = from, To = corner });
            // Drugi.
            wires.Add(new SketchWire(id++, corner, to));
        }

        // Bez odcinków zerowej długości.
        return [.. wires.Where(wire => wire.From != wire.To)];
    }

    // Szkic z jednym elementem zamienionym.
    private CircuitSketch Replace(SketchElement old, SketchElement replacement) =>
        // Elementy z zamianą.
        Sketch with { Elements = Sketch.Elements.Replace(old, replacement) };

    // Litera nazwy rodzaju.
    private static string Letter(EditorPartKind kind) => kind switch
    {
        // Rezystor.
        EditorPartKind.Resistor => "R",
        // Cewka.
        EditorPartKind.Inductor => "L",
        // Kondensator.
        EditorPartKind.Capacitor => "C",
        // Źródło napięcia.
        EditorPartKind.VoltageSource => "e",
        // Źródło prądu.
        EditorPartKind.CurrentSource => "j",
        // Masa.
        _ => "G",
    };

    // Wartość dociągnięta do siatki.
    private static int SnapValue(int value) => (int)Math.Round(value / (double)Grid, MidpointRounding.AwayFromZero) * Grid;

    // Zdejmuje ostatni szkic z listy.
    private static CircuitSketch Pop(List<CircuitSketch> list)
    {
        // Ostatni.
        CircuitSketch last = list[^1];
        // Bez niego.
        list.RemoveAt(list.Count - 1);
        // Szkic.
        return last;
    }

    // Nowy szkic jako zmiana do cofnięcia.
    private void Commit(CircuitSketch next)
    {
        // Bez zmiany nic.
        if (next == Sketch)
        {
            // Koniec.
            return;
        }

        // Bieżący do cofnięcia.
        _undo.Add(Sketch);
        // Limit historii.
        if (_undo.Count > HistoryLimit)
        {
            // Najstarszy wypada.
            _undo.RemoveAt(0);
        }

        // Nowa zmiana kasuje ponawianie.
        _redo.Clear();
        // Pokazujemy.
        Show(next);
    }

    // Ustawia szkic i powiadamia.
    private void Show(CircuitSketch sketch)
    {
        // Szkic.
        Sketch = sketch;
        // Zaznaczenie tylko tego, co jest.
        Select(SelectedElements, SelectedWires);
        // Powiadomienie.
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
