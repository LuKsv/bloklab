// Biblioteki: kolekcje niezmienne, grafika i rysowanie tekstu; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;
using Orientation = BlokLab.Engine.Diagrams.Orientation;

// Przestrzeń nazw płótna schematu.
namespace BlokLab.WinForms.Canvas;

/// <summary>
/// Draws the diagram of an <see cref="EditorState"/> like the website's canvas (docs/UX.md §3 and §9.2): a light dot
/// grid, blocks with rounded corners and their formula, summing junctions with signs, branch dots, input and output
/// arrows and wires routed by <see cref="WireRouter"/> with arrow heads. Positions and routes come from
/// <c>Engine.Diagrams.Layout</c>; sizes are in grid units, the same numbers the website's SVG uses. The view zooms with
/// the mouse wheel around the cursor and pans with the middle button (or Space and drag). With a placement tool of the
/// palette chosen, a half-transparent „ghost” follows the cursor on the grid and a click (or a drop from the palette)
/// puts the element there (WIN-006). With the selection tool the mouse selects (click, Shift+click, a frame), moves the
/// selection, connects ports by dragging, starts a branch from a wire and Delete removes the selection (WIN-007); all
/// through <see cref="EditorState"/>, so every change can be undone. A double click on a block opens
/// <see cref="BlockEditBox"/> under it and a click on a sign of a summing junction changes it (WIN-008).
/// </summary>
// Płótno schematu: własna kontrolka (dziedziczy po Control, rysuje w OnPaint) z motywem (interfejs IThemed).
public sealed class DiagramCanvas : Control, IThemed
{
    /// <summary>Grid scale in pixels per grid unit (at 96 DPI) for an empty or small diagram.</summary>
    // Domyślna skala: pikseli na jednostkę siatki.
    public const float DefaultScale = 20F;

    /// <summary>The smallest fitted scale of the editor as a share of the default one (NAP-055).</summary>
    // Najmniejsza część płótna, jaką ma zająć dopasowany schemat.
    public const float MinimumFitShare = 0.6F;

    // Sizes in grid units, as in src/BlokLab.Web/Components/Canvas/*.razor(.css).
    internal const float OutlineWidth = 0.08F;
    internal const float SelectedOutlineWidth = 0.15F;
    internal const float WireWidth = 0.1F;
    internal const float SelectedWireWidth = 0.18F;
    internal const float DirectionWidth = 0.06F;
    internal const float BlockRadius = 0.35F;
    internal const float BlockFormulaInset = 0.35F;
    internal const float BlockFormulaSize = 1F;

    // The room kept free for the arrow of the signal direction, at the side of the block the signal leaves (grid units).
    internal const float DirectionRoom = 1.1F;
    internal const float LabelSize = 1F;
    internal const float SumRadius = 0.9F;
    internal const float BranchRadius = 0.32F;
    internal const float PortRadius = 0.28F;
    internal const float GridStep = 2F;
    internal const float GridDotRadius = 0.08F;

    // Rysowanie wzorów.
    private readonly MathNodeRenderer _math = new();
    // Czcionka podpisów.
    private readonly GdiMathFont _label = new(Theme.UiFontFamily);
    // Wzory bloków (pamięć podręczna).
    private readonly Dictionary<string, MathNode> _formulas = new(StringComparer.Ordinal);
    // Bieżąca paleta kolorów.
    private ThemePalette _palette = Theme.Light;
    // Schemat, dla którego policzono trasy przewodów.
    private Diagram? _routedDiagram;
    // Trasy przewodów.
    private ImmutableDictionary<string, ImmutableArray<GridPoint>> _routes = ImmutableDictionary<string, ImmutableArray<GridPoint>>.Empty;
    // Czy widok już dopasowano.
    private bool _fitted;
    // Początek przesuwania widoku.
    private Point? _panFrom;
    // Czy wciśnięto spację (przesuwanie widoku).
    private bool _spaceDown;
    // Miejsce podglądu nowego elementu.
    private GridPoint? _previewPosition;
    // Czy schemat był pusty.
    private bool _wasEmpty = true;
    // Bieżący gest myszy.
    private Gesture _gesture = Gesture.Idle;
    // Początek gestu.
    private Point _gestureStart;
    // Ostatni punkt siatki przy przesuwaniu.
    private GridPoint _lastMoveGrid;

    // Dragging with guides (EDI-031): the diagram and the selection when the drag began and what has been applied since,
    // so that the pull towards an alignment never makes the elements stick; Alt switches the pull off.
    private Diagram? _moveStartDiagram;
    // Zaznaczenie na początku przesuwania.
    private HashSet<string> _moveSelection = [];
    // Punkt siatki na początku przesuwania.
    private GridPoint _moveStartGrid;
    // Przesunięcie już zastosowane.
    private GridPoint _moveApplied;
    // Linie wyrównania.
    private ImmutableArray<AlignmentGuide> _alignmentGuides = [];

    // Styl sumatora.
    private SumStyle _sumStyle = SumStyle.Signs;

    // Czy siatka jest widoczna.
    private bool _showGrid = true;

    /// <summary>Whether the dotted grid is drawn on the canvas (Plik → Ustawienia → Siatka).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowGrid
    {
        // Odczyt.
        get => _showGrid;
        // Zapis…
        set
        {
            // …zmiana…
            if (_showGrid != value)
            {
                // …zapamiętujemy…
                _showGrid = value;
                // …odświeżamy.
                Invalidate();
            }
        }
    }

