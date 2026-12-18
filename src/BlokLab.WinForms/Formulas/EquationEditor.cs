using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Globalization;
using BlokLab.Editing.Equations;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// An equation field like the equation editor of Word: the formula is drawn as it looks on paper while it is typed.
/// <c>/</c> (or the button „a/b”) makes a fraction with the bar, and the numerator and the denominator can be clicked or
/// reached with the arrows; <c>^</c> raises the exponent; empty places are dotted squares. The content lives in an
/// <see cref="EquationDocument"/>; <see cref="Text"/> is its text for the parser (<c>(a)/(b)</c>, <c>^(n)</c>).
/// </summary>
public sealed class EquationEditor : Control, IThemed
{
    private static readonly HashSet<string> FunctionNames = new(StringComparer.Ordinal) { "sin", "cos", "sinh", "cosh", "exp" };

    private readonly EquationDocument _document = new();
    private readonly Dictionary<(int Size, bool Italic), Font> _fonts = [];
    private readonly System.Windows.Forms.Timer _blink = new() { Interval = 530 };
    private Frame _frame = new();
    private ThemePalette _palette = Theme.Light;
    private float _scroll;
    private float _contentWidth;
    private bool _lit;
    private bool _caretShown = true;
    private EquationCaret? _error;
    private EquationCaret? _dragStart;

