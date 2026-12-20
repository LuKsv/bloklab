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
public sealed class DiagramCanvas : Control, IThemed
{
    /// <summary>Grid scale in pixels per grid unit (at 96 DPI) for an empty or small diagram.</summary>
    public const float DefaultScale = 20F;

    /// <summary>The smallest fitted scale of the editor as a share of the default one (NAP-055).</summary>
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

    private readonly MathNodeRenderer _math = new();
    private readonly GdiMathFont _label = new(Theme.UiFontFamily);
    private readonly Dictionary<string, MathNode> _formulas = new(StringComparer.Ordinal);
    private ThemePalette _palette = Theme.Light;
    private Diagram? _routedDiagram;
    private ImmutableDictionary<string, ImmutableArray<GridPoint>> _routes = ImmutableDictionary<string, ImmutableArray<GridPoint>>.Empty;
    private bool _fitted;
    private Point? _panFrom;
    private bool _spaceDown;
    private GridPoint? _previewPosition;
    private bool _wasEmpty = true;
    private Gesture _gesture = Gesture.Idle;
    private Point _gestureStart;
    private GridPoint _lastMoveGrid;

    // Dragging with guides (EDI-031): the diagram and the selection when the drag began and what has been applied since,
    // so that the pull towards an alignment never makes the elements stick; Alt switches the pull off.
    private Diagram? _moveStartDiagram;
    private HashSet<string> _moveSelection = [];
    private GridPoint _moveStartGrid;
    private GridPoint _moveApplied;
    private ImmutableArray<AlignmentGuide> _alignmentGuides = [];

    private SumStyle _sumStyle = SumStyle.Signs;

    private bool _showGrid = true;