    /// <summary>How summing junctions are drawn: with signs, or as quarters with a filled field at a negative input.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        // Odczyt.
        get => _sumStyle;
        // Zapis…
        set
        {
            // …zmiana…
            if (_sumStyle != value)
            {
                // …zapamiętujemy…
                _sumStyle = value;
                // …odświeżamy.
                Invalidate();
            }
        }
    }

    /// <summary>The guide lines shown while elements are dragged (empty at other times).</summary>
    // Linie wyrównania (do testów).
    internal ImmutableArray<AlignmentGuide> AlignmentLines => _alignmentGuides;
    // Licznik przesunięć (jedno przesunięcie = jedna zmiana w historii).
    private int _moveCount;
    // Położenie myszy.
    private Point? _pointer;
    // Przewód, z którego wychodzi rozgałęzienie.
    private string? _branchWireId;
    // Punkt rozgałęzienia.
    private GridPoint _branchPoint;
    // Schemat, dla którego policzono wolne końce.
    private Diagram? _stubDiagram;
    // Wolne końce portów.
    private ImmutableArray<PortStub> _stubs = [];
    // Port pod myszą.
    private PortRef? _hoverPort;
    // Porty, do których można podłączyć przewód.
    private IReadOnlySet<PortRef> _validPorts = new HashSet<PortRef>();
    // Cel upuszczenia przewodu.
    private DropTarget _drop = DropTarget.None;

    // Where a wire that is being pulled would end if the mouse was released now: on a port, on a wire (a new node) or nowhere.
    private readonly record struct DropTarget(PortRef? Port, string? WireId, GridPoint WirePoint)
    {
        // Brak celu.
        public static DropTarget None => new(null, null, default);
    }

    // Rodzaje gestów myszy.
    private enum Gesture
    {
        // Nic.
        Idle,
        // Przesuwanie elementów.
        Moving,
        // Ramka zaznaczenia.
        Frame,
        // Łączenie portów.
        Connecting,
        // Rozgałęzianie przewodu.
        Branching,
    }

    /// <summary>The selection frame being drawn, in client pixels, or null.</summary>
    // Ramka zaznaczenia na ekranie (gdy trwa).
    internal Rectangle? Frame => _gesture == Gesture.Frame && _pointer is Point p ? Normalized(_gestureStart, p) : null;

    /// <summary>Whether a wire is being dragged out of a port or a wire.</summary>
    // Czy trwa prowadzenie przewodu.
    internal bool IsConnecting => _gesture is Gesture.Connecting or Gesture.Branching;

    /// <summary>The radius of the tip (the handle) of a loose wire end, in grid units.</summary>
    // Promień uchwytu wolnego końca.
    internal const float HandleRadius = 0.4F;

    /// <summary>The loose ends of the free ports of the current diagram (computed once per diagram).</summary>
    // Wolne końce portów (liczone na nowo po zmianie schematu).
    internal ImmutableArray<PortStub> Stubs
    {
        // Odczyt…
        get
        {
            // …schemat się zmienił…
            if (!ReferenceEquals(_stubDiagram, Editor.Diagram))
            {
                // …liczymy od nowa…
                _stubs = PortStub.OfDiagram(Editor.Diagram);
                // …zapamiętujemy schemat.
                _stubDiagram = Editor.Diagram;
            }

            // Wolne końce.
            return _stubs;
        }
    }

    /// <summary>The radius of the clickable place around a sign of a summing junction, in grid units (as on the website).</summary>
    // Zasięg trafienia znaku sumatora.
    internal const float SumSignHitRadius = 0.55F;

    /// <summary>Where the sign of a summing-junction input on <paramref name="side"/> is drawn, relative to the junction.</summary>
    // Położenie znaku wejścia sumatora według strony.
    internal static PointF SumSignPosition(Side side, int shift = 0) => side switch
    {
        // Góra.
        Side.Top => new PointF(1F + (shift * 1.15F), -0.15F),
        // Dół.
        Side.Bottom => new PointF(1F + (shift * 1.15F), 2.15F),
        // Prawa.
        Side.Right => new PointF(2.15F, 1.3F + (shift * 1.15F)),
        // Lewa.
        _ => new PointF(-0.15F, 1.3F + (shift * 1.15F)),
    };

    /// <summary>The open edit box of a block, or null.</summary>
    // Otwarte okienko edycji bloku.
    public BlockEditBox? BlockEdit { get; private set; }

    /// <summary>Opens the edit box under the block <paramref name="blockId"/> (closing another one); false when it is not a block.</summary>
    // Otwiera okienko edycji bloku.
    public bool BeginBlockEdit(string blockId)
    {
        // To nie blok…
        if (Editor.Diagram.Elements.FirstOrDefault(element => element.Id == blockId) is not BlockElement)
        {
            // …fałsz.
            return false;
        }

        // Zamykamy poprzednie.
        CloseBlockEdit();
        // Nowe okienko.
        var box = new BlockEditBox(Editor, blockId);
        // Zatwierdzenie zamyka.
        box.Committed += (_, _) => CloseBlockEdit();
        // Anulowanie zamyka.
        box.Cancelled += (_, _) => CloseBlockEdit();
        // Motyw.
        Theme.Apply(box, _palette);
        // Zapamiętujemy.
        BlockEdit = box;
        // Dodajemy na płótno.
        Controls.Add(box);
        // Pod blokiem.
        PlaceBlockEdit();
        // Fokus w okienku.
        box.Focus();
        // Sukces.
        return true;
    }

    /// <summary>Closes the edit box without changing the diagram.</summary>
    // Zamyka okienko edycji bloku.
    public void CloseBlockEdit()
    {
        // Brak okienka…
        if (BlockEdit is not { } box)
        {
            // …koniec.
            return;
        }

        // Zapominamy.
        BlockEdit = null;
        // Czy miało fokus.
        bool hadFocus = box.ContainsFocus;
        // Usuwamy z płótna.
        Controls.Remove(box);
        // Zwalniamy.
        box.Dispose();
        // Miało fokus…
        if (hadFocus)
        {
            // …wraca na płótno.
            Focus();
        }
    }

    // Keeps the edit box under its block when the view or the diagram changes.
    private void PlaceBlockEdit()
    {
        // Brak okienka…
        if (BlockEdit is not { } box)
        {
            // …koniec.
            return;
        }

        // Blok zniknął…
        if (Editor.Diagram.Elements.FirstOrDefault(element => element.Id == box.BlockId) is not BlockElement block)
        {
            // …zamykamy…
            CloseBlockEdit();
            // …koniec.
            return;
        }

        // Granice bloku.
        GridRectangle bounds = new ElementGeometry(block).Bounds;
        // Punkt pod blokiem.
        PointF at = GridToScreen(bounds.X, bounds.Y + bounds.Height + 0.4);
        // X w granicach płótna.
        int x = Math.Clamp((int)at.X, 0, Math.Max(0, ClientSize.Width - box.Width));
        // Y w granicach płótna.
        int y = Math.Clamp((int)at.Y, 0, Math.Max(0, ClientSize.Height - box.Height));
        // Położenie okienka.
        box.Location = new Point(x, y);
    }

    /// <summary>What lies under <paramref name="point"/> (client pixels): a port, a sign of a summing junction, an element body or a wire, in that order.</summary>
    // Co jest pod punktem ekranu.
    public CanvasHit HitTest(Point point)
    {
        // Schemat.
        Diagram diagram = Editor.Diagram;
        // Skala.
        float scale = (float)View.Transform.Scale;
        // Zasięg portu.
        float portReach = Math.Max(PortRadius * scale, LogicalToDeviceUnits(6));
        // Najbliższy port.
        CanvasHit? port = null;
        // Najmniejsza odległość.
        float best = float.MaxValue;
        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …geometria…
            var geometry = new ElementGeometry(element);
            // …dla każdego portu…
            foreach (ElementPort candidate in geometry.Ports)
            {
                // …położenie portu…
                GridPoint at = geometry.PortPosition(candidate.Reference);
                // …odległość…
                float distance = Distance(point, GridToScreen(at.X, at.Y));
                // …bliżej…
                if (distance <= portReach && distance < best)
                {
                    // …zapamiętujemy.
                    (port, best) = (new CanvasHit.Port(candidate.Reference), distance);
                }
            }
        }

        // A loose end is grabbed anywhere along it, the tip included.
        float stubReach = Math.Max((HandleRadius + 0.15F) * scale, LogicalToDeviceUnits(8));
        // Dla każdego wolnego końca…
        foreach (PortStub stub in Stubs)
        {
            // …początek…
            PointF a = GridToScreen(stub.Start.X, stub.Start.Y);
            // …koniec…
            PointF b = GridToScreen(stub.End.X, stub.End.Y);
            // …odległość od odcinka…
            (float distance, _) = SegmentDistance(point, a, b);
            // …bliżej…
            if (distance <= stubReach && distance < best)
            {
                // …zapamiętujemy.
                (port, best) = (new CanvasHit.Port(stub.Port), distance);
            }
        }

        // A sign lies next to the port of its input: the nearer of the two wins.
        float signReach = Math.Max(SumSignHitRadius * scale, LogicalToDeviceUnits(6));
        // Od ostatniego elementu…
        for (int i = diagram.Elements.Length - 1; i >= 0; i--)
        {
            // …nie sumator…
            if (diagram.Elements[i] is not SumElement sum)
            {
                // …pomijamy.
                continue;
            }

            // Dla każdego wejścia…
            for (int input = 0; input < sum.Inputs.Length; input++)
            {
                // …położenie znaku…
                PointF sign = SumSignPosition(sum.Inputs[input].Side, new ElementGeometry(sum).PortShift(PortRef.In(sum.Id, input)));
                // …odległość…
                float distance = Distance(point, GridToScreen(sum.Position.X + sign.X, sum.Position.Y + sign.Y));
                // …bliżej…
                if (distance <= signReach && distance < best)
                {
                    // …zapamiętujemy.
                    (port, best) = (new CanvasHit.SumSign(sum.Id, input), distance);
                }
            }
        }

        // Trafiono port albo znak…
        if (port is not null)
        {
            // …zwracamy.
            return port;
        }

        // Later elements are drawn on top, so they are hit first.
        for (int i = diagram.Elements.Length - 1; i >= 0; i--)
        {
            // Element.
            Element element = diagram.Elements[i];
            // Węzeł…
            if (element is BranchElement)
            {
                // …środek…
                PointF center = GridToScreen(element.Position.X, element.Position.Y);
                // …blisko…
                if (Distance(point, center) <= Math.Max(BranchRadius * scale, LogicalToDeviceUnits(5)))
                {
                    // …trafiony…
                    return new CanvasHit.Element(element.Id);
                }

                // …dalej.
                continue;
            }

            // Granice.
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            // Lewy górny róg.
            PointF topLeft = GridToScreen(bounds.X, bounds.Y);
            // Punkt wewnątrz…
            if (new RectangleF(topLeft.X, topLeft.Y, bounds.Width * scale, bounds.Height * scale).Contains(point))
            {
                // …trafiony.
                return new CanvasHit.Element(element.Id);
            }
        }

        // Zasięg przewodu.
        float wireReach = Math.Max(0.4F * scale, LogicalToDeviceUnits(4));
        // Dla każdego przewodu…
        foreach (Engine.Diagrams.Wire wire in diagram.Wires)
        {
            // …brak trasy…
            if (!Routes.TryGetValue(wire.Id, out ImmutableArray<GridPoint> route))
            {
                // …pomijamy.
                continue;
            }

            // Dla każdego odcinka…
            for (int i = 1; i < route.Length; i++)
            {
                // …początek…
                PointF a = GridToScreen(route[i - 1].X, route[i - 1].Y);
                // …koniec…
                PointF b = GridToScreen(route[i].X, route[i].Y);
                // …odległość i położenie na odcinku…
                (float distance, float t) = SegmentDistance(point, a, b);
                // …blisko…
                if (distance <= wireReach)
                {
                    // Routes are axis-aligned on whole grid units, so the rounded projection stays on the wire.
                    GridPoint on = new(
                        (int)Math.Round(route[i - 1].X + ((route[i].X - route[i - 1].X) * t), MidpointRounding.AwayFromZero),
                        (int)Math.Round(route[i - 1].Y + ((route[i].Y - route[i - 1].Y) * t), MidpointRounding.AwayFromZero));
                    // …przewód z punktem.
                    return new CanvasHit.Wire(wire.Id, on);
                }
            }
        }

        // Nic.
        return new CanvasHit.None();
    }

    /// <summary>The mouse button went down at <paramref name="point"/> (also used by tests instead of real mouse messages).</summary>
    // Wciśnięcie przycisku myszy.
    internal void PointerDown(Point point, bool shift)
    {
        // Tylko do odczytu…
        if (ReadOnly)
        {
            // …nic.
            return;
        }

        // Położenie.
        _pointer = point;
        // Początek gestu.
        _gestureStart = point;
        // Narzędzie inne niż zaznaczanie…
        if (Editor.Tool != EditorTool.Select)
        {
            // …wstawiamy element…
            PlaceAt(point);
            // …koniec.
            return;
        }

        // Według trafienia…
        switch (HitTest(point))
        {
            // …port…
            case CanvasHit.Port port:
                // …zaczynamy łączenie…
                if (Editor.BeginConnection(port.Reference, out _))
                {
                    // …gest łączenia…
                    _gesture = Gesture.Connecting;
                    // …dozwolone porty…
                    _validPorts = ValidTargets(branch: null);
                    // …bez celu.
                    _drop = DropTarget.None;
                }

                // Koniec.
                break;
            // Znak sumatora…
            case CanvasHit.SumSign sign:
                // …zmieniamy znak…
                Editor.ToggleSumInputSign(sign.ElementId, sign.InputIndex);
                // …koniec.
                break;
            // Element…
            case CanvasHit.Element element:
                // …z Shift…
                if (shift)
                {
                    // …dodajemy do zaznaczenia…
                    Editor.SelectElement(element.ElementId, additive: true);
                }
                // …niezaznaczony…
                else if (!Editor.Selection.Contains(element.ElementId))
                {
                    // …zaznaczamy tylko jego.
                    Editor.SelectElement(element.ElementId);
                }

                // Gest przesuwania.
                _gesture = Gesture.Moving;
                // Punkt siatki.
                _lastMoveGrid = ScreenToGrid(point);
                // Nowe przesunięcie.
                _moveCount++;
                // Początek.
                _moveStartGrid = _lastMoveGrid;
                // Schemat na początku.
                _moveStartDiagram = Editor.Diagram;
                // Zaznaczenie na początku.
                _moveSelection = [.. Editor.Selection];
                // Nic jeszcze nie przesunięto.
                _moveApplied = default;
                // Koniec.
                break;
            // Przewód…
            case CanvasHit.Wire wire:
                // …zaznaczamy…
                Editor.SelectWire(wire.WireId, wire.PointOnWire, additive: shift);
                // …gest rozgałęzienia…
                _gesture = Gesture.Branching;
                // …przewód…
                _branchWireId = wire.WireId;
                // …punkt…
                _branchPoint = wire.PointOnWire;
                // …dozwolone porty…
                _validPorts = ValidTargets(branch: (wire.WireId, wire.PointOnWire));
                // …bez celu…
                _drop = DropTarget.None;
                // …koniec.
                break;
            // Puste miejsce…
            default:
                // …ramka zaznaczenia…
                _gesture = Gesture.Frame;
                // …koniec.
                break;
        }

        // Odświeżamy.
        Invalidate();
    }

    /// <summary>The mouse moved to <paramref name="point"/> with the button held (or not, for the ghost and the cursor).</summary>
    // Ruch myszy.
    internal void PointerMove(Point point)
    {
        // Położenie.
        _pointer = point;
        // Według gestu…
        switch (_gesture)
        {
            // …przesuwanie…
            case Gesture.Moving:
                // …punkt siatki…
                GridPoint grid = ScreenToGrid(point);
                // …zmienił się…
                if (grid != _lastMoveGrid && _moveStartDiagram is Diagram startDiagram)
                {
                    // …przesunięcie od początku…
                    GridPoint raw = new(grid.X - _moveStartGrid.X, grid.Y - _moveStartGrid.Y);
                    // …przyciąganie do wyrównania (Alt je wyłącza)…
                    AlignmentResult alignment = (ModifierKeys & Keys.Alt) != 0
                        ? AlignmentResult.None
                        : AlignmentGuides.Find(startDiagram, _moveSelection, raw);
                    // …cel z poprawką wyrównania…
                    GridPoint target = new(raw.X + alignment.Adjustment.X, raw.Y + alignment.Adjustment.Y);
                    // …przesuwamy o różnicę (jedna zmiana w historii)…
                    Editor.MoveSelectionBy(new GridPoint(target.X - _moveApplied.X, target.Y - _moveApplied.Y), mergeKey: $"canvas-move-{_moveCount}");
                    // …zapamiętujemy zastosowane…
                    _moveApplied = target;
                    // …linie wyrównania…
                    _alignmentGuides = alignment.Guides;
                    // …ostatni punkt…
                    _lastMoveGrid = grid;
                    // …odświeżamy.
                    Invalidate();
                }

                // Koniec.
                break;
            // Bez gestu…
            case Gesture.Idle:
                // …podgląd wstawianego elementu…
                PreviewAt(point);
                // …co jest pod myszą…
                CanvasHit hit = HitTest(point);
                // …kursor…
                Cursor = CursorFor(hit);
                // …port pod myszą…
                SetHoverPort((hit as CanvasHit.Port)?.Reference);
                // …koniec.
                break;
            // Prowadzenie przewodu…
            case Gesture.Connecting or Gesture.Branching:
                // …cel upuszczenia…
                _drop = DropTargetAt(point);
                // …kursor: dłoń nad celem, krzyżyk poza nim…
                Cursor = _drop.Port is not null || _drop.WireId is not null ? Cursors.Hand : Cursors.Cross;
                // …odświeżamy…
                Invalidate();
                // …koniec.
                break;
            // Inne (ramka)…
            default:
                // …odświeżamy…
                Invalidate();
                // …koniec.
                break;
        }
    }

    /// <summary>The mouse button was released at <paramref name="point"/>.</summary>
    // Zwolnienie przycisku myszy.
    internal void PointerUp(Point point)
    {
        // Położenie.
        _pointer = point;
        // Kończony gest.
        Gesture gesture = _gesture;
        // Bez gestu.
        _gesture = Gesture.Idle;
        // Koniec przesuwania…
        if (gesture == Gesture.Moving)
        {
            // …zapominamy schemat…
            _moveStartDiagram = null;
            // …bez linii wyrównania…
            _alignmentGuides = [];
            // …odświeżamy.
            Invalidate();
        }

        // Według gestu…
        switch (gesture)
        {
            // …łączenie…
            case Gesture.Connecting:
                // …cel…
                DropTarget target = DropTargetAt(point);
                // …port…
                if (target.Port is PortRef port)
                {
                    // …kończymy połączenie…
                    Editor.CompleteConnection(port, out _);
                }
                // …wolne wejście upuszczone na przewód…
                else if (target.WireId is string wire && Editor.ConnectionStart is PortRef loose)
                {
                    // A loose input dropped on a wire: a node appears there and feeds the input.
                    Editor.ConnectFromWireBranch(wire, target.WirePoint, loose, out _);
                }

                // …kończymy tryb łączenia…
                Editor.CancelConnection();
                // …koniec.
                break;
            // Rozgałęzienie…
            case Gesture.Branching:
                // …upuszczone na port…
                if (_branchWireId is string wireId && DropTargetAt(point).Port is PortRef branchTarget)
                {
                    // …nowe rozgałęzienie…
                    Editor.ConnectFromWireBranch(wireId, _branchPoint, branchTarget, out _);
                }

                // …zapominamy przewód…
                _branchWireId = null;
                // …koniec.
                break;
            // Ramka…
            case Gesture.Frame:
                // …prostokąt…
                Rectangle frame = Normalized(_gestureStart, point);
                // …bardzo mały (zwykły klik)…
                if (frame.Width < 3 && frame.Height < 3)
                {
                    // …czyścimy zaznaczenie…
                    Editor.SetSelection([]);
                }
                // …inaczej…
                else
                {
                    // …lewy górny róg w siatce…
                    GridPoint a = ScreenToGrid(frame.Location);
                    // …prawy dolny…
                    GridPoint b = ScreenToGrid(new Point(frame.Right, frame.Bottom));
                    // …zaznaczamy elementy w środku.
                    Editor.SelectInRectangle(new GridRectangle(a.X, a.Y, b.X - a.X, b.Y - a.Y));
                }

                // Koniec.
                break;
        }

        // Bez celu.
        _drop = DropTarget.None;
        // Bez dozwolonych portów.
        _validPorts = new HashSet<PortRef>();
        // Odświeżamy.
        Invalidate();
    }

    // The input ports that can take the wire being pulled: from the pulled port (Connecting) or from a point of a wire (Branching).
    private HashSet<PortRef> ValidTargets((string WireId, GridPoint Point)? branch) => branch is not (string WireId, GridPoint Point) wireBranch
        ? [.. Editor.Diagram.Elements.SelectMany(element => element.Ports()).Select(port => port.Reference).Where(port => Editor.CanCompleteConnection(port, out _))]
        : [.. Editor.Diagram.Elements.SelectMany(element => element.Ports()).Select(port => port.Reference)
            .Where(port => port.Direction == PortDirection.Input && Editor.CanConnectFromWireBranch(wireBranch.WireId, wireBranch.Point, port))];

    // Położenie portu w siatce.
    private GridPoint PortGrid(PortRef port) => new ElementGeometry(Editor.Diagram.Elements.First(element => element.Id == port.ElementId)).PortPosition(port);

    // Where the wire would end if the mouse was released at point: on the nearest port that accepts it (also when the mouse is on
    // the element and not exactly on the port), or, for a loose input, on a wire.
    private DropTarget DropTargetAt(Point point)
    {
        // Skala.
        float scale = (float)View.Transform.Scale;
        // Zasięg.
        float reach = Math.Max((HandleRadius + 0.6F) * scale, LogicalToDeviceUnits(10));
        // Najlepszy port.
        PortRef? best = null;
        // Najmniejsza odległość.
        float bestDistance = float.MaxValue;
        // Dla każdego dozwolonego portu…
        foreach (PortRef port in _validPorts)
        {
            // …położenie…
            GridPoint at = PortGrid(port);
            // …odległość…
            float distance = Distance(point, GridToScreen(at.X, at.Y));
            // …wolny koniec tego portu…
            PortStub? stub = Stubs.Where(candidate => candidate.Port == port).Select(candidate => (PortStub?)candidate).FirstOrDefault();
            // …jest…
            if (stub is PortStub loose)
            {
                // …liczymy też odległość od niego…
                distance = Math.Min(distance, SegmentDistance(point, GridToScreen(loose.Start.X, loose.Start.Y), GridToScreen(loose.End.X, loose.End.Y)).Distance);
            }

            // …bliżej…
            if (distance <= reach && distance < bestDistance)
            {
                // …zapamiętujemy.
                (best, bestDistance) = (port, distance);
            }
        }

        // Co jest pod myszą.
        CanvasHit hit = HitTest(point);
        // Brak portu, a mysz na elemencie…
        if (best is null && hit is CanvasHit.Element body)
        {
            // Dropped on an element: the nearest of its ports that accepts the wire.
            best = _validPorts.Where(port => port.ElementId == body.ElementId)
                .OrderBy(port => { GridPoint at = PortGrid(port); return Distance(point, GridToScreen(at.X, at.Y)); })
                .Select(port => (PortRef?)port)
                .FirstOrDefault();
        }

        // Znaleziono port…
        if (best is PortRef found)
        {
            // …cel: port.
            return new DropTarget(found, null, default);
        }

        // Wolne wejście nad przewodem…
        if (Editor.ConnectionStart is { Direction: PortDirection.Input } start
            && hit is CanvasHit.Wire onWire && Editor.CanConnectFromWireBranch(onWire.WireId, onWire.PointOnWire, start))
        {
            // …cel: przewód.
            return new DropTarget(null, onWire.WireId, onWire.PointOnWire);
        }

        // Brak celu.
        return DropTarget.None;
    }

    // Ustawia port pod myszą.
    private void SetHoverPort(PortRef? port)
    {
        // Zmiana…
        if (port != _hoverPort)
        {
            // …zapamiętujemy…
            _hoverPort = port;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The cursor for what lies under the mouse and the current tool.</summary>
    // Kursor według narzędzia i trafienia.
    internal Cursor CursorFor(CanvasHit hit) => Editor.Tool switch
    {
        // Przesuwanie widoku: dłoń.
        EditorTool.Pan => Cursors.Hand,
        // Zaznaczanie…
        EditorTool.Select => hit switch
        {
            // …port albo przewód: krzyżyk…
            CanvasHit.Port or CanvasHit.Wire => Cursors.Cross,
            // …znak: dłoń…
            CanvasHit.SumSign => Cursors.Hand,
            // …element: strzałki…
            CanvasHit.Element => Cursors.SizeAll,
            // …inne: zwykły.
            _ => Cursors.Default,
        },
        // Wstawianie: krzyżyk.
        _ => Cursors.Cross,
    };

    // Prostokąt z dwóch rogów.
    private static Rectangle Normalized(Point a, Point b) =>
        Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    // Odległość dwóch punktów.
    private static float Distance(PointF a, PointF b) => MathF.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    // Distance from p to the segment a–b and the position of the nearest point along it (0 at a, 1 at b).
    private static (float Distance, float T) SegmentDistance(PointF p, PointF a, PointF b)
    {
        // Wektor odcinka: x.
        float dx = b.X - a.X;
        // Wektor odcinka: y.
        float dy = b.Y - a.Y;
        // Kwadrat długości.
        float lengthSquared = (dx * dx) + (dy * dy);
        // Rzut punktu na odcinek (0–1).
        float t = lengthSquared < 0.0001F ? 0 : Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / lengthSquared, 0, 1);
        // Odległość od najbliższego punktu i jego położenie.
        return (Distance(p, new PointF(a.X + (t * dx), a.Y + (t * dy))), t);
    }

    /// <summary>The data format of a palette tool dragged onto the canvas.</summary>
    // Format danych przeciąganego narzędzia.
    public const string ToolDataFormat = "BlokLab.EditorTool";

    // The website shows the element being placed at 45 % opacity.
    private const int GhostAlpha = 115;

    /// <summary>A canvas showing the diagram of <paramref name="editor"/>.</summary>
    // Konstruktor: płótno edytora.
    public DiagramCanvas(EditorState editor)
    {
        // Edytor nie może być null.
        Editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        // Fokus klawiszem Tab.
        TabStop = true;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.EditorCanvasLabel;
        // Rola: grafika.
        AccessibleRole = AccessibleRole.Graphic;
        // Nasłuchujemy zmian schematu.
        Editor.Changed += OnEditorChanged;
        // Przeciąganie, gdy dostępne.
        AllowDrop = DropSupport.Available;
    }

    // Tylko do odczytu.
    private bool _readOnly;
    // Siła wyróżnienia (0–1).
    private float _highlightStrength = 1F;

    /// <summary>
    /// A picture only, as the thumbnail of a solution step: no grid, ports or loose ends, the mouse and the keyboard
    /// change nothing and the diagram is fitted again whenever the size changes.
    /// </summary>
    // Atrybut: domyślnie fałsz.
    [System.ComponentModel.DefaultValue(false)]
    public bool ReadOnly
    {
        // Odczyt.
        get => _readOnly;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _readOnly = value;
            // …bez fokusu przy odczycie…
            TabStop = !value;
            // …przeciąganie tylko przy edycji…
            AllowDrop = !value && DropSupport.Available;
            // …dopasowujemy widok…
            FitToView();
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Marks that stay on the picture (the new and changed elements of a step), before those of the editor.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<DiagramHighlight> FixedHighlights { get; set; } = [];


    /// <summary>How strongly the marks of <see cref="FixedHighlights"/> show, 0 (the normal colours) to 1 (the full marks); a step player fades them in.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public float HighlightStrength
    {
        // Odczyt.
        get => _highlightStrength;
        // Zapis…
        set
        {
            // …w granicach 0–1…
            _highlightStrength = Math.Clamp(value, 0F, 1F);
            // …odświeżamy.
            Invalidate();
        }
    }

    // The colour of a mark at the current strength: between the colour the element has without it and the full mark.
    private Color Faded(Color mark, Color rest)
    {
        // Siła.
        float t = _highlightStrength;
        // Pełna: kolor znaku; inaczej mieszanka składowych.
        return t >= 1F ? mark : Color.FromArgb(
            (int)Math.Round(rest.A + ((mark.A - rest.A) * t)),
            (int)Math.Round(rest.R + ((mark.R - rest.R) * t)),
            (int)Math.Round(rest.G + ((mark.G - rest.G) * t)),
            (int)Math.Round(rest.B + ((mark.B - rest.B) * t)));
    }

    /// <summary>The height a thumbnail needs for <paramref name="width"/> pixels: the shape of the diagram, within limits.</summary>
    // Wysokość miniatury dla szerokości.
    public int ThumbnailHeight(int width)
    {
        // Granice schematu.
        GridRectangle bounds = DiagramBounds.GetBounds(Editor.Diagram);
        // Proporcje.
        double shape = (bounds.Height + 2d) / Math.Max(1, bounds.Width + 2);
        // Wysokość w granicach.
        return Math.Clamp((int)Math.Ceiling(width * shape), LogicalToDeviceUnits(90), LogicalToDeviceUnits(260));
    }

    /// <inheritdoc/>
    // Preferowany rozmiar: miniatura albo zwykły.
    public override Size GetPreferredSize(Size proposedSize) =>
        ReadOnly && proposedSize.Width > 0
            ? new Size(proposedSize.Width, ThumbnailHeight(proposedSize.Width))
            : base.GetPreferredSize(proposedSize);

    /// <summary>The element that would be placed where the cursor is (the ghost), or null.</summary>
    // Podgląd wstawianego elementu.
    public Element? Preview => _previewPosition is GridPoint position ? Editor.CreatePreviewElement(position) : null;

    /// <summary>Shows the ghost of the current placement tool at the grid point under <paramref name="point"/>; null hides it.</summary>
    // Ustawia podgląd w punkcie.
    public void PreviewAt(Point? point)
    {
        // Uporządkowane położenie, gdy narzędzie coś wstawia.
        GridPoint? position = point is Point p && Editor.CreatePreviewElement(default) is not null ? Editor.TidyPosition(ScreenToGrid(p)) : null;
        // Zmiana…
        if (position != _previewPosition)
        {
            // …zapamiętujemy…
            _previewPosition = position;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Places an element of the current placement tool at the grid point under <paramref name="point"/>; null when the tool places nothing.</summary>
    // Wstawia element w punkcie.
    public Element? PlaceAt(Point point)
    {
        // Narzędzie nic nie wstawia…
        if (Editor.CreatePreviewElement(default) is null)
        {
            // …null.
            return null;
        }

        // The element lands tidy (centred, in line with its neighbours, not on top of another) and is selected; the tool goes back
        // to selecting, so that the loose ends of the new element can be grabbed at once (Shift keeps the tool for several elements).
        Element placed = Editor.PlaceElement(Editor.TidyPosition(ScreenToGrid(point)));
        // Bez podglądu.
        _previewPosition = null;
        // Zaznaczamy nowy element.
        Editor.SelectElement(placed.Id);
        // Bez Shift…
        if ((ModifierKeys & Keys.Shift) == 0)
        {
            // …wracamy do zaznaczania.
            Editor.SetTool(EditorTool.Select);
        }

        // Wstawiony element.
        return placed;
    }

    /// <summary>Drops <paramref name="tool"/> from the palette at <paramref name="point"/>: chooses the tool and places its element.</summary>
    // Wstawia element przeciągnięty z palety.
    public Element? DropTool(EditorTool tool, Point point)
    {
        // Narzędzie.
        Editor.SetTool(tool);
        // Wstawiamy.
        return PlaceAt(point);
    }

    // Narzędzie z przeciąganych danych.
    private static EditorTool? ToolOf(IDataObject? data) =>
        data?.GetData(ToolDataFormat) is string name && Enum.TryParse(name, out EditorTool tool) ? tool : null;

    // Wejście przeciągania.
    protected override void OnDragEnter(DragEventArgs drgevent)
    {
        // Metoda bazowa.
        base.OnDragEnter(drgevent);
        // Jak ruch.
        OnDragOver(drgevent);
    }

    // Ruch przeciągania.
    protected override void OnDragOver(DragEventArgs drgevent)
    {
        // Metoda bazowa.
        base.OnDragOver(drgevent);
        // Przeciągane narzędzie…
        if (ToolOf(drgevent.Data) is EditorTool tool)
        {
            // …kopiowanie…
            drgevent.Effect = DragDropEffects.Copy;
            // …inne narzędzie…
            if (Editor.Tool != tool)
            {
                // …ustawiamy…
                Editor.SetTool(tool);
            }

            // …podgląd.
            PreviewAt(PointToClient(new Point(drgevent.X, drgevent.Y)));
        }
        // Inne dane…
        else
        {
            // …nic.
            drgevent.Effect = DragDropEffects.None;
        }
    }

    // Upuszczenie.
    protected override void OnDragDrop(DragEventArgs drgevent)
    {
        // Metoda bazowa.
        base.OnDragDrop(drgevent);
        // Przeciągane narzędzie…
        if (ToolOf(drgevent.Data) is EditorTool tool)
        {
            // …wstawiamy…
            DropTool(tool, PointToClient(new Point(drgevent.X, drgevent.Y)));
            // …fokus.
            Focus();
        }
    }

    // Wyjście przeciągania.
    protected override void OnDragLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnDragLeave(e);
        // Bez podglądu.
        PreviewAt(null);
    }

    // Wyjście myszy.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Bez podglądu.
        PreviewAt(null);
    }

    /// <summary>The editor whose diagram is drawn.</summary>
    // Stan edytora.
    public EditorState Editor { get; }

    /// <summary>The zoom and pan of the view (shared logic with the website).</summary>
    // Stan widoku (skala, przesunięcie).
    public CanvasViewState View { get; } = new();

    /// <summary>The largest scale when fitting, in pixels per grid unit at the current DPI.</summary>
    // Największa skala dopasowania (zależna od DPI).
    public float MaximumFitScale => DefaultScale * DeviceDpi / 96F;

    /// <summary>The smallest scale the editor fits a diagram to (60% of <see cref="MaximumFitScale"/>): a larger diagram is moved, not shrunk.</summary>
    // Najmniejsza skala dopasowania.
    public float MinimumFitScale => MaximumFitScale * MinimumFitShare;

    /// <summary>The colours in use.</summary>
    // Paleta kolorów.
    public ThemePalette Palette => _palette;

    /// <summary>Fits the whole diagram into the canvas (as „Dopasuj” on the website); a small one is centred at the default scale.</summary>
    // Dopasowuje widok do schematu.
    public void FitToView()
    {
        // Płótno za małe…
        if (ClientSize.Width <= 30 || ClientSize.Height <= 30)
        {
            // …koniec.
            return;
        }

        // The editor never shrinks a diagram below the readable minimum (a picture shows it whole).
        View.Fit(Editor.Diagram, ClientSize.Width, ClientSize.Height, padding: Math.Min(24, (Math.Min(ClientSize.Width, ClientSize.Height) / 2) - 1), maximumScale: MaximumFitScale, minimumScale: ReadOnly ? 0 : MinimumFitScale);
        // Dopasowano.
        _fitted = true;
        // Okienko pod blokiem.
        PlaceBlockEdit();
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>Screen position (client pixels) of a grid point.</summary>
    // Siatka → ekran.
    public PointF GridToScreen(double x, double y) =>
        new((float)((x * View.Transform.Scale) + View.Transform.OffsetX), (float)((y * View.Transform.Scale) + View.Transform.OffsetY));

    /// <summary>The grid point nearest to a screen position (client pixels).</summary>
    // Ekran → siatka.
    public GridPoint ScreenToGrid(Point point) => View.ToGridPoint(point.X, point.Y);

    /// <summary>Zooms by a mouse-wheel turn (<paramref name="wheelDelta"/> as in <see cref="MouseEventArgs.Delta"/>) around <paramref name="anchor"/>.</summary>
    // Powiększenie kółkiem myszy.
    public void ZoomAt(int wheelDelta, Point anchor)
    {
        // The website gets about 100 per notch, wheel down positive; Windows gives 120 per notch, wheel up positive.
        View.ZoomAt(-wheelDelta * 100d / SystemInformation.MouseWheelScrollDelta, anchor.X, anchor.Y);
        // Okienko pod blokiem.
        PlaceBlockEdit();
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>Moves the view by a screen distance.</summary>
    // Przesuwa widok.
    public void PanBy(int dx, int dy)
    {
        // Przesunięcie.
        View.PanBy(dx, dy);
        // Okienko pod blokiem.
        PlaceBlockEdit();
        // Odświeżamy.
        Invalidate();
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Tło.
        BackColor = palette.Surface;
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>The routes of every wire of the current diagram (computed once per diagram).</summary>
    // Trasy przewodów (liczone na nowo po zmianie schematu).
    internal ImmutableDictionary<string, ImmutableArray<GridPoint>> Routes
    {
        // Odczyt…
        get
        {
            // …schemat się zmienił…
            if (!ReferenceEquals(_routedDiagram, Editor.Diagram))
            {
                // …prowadzimy przewody…
                _routes = WireRouter.RouteAll(Editor.Diagram);
                // …zapamiętujemy schemat.
                _routedDiagram = Editor.Diagram;
            }

            // Trasy.
            return _routes;
        }
    }

    /// <summary>The formula shown in a block: its value, or its name when it has none or the value cannot be read (as on the website).</summary>
    // Wzór bloku (z pamięci podręcznej).
    internal MathNode BlockFormula(BlockElement block)
    {
        // Tekst: wartość albo nazwa.
        string expression = block.Value ?? block.Name;
        // Brak w pamięci…
        if (!_formulas.TryGetValue(expression, out MathNode? node))
        {
            // …parsujemy…
            ParseResult parsed = ExprParser.Parse(expression);
            // …błąd…
            if (!parsed.IsSuccess)
            {
                // …wtedy sama nazwa.
                parsed = ExprParser.Parse(block.Name);
            }

            // Wzór albo zwykły tekst.
            node = parsed.IsSuccess ? DisplayBuilder.FromExpr(parsed.Value!) : new MathNode.Text(block.Name);
            // Zapamiętujemy.
            _formulas[expression] = node;
        }

        // Wzór.
        return node;
    }

    // Reakcja na zmianę schematu.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // The first drawing, and a diagram that has just become empty („Nowy schemat”), are fitted; edits keep the view.
        bool empty = Editor.Diagram.Elements.IsEmpty;
        // Pierwszy rysunek albo schemat właśnie opróżniony…
        if (!_fitted || (empty && !_wasEmpty))
        {
            // …dopasowujemy…
            _fitted = false;
            // …widok.
            FitToView();
        }

        // Zapamiętujemy pustość.
        _wasEmpty = empty;
        // Okienko pod blokiem.
        PlaceBlockEdit();
        // Odświeżamy.
        Invalidate();
    }

    // Zmiana rozmiaru.
    protected override void OnSizeChanged(EventArgs e)
    {
        // Metoda bazowa.
        base.OnSizeChanged(e);
        // Jeszcze nie dopasowano albo miniatura…
        if (!_fitted || ReadOnly)
        {
            // …dopasowujemy.
            FitToView();
        }
    }

    // Zmiana DPI.
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        // Metoda bazowa.
        base.OnDpiChangedAfterParent(e);
        // Trzeba dopasować na nowo.
        _fitted = false;
        // Dopasowujemy.
        FitToView();
    }

    // Kółko myszy.
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseWheel(e);
        // Przy edycji powiększamy.
        if (!ReadOnly)
        {
            // Over a thumbnail the wheel scrolls the solution instead.
            ZoomAt(e.Delta, e.Location);
        }
    }

    // Wciśnięcie przycisku myszy.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseDown(e);
        // Tylko do odczytu…
        if (ReadOnly)
        {
            // …nic.
            return;
        }

        // Zatwierdzamy otwarte okienko edycji.
        CommitOrCloseBlockEdit();
        // Fokus na płótnie.
        Focus();
        // Środkowy przycisk albo lewy ze spacją lub narzędziem przesuwania…
        if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && (_spaceDown || Editor.Tool == EditorTool.Pan)))
        {
            // …początek przesuwania widoku…
            _panFrom = e.Location;
            // …kursor.
            Cursor = Cursors.SizeAll;
        }
        // Lewy przycisk…
        else if (e.Button == MouseButtons.Left)
        {
            // …zwykły gest.
            PointerDown(e.Location, (ModifierKeys & Keys.Shift) != 0);
        }
    }

    // Podwójny klik.
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseDoubleClick(e);
        // Lewym przyciskiem…
        if (e.Button == MouseButtons.Left)
        {
            // …edycja bloku.
            DoubleClickAt(e.Location);
        }
    }

    /// <summary>A double click at <paramref name="point"/>: opens the edit box of the block there (tests call it directly).</summary>
    // Podwójny klik na bloku otwiera jego edycję.
    internal bool DoubleClickAt(Point point) =>
        !ReadOnly && Editor.Tool == EditorTool.Select && HitTest(point) is CanvasHit.Element element && BeginBlockEdit(element.ElementId);

    // A click on the canvas commits the open edit box (as leaving the field on the website); a wrong text is dropped.
    private void CommitOrCloseBlockEdit()
    {
        // Okienko otwarte, a tekst błędny…
        if (BlockEdit is { } box && !box.Commit())
        {
            // …zamykamy bez zmian.
            CloseBlockEdit();
        }
    }

    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseMove(e);
        // Tylko do odczytu…
        if (ReadOnly)
        {
            // …nic.
            return;
        }

        // Przesuwanie widoku…
        if (_panFrom is { } from)
        {
            // …o różnicę…
            PanBy(e.X - from.X, e.Y - from.Y);
            // …nowy punkt.
            _panFrom = e.Location;
        }
        // Inaczej…
        else
        {
            // …zwykły gest.
            PointerMove(e.Location);
        }
    }

    // Zwolnienie przycisku myszy.
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseUp(e);
        // Koniec przesuwania widoku…
        if (_panFrom is not null)
        {
            // …zapominamy…
            _panFrom = null;
            // …zwykły kursor.
            Cursor = Cursors.Default;
        }
        // Lewy przycisk…
        else if (e.Button == MouseButtons.Left)
        {
            // …koniec gestu.
            PointerUp(e.Location);
        }
        // Prawy przycisk…
        else if (e.Button == MouseButtons.Right)
        {
            // …menu podręczne.
            ShowContextMenu(e.Location);
        }
    }

    /// <summary>The commands of the menu of the right mouse button for the block under <paramref name="point"/> (null when there is none): flip and the three sizes.</summary>
    // Menu podręczne bloku pod punktem.
    internal ContextMenuStrip? BuildContextMenu(Point point)
    {
        // Nie zaznaczanie albo nie blok…
        if (Editor.Tool != EditorTool.Select || HitTest(point) is not CanvasHit.Element hit
            || Editor.Diagram.Elements.FirstOrDefault(element => element.Id == hit.ElementId) is not BlockElement block)
        {
            // …brak menu.
            return null;
        }

        // Blok niezaznaczony…
        if (!Editor.Selection.Contains(block.Id))
        {
            // …zaznaczamy go.
            Editor.SelectElement(block.Id);
        }

        // Rozmiary zaznaczonych bloków.
        BlockSize[] current = [.. Editor.Diagram.Elements.OfType<BlockElement>().Where(candidate => Editor.Selection.Contains(candidate.Id)).Select(candidate => candidate.Size).Distinct()];
        // Menu.
        var menu = new ContextMenuStrip();
        // Pozycja „Odwróć”.
        menu.Items.Add(new ToolStripMenuItem(Ui.EditorContextFlip, null, (_, _) => Editor.FlipSelectedElements()) { Name = "flip" });
        // Dla każdego rozmiaru…
        foreach ((BlockSize size, string text) in new[] { (BlockSize.Small, Ui.EditorContextSizeSmall), (BlockSize.Normal, Ui.EditorContextSizeNormal), (BlockSize.Large, Ui.EditorContextSizeLarge) })
        {
            // …pozycja (zaznaczona przy bieżącym rozmiarze).
            menu.Items.Add(new ToolStripMenuItem(text, null, (_, _) => Editor.SetSelectedBlockSize(size))
            {
                Name = $"size-{size}",
                Checked = current.Length == 1 && current[0] == size,
            });
        }

        // Menu.
        return menu;
    }

    // Pokazuje menu podręczne.
    private void ShowContextMenu(Point point)
    {
        // Menu.
        ContextMenuStrip? menu = BuildContextMenu(point);
        // Brak…
        if (menu is null)
        {
            // …koniec.
            return;
        }

        // Zwalniamy po zamknięciu.
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        // Pokazujemy w punkcie.
        menu.Show(this, point);
    }

    /// <summary>Handles a key (with modifiers, e.g. <c>Keys.Control | Keys.C</c>) as if it was pressed on the canvas (tests).</summary>
    // Wciśnięcie klawisza (do testów).
    internal void PressKey(Keys key) => OnKeyDown(new KeyEventArgs(key));

    /// <summary>Raised with a Polish message when a key could not do its job (e.g. an empty clipboard).</summary>
    // Zdarzenie: komunikat dla użytkownika.
    public event EventHandler<string>? Notice;

    /// <summary>Raised with a picture when Ctrl+V finds a picture on the clipboard instead of text (a screenshot of a task); the receiver owns it.</summary>
    // Zdarzenie: wklejono obraz.
    public event EventHandler<Bitmap>? ImagePasted;

    /// <summary>Reads a picture from the clipboard (null when there is none); tests replace the Windows clipboard.</summary>
    // Atrybut: projektant tego nie zapisuje (odczyt obrazu ze schowka).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<Bitmap?> ReadImage { get; set; } = BlokLab.WinForms.Controls.WindowsClipboard.GetImage;

    /// <summary>Copies text to the clipboard (true when copied); tests replace the Windows clipboard.</summary>
    // Atrybut: projektant tego nie zapisuje (zapis tekstu do schowka).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<string, bool> CopyText { get; set; } = BlokLab.WinForms.Controls.WindowsClipboard.SetText;

    /// <summary>Reads text from the clipboard (null when empty); tests replace the Windows clipboard.</summary>
    // Atrybut: projektant tego nie zapisuje (odczyt tekstu ze schowka).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<string?> ReadText { get; set; } = BlokLab.WinForms.Controls.WindowsClipboard.GetText;

    // Arrows, Tab, Enter and Escape belong to the canvas (they would otherwise move the focus or press a button).
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Tab or Keys.Enter or Keys.Escape
        || base.IsInputKey(keyData);

    // The keys of the website's canvas (DiagramCanvas.razor, KeyDown); listed in the shortcut help by MainForm.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // Obsługujemy klawisz.
        e.Handled = HandleKey(e.KeyCode, e.Control, e.Shift, e.Alt);
        // Obsłużono…
        if (e.Handled)
        {
            // …bez znaku…
            e.SuppressKeyPress = true;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Obsługa klawisza.
    private bool HandleKey(Keys key, bool control, bool shift, bool alt)
    {
        // Spacja…
        if (key == Keys.Space)
        {
            // …przesuwanie widoku…
            _spaceDown = true;
            // …obsłużono.
            return true;
        }

        // Z Ctrl…
        if (control)
        {
            // …według klawisza…
            switch (key)
            {
                // …C: kopiuj…
                case Keys.C:
                    // …nie udało się zapisać…
                    if (Editor.CopySelection() is string script && !CopyText(script))
                    {
                        // …komunikat…
                        Notice?.Invoke(this, Ui.ClipboardWriteErrorWindows);
                    }

                    // …obsłużono.
                    return true;
                // V: wklej…
                case Keys.V:
                    // …w schowku obraz…
                    if (ReadText() is null && ImagePasted is not null && ReadImage() is { } pasted)
                    {
                        // …zdarzenie…
                        ImagePasted(this, pasted);
                        // …obsłużono.
                        return true;
                    }

                    // Tekst ze schowka.
                    string? text = ReadText();
                    // Pusty…
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        // …komunikat…
                        Notice?.Invoke(this, Ui.ClipboardEmptyWindows);
                    }
                    // …nie udało się wkleić…
                    else if (!Editor.PasteSelection(text, out string? pasteError))
                    {
                        // …komunikat.
                        Notice?.Invoke(this, pasteError ?? Ui.ClipboardEmptyWindows);
                    }

                    // Obsłużono.
                    return true;
                // D: duplikuj…
                case Keys.D:
                    // …nie udało się…
                    if (!Editor.DuplicateSelection(out string? duplicateError) && duplicateError is not null)
                    {
                        // …komunikat…
                        Notice?.Invoke(this, duplicateError);
                    }

                    // …obsłużono.
                    return true;
                // I: odwróć…
                case Keys.I:
                    // …odwracamy…
                    Editor.FlipSelectedElements();
                    // …obsłużono.
                    return true;
                // 0: dopasuj widok…
                case Keys.D0 or Keys.NumPad0:
                    // …dopasowujemy…
                    FitToView();
                    // …obsłużono.
                    return true;
                // Plus: powiększ…
                case Keys.Oemplus or Keys.Add:
                    // …w środku płótna…
                    ZoomAt(SystemInformation.MouseWheelScrollDelta, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
                    // …obsłużono.
                    return true;
                // Minus: pomniejsz…
                case Keys.OemMinus or Keys.Subtract:
                    // …w środku płótna…
                    ZoomAt(-SystemInformation.MouseWheelScrollDelta, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
                    // …obsłużono.
                    return true;
                // Inne…
                default:
                    // …nie.
                    return false;
            }
        }

        // Z Alt…
        if (alt)
        {
            // …nie obsługujemy.
            return false;
        }

        // Krok strzałek: 5 z Shift, inaczej 1.
        int step = shift ? 5 : 1;
        // Przesunięcie według strzałki.
        GridPoint? delta = key switch
        {
            // W lewo.
            Keys.Left => new GridPoint(-step, 0),
            // W prawo.
            Keys.Right => new GridPoint(step, 0),
            // W górę.
            Keys.Up => new GridPoint(0, -step),
            // W dół.
            Keys.Down => new GridPoint(0, step),
            // Inne: brak.
            _ => null,
        };
        // Strzałka…
        if (delta is GridPoint move)
        {
            // …przesuwamy zaznaczenie…
            Editor.MoveSelectionBy(move);
            // …obsłużono.
            return true;
        }

        // Szybkie narzędzia.
        EditorTool? quick = key switch
        {
            // U: wejście.
            Keys.U => EditorTool.AddInput,
            // G: blok.
            Keys.G => EditorTool.AddBlock,
            // S: sumator.
            Keys.S => EditorTool.AddSum,
            // Y: wyjście.
            Keys.Y => EditorTool.AddOutput,
            // Inne: brak.
            _ => null,
        };
        // Szybkie narzędzie…
        if (quick is EditorTool tool)
        {
            // …przy myszy albo w środku…
            GridPoint at = ScreenToGrid(_pointer ?? new Point(ClientSize.Width / 2, ClientSize.Height / 2));
            // …nie udało się dodać…
            if (!Editor.AddQuickChainElement(tool, at, out string? error))
            {
                // …komunikat…
                Notice?.Invoke(this, error ?? Ui.EditorQuickChainConnectionError);
            }

            // …obsłużono.
            return true;
        }

        // Inne klawisze…
        switch (key)
        {
            // …Tab…
            case Keys.Tab:
                // …następny element…
                Editor.SelectNextElement(shift);
                // …obsłużono.
                return true;
            // …H…
            case Keys.H:
                // …szybkie sprzężenie…
                QuickFeedback();
                // …obsłużono.
                return true;
            // …Enter przy jednym zaznaczonym bloku…
            case Keys.Enter when Editor.Selection.Count == 1
                && Editor.Diagram.Elements.FirstOrDefault(element => Editor.Selection.Contains(element.Id)) is BlockElement block:
                // …edycja bloku…
                BeginBlockEdit(block.Id);
                // …obsłużono.
                return true;
            // …Delete albo Backspace…
            case Keys.Delete or Keys.Back:
                // …usuwamy zaznaczenie…
                Editor.DeleteSelection();
                // …obsłużono.
                return true;
            // …Esc…
            case Keys.Escape:
                // …bez gestu…
                _gesture = Gesture.Idle;
                // …bez celu…
                _drop = DropTarget.None;
                // …bez dozwolonych portów…
                _validPorts = new HashSet<PortRef>();
                // …kończymy łączenie…
                Editor.CancelConnection();
                // …narzędzie zaznaczania…
                Editor.SetTool(EditorTool.Select);
                // …obsłużono.
                return true;
            // …inne…
            default:
                // …nie.
                return false;
        }
    }

    // H: a feedback loop from the selected wire (or branch dot) to the selected summing junction, as on the website.
    private void QuickFeedback()
    {
        // Zaznaczone elementy.
        Element[] selected = [.. Editor.Diagram.Elements.Where(element => Editor.Selection.Contains(element.Id))];
        // Zaznaczone sumatory.
        string[] sums = [.. selected.OfType<SumElement>().Select(sum => sum.Id)];
        // Zaznaczone węzły.
        string[] branches = [.. selected.OfType<BranchElement>().Select(branch => branch.Id)];
        // Zaznaczony przewód.
        string? wireId = Editor.SelectedWireId;
        // Jeden sumator.
        string? sumId = sums.Length == 1 ? sums[0] : null;
        // Jeden węzeł (gdy bez przewodu).
        string? branchId = wireId is null && branches.Length == 1 ? branches[0] : null;
        // Jest sumator i przewód albo węzeł…
        if (sumId is not null && ((wireId is not null && Editor.SelectedWirePosition is not null) || branchId is not null))
        {
            // …tworzymy pętlę, nie udało się…
            if (!Editor.CreateQuickFeedbackLoop(wireId, Editor.SelectedWirePosition, branchId, sumId, out string? error))
            {
                // …komunikat.
                Notice?.Invoke(this, error ?? Ui.EditorQuickFeedbackSelectionError);
            }
        }
        // Inaczej…
        else
        {
            // …komunikat o złym zaznaczeniu.
            Notice?.Invoke(this, Ui.EditorQuickFeedbackSelectionError);
        }
    }

    // Puszczenie klawisza.
    protected override void OnKeyUp(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyUp(e);
        // Spacja…
        if (e.KeyCode == Keys.Space)
        {
            // …koniec przesuwania widoku.
            _spaceDown = false;
        }
    }

    // Rysowanie płótna.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Grafika.
        Graphics g = e.Graphics;
        // Tło.
        g.Clear(_palette.Surface);
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Dokładne piksele.
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        // Wygładzony tekst.
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        // Rysujemy schemat.
        Render(g);
    }

    // Przezroczystość zdjęcia w tle.
    private float _backdropOpacity = 0.4F;

    /// <summary>A picture drawn under the diagram, fitted to its extent (the photo it was recognised from); the owner disposes it.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Bitmap? Backdrop
    {
        // Odczyt.
        get => _backdrop;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _backdrop = value;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Zdjęcie w tle.
    private Bitmap? _backdrop;

    /// <summary>How opaque the backdrop is, 0 (invisible) to 1.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public float BackdropOpacity
    {
        // Odczyt.
        get => _backdropOpacity;
        // Zapis…
        set
        {
            // …w granicach 0–1…
            _backdropOpacity = Math.Clamp(value, 0F, 1F);
            // …odświeżamy.
            Invalidate();
        }
    }

    // The backdrop picture, half transparent, inside the extent of the diagram plus one grid unit.
    private void DrawBackdrop(Graphics g)
    {
        // Brak zdjęcia, zerowa przezroczystość albo pusty schemat…
        if (_backdrop is not { } image || _backdropOpacity <= 0F || Editor.Diagram.Elements.IsEmpty)
        {
            // …nic.
            return;
        }

        // Granice schematu.
        GridRectangle bounds = DiagramBounds.GetBounds(Editor.Diagram);
        // Lewy górny róg z zapasem.
        PointF a = GridToScreen(bounds.X - 1, bounds.Y - 1);
        // Prawy dolny róg z zapasem.
        PointF b = GridToScreen(bounds.X + bounds.Width + 1, bounds.Y + bounds.Height + 1);
        // Obszar.
        var area = RectangleF.FromLTRB(a.X, a.Y, b.X, b.Y);
        // Skala dopasowania.
        float fit = Math.Min(area.Width / image.Width, area.Height / image.Height);
        // Szerokość.
        float width = image.Width * fit;
        // Wysokość.
        float height = image.Height * fit;
        // Prostokąt na środku obszaru.
        var target = new Rectangle((int)(area.X + ((area.Width - width) / 2)), (int)(area.Y + ((area.Height - height) / 2)), (int)width, (int)height);
        // Atrybuty obrazu.
        using var attributes = new System.Drawing.Imaging.ImageAttributes();
        // Przezroczystość.
        attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = _backdropOpacity });
        // Dokładne skalowanie.
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        // Rysujemy.
        g.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }

    // Id niepewnych elementów.
    private IReadOnlySet<string> _uncertain = new HashSet<string>();

    /// <summary>Ids of the elements a photo recognition was unsure about: they get an orange dashed frame and a „?” until they are confirmed.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlySet<string> UncertainIds
    {
        // Odczyt.
        get => _uncertain;
        // Zapis…
        set
        {
            // …zapamiętujemy (null: pusty zbiór)…
            _uncertain = value ?? new HashSet<string>();
            // …odświeżamy.
            Invalidate();
        }
    }

    // The orange dashed frame and the „?” badge of an element that is still to be checked.
    private void DrawUncertain(Graphics g, Element element, float scale)
    {
        // Ramka.
        RectangleF frame;
        // Węzeł…
        if (element is BranchElement)
        {
            // …środek…
            PointF center = GridToScreen(element.Position.X, element.Position.Y);
            // …promień…
            float r = Math.Max(BranchRadius * scale * 2, LogicalToDeviceUnits(8));
            // …kwadrat wokół.
            frame = new RectangleF(center.X - r, center.Y - r, 2 * r, 2 * r);
        }
        // Inny element…
        else
        {
            // …granice…
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            // …lewy górny róg…
            PointF topLeft = GridToScreen(bounds.X, bounds.Y);
            // …margines…
            float pad = LogicalToDeviceUnits(4);
            // …ramka z marginesem.
            frame = new RectangleF(topLeft.X - pad, topLeft.Y - pad, (bounds.Width * scale) + (2 * pad), (bounds.Height * scale) + (2 * pad));
        }

        // Pomarańczowe pióro przerywane.
        using var pen = new Pen(UncertainColor, Math.Max(2F, LogicalToDeviceUnits(2))) { DashStyle = DashStyle.Dash };
        // Ramka.
        g.DrawRectangle(pen, frame.X, frame.Y, frame.Width, frame.Height);
        // Rozmiar plakietki.
        float badge = LogicalToDeviceUnits(16);
        // Kółko w prawym górnym rogu.
        var circle = new RectangleF(frame.Right - (badge / 2), frame.Top - (badge / 2), badge, badge);
        // Pędzel.
        using var fill = new SolidBrush(UncertainColor);
        // Kółko.
        g.FillEllipse(fill, circle);
        // Czcionka.
        using var font = new Font(Font.FontFamily, badge * 0.55F, FontStyle.Bold, GraphicsUnit.Pixel);
        // Tekst na środku.
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        // Znak zapytania.
        g.DrawString("?", font, Brushes.White, circle, format);
    }

    /// <summary>The orange of the uncertain-place frame.</summary>
    // Kolor niepewnych elementów (pomarańczowy).
    internal static Color UncertainColor { get; } = Color.FromArgb(255, 230, 126, 34);

    /// <summary>Draws the canvas (grid, wires, elements or the empty hint) on <paramref name="g"/>; also used to render into a bitmap.</summary>
    // Rysuje schemat (płótno, miniatura, eksport).
    public void Render(Graphics g)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Skala.
        float scale = (float)View.Transform.Scale;
        // Zdjęcie w tle.
        DrawBackdrop(g);
        // Edycja i siatka włączona…
        if (!ReadOnly && _showGrid)
        {
            // …siatka.
            DrawGrid(g, scale);
        }

        // Schemat.
        Diagram diagram = Editor.Diagram;
        // Pusty schemat…
        if (diagram.Elements.IsEmpty)
        {
            // …bez podglądu…
            if (Preview is null)
            {
                // …podpowiedź…
                DrawEmptyHint(g);
            }

            // …podgląd wstawianego…
            DrawGhost(g, diagram, scale);
            // …koniec.
            return;
        }

        // Dla każdego przewodu…
        foreach (Wire wire in diagram.Wires)
        {
            // …ma trasę…
            if (Routes.TryGetValue(wire.Id, out ImmutableArray<GridPoint> route) && route.Length >= 2)
            {
                // …zaznaczony…
                bool selected = Editor.SelectedWireId == wire.Id;
                // …kolor i grubość: wyróżnienie, zaznaczenie albo zwykły…
                (Color color, float width) = HighlightOf(wire.Id, wires: true) is HighlightStyle style
                    ? (Faded(HighlightColor(style), _palette.TextMuted), HighlightWidth(style, wire: true))
                    : selected ? (_palette.Accent, SelectedWireWidth) : (_palette.TextMuted, WireWidth);
                // …rysujemy.
                DrawWire(g, route, color, width * scale);
            }
        }

        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …rysujemy.
            DrawElement(g, diagram, element, scale, Editor.Selection.Contains(element.Id));
        }

        // Dla niepewnych elementów…
        foreach (Element element in diagram.Elements.Where(element => _uncertain.Contains(element.Id)))
        {
            // …ramka i znak zapytania.
            DrawUncertain(g, element, scale);
        }

        // Miniatura…
        if (ReadOnly)
        {
            // …koniec.
            return;
        }

        // Wolne końce.
        DrawStubs(g, Stubs, scale);
        // Podgląd wstawianego.
        DrawGhost(g, diagram, scale);
        // Gesty.
        DrawGestures(g, diagram);
    }

    // The selection frame and the wire being dragged out of a port or a wire (dashed, in the accent colour).
    private void DrawGestures(Graphics g, Diagram diagram)
    {
        // Ramka zaznaczenia…
        if (Frame is Rectangle frame)
        {
            // …wypełnienie…
            using var fill = new SolidBrush(Color.FromArgb(30, _palette.Accent));
            // …pióro…
            using var pen = new Pen(_palette.Accent, 1F) { DashStyle = DashStyle.Dash };
            // …wypełniamy…
            g.FillRectangle(fill, frame);
            // …obrys.
            g.DrawRectangle(pen, frame);
        }

        // Linie wyrównania.
        DrawAlignmentGuides(g);
        // Przewód w trakcie prowadzenia.
        DrawConnectionDraft(g, diagram);
    }

    // Dashed lines in the accent colour through the centres that line up with another element.
    private void DrawAlignmentGuides(Graphics g)
    {
        // Brak…
        if (_alignmentGuides.IsEmpty)
        {
            // …koniec.
            return;
        }

        // Pióro przerywane.
        using var pen = new Pen(_palette.Accent, 1F) { DashStyle = DashStyle.Dash };
        // Dla każdej linii…
        foreach (AlignmentGuide guide in _alignmentGuides)
        {
            // …początek…
            PointF from = guide.Vertical ? GridToScreen(guide.Position, guide.Start) : GridToScreen(guide.Start, guide.Position);
            // …koniec…
            PointF to = guide.Vertical ? GridToScreen(guide.Position, guide.End) : GridToScreen(guide.End, guide.Position);
            // …rysujemy.
            g.DrawLine(pen, from, to);
        }
    }

    // The loose ends of the free ports: a short wire with a round handle at its tip, which is grabbed and pulled to a port.
    // While a wire is pulled, the ends that can take it are marked and the others fade.
    private void DrawStubs(Graphics g, IEnumerable<PortStub> stubs, float scale, bool ghost = false)
    {
        // Grubość.
        float width = Math.Max(1.5F, WireWidth * scale);
        // Promień uchwytu.
        float radius = Math.Max(4F, HandleRadius * scale);
        // Czy trwa prowadzenie przewodu.
        bool pulling = IsConnecting;
        // Kolor wyróżnienia.
        Color accent = _palette.Accent;
        // Dla każdego wolnego końca…
        foreach (PortStub stub in stubs)
        {
            // …początek prowadzonego przewodu…
            if (pulling && Editor.ConnectionStart == stub.Port)
            {
                // …pomijamy.
                continue;
            }

            // Czy można tu podłączyć.
            bool valid = !pulling || _validPorts.Contains(stub.Port);
            // Czy mysz nad nim.
            bool hover = !pulling && stub.Port == _hoverPort;
            // Czy to cel.
            bool target = pulling && _drop.Port == stub.Port;
            // Kolor linii (wyblakły, gdy nie można).
            Color line = valid ? _palette.TextMuted : Color.FromArgb(70, _palette.TextMuted);
            // Początek.
            PointF a = GridToScreen(stub.Start.X, stub.Start.Y);
            // Koniec.
            PointF b = GridToScreen(stub.End.X, stub.End.Y);
            // Pióro.
            using (var pen = new Pen(ghost ? Color.FromArgb(GhostAlpha, line) : line, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                // Linia.
                g.DrawLine(pen, a, b);
            }

            // Wejście…
            if (stub.Port.Direction == PortDirection.Input)
            {
                // …strzałka.
                DrawArrowHead(g, b, a, ghost ? Color.FromArgb(GhostAlpha, line) : line, width);
            }

            // Nie można podłączyć…
            if (!valid)
            {
                // …bez uchwytu.
                continue;
            }

            // Uchwyt.
            RectangleF handle = new(b.X - radius, b.Y - radius, 2 * radius, 2 * radius);
            // Kolor obrysu.
            Color outline = ghost ? Color.FromArgb(GhostAlpha, accent) : accent;
            // Wypełnienie: pełne przy najechaniu albo celu.
            using var fill = new SolidBrush(hover || target ? outline : ghost ? Color.FromArgb(GhostAlpha, _palette.Surface) : _palette.Surface);
            // Obrys.
            using var ring = new Pen(outline, hover || target || pulling ? 2.5F : 1.75F);
            // Wypełniamy.
            g.FillEllipse(fill, handle);
            // Obrys.
            g.DrawEllipse(ring, handle);
        }
    }

    // The wire being pulled: an orthogonal route (the one the finished wire would get when the mouse is over a port that takes it),
    // a node where it would join a wire, and a round end under the mouse.
    private void DrawConnectionDraft(Graphics g, Diagram diagram)
    {
        // Nie trwa albo brak myszy…
        if (!IsConnecting || _pointer is not Point pointer)
        {
            // …koniec.
            return;
        }

        // Skala.
        float scale = (float)View.Transform.Scale;
        // Mysz w siatce.
        GridPoint mouse = ScreenToGrid(pointer);
        // Trasa.
        ImmutableArray<GridPoint> route;
        // Z portu…
        if (_gesture == Gesture.Connecting && Editor.ConnectionStart is PortRef start)
        {
            // …trasa do celu albo myszy.
            route = ConnectionDraft.FromPort(diagram, start, _drop.WireId is not null ? _drop.WirePoint : mouse, _drop.Port);
        }
        // Z przewodu…
        else if (_gesture == Gesture.Branching)
        {
            // …trasa od punktu rozgałęzienia.
            route = ConnectionDraft.FromWirePoint(_branchPoint, _drop.Port is PortRef port ? PortGrid(port) : mouse);
        }
        // Inaczej…
        else
        {
            // …koniec.
            return;
        }

        // Pierwszy punkt.
        PointF first = GridToScreen(route[0].X, route[0].Y);
        // Za krótko…
        if (route.Length < 2 || Distance(first, pointer) <= 3)
        {
            // …koniec.
            return;
        }

        // Pióro.
        using (var pen = new Pen(_palette.Accent, Math.Max(2F, 0.14F * scale)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            // Linia łamana.
            g.DrawLines(pen, [.. route.Select(point => GridToScreen(point.X, point.Y))]);
        }

        // A node where the wire would join another wire (or leave one), a plain round end when the mouse is over nothing.
        float dot = Math.Max(3F, BranchRadius * scale);
        // Pędzel.
        using var brush = new SolidBrush(_palette.Accent);
        // Cel na przewodzie…
        if (_drop.WireId is not null)
        {
            // …węzeł…
            PointF node = GridToScreen(_drop.WirePoint.X, _drop.WirePoint.Y);
            // …kropka.
            g.FillEllipse(brush, node.X - dot, node.Y - dot, 2 * dot, 2 * dot);
        }
        // Brak celu…
        else if (_drop.Port is null)
        {
            // …koniec…
            PointF tip = GridToScreen(route[^1].X, route[^1].Y);
            // …kropka.
            g.FillEllipse(brush, tip.X - (dot * 0.8F), tip.Y - (dot * 0.8F), 1.6F * dot, 1.6F * dot);
        }
    }

    // The element being placed, half transparent, in the palette colours with an alpha channel.
    private void DrawGhost(Graphics g, Diagram diagram, float scale)
    {
        // Brak podglądu…
        if (Preview is not Element ghost)
        {
            // …koniec.
            return;
        }

        // Zwykła paleta.
        ThemePalette solid = _palette;
        // Na chwilę paleta półprzezroczysta.
        _palette = solid with
        {
            // Tło.
            Surface = Color.FromArgb(GhostAlpha, solid.Surface),
            // Tekst.
            Text = Color.FromArgb(GhostAlpha, solid.Text),
            // Tekst przygaszony.
            TextMuted = Color.FromArgb(GhostAlpha, solid.TextMuted),
        };
        // Próbujemy…
        try
        {
            // …element…
            DrawElement(g, diagram, ghost, scale, selected: false);
            // …wolne końce.
            DrawStubs(g, PortStub.OfElement(diagram, ghost), scale, ghost: true);
        }
        // Zawsze…
        finally
        {
            // …przywracamy paletę.
            _palette = solid;
        }
    }

    // A dot every two grid units, only where the canvas is visible; left out when the dots would merge.
    private void DrawGrid(Graphics g, float scale)
    {
        // Krok siatki na ekranie.
        float step = GridStep * scale;
        // Za gęsto…
        if (step < 6)
        {
            // …nic.
            return;
        }

        // Promień kropki.
        float radius = Math.Max(0.75F, GridDotRadius * scale);
        // Pędzel.
        using var brush = new SolidBrush(Color.FromArgb(153, _palette.Border));
        // Pierwsza kolumna.
        double firstX = Math.Floor(-View.Transform.OffsetX / scale / GridStep) * GridStep;
        // Pierwszy wiersz.
        double firstY = Math.Floor(-View.Transform.OffsetY / scale / GridStep) * GridStep;
        // Dla każdego wiersza…
        for (double y = firstY; ; y += GridStep)
        {
            // …położenie…
            PointF row = GridToScreen(firstX, y + 0.12);
            // …poza płótnem…
            if (row.Y > ClientSize.Height + step)
            {
                // …koniec.
                break;
            }

            // Dla każdej kolumny…
            for (double x = firstX; ; x += GridStep)
            {
                // …położenie kropki…
                PointF dot = GridToScreen(x + 0.12, y + 0.12);
                // …poza płótnem…
                if (dot.X > ClientSize.Width + step)
                {
                    // …koniec.
                    break;
                }

                // Kropka.
                g.FillEllipse(brush, dot.X - radius, dot.Y - radius, 2 * radius, 2 * radius);
            }
        }
    }

    // Podpowiedź na pustym płótnie.
    private void DrawEmptyHint(Graphics g)
    {
        // Obszar.
        Rectangle area = ClientRectangle;
        // Marginesy boczne.
        area.Inflate(-LogicalToDeviceUnits(24), 0);
        // Tekst na środku.
        TextRenderer.DrawText(g, Ui.EditorCanvasEmpty, Font, area, _palette.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    // The first highlight (from the solution panel) that contains the element or wire, or null.
    private HighlightStyle? HighlightOf(string id, bool wires)
    {
        // Dla każdego wyróżnienia…
        foreach (DiagramHighlight highlight in FixedHighlights.Concat(Editor.Highlights))
        {
            // …zawiera…
            if ((wires ? highlight.WireIds : highlight.ElementIds).Contains(id))
            {
                // …jego styl.
                return highlight.Style;
            }
        }

        // Brak.
        return null;
    }

    /// <summary>The colour of a highlight (docs/UX.md §3, the website's <c>--bl-hl-*</c>).</summary>
    // Kolor stylu wyróżnienia.
    internal Color HighlightColor(HighlightStyle style) => style switch
    {
        // Nowe.
        HighlightStyle.New => _palette.HlNew,
        // Zastąpione.
        HighlightStyle.Replaced => _palette.HlReplaced,
        // Dotknięte.
        HighlightStyle.Affected => _palette.HlAffected,
        // Ścieżka.
        _ => _palette.HlPath,
    };

    // Line widths of the website's .hl-* rules: a highlight is thicker, not only another colour.
    private static float HighlightWidth(HighlightStyle style, bool wire) => style switch
    {
        // Nowe.
        HighlightStyle.New => 0.22F,
        // Dotknięte.
        HighlightStyle.Affected => 0.18F,
        // Zastąpione: zwykła grubość.
        HighlightStyle.Replaced => wire ? WireWidth : OutlineWidth,
        // Ścieżka.
        _ => wire ? 0.22F : 0.2F,
    };

    // Rysuje przewód.
    private void DrawWire(Graphics g, ImmutableArray<GridPoint> route, Color color, float width)
    {
        // Punkty na ekranie.
        PointF[] points = [.. route.Select(p => GridToScreen(p.X, p.Y))];
        // Pióro.
        using var pen = new Pen(color, Math.Max(1F, width)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        // Linia łamana.
        g.DrawLines(pen, points);
        // Strzałka na końcu.
        DrawArrowHead(g, points[^2], points[^1], color, Math.Max(1F, width));
    }

    // The website's marker: a triangle four stroke widths long, its tip half a stroke width past the end of the line.
    private static void DrawArrowHead(Graphics g, PointF from, PointF to, Color color, float strokeWidth)
    {
        // Wektor: x.
        float dx = to.X - from.X;
        // Wektor: y.
        float dy = to.Y - from.Y;
        // Długość.
        float length = MathF.Sqrt((dx * dx) + (dy * dy));
        // Zerowa…
        if (length < 0.001F)
        {
            // …nic.
            return;
        }

        // Kierunek: x.
        float ux = dx / length;
        // Kierunek: y.
        float uy = dy / length;
        // Długość grotu.
        float size = 4 * strokeWidth;
        // Czubek.
        PointF tip = new(to.X + (ux * 0.5F * strokeWidth), to.Y + (uy * 0.5F * strokeWidth));
        // Tył.
        PointF back = new(tip.X - (ux * size), tip.Y - (uy * size));
        // Lewy róg.
        PointF left = new(back.X - (uy * size / 2), back.Y + (ux * size / 2));
        // Prawy róg.
        PointF right = new(back.X + (uy * size / 2), back.Y - (ux * size / 2));
        // Pędzel.
        using var brush = new SolidBrush(color);
        // Trójkąt.
        g.FillPolygon(brush, [tip, left, right]);
    }

    // Rysuje element.
    private void DrawElement(Graphics g, Diagram diagram, Element element, float scale, bool selected)
    {
        // Wyróżnienie.
        HighlightStyle? highlight = HighlightOf(element.Id, wires: false);
        // Kolor obrysu.
        Color outline = highlight is HighlightStyle style ? Faded(HighlightColor(style), selected ? _palette.Accent : _palette.Text) : selected ? _palette.Accent : _palette.Text;
        // Grubość obrysu.
        float outlineWidth = Math.Max(1F, (highlight is HighlightStyle h ? HighlightWidth(h, wire: false) : selected ? SelectedOutlineWidth : OutlineWidth) * scale);
        // X.
        float x = element.Position.X;
        // Y.
        float y = element.Position.Y;
        // Według rodzaju…
        switch (element)
        {
            // …blok…
            case BlockElement block:
                // …rysujemy…
                DrawBlock(g, block, scale, outline, outlineWidth);
                // …koniec.
                break;
            // Sumator…
            case SumElement sum:
                // …rysujemy…
                DrawSum(g, sum, scale, outline, outlineWidth);
                // …koniec.
                break;
            // Węzeł…
            case BranchElement:
                {
                    // …środek…
                    PointF center = GridToScreen(x, y);
                    // …promień…
                    float r = BranchRadius * scale;
                    // …pędzel…
                    using var brush = new SolidBrush(highlight is not null || selected ? outline : _palette.Text);
                    // …kropka…
                    g.FillEllipse(brush, center.X - r, center.Y - r, 2 * r, 2 * r);
                    // …koniec.
                    break;
                }

            // Wejście albo wyjście: strzałka-pięciokąt…
            case InputElement or OutputElement:
                {
                    // …punkty kształtu na ekranie…
                    PointF[] arrow = [.. new (float X, float Y)[] { (0, 0.25F), (2, 0.25F), (3, 1), (2, 1.75F), (0, 1.75F) }.Select(p => GridToScreen(x + p.X, y + p.Y))];
                    // …pędzel tła…
                    using (var fill = new SolidBrush(_palette.Surface))
                    {
                        // …wypełniamy…
                        g.FillPolygon(fill, arrow);
                    }

                    // …pióro obrysu…
                    using (var pen = new Pen(outline, outlineWidth) { LineJoin = LineJoin.Round })
                    {
                        // …obrys…
                        g.DrawPolygon(pen, arrow);
                    }

                    // …nazwa…
                    DrawLabel(g, element.Name, x + 1.4F, y + 1.35F, LabelSize * scale);
                    // …koniec.
                    break;
                }
        }

        // Sums and pickoffs numbered by a reduction show their number ("węzeł 3" in the step text).
        if (element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is int nodeNumber)
        {
            // Numer jako tekst.
            string text = nodeNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
            // Sumator…
            if (element is SumElement)
            {
                // …numer nad nim.
                DrawLabel(g, text, x + 1, y - 0.3F, LabelSize * scale);
            }
            // Węzeł…
            else
            {
                // …numer obok.
                DrawLabel(g, text, x + 0.7F, y - 0.55F, LabelSize * scale);
            }
        }

        // Przy edycji…
        if (!ReadOnly)
        {
            // …porty.
            DrawPorts(g, diagram, element, scale);
        }

        // Sumator…
        if (element is SumElement signs)
        {
            // …znaki wejść.
            DrawSumSigns(g, signs, scale);
        }
    }

    // Rysuje blok.
    private void DrawBlock(Graphics g, BlockElement block, float scale, Color outline, float outlineWidth)
    {
        // Granice.
        GridRectangle bounds = new ElementGeometry(block).Bounds;
        // Lewy górny róg.
        PointF topLeft = GridToScreen(bounds.X, bounds.Y);
        // Prostokąt na ekranie.
        RectangleF rect = new(topLeft.X, topLeft.Y, bounds.Width * scale, bounds.Height * scale);
        // Zaokrąglony prostokąt…
        using (GraphicsPath path = RoundedRectangle.Path(rect, BlockRadius * scale))
        {
            // …pędzel tła…
            using var fill = new SolidBrush(_palette.Surface);
            // …pióro…
            using var pen = new Pen(outline, outlineWidth);
            // …wypełniamy…
            g.FillPath(fill, path);
            // …obrys.
            g.DrawPath(pen, path);
        }

        // Blok z wartością…
        if (block.Value is not null)
        {
            // …nazwa nad blokiem.
            DrawLabel(g, block.Name, bounds.X + (bounds.Width / 2F), bounds.Y - 0.45F, LabelSize * scale);
        }

        // Wzór mieści się…
        if (BlockFormulaLayout(block, rect, scale) is { } layout)
        {
            // …lewa krawędź (wyśrodkowany)…
            float left = layout.Area.Left + ((layout.Area.Width - layout.Box.Width) / 2);
            // …linia bazowa…
            float baseline = layout.Area.Top + ((layout.Area.Height - layout.Box.Height) / 2) + layout.Box.Ascent;
            // …zapamiętujemy stan grafiki…
            GraphicsState state = g.Save();
            // …przycinamy do bloku…
            g.SetClip(rect);
            // …rysujemy wzór…
            _math.Draw(g, layout.Box, new PointF(left, baseline), _palette.Text);
            // …przywracamy stan.
            g.Restore(state);
        }

        // The short arrow at the edge of the block that shows the direction of the signal (beside the formula, not over it).
        (float x1, float y1, float x2, float y2) = block.Orientation switch
        {
            // W lewo.
            Orientation.Left => (1F, bounds.Height / 2F, 0.35F, bounds.Height / 2F),
            // W górę.
            Orientation.Up => (bounds.Width / 2F, 1F, bounds.Width / 2F, 0.35F),
            // W dół.
            Orientation.Down => (bounds.Width / 2F, bounds.Height - 1F, bounds.Width / 2F, bounds.Height - 0.35F),
            // W prawo.
            _ => (bounds.Width - 1F, bounds.Height / 2F, bounds.Width - 0.35F, bounds.Height / 2F),
        };
        // Strzałka kierunku.
        DrawDirection(g, bounds.X + x1, bounds.Y + y1, bounds.X + x2, bounds.Y + y2, scale);
    }

    /// <summary>
    /// The formula of a block laid out to fit it: display style (fractions at full size), at most the size of ordinary text,
    /// in the block minus a small margin and the room of the direction arrow; null when the block is too small to show it.
    /// </summary>
    // Wzór bloku dopasowany do wnętrza (albo null, gdy się nie mieści).
    internal (MathBox Box, RectangleF Area)? BlockFormulaLayout(BlockElement block, RectangleF rect, float scale)
    {
        // Margines wewnętrzny.
        float inset = BlockFormulaInset * scale;
        // Miejsce na strzałkę kierunku.
        float room = DirectionRoom * scale;
        // Wnętrze bloku.
        RectangleF area = RectangleF.FromLTRB(rect.Left + inset, rect.Top + inset, rect.Right - inset, rect.Bottom - inset);
        // Bez miejsca na strzałkę po stronie wyjścia sygnału.
        area = block.Orientation switch
        {
            // W lewo.
            Orientation.Left => RectangleF.FromLTRB(rect.Left + room, area.Top, area.Right, area.Bottom),
            // W górę.
            Orientation.Up => RectangleF.FromLTRB(area.Left, rect.Top + room, area.Right, area.Bottom),
            // W dół.
            Orientation.Down => RectangleF.FromLTRB(area.Left, area.Top, area.Right, rect.Bottom - room),
            // W prawo.
            _ => RectangleF.FromLTRB(area.Left, area.Top, rect.Right - room, area.Bottom),
        };
        // Za mało miejsca…
        if (area.Width <= 2 || area.Height <= 2)
        {
            // …null.
            return null;
        }

        // Wzór dopasowany do obszaru.
        MathBox box = _math.MeasureToFit(BlockFormula(block), area.Size, Math.Max(MathLayout.MinimumSize, BlockFormulaSize * scale), display: true);
        // Wzór i obszar.
        return (box, area);
    }

    // Rysuje sumator.
    private void DrawSum(Graphics g, SumElement sum, float scale, Color outline, float outlineWidth)
    {
        // X.
        float x = sum.Position.X;
        // Y.
        float y = sum.Position.Y;
        // Środek koła.
        PointF center = GridToScreen(x + 1, y + 1);
        // Promień.
        float r = SumRadius * scale;
        // Pędzel tła…
        using (var fill = new SolidBrush(_palette.Surface))
        {
            // …wypełniamy koło.
            g.FillEllipse(fill, center.X - r, center.Y - r, 2 * r, 2 * r);
        }

        // Pióro…
        using (var pen = new Pen(outline, outlineWidth))
        {
            // …obrys koła.
            g.DrawEllipse(pen, center.X - r, center.Y - r, 2 * r, 2 * r);

            // An input that shares its side stands at a corner: a short line leads from it to the circle.
            var geometry = new ElementGeometry(sum);
            // Dla każdego wejścia…
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                // …port…
                PortRef input = PortRef.In(sum.Id, index);
                // …na środku boku…
                if (geometry.PortShift(input) == 0)
                {
                    // …pomijamy.
                    continue;
                }

                // Położenie portu.
                GridPoint port = geometry.PortPosition(input);
                // Na ekranie.
                PointF at = GridToScreen(port.X, port.Y);
                // Wektor: x.
                float dx = at.X - center.X;
                // Wektor: y.
                float dy = at.Y - center.Y;
                // Długość.
                float length = MathF.Sqrt((dx * dx) + (dy * dy));
                // Port poza kołem…
                if (length > r)
                {
                    // …kreska do koła.
                    g.DrawLine(pen, at, new PointF(center.X + (dx * r / length), center.Y + (dy * r / length)));
                }
            }
        }

        // Strzałka kierunku według orientacji.
        (float x1, float y1, float x2, float y2) = sum.Orientation switch
        {
            // W lewo.
            Orientation.Left => (0.2F, 1F, -0.75F, 1F),
            // W górę.
            Orientation.Up => (1F, 0.2F, 1F, -0.75F),
            // W dół.
            Orientation.Down => (1F, 1.8F, 1F, 2.75F),
            // W prawo.
            _ => (1.8F, 1F, 2.75F, 1F),
        };
        // Rysujemy strzałkę.
        DrawDirection(g, x + x1, y + y1, x + x2, y + y2, scale);
        // Styl ćwiartek…
        if (_sumStyle == SumStyle.FilledField)
        {
            // …ćwiartki.
            DrawSumQuarters(g, sum, center, r, outline, outlineWidth);
        }
        // Inaczej…
        else
        {
            // …znak Σ.
            DrawLabel(g, "Σ", x + 1, y + 1.3F, 1.2F * scale);
        }
    }

    // Polish textbooks: two diagonals divide the circle into quarters facing the four sides; the quarter of every negative input is black.
    private void DrawSumQuarters(Graphics g, SumElement sum, PointF center, float r, Color outline, float outlineWidth)
    {
        // Prostokąt koła.
        RectangleF circle = new(center.X - r, center.Y - r, 2 * r, 2 * r);
        // Czarny pędzel…
        using (var black = new SolidBrush(_palette.Text))
        {
            // …dla każdego wejścia ujemnego…
            foreach (SumInput input in sum.Inputs.Where(input => input.Sign == Sign.Minus))
            {
                // …kąt początku ćwiartki…
                float start = input.Side switch
                {
                    // …prawa…
                    Side.Right => -45F,
                    // …dół…
                    Side.Bottom => 45F,
                    // …lewa…
                    Side.Left => 135F,
                    // …góra…
                    _ => 225F,
                };
                // …zamalowana ćwiartka.
                g.FillPie(black, circle, start, 90F);
            }
        }

        // Połowa przekątnej.
        float d = r * 0.7071F;
        // Pióro.
        using var pen = new Pen(outline, outlineWidth);
        // Przekątna pierwsza.
        g.DrawLine(pen, center.X - d, center.Y - d, center.X + d, center.Y + d);
        // Przekątna druga.
        g.DrawLine(pen, center.X + d, center.Y - d, center.X - d, center.Y + d);
    }

    // The signs of the inputs, drawn after the ports so that a port never hides a sign.
    private void DrawSumSigns(Graphics g, SumElement sum, float scale)
    {
        // Styl ćwiartek…
        if (_sumStyle == SumStyle.FilledField)
        {
            // …bez znaków.
            return;
        }

        // X.
        float x = sum.Position.X;
        // Y.
        float y = sum.Position.Y;
        // Geometria.
        var geometry = new ElementGeometry(sum);
        // Dla każdego wejścia…
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            // …wejście…
            SumInput input = sum.Inputs[index];
            // …położenie znaku…
            PointF sign = SumSignPosition(input.Side, geometry.PortShift(PortRef.In(sum.Id, index)));
            // …plus albo minus.
            DrawLabel(g, input.Sign == Sign.Plus ? "+" : "−", x + sign.X, y + sign.Y, LabelSize * scale);
        }
    }

    // Rysuje strzałkę kierunku sygnału.
    private void DrawDirection(Graphics g, float x1, float y1, float x2, float y2, float scale)
    {
        // Początek.
        PointF from = GridToScreen(x1, y1);
        // Koniec.
        PointF to = GridToScreen(x2, y2);
        // Grubość.
        float width = Math.Max(1F, DirectionWidth * scale);
        // Pióro.
        using var pen = new Pen(_palette.TextMuted, width);
        // Linia.
        g.DrawLine(pen, from, to);
        // Grot.
        DrawArrowHead(g, from, to, _palette.TextMuted, width);
    }

    // Rysuje porty elementu.
    private void DrawPorts(Graphics g, Diagram diagram, Element element, float scale)
    {
        // Geometria.
        var geometry = new ElementGeometry(element);
        bool inDiagram = diagram.Elements.Any(e => e.Id == element.Id); // the ghost is not in the diagram: its ports are free
        // Promień.
        float r = PortRadius * scale;
        // Za małe…
        if (r < 1.5F)
        {
            // …nic.
            return;
        }

        // Pędzel wolnego portu.
        using var free = new SolidBrush(_palette.Surface);
        // Pędzel podłączonego.
        using var connected = new SolidBrush(_palette.TextMuted);
        // Obrys wolnego.
        using var freeOutline = new Pen(_palette.TextMuted, 1F);
        // Obrys podłączonego.
        using var connectedOutline = new Pen(_palette.Surface, 1F);
        // Dla każdego portu…
        foreach (ElementPort port in geometry.Ports)
        {
            // …położenie…
            GridPoint position = geometry.PortPosition(port.Reference);
            // …na ekranie…
            PointF center = GridToScreen(position.X, position.Y);
            // …czy podłączony…
            bool isConnected = inDiagram && (port.Reference.Direction == PortDirection.Input
                ? diagram.IncomingWire(port.Reference) is not null
                : !diagram.OutgoingWires(port.Reference).IsEmpty);
            // …kółko…
            RectangleF circle = new(center.X - r, center.Y - r, 2 * r, 2 * r);
            // …wypełniamy…
            g.FillEllipse(isConnected ? connected : free, circle);
            // …obrys.
            g.DrawEllipse(isConnected ? connectedOutline : freeOutline, circle);
        }
    }

    // Text centred on (x, baseline) in grid units, like SVG text with text-anchor="middle".
    private void DrawLabel(Graphics g, string text, float x, float baseline, float size)
    {
        // Za mały…
        if (size < 3)
        {
            // …nic.
            return;
        }

        // Punkt na ekranie.
        PointF at = GridToScreen(x, baseline);
        // Szerokość tekstu.
        float width = _label.Width(text, size);
        // Pędzel.
        using var brush = new SolidBrush(_palette.Text);
        // Tekst wyśrodkowany.
        _label.Draw(g, text, size, at.X - (width / 2), at.Y, brush);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przestajemy słuchać edytora…
            Editor.Changed -= OnEditorChanged;
            // …rysowanie wzorów…
            _math.Dispose();
            // …czcionka.
            _label.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