    /// <summary>An empty field.</summary>
    public EquationEditor()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.IBeam;
        _document.Changed += (_, _) =>
        {
            // A change makes the old error place stale; the owner marks the new one after parsing again.
            _error = null;
            Arrange();
            OnTextChanged(EventArgs.Empty);
        };
        ContextMenuStrip = BuildMenu();
        _blink.Tick += (_, _) =>
        {
            _caretShown = !_caretShown;
            Invalidate();
        };
    }

    /// <summary>Raised when the clipboard is held by another program and nothing was copied.</summary>
    public event EventHandler? CopyFailed;

    /// <summary>Copies text to the clipboard (false when it is busy); tests replace the Windows clipboard.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string, bool> CopyToClipboard { get; set; } = WindowsClipboard.SetText;

    /// <summary>Reads text from the clipboard (null when empty or busy); tests replace the Windows clipboard.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string?> ReadClipboard { get; set; } = WindowsClipboard.GetText;

    /// <summary>The content being edited.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EquationDocument Document => _document;

    /// <summary>The equation as text for the parser; setting it loads the text (exponents are raised again).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AllowNull]
    public override string Text
    {
        get => _document.ToText();
        set
        {
            _document.Load(value ?? "");
            ScrollToCaret();
        }
    }

    /// <summary>The grey hint shown while the field is empty.</summary>
    [Category("Appearance")]
    [DefaultValue("")]
    public string Placeholder { get; set; } = "";

    /// <summary>Where the caret is drawn (relative to the control), for tests.</summary>
    [Browsable(false)]
    public RectangleF CaretBounds => _frame.Slots.FirstOrDefault(slot => slot.Row == _document.Caret.Row && slot.Index == _document.Caret.Index) is { Row: not null } slot
        ? new RectangleF(slot.X - _scroll, slot.Top, 1, slot.Bottom - slot.Top)
        : RectangleF.Empty;

    /// <summary>The place of the error marked by <see cref="ShowErrorAt"/>; null when there is none.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EquationCaret? ErrorPlace => _error;

    /// <summary>Where the wavy underline of the error is drawn (relative to the control), empty without an error; for tests.</summary>
    [Browsable(false)]
    public RectangleF ErrorBounds => ErrorSpan() is { } span ? span with { X = span.X - _scroll } : RectangleF.Empty;

    /// <summary>
    /// Underlines with a red wave the element that wrote the character <paramref name="position"/> of <see cref="Text"/>
    /// (the position of a parse error, <see cref="EquationDocument.CaretAt"/>); null takes the underline away.
    /// </summary>
    public void ShowErrorAt(int? position)
    {
        _error = position is int at ? _document.CaretAt(at) : null;
        Invalidate();
    }

    /// <summary>Puts the caret before the element with the error (what a click on the message does).</summary>
    public void GoToError()
    {
        if (_error is { } place)
        {
            _document.MoveTo(place);
            Focus();
            ShowCaret();
        }
    }

    /// <summary>Inserts an empty fraction at the caret and puts the caret into the numerator.</summary>
    public void InsertFraction() => Edit(_document.InsertFraction);

    /// <summary>Inserts an empty exponent at the caret.</summary>
    public void InsertPower() => Edit(_document.InsertPower);

    /// <summary>Ctrl+C: the selection (or the whole equation) as on paper; false when nothing was copied.</summary>
    public bool Copy()
    {
        if (_document.IsEmpty)
        {
            return false;
        }

        if (CopyToClipboard(_document.CopyText()))
        {
            return true;
        }

        CopyFailed?.Invoke(this, EventArgs.Empty);
        return false;
    }

    /// <summary>Ctrl+X: copies the selection and deletes it (nothing without a selection).</summary>
    public void Cut()
    {
        if (_document.Selection is not null && Copy())
        {
            Edit(_document.Backspace);
        }
    }

    /// <summary>Ctrl+V: the text of the clipboard at the caret (in place of the selection); nothing when the clipboard is busy.</summary>
    public void Paste()
    {
        if (ReadClipboard() is { Length: > 0 } text)
        {
            Edit(() => _document.TypeText(text));
        }
    }

    /// <summary>Ctrl+Z: the equation before the last change.</summary>
    public void Undo() => Edit(() => _document.Undo());

    /// <summary>Ctrl+Y or Ctrl+Shift+Z: the last undone change again.</summary>
    public void Redo() => Edit(() => _document.Redo());

    /// <summary>Inserts characters with the caret at <paramref name="slot"/> (e.g. <c>sin(▯)</c>).</summary>
    public void InsertTemplate(string template, char slot) => Edit(() => _document.InsertTemplate(template, slot));

    /// <summary>Where the selection is highlighted (relative to the control), empty without a selection; for tests.</summary>
    [Browsable(false)]
    public RectangleF SelectionBounds => SelectionSpan() is { } span ? span with { X = span.X - _scroll } : RectangleF.Empty;

    /// <summary>Puts the caret at the place nearest to <paramref name="point"/> (what a click does).</summary>
    public void PlaceCaret(Point point)
    {
        if (PlaceAt(point) is { } place)
        {
            _document.MoveTo(place);
            ShowCaret();
        }
    }

    /// <summary>A drag of the mouse from <paramref name="start"/> to <paramref name="end"/>: selects in the row where it started.</summary>
    public void SelectBetween(Point start, Point end)
    {
        if (PlaceAt(start) is { } from && PlaceAt(end) is { } to)
        {
            _document.SelectBetween(from, to);
            ShowCaret();
        }
    }

    /// <summary>A double click at <paramref name="point"/>: the word or the number there.</summary>
    public void SelectWordAt(Point point)
    {
        if (PlaceAt(point) is { } place)
        {
            _document.SelectWordAt(place);
            ShowCaret();
        }
    }

    // The place of the caret nearest to the point.
    private EquationCaret? PlaceAt(Point point)
    {
        Slot? best = null;
        float bestCost = float.MaxValue;
        foreach (Slot slot in _frame.Slots)
        {
            float x = slot.X - _scroll;
            float dy = point.Y < slot.Top ? slot.Top - point.Y : point.Y > slot.Bottom ? point.Y - slot.Bottom : 0;
            float cost = (3 * dy) + Math.Abs(point.X - x) + (dy == 0 ? -slot.Depth * 0.5F : 0);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = slot;
            }
        }

        return best is { } found ? new EquationCaret(found.Row, found.Index) : null;
    }

    /// <summary>The colours the field is painted in.</summary>
    [Browsable(false)]
    public ThemePalette Palette => _palette;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.Back or Keys.Delete or Keys.Enter or Keys.Escape => true,
        _ => base.IsInputKey(keyData),
    };

    /// <summary>True when the field keeps the key itself (Tab is not kept: it moves the focus on); for tests.</summary>
    internal bool KeepsKey(Keys key) => IsInputKey(key);

    /// <summary>A key pressed in the field, as from the keyboard; for tests.</summary>
    internal void PressKey(Keys key) => OnKeyDown(new KeyEventArgs(key));

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        Action? action = (e.KeyCode, e.Control) switch
        {
            (Keys.Left, true) when !e.Shift => _document.MoveWordLeft,
            (Keys.Right, true) when !e.Shift => _document.MoveWordRight,
            (Keys.Back, true) => _document.DeleteWordLeft,
            (Keys.Delete, true) => _document.DeleteWordRight,
            (Keys.Left, _) when e.Shift => _document.ExtendLeft,
            (Keys.Right, _) when e.Shift => _document.ExtendRight,
            (Keys.Home, _) when e.Shift => _document.ExtendHome,
            (Keys.End, _) when e.Shift => _document.ExtendEnd,
            (Keys.A, true) => _document.SelectAll,
            (Keys.Z, true) when e.Shift => () => _document.Redo(),
            (Keys.Z, true) => () => _document.Undo(),
            (Keys.Y, true) => () => _document.Redo(),
            (Keys.Left, _) => _document.MoveLeft,
            (Keys.Right, _) => _document.MoveRight,
            (Keys.Up, _) => _document.MoveUp,
            (Keys.Down, _) => _document.MoveDown,
            (Keys.Home, _) => _document.MoveHome,
            (Keys.End, _) => _document.MoveEnd,
            (Keys.Back, _) => _document.Backspace,
            (Keys.Delete, _) => _document.Delete,
            (Keys.V, true) => Paste,
            (Keys.C, true) => () => Copy(),
            (Keys.X, true) => Cut,
            _ => null,
        };
        if (action is not null)
        {
            Edit(action);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (!e.Handled && !char.IsControl(e.KeyChar))
        {
            Edit(() => _document.Type(e.KeyChar));
            e.Handled = true;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left && e.Clicks == 2)
        {
            SelectWordAt(e.Location);
            _dragStart = null;
            return;
        }

        if (e.Button == MouseButtons.Left && ArrowAt(e.Location) is { } step)
        {
            ScrollBy(step);
            _dragStart = null;
            return;
        }

        PlaceCaret(e.Location);
        _dragStart = e.Button == MouseButtons.Left ? _document.Caret : null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = e.Button == MouseButtons.None && ArrowAt(e.Location) is not null ? Cursors.Hand : Cursors.IBeam;
        if (_dragStart is { } start && e.Button == MouseButtons.Left && PlaceAt(e.Location) is { } place)
        {
            _document.SelectBetween(start, place);
            ShowCaret();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        // Shift with the wheel moves the formula sideways, as in a text box with a long line.
        if ((ModifierKeys & Keys.Shift) == Keys.Shift)
        {
            WheelSideways(e.Delta);
            if (e is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragStart = null;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _blink.Start();
        ShowCaret();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _blink.Stop();
        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ClearFonts();
        Arrange();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ClearFonts();
        Arrange();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Arrange();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ScrollToCaret();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RoundedRectangle.Paint(g, ClientRectangle, LogicalToDeviceUnits(Theme.Radius), IsLit ? LitSurface() : _palette.Surface, Focused ? _palette.Focus : _palette.Border, LogicalToDeviceUnits(1) * (Focused ? 2F : 1F));
        Rectangle inner = Rectangle.Inflate(ClientRectangle, -LogicalToDeviceUnits(2), -LogicalToDeviceUnits(2));
        g.SetClip(inner);
        if (ShowsPlaceholder)
        {
            // Drawn also with the caret in the field (the window opens so), a little after the caret.
            TextRenderer.DrawText(g, Placeholder, base.Font, new Point(SidePadding + LogicalToDeviceUnits(4), (Height - base.Font.Height) / 2), _palette.TextMuted, TextFormatFlags.NoPadding);
        }

        g.TranslateTransform(-_scroll, 0);
        using var dotted = new Pen(_palette.TextMuted, Math.Max(1, LogicalToDeviceUnits(1))) { DashStyle = DashStyle.Dot };
        foreach (RectangleF box in _frame.Placeholders)
        {
            g.DrawRectangle(dotted, box.X, box.Y, box.Width, box.Height);
        }

        if (SelectionSpan() is { } selection)
        {
            using var highlight = new SolidBrush(Color.FromArgb(_palette.IsDark ? 110 : 70, _palette.Accent));
            g.FillRectangle(highlight, selection);
        }

        using var bar = new SolidBrush(_palette.Text);
        foreach (RectangleF line in _frame.Bars)
        {
            g.FillRectangle(bar, line);
        }

        foreach (Glyph glyph in _frame.Glyphs)
        {
            TextRenderer.DrawText(g, glyph.Text, glyph.Font, new Point((int)Math.Round(glyph.X), (int)Math.Round(glyph.Top)), _palette.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoClipping | TextFormatFlags.PreserveGraphicsTranslateTransform | TextFormatFlags.PreserveGraphicsClipping);
        }

        if (ErrorSpan() is { } error)
        {
            PaintWave(g, error);
        }

        g.ResetTransform();
        PaintHiddenSides(g, inner);
        g.TranslateTransform(-_scroll, 0);
        if (Focused && _caretShown && _frame.Slots.FirstOrDefault(slot => slot.Row == _document.Caret.Row && slot.Index == _document.Caret.Index) is { Row: not null } caret)
        {
            g.FillRectangle(bar, caret.X, caret.Top, Math.Max(1.5F, LogicalToDeviceUnits(1) * 1.5F), caret.Bottom - caret.Top);
        }
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new EditorAccessible(this);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blink.Dispose();
            ContextMenuStrip?.Dispose();
            ClearFonts();
        }

        base.Dispose(disposing);
    }

    // The menu of the right button: cut, copy, paste, select all, clear.
    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        var cut = new ToolStripMenuItem(Ui.EquationMenuCut, null, (_, _) => Cut()) { ShortcutKeyDisplayString = "Ctrl+X" };
        var copy = new ToolStripMenuItem(Ui.ShortcutCopy, null, (_, _) => Copy()) { ShortcutKeyDisplayString = "Ctrl+C" };
        var paste = new ToolStripMenuItem(Ui.ShortcutPaste, null, (_, _) => Paste()) { ShortcutKeyDisplayString = "Ctrl+V" };
        var all = new ToolStripMenuItem(Ui.EquationMenuSelectAll, null, (_, _) => Edit(_document.SelectAll)) { ShortcutKeyDisplayString = "Ctrl+A" };
        var clear = new ToolStripMenuItem(Ui.EquationMenuClear, null, (_, _) => Edit(() =>
        {
            _document.SelectAll();
            _document.Delete();
        }));
        menu.Items.AddRange([cut, copy, paste, new ToolStripSeparator(), all, clear]);
        menu.Opening += (_, _) =>
        {
            cut.Enabled = _document.Selection is not null;
            copy.Enabled = clear.Enabled = !_document.IsEmpty;
        };
        return menu;
    }

    /// <summary>The name of the place of the caret for screen readers: the equation, a numerator, a denominator or an exponent.</summary>
    [Browsable(false)]
    public string CaretPlaceName => _document.Caret.Row.Owner switch
    {
        EquationFraction fraction when _document.Caret.Row == fraction.Numerator => Ui.EquationPlaceNumerator,
        EquationFraction => Ui.EquationPlaceDenominator,
        EquationPower => Ui.EquationPlaceExponent,
        _ => Ui.EquationPlaceMain,
    };

    /// <summary>True while the field is lit in the accent colour (a value has just been put into it).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLit
    {
        get => _lit;
        set
        {
            _lit = value;
            Invalidate();
        }
    }

    // The surface with a quarter of the accent.
    private Color LitSurface()
    {
        static int Mix(int surface, int accent) => surface + ((accent - surface) / 4);
        Color surface = _palette.Surface;
        Color accent = _palette.Accent;
        return Color.FromArgb(Mix(surface.R, accent.R), Mix(surface.G, accent.G), Mix(surface.B, accent.B));
    }

    /// <summary>True when the hint is drawn: the field is empty, whether it has the caret or not.</summary>
    [Browsable(false)]
    public bool ShowsPlaceholder => _document.IsEmpty && Placeholder.Length > 0;

    private int SidePadding => LogicalToDeviceUnits(Theme.Space(3));

    private float BaseSize => base.Font.SizeInPoints * DeviceDpi / 72F;

    private void Edit(Action action)
    {
        action();
        ShowCaret();
    }

    private void ShowCaret()
    {
        _caretShown = true;
        ScrollToCaret();
        Invalidate();
    }

    // Lays the formula out, grows the field to its height and keeps the caret in view.
    private void Arrange()
    {
        float size = BaseSize;
        RowBox root = Measure(_document.Root, size);
        int verticalPadding = LogicalToDeviceUnits(Theme.Space(2));
        // The field is as high as one level of a fraction from the start, so the first fraction does not move what is below.
        float content = Math.Max(root.Ascent + root.Descent, OneFractionHeight(size));
        int height = (int)Math.Ceiling(content) + (2 * verticalPadding) + LogicalToDeviceUnits(4);
        int wanted = Math.Max(MinimumSize.Height, height);
        if (wanted != Height && Dock is DockStyle.Top or DockStyle.Bottom or DockStyle.None)
        {
            Height = wanted;
        }

        var frame = new Frame();
        float baseline = ((Height - (root.Ascent + root.Descent)) / 2F) + root.Ascent;
        root.Place(SidePadding, baseline, frame);
        _frame = frame;
        _contentWidth = root.Width + (2 * SidePadding);
        ScrollToCaret();
        Invalidate();
    }

    private void ScrollToCaret()
    {
        if (_frame.Slots.FirstOrDefault(slot => slot.Row == _document.Caret.Row && slot.Index == _document.Caret.Index) is not { Row: not null } caret)
        {
            return;
        }

        float right = Width - SidePadding;
        if (caret.X - _scroll > right)
        {
            _scroll = caret.X - right;
        }
        else if (caret.X - _scroll < SidePadding)
        {
            _scroll = Math.Max(0, caret.X - SidePadding);
        }

        _scroll = Math.Clamp(_scroll, 0, MaxScroll);
    }

    private float MaxScroll => Math.Max(0, _contentWidth - Width);

    /// <summary>How far the formula is moved to the left (0 at its start).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float ScrollOffset => _scroll;

    /// <summary>True when a part of the formula is hidden behind the left edge.</summary>
    [Browsable(false)]
    public bool IsCutOnTheLeft => _scroll > 0.5F;

    /// <summary>True when a part of the formula is hidden behind the right edge.</summary>
    [Browsable(false)]
    public bool IsCutOnTheRight => _scroll < MaxScroll - 0.5F;

    /// <summary>The arrow at the left edge, clicked to see the hidden start (empty when nothing is hidden there).</summary>
    [Browsable(false)]
    public Rectangle LeftArrowBounds => IsCutOnTheLeft ? ArrowBounds(left: true) : Rectangle.Empty;

    /// <summary>The arrow at the right edge, clicked to see the hidden end (empty when nothing is hidden there).</summary>
    [Browsable(false)]
    public Rectangle RightArrowBounds => IsCutOnTheRight ? ArrowBounds(left: false) : Rectangle.Empty;

    /// <summary>Moves the formula sideways by a turn of the wheel (positive delta shows the start).</summary>
    public void WheelSideways(int delta) => ScrollBy(-delta / 120F * Step);

    // One click of an arrow or one notch of the wheel: a third of the field.
    private float Step => Math.Max(LogicalToDeviceUnits(24), Width / 3F);

    private void ScrollBy(float distance)
    {
        float wanted = Math.Clamp(_scroll + distance, 0, MaxScroll);
        if (wanted != _scroll)
        {
            _scroll = wanted;
            Invalidate();
        }
    }

    private Rectangle ArrowBounds(bool left)
    {
        int width = LogicalToDeviceUnits(18);
        int edge = LogicalToDeviceUnits(2);
        return new Rectangle(left ? edge : Width - edge - width, edge, width, Height - (2 * edge));
    }

    private float? ArrowAt(Point point) =>
        LeftArrowBounds.Contains(point) ? -Step
        : RightArrowBounds.Contains(point) ? Step
        : null;

    // A side with a hidden part fades into the background and shows a small arrow that points to it.
    private void PaintHiddenSides(Graphics g, Rectangle inner)
    {
        foreach ((Rectangle arrow, bool left) in new[] { (LeftArrowBounds, true), (RightArrowBounds, false) })
        {
            if (arrow.IsEmpty)
            {
                continue;
            }

            int fadeWidth = LogicalToDeviceUnits(36);
            var fade = new Rectangle(left ? inner.Left : inner.Right - fadeWidth, inner.Top, fadeWidth, inner.Height);
            Color solid = _palette.Surface;
            Color clear = Color.FromArgb(0, solid);
            using (var brush = new LinearGradientBrush(new Rectangle(fade.X - 1, fade.Y, fade.Width + 2, fade.Height), left ? solid : clear, left ? clear : solid, LinearGradientMode.Horizontal))
            {
                g.FillRectangle(brush, fade);
            }

            float middleY = arrow.Top + (arrow.Height / 2F);
            float half = LogicalToDeviceUnits(4);
            float tipX = left ? arrow.Left + LogicalToDeviceUnits(5) : arrow.Right - LogicalToDeviceUnits(5);
            float backX = left ? tipX + half : tipX - half;
            using var pen = new Pen(_palette.Accent, Math.Max(1.5F, LogicalToDeviceUnits(1) * 1.75F)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(pen, [new PointF(backX, middleY - half), new PointF(tipX, middleY), new PointF(backX, middleY + half)]);
        }
    }

    // From the slot at the start of the selection to the slot at its end, as high as the row.
    private RectangleF? SelectionSpan()
    {
        if (_document.Selection is not { } selection)
        {
            return null;
        }

        Slot[] slots = [.. _frame.Slots.Where(slot => slot.Row == selection.Row && (slot.Index == selection.Start || slot.Index == selection.End))];
        if (slots.Length < 2)
        {
            return null;
        }

        Slot first = slots.First(slot => slot.Index == selection.Start);
        Slot last = slots.First(slot => slot.Index == selection.End);
        float top = Math.Min(first.Top, last.Top);
        float bottom = Math.Max(first.Bottom, last.Bottom);
        // A fraction or an exponent inside: the highlight covers its whole height.
        var inner = new HashSet<EquationRow>();
        var pending = new Stack<EquationNode>(selection.Row.Items.Skip(selection.Start).Take(selection.Length));
        while (pending.Count > 0)
        {
            foreach (EquationRow row in pending.Pop().Rows)
            {
                inner.Add(row);
                foreach (EquationNode node in row.Items)
                {
                    pending.Push(node);
                }
            }
        }

        foreach (Slot slot in _frame.Slots.Where(slot => inner.Contains(slot.Row)))
        {
            top = Math.Min(top, slot.Top);
            bottom = Math.Max(bottom, slot.Bottom);
        }

        return RectangleF.FromLTRB(first.X, top, last.X, bottom);
    }

    // Under the element at the error place: from its slot to the next one; at the end of a row, a short piece after it.
    private RectangleF? ErrorSpan()
    {
        if (_error is not { } place)
        {
            return null;
        }

        Slot? start = null;
        Slot? end = null;
        foreach (Slot slot in _frame.Slots.Where(slot => slot.Row == place.Row))
        {
            if (slot.Index == place.Index)
            {
                start = slot;
            }
            else if (slot.Index == place.Index + 1)
            {
                end = slot;
            }
        }

        if (start is not { } from)
        {
            return null;
        }

        float width = end is { } to ? to.X - from.X : BaseSize * 0.5F;
        return new RectangleF(from.X, from.Bottom - LogicalToDeviceUnits(2), Math.Max(width, LogicalToDeviceUnits(4)), LogicalToDeviceUnits(4));
    }

    // The wavy underline of a spelling error, in the colour of a replaced part.
    private void PaintWave(Graphics g, RectangleF span)
    {
        float step = Math.Max(2F, LogicalToDeviceUnits(2));
        var points = new List<PointF>();
        for (float x = span.Left, k = 0; x <= span.Right; x += step, k++)
        {
            points.Add(new PointF(x, k % 2 == 0 ? span.Bottom : span.Top));
        }

        if (points.Count > 1)
        {
            using var pen = new Pen(_palette.HlReplaced, Math.Max(1F, LogicalToDeviceUnits(1)));
            g.DrawLines(pen, [.. points]);
        }
    }

    private Font FontOf(float size, bool italic)
    {
        var key = ((int)Math.Round(size * 10), italic);
        if (!_fonts.TryGetValue(key, out Font? font))
        {
            font = new Font("Cambria", Math.Max(6F, size), italic ? FontStyle.Italic : FontStyle.Regular, GraphicsUnit.Pixel);
            _fonts[key] = font;
        }

        return font;
    }

    private void ClearFonts()
    {
        foreach (Font font in _fonts.Values)
        {
            font.Dispose();
        }

        _fonts.Clear();
    }

    // Measuring: every row and element becomes a box with its width, the height above the baseline and below it.
    private RowBox Measure(EquationRow row, float size)
    {
        var box = new RowBox(row, size);
        bool[] upright = UprightLetters(row);
        for (int i = 0; i < row.Items.Count; i++)
        {
            box.Items.Add(row.Items[i] switch
            {
                EquationFraction fraction => MeasureFraction(fraction, size),
                EquationPower power => MeasurePower(power, size),
                EquationSymbol symbol => MeasureSymbol(row, i, symbol, size, upright[i]),
                _ => throw new InvalidOperationException("Unknown element."),
            });
        }

        box.Finish();
        return box;
    }

    // The height of a fraction of single characters (x over 2) with an exponent in it: the room kept for one level.
    private float OneFractionHeight(float size)
    {
        var sample = new EquationFraction();
        sample.Numerator.Insert(0, new EquationSymbol('x'));
        var power = new EquationPower();
        power.Exponent.Insert(0, new EquationSymbol('2'));
        sample.Denominator.Insert(0, new EquationSymbol('s'));
        sample.Denominator.Insert(1, power);
        Box box = MeasureFraction(sample, size);
        return box.Ascent + box.Descent;
    }

    private Box MeasureFraction(EquationFraction fraction, float size)
    {
        float inner = Math.Max(9F, size * 0.9F);
        return new FractionBox(Measure(fraction.Numerator, inner), Measure(fraction.Denominator, inner), size);
    }

    private Box MeasurePower(EquationPower power, float size) => new PowerBox(Measure(power.Exponent, Math.Max(8F, size * 0.68F)), size);

    private GlyphBox MeasureSymbol(EquationRow row, int index, EquationSymbol symbol, float size, bool upright)
    {
        char c = symbol.Value;
        int previous = index - 1;
        while (previous >= 0 && row.Items[previous] is EquationSymbol { Value: ' ' })
        {
            previous--;
        }

        bool unary = c is '-' or '+' && (previous < 0 || row.Items[previous] is EquationSymbol { Value: '(' or '=' or ',' or ';' or '^' });

        // Typed spaces next to an operator (which has its own gap) take no room, and a run of spaces is one gap: never two.
        bool collapsed = false;
        if (c == ' ')
        {
            int start = index;
            while (start > 0 && row.Items[start - 1] is EquationSymbol { Value: ' ' })
            {
                start--;
            }

            int end = index;
            while (end + 1 < row.Items.Count && row.Items[end + 1] is EquationSymbol { Value: ' ' })
            {
                end++;
            }

            static bool Operator(EquationNode node) => node is EquationSymbol { Value: '+' or '-' or '−' or '=' or '*' or ',' or ';' };
            collapsed = index != start || (start > 0 && Operator(row.Items[start - 1])) || (end + 1 < row.Items.Count && Operator(row.Items[end + 1]));
        }
        (string text, float before, float after) = c switch
        {
            '-' => ("−", unary ? 0 : 0.22F, unary ? 0.05F : 0.22F),
            '+' => ("+", unary ? 0 : 0.22F, unary ? 0.05F : 0.22F),
            '=' => ("=", 0.28F, 0.28F),
            '*' => ("·", 0.1F, 0.1F),
            '\'' => (Primes(row, index), 0, 0.02F),
            ',' or ';' => (c.ToString(), 0, 0.4F),
            ' ' => ("", 0, collapsed ? 0 : 0.18F),
            _ => (c.ToString(), 0, 0),
        };
        if (c == '\'' && text.Length == 0)
        {
            // The second and third prime of ″ and ‴ are drawn by the first one.
            after = 0;
        }

        bool italic = char.IsLetter(c) && !upright && c is not ('e' or 'π');
        Font font = FontOf(size, italic);
        float width = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding).Width;
        float ascent = font.FontFamily.GetCellAscent(font.Style) * font.Size / font.FontFamily.GetEmHeight(font.Style);
        return new GlyphBox(text, font, width, size * before, size * after, ascent, size);
    }

    // Two or three apostrophes in a row are drawn as one mark, ″ or ‴, close to the letter; the rest of the run takes no room.
    private static string Primes(EquationRow row, int index)
    {
        static bool Prime(EquationNode node) => node is EquationSymbol { Value: '\'' };
        int start = index;
        while (start > 0 && Prime(row.Items[start - 1]))
        {
            start--;
        }

        int end = index;
        while (end + 1 < row.Items.Count && Prime(row.Items[end + 1]))
        {
            end++;
        }

        int length = end - start + 1;
        if (length > 3)
        {
            return "′";
        }

        return index != start ? "" : length switch { 1 => "′", 2 => "″", _ => "‴" };
    }

    // Letters of sin, cos, sinh, cosh and exp stand upright, like on paper.
    private static bool[] UprightLetters(EquationRow row)
    {
        var upright = new bool[row.Items.Count];
        int i = 0;
        while (i < row.Items.Count)
        {
            int start = i;
            while (i < row.Items.Count && row.Items[i] is EquationSymbol { IsLetter: true })
            {
                i++;
            }

            if (i > start)
            {
                string word = string.Concat(row.Items.Skip(start).Take(i - start).Cast<EquationSymbol>().Select(s => s.Value));
                foreach (string name in FunctionNames)
                {
                    for (int at = word.IndexOf(name, StringComparison.Ordinal); at >= 0; at = word.IndexOf(name, at + 1, StringComparison.Ordinal))
                    {
                        for (int k = 0; k < name.Length; k++)
                        {
                            upright[start + at + k] = true;
                        }
                    }
                }
            }
            else
            {
                i++;
            }
        }

        return upright;
    }

    private readonly record struct Slot(EquationRow Row, int Index, float X, float Top, float Bottom, int Depth);

    private readonly record struct Glyph(string Text, Font Font, float X, float Top);

    private sealed class Frame
    {
        public List<Slot> Slots { get; } = [];

        public List<Glyph> Glyphs { get; } = [];

        public List<RectangleF> Bars { get; } = [];

        public List<RectangleF> Placeholders { get; } = [];
    }

    private abstract class Box
    {
        public float Width { get; protected set; }

        public float Ascent { get; protected set; }

        public float Descent { get; protected set; }

        public abstract void Place(float x, float baseline, Frame frame);
    }

    private sealed class GlyphBox : Box
    {
        private readonly string _text;
        private readonly Font _font;
        private readonly float _before;
        private readonly float _fontAscent;

        public GlyphBox(string text, Font font, float width, float before, float after, float fontAscent, float size)
        {
            _text = text;
            _font = font;
            _before = before;
            _fontAscent = fontAscent;
            Width = before + width + after;
            Ascent = size * 0.74F;
            Descent = size * 0.24F;
        }

        public override void Place(float x, float baseline, Frame frame) =>
            frame.Glyphs.Add(new Glyph(_text, _font, x + _before, baseline - _fontAscent));
    }

    private sealed class RowBox(EquationRow row, float size) : Box
    {
        private bool _placeholder;

        public List<Box> Items { get; } = [];

        public void Finish()
        {
            if (Items.Count == 0)
            {
                // An empty place: a dotted square (the whole equation shows the hint instead).
                _placeholder = row.Owner is not null;
                Width = _placeholder ? size * 0.62F : size * 0.1F;
                Ascent = size * 0.74F;
                Descent = size * 0.16F;
                return;
            }

            Width = Items.Sum(item => item.Width);
            Ascent = Math.Max(size * 0.74F, Items.Max(item => item.Ascent));
            Descent = Math.Max(size * 0.24F, Items.Max(item => item.Descent));
        }

        public override void Place(float x, float baseline, Frame frame)
        {
            float top = baseline - (size * 0.82F);
            float bottom = baseline + (size * 0.26F);
            if (_placeholder)
            {
                frame.Placeholders.Add(new RectangleF(x + (size * 0.06F), baseline - (size * 0.7F), size * 0.5F, size * 0.82F));
                frame.Slots.Add(new Slot(row, 0, x + (size * 0.12F), top, bottom, row.Depth));
                return;
            }

            float position = x;
            for (int i = 0; i < Items.Count; i++)
            {
                frame.Slots.Add(new Slot(row, i, position, top, bottom, row.Depth));
                Items[i].Place(position, baseline, frame);
                position += Items[i].Width;
            }

            frame.Slots.Add(new Slot(row, Items.Count, position, top, bottom, row.Depth));
        }
    }

    private sealed class FractionBox : Box
    {
        private readonly RowBox _numerator;
        private readonly RowBox _denominator;
        private readonly float _axis;
        private readonly float _gap;
        private readonly float _thickness;
        private readonly float _pad;

        public FractionBox(RowBox numerator, RowBox denominator, float size)
        {
            _numerator = numerator;
            _denominator = denominator;
            _axis = size * 0.27F;
            _gap = size * 0.1F;
            _thickness = Math.Max(1F, size * 0.055F);
            _pad = size * 0.12F;
            Width = Math.Max(numerator.Width, denominator.Width) + (2 * _pad);
            Ascent = _axis + _gap + numerator.Descent + numerator.Ascent;
            Descent = -_axis + _gap + denominator.Ascent + denominator.Descent;
        }

        public override void Place(float x, float baseline, Frame frame)
        {
            float bar = baseline - _axis;
            frame.Bars.Add(new RectangleF(x + (_pad * 0.5F), bar - (_thickness / 2), Width - _pad, _thickness));
            _numerator.Place(x + ((Width - _numerator.Width) / 2), bar - _gap - _numerator.Descent, frame);
            _denominator.Place(x + ((Width - _denominator.Width) / 2), bar + _gap + _denominator.Ascent, frame);
        }
    }

    private sealed class PowerBox : Box
    {
        private readonly RowBox _exponent;
        private readonly float _shift;

        public PowerBox(RowBox exponent, float size)
        {
            _exponent = exponent;
            _shift = size * 0.42F;
            Width = exponent.Width + (size * 0.06F);
            Ascent = _shift + exponent.Ascent;
            Descent = Math.Max(0, exponent.Descent - _shift);
        }

        public override void Place(float x, float baseline, Frame frame) => _exponent.Place(x + 1, baseline - _shift, frame);
    }

    private sealed class EditorAccessible(EquationEditor owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.Text;

        // As on paper (1/2, e^(-t)), not the notation of the parser with its extra parentheses.
        public override string? Value
        {
            get => owner.Document.Root.PlainText();
            set => owner.Text = value ?? "";
        }

        // Where the caret is (numerator, denominator, exponent), then the description of the field.
        public override string Description =>
            string.Format(CultureInfo.CurrentCulture, Ui.EquationCaretPlaceFormat, owner.CaretPlaceName, owner.AccessibleDescription ?? "").TrimEnd();
    }
}