    /// <summary>Whether the dotted grid is drawn on the canvas (Plik → Ustawienia → Siatka).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            if (_showGrid != value)
            {
                _showGrid = value;
                Invalidate();
            }
        }
    }

    /// <summary>How summing junctions are drawn: with signs, or as quarters with a filled field at a negative input.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        get => _sumStyle;
        set
        {
            if (_sumStyle != value)
            {
                _sumStyle = value;
                Invalidate();
            }
        }
    }

    /// <summary>The guide lines shown while elements are dragged (empty at other times).</summary>
    internal ImmutableArray<AlignmentGuide> AlignmentLines => _alignmentGuides;
    private int _moveCount;
    private Point? _pointer;
    private string? _branchWireId;
    private GridPoint _branchPoint;
    private Diagram? _stubDiagram;
    private ImmutableArray<PortStub> _stubs = [];
    private PortRef? _hoverPort;
    private IReadOnlySet<PortRef> _validPorts = new HashSet<PortRef>();
    private DropTarget _drop = DropTarget.None;

    // Where a wire that is being pulled would end if the mouse was released now: on a port, on a wire (a new node) or nowhere.
    private readonly record struct DropTarget(PortRef? Port, string? WireId, GridPoint WirePoint)
    {
        public static DropTarget None => new(null, null, default);
    }

    private enum Gesture
    {
        Idle,
        Moving,
        Frame,
        Connecting,
        Branching,
    }

    /// <summary>The selection frame being drawn, in client pixels, or null.</summary>
    internal Rectangle? Frame => _gesture == Gesture.Frame && _pointer is Point p ? Normalized(_gestureStart, p) : null;

    /// <summary>Whether a wire is being dragged out of a port or a wire.</summary>
    internal bool IsConnecting => _gesture is Gesture.Connecting or Gesture.Branching;

    /// <summary>The radius of the tip (the handle) of a loose wire end, in grid units.</summary>
    internal const float HandleRadius = 0.4F;

    /// <summary>The loose ends of the free ports of the current diagram (computed once per diagram).</summary>
    internal ImmutableArray<PortStub> Stubs
    {
        get
        {
            if (!ReferenceEquals(_stubDiagram, Editor.Diagram))
            {
                _stubs = PortStub.OfDiagram(Editor.Diagram);
                _stubDiagram = Editor.Diagram;
            }

            return _stubs;
        }
    }

    /// <summary>The radius of the clickable place around a sign of a summing junction, in grid units (as on the website).</summary>
    internal const float SumSignHitRadius = 0.55F;

    /// <summary>Where the sign of a summing-junction input on <paramref name="side"/> is drawn, relative to the junction.</summary>
    internal static PointF SumSignPosition(Side side, int shift = 0) => side switch
    {
        Side.Top => new PointF(1F + (shift * 1.15F), -0.15F),
        Side.Bottom => new PointF(1F + (shift * 1.15F), 2.15F),
        Side.Right => new PointF(2.15F, 1.3F + (shift * 1.15F)),
        _ => new PointF(-0.15F, 1.3F + (shift * 1.15F)),
    };

    /// <summary>The open edit box of a block, or null.</summary>
    public BlockEditBox? BlockEdit { get; private set; }

    /// <summary>Opens the edit box under the block <paramref name="blockId"/> (closing another one); false when it is not a block.</summary>
    public bool BeginBlockEdit(string blockId)
    {
        if (Editor.Diagram.Elements.FirstOrDefault(element => element.Id == blockId) is not BlockElement)
        {
            return false;
        }

        CloseBlockEdit();
        var box = new BlockEditBox(Editor, blockId);
        box.Committed += (_, _) => CloseBlockEdit();
        box.Cancelled += (_, _) => CloseBlockEdit();
        Theme.Apply(box, _palette);
        BlockEdit = box;
        Controls.Add(box);
        PlaceBlockEdit();
        box.Focus();
        return true;
    }

    /// <summary>Closes the edit box without changing the diagram.</summary>
    public void CloseBlockEdit()
    {
        if (BlockEdit is not { } box)
        {
            return;
        }

        BlockEdit = null;
        bool hadFocus = box.ContainsFocus;
        Controls.Remove(box);
        box.Dispose();
        if (hadFocus)
        {
            Focus();
        }
    }

    // Keeps the edit box under its block when the view or the diagram changes.
    private void PlaceBlockEdit()
    {
        if (BlockEdit is not { } box)
        {
            return;
        }

        if (Editor.Diagram.Elements.FirstOrDefault(element => element.Id == box.BlockId) is not BlockElement block)
        {
            CloseBlockEdit();
            return;
        }

        GridRectangle bounds = new ElementGeometry(block).Bounds;
        PointF at = GridToScreen(bounds.X, bounds.Y + bounds.Height + 0.4);
        int x = Math.Clamp((int)at.X, 0, Math.Max(0, ClientSize.Width - box.Width));
        int y = Math.Clamp((int)at.Y, 0, Math.Max(0, ClientSize.Height - box.Height));
        box.Location = new Point(x, y);
    }

    /// <summary>What lies under <paramref name="point"/> (client pixels): a port, a sign of a summing junction, an element body or a wire, in that order.</summary>
    public CanvasHit HitTest(Point point)
    {
        Diagram diagram = Editor.Diagram;
        float scale = (float)View.Transform.Scale;
        float portReach = Math.Max(PortRadius * scale, LogicalToDeviceUnits(6));
        CanvasHit? port = null;
        float best = float.MaxValue;
        foreach (Element element in diagram.Elements)
        {
            var geometry = new ElementGeometry(element);
            foreach (ElementPort candidate in geometry.Ports)
            {
                GridPoint at = geometry.PortPosition(candidate.Reference);
                float distance = Distance(point, GridToScreen(at.X, at.Y));
                if (distance <= portReach && distance < best)
                {
                    (port, best) = (new CanvasHit.Port(candidate.Reference), distance);
                }
            }
        }

        // A loose end is grabbed anywhere along it, the tip included.
        float stubReach = Math.Max((HandleRadius + 0.15F) * scale, LogicalToDeviceUnits(8));
        foreach (PortStub stub in Stubs)
        {
            PointF a = GridToScreen(stub.Start.X, stub.Start.Y);
            PointF b = GridToScreen(stub.End.X, stub.End.Y);
            (float distance, _) = SegmentDistance(point, a, b);
            if (distance <= stubReach && distance < best)
            {
                (port, best) = (new CanvasHit.Port(stub.Port), distance);
            }
        }

        // A sign lies next to the port of its input: the nearer of the two wins.
        float signReach = Math.Max(SumSignHitRadius * scale, LogicalToDeviceUnits(6));
        for (int i = diagram.Elements.Length - 1; i >= 0; i--)
        {
            if (diagram.Elements[i] is not SumElement sum)
            {
                continue;
            }

            for (int input = 0; input < sum.Inputs.Length; input++)
            {
                PointF sign = SumSignPosition(sum.Inputs[input].Side, new ElementGeometry(sum).PortShift(PortRef.In(sum.Id, input)));
                float distance = Distance(point, GridToScreen(sum.Position.X + sign.X, sum.Position.Y + sign.Y));
                if (distance <= signReach && distance < best)
                {
                    (port, best) = (new CanvasHit.SumSign(sum.Id, input), distance);
                }
            }
        }

        if (port is not null)
        {
            return port;
        }

        // Later elements are drawn on top, so they are hit first.
        for (int i = diagram.Elements.Length - 1; i >= 0; i--)
        {
            Element element = diagram.Elements[i];
            if (element is BranchElement)
            {
                PointF center = GridToScreen(element.Position.X, element.Position.Y);
                if (Distance(point, center) <= Math.Max(BranchRadius * scale, LogicalToDeviceUnits(5)))
                {
                    return new CanvasHit.Element(element.Id);
                }

                continue;
            }

            GridRectangle bounds = new ElementGeometry(element).Bounds;
            PointF topLeft = GridToScreen(bounds.X, bounds.Y);
            if (new RectangleF(topLeft.X, topLeft.Y, bounds.Width * scale, bounds.Height * scale).Contains(point))
            {
                return new CanvasHit.Element(element.Id);
            }
        }

        float wireReach = Math.Max(0.4F * scale, LogicalToDeviceUnits(4));
        foreach (Engine.Diagrams.Wire wire in diagram.Wires)
        {
            if (!Routes.TryGetValue(wire.Id, out ImmutableArray<GridPoint> route))
            {
                continue;
            }

            for (int i = 1; i < route.Length; i++)
            {
                PointF a = GridToScreen(route[i - 1].X, route[i - 1].Y);
                PointF b = GridToScreen(route[i].X, route[i].Y);
                (float distance, float t) = SegmentDistance(point, a, b);
                if (distance <= wireReach)
                {
                    // Routes are axis-aligned on whole grid units, so the rounded projection stays on the wire.
                    GridPoint on = new(
                        (int)Math.Round(route[i - 1].X + ((route[i].X - route[i - 1].X) * t), MidpointRounding.AwayFromZero),
                        (int)Math.Round(route[i - 1].Y + ((route[i].Y - route[i - 1].Y) * t), MidpointRounding.AwayFromZero));
                    return new CanvasHit.Wire(wire.Id, on);
                }
            }
        }

        return new CanvasHit.None();
    }

    /// <summary>The mouse button went down at <paramref name="point"/> (also used by tests instead of real mouse messages).</summary>
    internal void PointerDown(Point point, bool shift)
    {
        if (ReadOnly)
        {
            return;
        }

        _pointer = point;
        _gestureStart = point;
        if (Editor.Tool != EditorTool.Select)
        {
            PlaceAt(point);
            return;
        }

        switch (HitTest(point))
        {
            case CanvasHit.Port port:
                if (Editor.BeginConnection(port.Reference, out _))
                {
                    _gesture = Gesture.Connecting;
                    _validPorts = ValidTargets(branch: null);
                    _drop = DropTarget.None;
                }

                break;
            case CanvasHit.SumSign sign:
                Editor.ToggleSumInputSign(sign.ElementId, sign.InputIndex);
                break;
            case CanvasHit.Element element:
                if (shift)
                {
                    Editor.SelectElement(element.ElementId, additive: true);
                }
                else if (!Editor.Selection.Contains(element.ElementId))
                {
                    Editor.SelectElement(element.ElementId);
                }

                _gesture = Gesture.Moving;
                _lastMoveGrid = ScreenToGrid(point);
                _moveCount++;
                _moveStartGrid = _lastMoveGrid;
                _moveStartDiagram = Editor.Diagram;
                _moveSelection = [.. Editor.Selection];
                _moveApplied = default;
                break;
            case CanvasHit.Wire wire:
                Editor.SelectWire(wire.WireId, wire.PointOnWire, additive: shift);
                _gesture = Gesture.Branching;
                _branchWireId = wire.WireId;
                _branchPoint = wire.PointOnWire;
                _validPorts = ValidTargets(branch: (wire.WireId, wire.PointOnWire));
                _drop = DropTarget.None;
                break;
            default:
                _gesture = Gesture.Frame;
                break;
        }

        Invalidate();
    }

    /// <summary>The mouse moved to <paramref name="point"/> with the button held (or not, for the ghost and the cursor).</summary>
    internal void PointerMove(Point point)
    {
        _pointer = point;
        switch (_gesture)
        {
            case Gesture.Moving:
                GridPoint grid = ScreenToGrid(point);
                if (grid != _lastMoveGrid && _moveStartDiagram is Diagram startDiagram)
                {
                    GridPoint raw = new(grid.X - _moveStartGrid.X, grid.Y - _moveStartGrid.Y);
                    AlignmentResult alignment = (ModifierKeys & Keys.Alt) != 0
                        ? AlignmentResult.None
                        : AlignmentGuides.Find(startDiagram, _moveSelection, raw);
                    GridPoint target = new(raw.X + alignment.Adjustment.X, raw.Y + alignment.Adjustment.Y);
                    Editor.MoveSelectionBy(new GridPoint(target.X - _moveApplied.X, target.Y - _moveApplied.Y), mergeKey: $"canvas-move-{_moveCount}");
                    _moveApplied = target;
                    _alignmentGuides = alignment.Guides;
                    _lastMoveGrid = grid;
                    Invalidate();
                }

                break;
            case Gesture.Idle:
                PreviewAt(point);
                CanvasHit hit = HitTest(point);
                Cursor = CursorFor(hit);
                SetHoverPort((hit as CanvasHit.Port)?.Reference);
                break;
            case Gesture.Connecting or Gesture.Branching:
                _drop = DropTargetAt(point);
                Cursor = _drop.Port is not null || _drop.WireId is not null ? Cursors.Hand : Cursors.Cross;
                Invalidate();
                break;
            default:
                Invalidate();
                break;
        }
    }

    /// <summary>The mouse button was released at <paramref name="point"/>.</summary>
    internal void PointerUp(Point point)
    {
        _pointer = point;
        Gesture gesture = _gesture;
        _gesture = Gesture.Idle;
        if (gesture == Gesture.Moving)
        {
            _moveStartDiagram = null;
            _alignmentGuides = [];
            Invalidate();
        }

        switch (gesture)
        {
            case Gesture.Connecting:
                DropTarget target = DropTargetAt(point);
                if (target.Port is PortRef port)
                {
                    Editor.CompleteConnection(port, out _);
                }
                else if (target.WireId is string wire && Editor.ConnectionStart is PortRef loose)
                {
                    // A loose input dropped on a wire: a node appears there and feeds the input.
                    Editor.ConnectFromWireBranch(wire, target.WirePoint, loose, out _);
                }

                Editor.CancelConnection();
                break;
            case Gesture.Branching:
                if (_branchWireId is string wireId && DropTargetAt(point).Port is PortRef branchTarget)
                {
                    Editor.ConnectFromWireBranch(wireId, _branchPoint, branchTarget, out _);
                }

                _branchWireId = null;
                break;
            case Gesture.Frame:
                Rectangle frame = Normalized(_gestureStart, point);
                if (frame.Width < 3 && frame.Height < 3)
                {
                    Editor.SetSelection([]);
                }
                else
                {
                    GridPoint a = ScreenToGrid(frame.Location);
                    GridPoint b = ScreenToGrid(new Point(frame.Right, frame.Bottom));
                    Editor.SelectInRectangle(new GridRectangle(a.X, a.Y, b.X - a.X, b.Y - a.Y));
                }

                break;
        }

        _drop = DropTarget.None;
        _validPorts = new HashSet<PortRef>();
        Invalidate();
    }

    // The input ports that can take the wire being pulled: from the pulled port (Connecting) or from a point of a wire (Branching).
    private HashSet<PortRef> ValidTargets((string WireId, GridPoint Point)? branch) => branch is not (string WireId, GridPoint Point) wireBranch
        ? [.. Editor.Diagram.Elements.SelectMany(element => element.Ports()).Select(port => port.Reference).Where(port => Editor.CanCompleteConnection(port, out _))]
        : [.. Editor.Diagram.Elements.SelectMany(element => element.Ports()).Select(port => port.Reference)
            .Where(port => port.Direction == PortDirection.Input && Editor.CanConnectFromWireBranch(wireBranch.WireId, wireBranch.Point, port))];

    private GridPoint PortGrid(PortRef port) => new ElementGeometry(Editor.Diagram.Elements.First(element => element.Id == port.ElementId)).PortPosition(port);

    // Where the wire would end if the mouse was released at point: on the nearest port that accepts it (also when the mouse is on
    // the element and not exactly on the port), or, for a loose input, on a wire.
    private DropTarget DropTargetAt(Point point)
    {
        float scale = (float)View.Transform.Scale;
        float reach = Math.Max((HandleRadius + 0.6F) * scale, LogicalToDeviceUnits(10));
        PortRef? best = null;
        float bestDistance = float.MaxValue;
        foreach (PortRef port in _validPorts)
        {
            GridPoint at = PortGrid(port);
            float distance = Distance(point, GridToScreen(at.X, at.Y));
            PortStub? stub = Stubs.Where(candidate => candidate.Port == port).Select(candidate => (PortStub?)candidate).FirstOrDefault();
            if (stub is PortStub loose)
            {
                distance = Math.Min(distance, SegmentDistance(point, GridToScreen(loose.Start.X, loose.Start.Y), GridToScreen(loose.End.X, loose.End.Y)).Distance);
            }

            if (distance <= reach && distance < bestDistance)
            {
                (best, bestDistance) = (port, distance);
            }
        }

        CanvasHit hit = HitTest(point);
        if (best is null && hit is CanvasHit.Element body)
        {
            // Dropped on an element: the nearest of its ports that accepts the wire.
            best = _validPorts.Where(port => port.ElementId == body.ElementId)
                .OrderBy(port => { GridPoint at = PortGrid(port); return Distance(point, GridToScreen(at.X, at.Y)); })
                .Select(port => (PortRef?)port)
                .FirstOrDefault();
        }

        if (best is PortRef found)
        {
            return new DropTarget(found, null, default);
        }

        if (Editor.ConnectionStart is { Direction: PortDirection.Input } start
            && hit is CanvasHit.Wire onWire && Editor.CanConnectFromWireBranch(onWire.WireId, onWire.PointOnWire, start))
        {
            return new DropTarget(null, onWire.WireId, onWire.PointOnWire);
        }

        return DropTarget.None;
    }

    private void SetHoverPort(PortRef? port)
    {
        if (port != _hoverPort)
        {
            _hoverPort = port;
            Invalidate();
        }
    }

    /// <summary>The cursor for what lies under the mouse and the current tool.</summary>
    internal Cursor CursorFor(CanvasHit hit) => Editor.Tool switch
    {
        EditorTool.Pan => Cursors.Hand,
        EditorTool.Select => hit switch
        {
            CanvasHit.Port or CanvasHit.Wire => Cursors.Cross,
            CanvasHit.SumSign => Cursors.Hand,
            CanvasHit.Element => Cursors.SizeAll,
            _ => Cursors.Default,
        },
        _ => Cursors.Cross,
    };

    private static Rectangle Normalized(Point a, Point b) =>
        Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    private static float Distance(PointF a, PointF b) => MathF.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    // Distance from p to the segment a–b and the position of the nearest point along it (0 at a, 1 at b).
    private static (float Distance, float T) SegmentDistance(PointF p, PointF a, PointF b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        float lengthSquared = (dx * dx) + (dy * dy);
        float t = lengthSquared < 0.0001F ? 0 : Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / lengthSquared, 0, 1);
        return (Distance(p, new PointF(a.X + (t * dx), a.Y + (t * dy))), t);
    }

    /// <summary>The data format of a palette tool dragged onto the canvas.</summary>
    public const string ToolDataFormat = "BlokLab.EditorTool";

    // The website shows the element being placed at 45 % opacity.
    private const int GhostAlpha = 115;

    /// <summary>A canvas showing the diagram of <paramref name="editor"/>.</summary>
    public DiagramCanvas(EditorState editor)
    {
        Editor = editor ?? throw new ArgumentNullException(nameof(editor));
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleName = Ui.EditorCanvasLabel;
        AccessibleRole = AccessibleRole.Graphic;
        Editor.Changed += OnEditorChanged;
        AllowDrop = DropSupport.Available;
    }

    private bool _readOnly;
    private float _highlightStrength = 1F;

    /// <summary>
    /// A picture only, as the thumbnail of a solution step: no grid, ports or loose ends, the mouse and the keyboard
    /// change nothing and the diagram is fitted again whenever the size changes.
    /// </summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            TabStop = !value;
            AllowDrop = !value && DropSupport.Available;
            FitToView();
            Invalidate();
        }
    }

    /// <summary>Marks that stay on the picture (the new and changed elements of a step), before those of the editor.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<DiagramHighlight> FixedHighlights { get; set; } = [];


    /// <summary>How strongly the marks of <see cref="FixedHighlights"/> show, 0 (the normal colours) to 1 (the full marks); a step player fades them in.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public float HighlightStrength
    {
        get => _highlightStrength;
        set
        {
            _highlightStrength = Math.Clamp(value, 0F, 1F);
            Invalidate();
        }
    }

    // The colour of a mark at the current strength: between the colour the element has without it and the full mark.
    private Color Faded(Color mark, Color rest)
    {
        float t = _highlightStrength;
        return t >= 1F ? mark : Color.FromArgb(
            (int)Math.Round(rest.A + ((mark.A - rest.A) * t)),
            (int)Math.Round(rest.R + ((mark.R - rest.R) * t)),
            (int)Math.Round(rest.G + ((mark.G - rest.G) * t)),
            (int)Math.Round(rest.B + ((mark.B - rest.B) * t)));
    }

    /// <summary>The height a thumbnail needs for <paramref name="width"/> pixels: the shape of the diagram, within limits.</summary>
    public int ThumbnailHeight(int width)
    {
        GridRectangle bounds = DiagramBounds.GetBounds(Editor.Diagram);
        double shape = (bounds.Height + 2d) / Math.Max(1, bounds.Width + 2);
        return Math.Clamp((int)Math.Ceiling(width * shape), LogicalToDeviceUnits(90), LogicalToDeviceUnits(260));
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize) =>
        ReadOnly && proposedSize.Width > 0
            ? new Size(proposedSize.Width, ThumbnailHeight(proposedSize.Width))
            : base.GetPreferredSize(proposedSize);

    /// <summary>The element that would be placed where the cursor is (the ghost), or null.</summary>
    public Element? Preview => _previewPosition is GridPoint position ? Editor.CreatePreviewElement(position) : null;

    /// <summary>Shows the ghost of the current placement tool at the grid point under <paramref name="point"/>; null hides it.</summary>
    public void PreviewAt(Point? point)
    {
        GridPoint? position = point is Point p && Editor.CreatePreviewElement(default) is not null ? Editor.TidyPosition(ScreenToGrid(p)) : null;
        if (position != _previewPosition)
        {
            _previewPosition = position;
            Invalidate();
        }
    }

    /// <summary>Places an element of the current placement tool at the grid point under <paramref name="point"/>; null when the tool places nothing.</summary>
    public Element? PlaceAt(Point point)
    {
        if (Editor.CreatePreviewElement(default) is null)
        {
            return null;
        }

        // The element lands tidy (centred, in line with its neighbours, not on top of another) and is selected; the tool goes back
        // to selecting, so that the loose ends of the new element can be grabbed at once (Shift keeps the tool for several elements).
        Element placed = Editor.PlaceElement(Editor.TidyPosition(ScreenToGrid(point)));
        _previewPosition = null;
        Editor.SelectElement(placed.Id);
        if ((ModifierKeys & Keys.Shift) == 0)
        {
            Editor.SetTool(EditorTool.Select);
        }

        return placed;
    }

    /// <summary>Drops <paramref name="tool"/> from the palette at <paramref name="point"/>: chooses the tool and places its element.</summary>
    public Element? DropTool(EditorTool tool, Point point)
    {
        Editor.SetTool(tool);
        return PlaceAt(point);
    }

    private static EditorTool? ToolOf(IDataObject? data) =>
        data?.GetData(ToolDataFormat) is string name && Enum.TryParse(name, out EditorTool tool) ? tool : null;

    protected override void OnDragEnter(DragEventArgs drgevent)
    {
        base.OnDragEnter(drgevent);
        OnDragOver(drgevent);
    }

    protected override void OnDragOver(DragEventArgs drgevent)
    {
        base.OnDragOver(drgevent);
        if (ToolOf(drgevent.Data) is EditorTool tool)
        {
            drgevent.Effect = DragDropEffects.Copy;
            if (Editor.Tool != tool)
            {
                Editor.SetTool(tool);
            }

            PreviewAt(PointToClient(new Point(drgevent.X, drgevent.Y)));
        }
        else
        {
            drgevent.Effect = DragDropEffects.None;
        }
    }

    protected override void OnDragDrop(DragEventArgs drgevent)
    {
        base.OnDragDrop(drgevent);
        if (ToolOf(drgevent.Data) is EditorTool tool)
        {
            DropTool(tool, PointToClient(new Point(drgevent.X, drgevent.Y)));
            Focus();
        }
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        PreviewAt(null);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        PreviewAt(null);
    }

    /// <summary>The editor whose diagram is drawn.</summary>
    public EditorState Editor { get; }

    /// <summary>The zoom and pan of the view (shared logic with the website).</summary>
    public CanvasViewState View { get; } = new();

    /// <summary>The largest scale when fitting, in pixels per grid unit at the current DPI.</summary>
    public float MaximumFitScale => DefaultScale * DeviceDpi / 96F;

    /// <summary>The smallest scale the editor fits a diagram to (60% of <see cref="MaximumFitScale"/>): a larger diagram is moved, not shrunk.</summary>
    public float MinimumFitScale => MaximumFitScale * MinimumFitShare;

    /// <summary>The colours in use.</summary>
    public ThemePalette Palette => _palette;

    /// <summary>Fits the whole diagram into the canvas (as „Dopasuj” on the website); a small one is centred at the default scale.</summary>
    public void FitToView()
    {
        if (ClientSize.Width <= 30 || ClientSize.Height <= 30)
        {
            return;
        }

        // The editor never shrinks a diagram below the readable minimum (a picture shows it whole).
        View.Fit(Editor.Diagram, ClientSize.Width, ClientSize.Height, padding: Math.Min(24, (Math.Min(ClientSize.Width, ClientSize.Height) / 2) - 1), maximumScale: MaximumFitScale, minimumScale: ReadOnly ? 0 : MinimumFitScale);
        _fitted = true;
        PlaceBlockEdit();
        Invalidate();
    }

    /// <summary>Screen position (client pixels) of a grid point.</summary>
    public PointF GridToScreen(double x, double y) =>
        new((float)((x * View.Transform.Scale) + View.Transform.OffsetX), (float)((y * View.Transform.Scale) + View.Transform.OffsetY));

    /// <summary>The grid point nearest to a screen position (client pixels).</summary>
    public GridPoint ScreenToGrid(Point point) => View.ToGridPoint(point.X, point.Y);

    /// <summary>Zooms by a mouse-wheel turn (<paramref name="wheelDelta"/> as in <see cref="MouseEventArgs.Delta"/>) around <paramref name="anchor"/>.</summary>
    public void ZoomAt(int wheelDelta, Point anchor)
    {
        // The website gets about 100 per notch, wheel down positive; Windows gives 120 per notch, wheel up positive.
        View.ZoomAt(-wheelDelta * 100d / SystemInformation.MouseWheelScrollDelta, anchor.X, anchor.Y);
        PlaceBlockEdit();
        Invalidate();
    }

    /// <summary>Moves the view by a screen distance.</summary>
    public void PanBy(int dx, int dy)
    {
        View.PanBy(dx, dy);
        PlaceBlockEdit();
        Invalidate();
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        Invalidate();
    }

    /// <summary>The routes of every wire of the current diagram (computed once per diagram).</summary>
    internal ImmutableDictionary<string, ImmutableArray<GridPoint>> Routes
    {
        get
        {
            if (!ReferenceEquals(_routedDiagram, Editor.Diagram))
            {
                _routes = WireRouter.RouteAll(Editor.Diagram);
                _routedDiagram = Editor.Diagram;
            }

            return _routes;
        }
    }

    /// <summary>The formula shown in a block: its value, or its name when it has none or the value cannot be read (as on the website).</summary>
    internal MathNode BlockFormula(BlockElement block)
    {
        string expression = block.Value ?? block.Name;
        if (!_formulas.TryGetValue(expression, out MathNode? node))
        {
            ParseResult parsed = ExprParser.Parse(expression);
            if (!parsed.IsSuccess)
            {
                parsed = ExprParser.Parse(block.Name);
            }

            node = parsed.IsSuccess ? DisplayBuilder.FromExpr(parsed.Value!) : new MathNode.Text(block.Name);
            _formulas[expression] = node;
        }

        return node;
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // The first drawing, and a diagram that has just become empty („Nowy schemat”), are fitted; edits keep the view.
        bool empty = Editor.Diagram.Elements.IsEmpty;
        if (!_fitted || (empty && !_wasEmpty))
        {
            _fitted = false;
            FitToView();
        }

        _wasEmpty = empty;
        PlaceBlockEdit();
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (!_fitted || ReadOnly)
        {
            FitToView();
        }
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        _fitted = false;
        FitToView();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!ReadOnly)
        {
            // Over a thumbnail the wheel scrolls the solution instead.
            ZoomAt(e.Delta, e.Location);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (ReadOnly)
        {
            return;
        }

        CommitOrCloseBlockEdit();
        Focus();
        if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && (_spaceDown || Editor.Tool == EditorTool.Pan)))
        {
            _panFrom = e.Location;
            Cursor = Cursors.SizeAll;
        }
        else if (e.Button == MouseButtons.Left)
        {
            PointerDown(e.Location, (ModifierKeys & Keys.Shift) != 0);
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left)
        {
            DoubleClickAt(e.Location);
        }
    }

    /// <summary>A double click at <paramref name="point"/>: opens the edit box of the block there (tests call it directly).</summary>
    internal bool DoubleClickAt(Point point) =>
        !ReadOnly && Editor.Tool == EditorTool.Select && HitTest(point) is CanvasHit.Element element && BeginBlockEdit(element.ElementId);

    // A click on the canvas commits the open edit box (as leaving the field on the website); a wrong text is dropped.
    private void CommitOrCloseBlockEdit()
    {
        if (BlockEdit is { } box && !box.Commit())
        {
            CloseBlockEdit();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (ReadOnly)
        {
            return;
        }

        if (_panFrom is { } from)
        {
            PanBy(e.X - from.X, e.Y - from.Y);
            _panFrom = e.Location;
        }
        else
        {
            PointerMove(e.Location);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_panFrom is not null)
        {
            _panFrom = null;
            Cursor = Cursors.Default;
        }
        else if (e.Button == MouseButtons.Left)
        {
            PointerUp(e.Location);
        }
        else if (e.Button == MouseButtons.Right)
        {
            ShowContextMenu(e.Location);
        }
    }

    /// <summary>The commands of the menu of the right mouse button for the block under <paramref name="point"/> (null when there is none): flip and the three sizes.</summary>
    internal ContextMenuStrip? BuildContextMenu(Point point)
    {
        if (Editor.Tool != EditorTool.Select || HitTest(point) is not CanvasHit.Element hit
            || Editor.Diagram.Elements.FirstOrDefault(element => element.Id == hit.ElementId) is not BlockElement block)
        {
            return null;
        }

        if (!Editor.Selection.Contains(block.Id))
        {
            Editor.SelectElement(block.Id);
        }

        BlockSize[] current = [.. Editor.Diagram.Elements.OfType<BlockElement>().Where(candidate => Editor.Selection.Contains(candidate.Id)).Select(candidate => candidate.Size).Distinct()];
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem(Ui.EditorContextFlip, null, (_, _) => Editor.FlipSelectedElements()) { Name = "flip" });
        foreach ((BlockSize size, string text) in new[] { (BlockSize.Small, Ui.EditorContextSizeSmall), (BlockSize.Normal, Ui.EditorContextSizeNormal), (BlockSize.Large, Ui.EditorContextSizeLarge) })
        {
            menu.Items.Add(new ToolStripMenuItem(text, null, (_, _) => Editor.SetSelectedBlockSize(size))
            {
                Name = $"size-{size}",
                Checked = current.Length == 1 && current[0] == size,
            });
        }

        return menu;
    }

    private void ShowContextMenu(Point point)
    {
        ContextMenuStrip? menu = BuildContextMenu(point);
        if (menu is null)
        {
            return;
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, point);
    }

    /// <summary>Handles a key (with modifiers, e.g. <c>Keys.Control | Keys.C</c>) as if it was pressed on the canvas (tests).</summary>
    internal void PressKey(Keys key) => OnKeyDown(new KeyEventArgs(key));

    /// <summary>Raised with a Polish message when a key could not do its job (e.g. an empty clipboard).</summary>
    public event EventHandler<string>? Notice;

    /// <summary>Raised with a picture when Ctrl+V finds a picture on the clipboard instead of text (a screenshot of a task); the receiver owns it.</summary>
    public event EventHandler<Bitmap>? ImagePasted;

    /// <summary>Reads a picture from the clipboard (null when there is none); tests replace the Windows clipboard.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<Bitmap?> ReadImage { get; set; } = BlokLab.WinForms.Controls.WindowsClipboard.GetImage;

    /// <summary>Copies text to the clipboard (true when copied); tests replace the Windows clipboard.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<string, bool> CopyText { get; set; } = BlokLab.WinForms.Controls.WindowsClipboard.SetText;

    /// <summary>Reads text from the clipboard (null when empty); tests replace the Windows clipboard.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<string?> ReadText { get; set; } = BlokLab.WinForms.Controls.WindowsClipboard.GetText;

    // Arrows, Tab, Enter and Escape belong to the canvas (they would otherwise move the focus or press a button).
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Tab or Keys.Enter or Keys.Escape
        || base.IsInputKey(keyData);

    // The keys of the website's canvas (DiagramCanvas.razor, KeyDown); listed in the shortcut help by MainForm.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        e.Handled = HandleKey(e.KeyCode, e.Control, e.Shift, e.Alt);
        if (e.Handled)
        {
            e.SuppressKeyPress = true;
            Invalidate();
        }
    }

    private bool HandleKey(Keys key, bool control, bool shift, bool alt)
    {
        if (key == Keys.Space)
        {
            _spaceDown = true;
            return true;
        }

        if (control)
        {
            switch (key)
            {
                case Keys.C:
                    if (Editor.CopySelection() is string script && !CopyText(script))
                    {
                        Notice?.Invoke(this, Ui.ClipboardWriteErrorWindows);
                    }

                    return true;
                case Keys.V:
                    if (ReadText() is null && ImagePasted is not null && ReadImage() is { } pasted)
                    {
                        ImagePasted(this, pasted);
                        return true;
                    }

                    string? text = ReadText();
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        Notice?.Invoke(this, Ui.ClipboardEmptyWindows);
                    }
                    else if (!Editor.PasteSelection(text, out string? pasteError))
                    {
                        Notice?.Invoke(this, pasteError ?? Ui.ClipboardEmptyWindows);
                    }

                    return true;
                case Keys.D:
                    if (!Editor.DuplicateSelection(out string? duplicateError) && duplicateError is not null)
                    {
                        Notice?.Invoke(this, duplicateError);
                    }

                    return true;
                case Keys.I:
                    Editor.FlipSelectedElements();
                    return true;
                case Keys.D0 or Keys.NumPad0:
                    FitToView();
                    return true;
                case Keys.Oemplus or Keys.Add:
                    ZoomAt(SystemInformation.MouseWheelScrollDelta, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
                    return true;
                case Keys.OemMinus or Keys.Subtract:
                    ZoomAt(-SystemInformation.MouseWheelScrollDelta, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
                    return true;
                default:
                    return false;
            }
        }

        if (alt)
        {
            return false;
        }

        int step = shift ? 5 : 1;
        GridPoint? delta = key switch
        {
            Keys.Left => new GridPoint(-step, 0),
            Keys.Right => new GridPoint(step, 0),
            Keys.Up => new GridPoint(0, -step),
            Keys.Down => new GridPoint(0, step),
            _ => null,
        };
        if (delta is GridPoint move)
        {
            Editor.MoveSelectionBy(move);
            return true;
        }

        EditorTool? quick = key switch
        {
            Keys.U => EditorTool.AddInput,
            Keys.G => EditorTool.AddBlock,
            Keys.S => EditorTool.AddSum,
            Keys.Y => EditorTool.AddOutput,
            _ => null,
        };
        if (quick is EditorTool tool)
        {
            GridPoint at = ScreenToGrid(_pointer ?? new Point(ClientSize.Width / 2, ClientSize.Height / 2));
            if (!Editor.AddQuickChainElement(tool, at, out string? error))
            {
                Notice?.Invoke(this, error ?? Ui.EditorQuickChainConnectionError);
            }

            return true;
        }

        switch (key)
        {
            case Keys.Tab:
                Editor.SelectNextElement(shift);
                return true;
            case Keys.H:
                QuickFeedback();
                return true;
            case Keys.Enter when Editor.Selection.Count == 1
                && Editor.Diagram.Elements.FirstOrDefault(element => Editor.Selection.Contains(element.Id)) is BlockElement block:
                BeginBlockEdit(block.Id);
                return true;
            case Keys.Delete or Keys.Back:
                Editor.DeleteSelection();
                return true;
            case Keys.Escape:
                _gesture = Gesture.Idle;
                _drop = DropTarget.None;
                _validPorts = new HashSet<PortRef>();
                Editor.CancelConnection();
                Editor.SetTool(EditorTool.Select);
                return true;
            default:
                return false;
        }
    }

    // H: a feedback loop from the selected wire (or branch dot) to the selected summing junction, as on the website.
    private void QuickFeedback()
    {
        Element[] selected = [.. Editor.Diagram.Elements.Where(element => Editor.Selection.Contains(element.Id))];
        string[] sums = [.. selected.OfType<SumElement>().Select(sum => sum.Id)];
        string[] branches = [.. selected.OfType<BranchElement>().Select(branch => branch.Id)];
        string? wireId = Editor.SelectedWireId;
        string? sumId = sums.Length == 1 ? sums[0] : null;
        string? branchId = wireId is null && branches.Length == 1 ? branches[0] : null;
        if (sumId is not null && ((wireId is not null && Editor.SelectedWirePosition is not null) || branchId is not null))
        {
            if (!Editor.CreateQuickFeedbackLoop(wireId, Editor.SelectedWirePosition, branchId, sumId, out string? error))
            {
                Notice?.Invoke(this, error ?? Ui.EditorQuickFeedbackSelectionError);
            }
        }
        else
        {
            Notice?.Invoke(this, Ui.EditorQuickFeedbackSelectionError);
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.Space)
        {
            _spaceDown = false;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(_palette.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        Render(g);
    }

    private float _backdropOpacity = 0.4F;

    /// <summary>A picture drawn under the diagram, fitted to its extent (the photo it was recognised from); the owner disposes it.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Bitmap? Backdrop
    {
        get => _backdrop;
        set
        {
            _backdrop = value;
            Invalidate();
        }
    }

    private Bitmap? _backdrop;

    /// <summary>How opaque the backdrop is, 0 (invisible) to 1.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public float BackdropOpacity
    {
        get => _backdropOpacity;
        set
        {
            _backdropOpacity = Math.Clamp(value, 0F, 1F);
            Invalidate();
        }
    }

    // The backdrop picture, half transparent, inside the extent of the diagram plus one grid unit.
    private void DrawBackdrop(Graphics g)
    {
        if (_backdrop is not { } image || _backdropOpacity <= 0F || Editor.Diagram.Elements.IsEmpty)
        {
            return;
        }

        GridRectangle bounds = DiagramBounds.GetBounds(Editor.Diagram);
        PointF a = GridToScreen(bounds.X - 1, bounds.Y - 1);
        PointF b = GridToScreen(bounds.X + bounds.Width + 1, bounds.Y + bounds.Height + 1);
        var area = RectangleF.FromLTRB(a.X, a.Y, b.X, b.Y);
        float fit = Math.Min(area.Width / image.Width, area.Height / image.Height);
        float width = image.Width * fit;
        float height = image.Height * fit;
        var target = new Rectangle((int)(area.X + ((area.Width - width) / 2)), (int)(area.Y + ((area.Height - height) / 2)), (int)width, (int)height);
        using var attributes = new System.Drawing.Imaging.ImageAttributes();
        attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = _backdropOpacity });
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }

    private IReadOnlySet<string> _uncertain = new HashSet<string>();

    /// <summary>Ids of the elements a photo recognition was unsure about: they get an orange dashed frame and a „?” until they are confirmed.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlySet<string> UncertainIds
    {
        get => _uncertain;
        set
        {
            _uncertain = value ?? new HashSet<string>();
            Invalidate();
        }
    }

    // The orange dashed frame and the „?” badge of an element that is still to be checked.
    private void DrawUncertain(Graphics g, Element element, float scale)
    {
        RectangleF frame;
        if (element is BranchElement)
        {
            PointF center = GridToScreen(element.Position.X, element.Position.Y);
            float r = Math.Max(BranchRadius * scale * 2, LogicalToDeviceUnits(8));
            frame = new RectangleF(center.X - r, center.Y - r, 2 * r, 2 * r);
        }
        else
        {
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            PointF topLeft = GridToScreen(bounds.X, bounds.Y);
            float pad = LogicalToDeviceUnits(4);
            frame = new RectangleF(topLeft.X - pad, topLeft.Y - pad, (bounds.Width * scale) + (2 * pad), (bounds.Height * scale) + (2 * pad));
        }

        using var pen = new Pen(UncertainColor, Math.Max(2F, LogicalToDeviceUnits(2))) { DashStyle = DashStyle.Dash };
        g.DrawRectangle(pen, frame.X, frame.Y, frame.Width, frame.Height);
        float badge = LogicalToDeviceUnits(16);
        var circle = new RectangleF(frame.Right - (badge / 2), frame.Top - (badge / 2), badge, badge);
        using var fill = new SolidBrush(UncertainColor);
        g.FillEllipse(fill, circle);
        using var font = new Font(Font.FontFamily, badge * 0.55F, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("?", font, Brushes.White, circle, format);
    }

    /// <summary>The orange of the uncertain-place frame.</summary>
    internal static Color UncertainColor { get; } = Color.FromArgb(255, 230, 126, 34);

    /// <summary>Draws the canvas (grid, wires, elements or the empty hint) on <paramref name="g"/>; also used to render into a bitmap.</summary>
    public void Render(Graphics g)
    {
        ArgumentNullException.ThrowIfNull(g);
        float scale = (float)View.Transform.Scale;
        DrawBackdrop(g);
        if (!ReadOnly && _showGrid)
        {
            DrawGrid(g, scale);
        }

        Diagram diagram = Editor.Diagram;
        if (diagram.Elements.IsEmpty)
        {
            if (Preview is null)
            {
                DrawEmptyHint(g);
            }

            DrawGhost(g, diagram, scale);
            return;
        }

        foreach (Wire wire in diagram.Wires)
        {
            if (Routes.TryGetValue(wire.Id, out ImmutableArray<GridPoint> route) && route.Length >= 2)
            {
                bool selected = Editor.SelectedWireId == wire.Id;
                (Color color, float width) = HighlightOf(wire.Id, wires: true) is HighlightStyle style
                    ? (Faded(HighlightColor(style), _palette.TextMuted), HighlightWidth(style, wire: true))
                    : selected ? (_palette.Accent, SelectedWireWidth) : (_palette.TextMuted, WireWidth);
                DrawWire(g, route, color, width * scale);
            }
        }

        foreach (Element element in diagram.Elements)
        {
            DrawElement(g, diagram, element, scale, Editor.Selection.Contains(element.Id));
        }

        foreach (Element element in diagram.Elements.Where(element => _uncertain.Contains(element.Id)))
        {
            DrawUncertain(g, element, scale);
        }

        if (ReadOnly)
        {
            return;
        }

        DrawStubs(g, Stubs, scale);
        DrawGhost(g, diagram, scale);
        DrawGestures(g, diagram);
    }

    // The selection frame and the wire being dragged out of a port or a wire (dashed, in the accent colour).
    private void DrawGestures(Graphics g, Diagram diagram)
    {
        if (Frame is Rectangle frame)
        {
            using var fill = new SolidBrush(Color.FromArgb(30, _palette.Accent));
            using var pen = new Pen(_palette.Accent, 1F) { DashStyle = DashStyle.Dash };
            g.FillRectangle(fill, frame);
            g.DrawRectangle(pen, frame);
        }

        DrawAlignmentGuides(g);
        DrawConnectionDraft(g, diagram);
    }

    // Dashed lines in the accent colour through the centres that line up with another element.
    private void DrawAlignmentGuides(Graphics g)
    {
        if (_alignmentGuides.IsEmpty)
        {
            return;
        }

        using var pen = new Pen(_palette.Accent, 1F) { DashStyle = DashStyle.Dash };
        foreach (AlignmentGuide guide in _alignmentGuides)
        {
            PointF from = guide.Vertical ? GridToScreen(guide.Position, guide.Start) : GridToScreen(guide.Start, guide.Position);
            PointF to = guide.Vertical ? GridToScreen(guide.Position, guide.End) : GridToScreen(guide.End, guide.Position);
            g.DrawLine(pen, from, to);
        }
    }

    // The loose ends of the free ports: a short wire with a round handle at its tip, which is grabbed and pulled to a port.
    // While a wire is pulled, the ends that can take it are marked and the others fade.
    private void DrawStubs(Graphics g, IEnumerable<PortStub> stubs, float scale, bool ghost = false)
    {
        float width = Math.Max(1.5F, WireWidth * scale);
        float radius = Math.Max(4F, HandleRadius * scale);
        bool pulling = IsConnecting;
        Color accent = _palette.Accent;
        foreach (PortStub stub in stubs)
        {
            if (pulling && Editor.ConnectionStart == stub.Port)
            {
                continue;
            }

            bool valid = !pulling || _validPorts.Contains(stub.Port);
            bool hover = !pulling && stub.Port == _hoverPort;
            bool target = pulling && _drop.Port == stub.Port;
            Color line = valid ? _palette.TextMuted : Color.FromArgb(70, _palette.TextMuted);
            PointF a = GridToScreen(stub.Start.X, stub.Start.Y);
            PointF b = GridToScreen(stub.End.X, stub.End.Y);
            using (var pen = new Pen(ghost ? Color.FromArgb(GhostAlpha, line) : line, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, a, b);
            }

            if (stub.Port.Direction == PortDirection.Input)
            {
                DrawArrowHead(g, b, a, ghost ? Color.FromArgb(GhostAlpha, line) : line, width);
            }

            if (!valid)
            {
                continue;
            }

            RectangleF handle = new(b.X - radius, b.Y - radius, 2 * radius, 2 * radius);
            Color outline = ghost ? Color.FromArgb(GhostAlpha, accent) : accent;
            using var fill = new SolidBrush(hover || target ? outline : ghost ? Color.FromArgb(GhostAlpha, _palette.Surface) : _palette.Surface);
            using var ring = new Pen(outline, hover || target || pulling ? 2.5F : 1.75F);
            g.FillEllipse(fill, handle);
            g.DrawEllipse(ring, handle);
        }
    }

    // The wire being pulled: an orthogonal route (the one the finished wire would get when the mouse is over a port that takes it),
    // a node where it would join a wire, and a round end under the mouse.
    private void DrawConnectionDraft(Graphics g, Diagram diagram)
    {
        if (!IsConnecting || _pointer is not Point pointer)
        {
            return;
        }

        float scale = (float)View.Transform.Scale;
        GridPoint mouse = ScreenToGrid(pointer);
        ImmutableArray<GridPoint> route;
        if (_gesture == Gesture.Connecting && Editor.ConnectionStart is PortRef start)
        {
            route = ConnectionDraft.FromPort(diagram, start, _drop.WireId is not null ? _drop.WirePoint : mouse, _drop.Port);
        }
        else if (_gesture == Gesture.Branching)
        {
            route = ConnectionDraft.FromWirePoint(_branchPoint, _drop.Port is PortRef port ? PortGrid(port) : mouse);
        }
        else
        {
            return;
        }

        PointF first = GridToScreen(route[0].X, route[0].Y);
        if (route.Length < 2 || Distance(first, pointer) <= 3)
        {
            return;
        }

        using (var pen = new Pen(_palette.Accent, Math.Max(2F, 0.14F * scale)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            g.DrawLines(pen, [.. route.Select(point => GridToScreen(point.X, point.Y))]);
        }

        // A node where the wire would join another wire (or leave one), a plain round end when the mouse is over nothing.
        float dot = Math.Max(3F, BranchRadius * scale);
        using var brush = new SolidBrush(_palette.Accent);
        if (_drop.WireId is not null)
        {
            PointF node = GridToScreen(_drop.WirePoint.X, _drop.WirePoint.Y);
            g.FillEllipse(brush, node.X - dot, node.Y - dot, 2 * dot, 2 * dot);
        }
        else if (_drop.Port is null)
        {
            PointF tip = GridToScreen(route[^1].X, route[^1].Y);
            g.FillEllipse(brush, tip.X - (dot * 0.8F), tip.Y - (dot * 0.8F), 1.6F * dot, 1.6F * dot);
        }
    }

    // The element being placed, half transparent, in the palette colours with an alpha channel.
    private void DrawGhost(Graphics g, Diagram diagram, float scale)
    {
        if (Preview is not Element ghost)
        {
            return;
        }

        ThemePalette solid = _palette;
        _palette = solid with
        {
            Surface = Color.FromArgb(GhostAlpha, solid.Surface),
            Text = Color.FromArgb(GhostAlpha, solid.Text),
            TextMuted = Color.FromArgb(GhostAlpha, solid.TextMuted),
        };
        try
        {
            DrawElement(g, diagram, ghost, scale, selected: false);
            DrawStubs(g, PortStub.OfElement(diagram, ghost), scale, ghost: true);
        }
        finally
        {
            _palette = solid;
        }
    }

    // A dot every two grid units, only where the canvas is visible; left out when the dots would merge.
    private void DrawGrid(Graphics g, float scale)
    {
        float step = GridStep * scale;
        if (step < 6)
        {
            return;
        }

        float radius = Math.Max(0.75F, GridDotRadius * scale);
        using var brush = new SolidBrush(Color.FromArgb(153, _palette.Border));
        double firstX = Math.Floor(-View.Transform.OffsetX / scale / GridStep) * GridStep;
        double firstY = Math.Floor(-View.Transform.OffsetY / scale / GridStep) * GridStep;
        for (double y = firstY; ; y += GridStep)
        {
            PointF row = GridToScreen(firstX, y + 0.12);
            if (row.Y > ClientSize.Height + step)
            {
                break;
            }

            for (double x = firstX; ; x += GridStep)
            {
                PointF dot = GridToScreen(x + 0.12, y + 0.12);
                if (dot.X > ClientSize.Width + step)
                {
                    break;
                }

                g.FillEllipse(brush, dot.X - radius, dot.Y - radius, 2 * radius, 2 * radius);
            }
        }
    }

    private void DrawEmptyHint(Graphics g)
    {
        Rectangle area = ClientRectangle;
        area.Inflate(-LogicalToDeviceUnits(24), 0);
        TextRenderer.DrawText(g, Ui.EditorCanvasEmpty, Font, area, _palette.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    // The first highlight (from the solution panel) that contains the element or wire, or null.
    private HighlightStyle? HighlightOf(string id, bool wires)
    {
        foreach (DiagramHighlight highlight in FixedHighlights.Concat(Editor.Highlights))
        {
            if ((wires ? highlight.WireIds : highlight.ElementIds).Contains(id))
            {
                return highlight.Style;
            }
        }

        return null;
    }

    /// <summary>The colour of a highlight (docs/UX.md §3, the website's <c>--bl-hl-*</c>).</summary>
    internal Color HighlightColor(HighlightStyle style) => style switch
    {
        HighlightStyle.New => _palette.HlNew,
        HighlightStyle.Replaced => _palette.HlReplaced,
        HighlightStyle.Affected => _palette.HlAffected,
        _ => _palette.HlPath,
    };

    // Line widths of the website's .hl-* rules: a highlight is thicker, not only another colour.
    private static float HighlightWidth(HighlightStyle style, bool wire) => style switch
    {
        HighlightStyle.New => 0.22F,
        HighlightStyle.Affected => 0.18F,
        HighlightStyle.Replaced => wire ? WireWidth : OutlineWidth,
        _ => wire ? 0.22F : 0.2F,
    };

    private void DrawWire(Graphics g, ImmutableArray<GridPoint> route, Color color, float width)
    {
        PointF[] points = [.. route.Select(p => GridToScreen(p.X, p.Y))];
        using var pen = new Pen(color, Math.Max(1F, width)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, points);
        DrawArrowHead(g, points[^2], points[^1], color, Math.Max(1F, width));
    }

    // The website's marker: a triangle four stroke widths long, its tip half a stroke width past the end of the line.
    private static void DrawArrowHead(Graphics g, PointF from, PointF to, Color color, float strokeWidth)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = MathF.Sqrt((dx * dx) + (dy * dy));
        if (length < 0.001F)
        {
            return;
        }

        float ux = dx / length;
        float uy = dy / length;
        float size = 4 * strokeWidth;
        PointF tip = new(to.X + (ux * 0.5F * strokeWidth), to.Y + (uy * 0.5F * strokeWidth));
        PointF back = new(tip.X - (ux * size), tip.Y - (uy * size));
        PointF left = new(back.X - (uy * size / 2), back.Y + (ux * size / 2));
        PointF right = new(back.X + (uy * size / 2), back.Y - (ux * size / 2));
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, [tip, left, right]);
    }

    private void DrawElement(Graphics g, Diagram diagram, Element element, float scale, bool selected)
    {
        HighlightStyle? highlight = HighlightOf(element.Id, wires: false);
        Color outline = highlight is HighlightStyle style ? Faded(HighlightColor(style), selected ? _palette.Accent : _palette.Text) : selected ? _palette.Accent : _palette.Text;
        float outlineWidth = Math.Max(1F, (highlight is HighlightStyle h ? HighlightWidth(h, wire: false) : selected ? SelectedOutlineWidth : OutlineWidth) * scale);
        float x = element.Position.X;
        float y = element.Position.Y;
        switch (element)
        {
            case BlockElement block:
                DrawBlock(g, block, scale, outline, outlineWidth);
                break;
            case SumElement sum:
                DrawSum(g, sum, scale, outline, outlineWidth);
                break;
            case BranchElement:
                {
                    PointF center = GridToScreen(x, y);
                    float r = BranchRadius * scale;
                    using var brush = new SolidBrush(highlight is not null || selected ? outline : _palette.Text);
                    g.FillEllipse(brush, center.X - r, center.Y - r, 2 * r, 2 * r);
                    break;
                }

            case InputElement or OutputElement:
                {
                    PointF[] arrow = [.. new (float X, float Y)[] { (0, 0.25F), (2, 0.25F), (3, 1), (2, 1.75F), (0, 1.75F) }.Select(p => GridToScreen(x + p.X, y + p.Y))];
                    using (var fill = new SolidBrush(_palette.Surface))
                    {
                        g.FillPolygon(fill, arrow);
                    }

                    using (var pen = new Pen(outline, outlineWidth) { LineJoin = LineJoin.Round })
                    {
                        g.DrawPolygon(pen, arrow);
                    }

                    DrawLabel(g, element.Name, x + 1.4F, y + 1.35F, LabelSize * scale);
                    break;
                }
        }

        // Sums and pickoffs numbered by a reduction show their number ("węzeł 3" in the step text).
        if (element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is int nodeNumber)
        {
            string text = nodeNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (element is SumElement)
            {
                DrawLabel(g, text, x + 1, y - 0.3F, LabelSize * scale);
            }
            else
            {
                DrawLabel(g, text, x + 0.7F, y - 0.55F, LabelSize * scale);
            }
        }

        if (!ReadOnly)
        {
            DrawPorts(g, diagram, element, scale);
        }

        if (element is SumElement signs)
        {
            DrawSumSigns(g, signs, scale);
        }
    }

    private void DrawBlock(Graphics g, BlockElement block, float scale, Color outline, float outlineWidth)
    {
        GridRectangle bounds = new ElementGeometry(block).Bounds;
        PointF topLeft = GridToScreen(bounds.X, bounds.Y);
        RectangleF rect = new(topLeft.X, topLeft.Y, bounds.Width * scale, bounds.Height * scale);
        using (GraphicsPath path = RoundedRectangle.Path(rect, BlockRadius * scale))
        {
            using var fill = new SolidBrush(_palette.Surface);
            using var pen = new Pen(outline, outlineWidth);
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        if (block.Value is not null)
        {
            DrawLabel(g, block.Name, bounds.X + (bounds.Width / 2F), bounds.Y - 0.45F, LabelSize * scale);
        }

        if (BlockFormulaLayout(block, rect, scale) is { } layout)
        {
            float left = layout.Area.Left + ((layout.Area.Width - layout.Box.Width) / 2);
            float baseline = layout.Area.Top + ((layout.Area.Height - layout.Box.Height) / 2) + layout.Box.Ascent;
            GraphicsState state = g.Save();
            g.SetClip(rect);
            _math.Draw(g, layout.Box, new PointF(left, baseline), _palette.Text);
            g.Restore(state);
        }

        // The short arrow at the edge of the block that shows the direction of the signal (beside the formula, not over it).
        (float x1, float y1, float x2, float y2) = block.Orientation switch
        {
            Orientation.Left => (1F, bounds.Height / 2F, 0.35F, bounds.Height / 2F),
            Orientation.Up => (bounds.Width / 2F, 1F, bounds.Width / 2F, 0.35F),
            Orientation.Down => (bounds.Width / 2F, bounds.Height - 1F, bounds.Width / 2F, bounds.Height - 0.35F),
            _ => (bounds.Width - 1F, bounds.Height / 2F, bounds.Width - 0.35F, bounds.Height / 2F),
        };
        DrawDirection(g, bounds.X + x1, bounds.Y + y1, bounds.X + x2, bounds.Y + y2, scale);
    }

    /// <summary>
    /// The formula of a block laid out to fit it: display style (fractions at full size), at most the size of ordinary text,
    /// in the block minus a small margin and the room of the direction arrow; null when the block is too small to show it.
    /// </summary>
    internal (MathBox Box, RectangleF Area)? BlockFormulaLayout(BlockElement block, RectangleF rect, float scale)
    {
        float inset = BlockFormulaInset * scale;
        float room = DirectionRoom * scale;
        RectangleF area = RectangleF.FromLTRB(rect.Left + inset, rect.Top + inset, rect.Right - inset, rect.Bottom - inset);
        area = block.Orientation switch
        {
            Orientation.Left => RectangleF.FromLTRB(rect.Left + room, area.Top, area.Right, area.Bottom),
            Orientation.Up => RectangleF.FromLTRB(area.Left, rect.Top + room, area.Right, area.Bottom),
            Orientation.Down => RectangleF.FromLTRB(area.Left, area.Top, area.Right, rect.Bottom - room),
            _ => RectangleF.FromLTRB(area.Left, area.Top, rect.Right - room, area.Bottom),
        };
        if (area.Width <= 2 || area.Height <= 2)
        {
            return null;
        }

        MathBox box = _math.MeasureToFit(BlockFormula(block), area.Size, Math.Max(MathLayout.MinimumSize, BlockFormulaSize * scale), display: true);
        return (box, area);
    }

    private void DrawSum(Graphics g, SumElement sum, float scale, Color outline, float outlineWidth)
    {
        float x = sum.Position.X;
        float y = sum.Position.Y;
        PointF center = GridToScreen(x + 1, y + 1);
        float r = SumRadius * scale;
        using (var fill = new SolidBrush(_palette.Surface))
        {
            g.FillEllipse(fill, center.X - r, center.Y - r, 2 * r, 2 * r);
        }

        using (var pen = new Pen(outline, outlineWidth))
        {
            g.DrawEllipse(pen, center.X - r, center.Y - r, 2 * r, 2 * r);

            // An input that shares its side stands at a corner: a short line leads from it to the circle.
            var geometry = new ElementGeometry(sum);
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                PortRef input = PortRef.In(sum.Id, index);
                if (geometry.PortShift(input) == 0)
                {
                    continue;
                }

                GridPoint port = geometry.PortPosition(input);
                PointF at = GridToScreen(port.X, port.Y);
                float dx = at.X - center.X;
                float dy = at.Y - center.Y;
                float length = MathF.Sqrt((dx * dx) + (dy * dy));
                if (length > r)
                {
                    g.DrawLine(pen, at, new PointF(center.X + (dx * r / length), center.Y + (dy * r / length)));
                }
            }
        }

        (float x1, float y1, float x2, float y2) = sum.Orientation switch
        {
            Orientation.Left => (0.2F, 1F, -0.75F, 1F),
            Orientation.Up => (1F, 0.2F, 1F, -0.75F),
            Orientation.Down => (1F, 1.8F, 1F, 2.75F),
            _ => (1.8F, 1F, 2.75F, 1F),
        };
        DrawDirection(g, x + x1, y + y1, x + x2, y + y2, scale);
        if (_sumStyle == SumStyle.FilledField)
        {
            DrawSumQuarters(g, sum, center, r, outline, outlineWidth);
        }
        else
        {
            DrawLabel(g, "Σ", x + 1, y + 1.3F, 1.2F * scale);
        }
    }

    // Polish textbooks: two diagonals divide the circle into quarters facing the four sides; the quarter of every negative input is black.
    private void DrawSumQuarters(Graphics g, SumElement sum, PointF center, float r, Color outline, float outlineWidth)
    {
        RectangleF circle = new(center.X - r, center.Y - r, 2 * r, 2 * r);
        using (var black = new SolidBrush(_palette.Text))
        {
            foreach (SumInput input in sum.Inputs.Where(input => input.Sign == Sign.Minus))
            {
                float start = input.Side switch
                {
                    Side.Right => -45F,
                    Side.Bottom => 45F,
                    Side.Left => 135F,
                    _ => 225F,
                };
                g.FillPie(black, circle, start, 90F);
            }
        }

        float d = r * 0.7071F;
        using var pen = new Pen(outline, outlineWidth);
        g.DrawLine(pen, center.X - d, center.Y - d, center.X + d, center.Y + d);
        g.DrawLine(pen, center.X + d, center.Y - d, center.X - d, center.Y + d);
    }

    // The signs of the inputs, drawn after the ports so that a port never hides a sign.
    private void DrawSumSigns(Graphics g, SumElement sum, float scale)
    {
        if (_sumStyle == SumStyle.FilledField)
        {
            return;
        }

        float x = sum.Position.X;
        float y = sum.Position.Y;
        var geometry = new ElementGeometry(sum);
        for (int index = 0; index < sum.Inputs.Length; index++)
        {
            SumInput input = sum.Inputs[index];
            PointF sign = SumSignPosition(input.Side, geometry.PortShift(PortRef.In(sum.Id, index)));
            DrawLabel(g, input.Sign == Sign.Plus ? "+" : "−", x + sign.X, y + sign.Y, LabelSize * scale);
        }
    }

    private void DrawDirection(Graphics g, float x1, float y1, float x2, float y2, float scale)
    {
        PointF from = GridToScreen(x1, y1);
        PointF to = GridToScreen(x2, y2);
        float width = Math.Max(1F, DirectionWidth * scale);
        using var pen = new Pen(_palette.TextMuted, width);
        g.DrawLine(pen, from, to);
        DrawArrowHead(g, from, to, _palette.TextMuted, width);
    }

    private void DrawPorts(Graphics g, Diagram diagram, Element element, float scale)
    {
        var geometry = new ElementGeometry(element);
        bool inDiagram = diagram.Elements.Any(e => e.Id == element.Id); // the ghost is not in the diagram: its ports are free
        float r = PortRadius * scale;
        if (r < 1.5F)
        {
            return;
        }

        using var free = new SolidBrush(_palette.Surface);
        using var connected = new SolidBrush(_palette.TextMuted);
        using var freeOutline = new Pen(_palette.TextMuted, 1F);
        using var connectedOutline = new Pen(_palette.Surface, 1F);
        foreach (ElementPort port in geometry.Ports)
        {
            GridPoint position = geometry.PortPosition(port.Reference);
            PointF center = GridToScreen(position.X, position.Y);
            bool isConnected = inDiagram && (port.Reference.Direction == PortDirection.Input
                ? diagram.IncomingWire(port.Reference) is not null
                : !diagram.OutgoingWires(port.Reference).IsEmpty);
            RectangleF circle = new(center.X - r, center.Y - r, 2 * r, 2 * r);
            g.FillEllipse(isConnected ? connected : free, circle);
            g.DrawEllipse(isConnected ? connectedOutline : freeOutline, circle);
        }
    }

    // Text centred on (x, baseline) in grid units, like SVG text with text-anchor="middle".
    private void DrawLabel(Graphics g, string text, float x, float baseline, float size)
    {
        if (size < 3)
        {
            return;
        }

        PointF at = GridToScreen(x, baseline);
        float width = _label.Width(text, size);
        using var brush = new SolidBrush(_palette.Text);
        _label.Draw(g, text, size, at.X - (width / 2), at.Y, brush);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Editor.Changed -= OnEditorChanged;
            _math.Dispose();
            _label.Dispose();
        }

        base.Dispose(disposing);
    }
}
