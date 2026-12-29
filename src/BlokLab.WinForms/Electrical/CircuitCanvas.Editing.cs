// Biblioteki: atrybuty projektanta, grafika i edytor szkicu obwodu.
using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.Editing.Circuits;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

// Część płótna odpowiedzialna za rysowanie myszą i klawiaturą (ELE-017).
public sealed partial class CircuitCanvas
{
    // Edytor szkicu (null: płótno tylko pokazuje obwód).
    private CircuitEditor? _editor;

    // Wybrane narzędzie.
    private CircuitTool _tool = CircuitTool.Select;

    // Końcówka, od której ciągniemy przewód.
    private SketchTerminal? _wireFrom;

    // Punkt początku przeciągania zaznaczenia.
    private Point? _dragFrom;

    // Róg prostokąta zaznaczenia.
    private Point? _boxFrom;

    // Bieżące położenie myszy.
    private Point _pointer;

    // Dymek z równaniem elementu.
    private readonly ToolTip _hint = new();

    /// <summary>Raised on a right click on an element (the window shows its menu).</summary>
    // Zdarzenie menu elementu.
    public event EventHandler<PartMenuEventArgs>? PartMenuRequested;

    /// <summary>Raised after an element was placed with a tool (the window opens the value window).</summary>
    // Zdarzenie wstawienia elementu.
    public event EventHandler<PartPlacedEventArgs>? PartPlaced;

    /// <summary>The equation of the element under the mouse (shown in a tip), or empty.</summary>
    // Równanie elementu pod myszą.
    [Browsable(false)]
    public string HoverText { get; private set; } = string.Empty;

    /// <summary>Raised when the tool changes (the bar shows the checked tool).</summary>
    // Zdarzenie zmiany narzędzia.
    public event EventHandler? ToolChanged;

    /// <summary>The editor whose sketch the canvas draws and changes; null for a canvas that only shows <see cref="Circuit"/>.</summary>
    // Edytor szkicu.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CircuitEditor? Editor
    {
        // Odczyt.
        get => _editor;
        // Zapis: nasłuch zmian.
        set
        {
            // Stary edytor bez nasłuchu.
            if (_editor is not null)
            {
                // Odpinamy.
                _editor.Changed -= Editor_Changed;
            }

            // Nowy.
            _editor = value;
            // Nasłuch.
            if (_editor is not null)
            {
                // Przypinamy.
                _editor.Changed += Editor_Changed;
            }

            // Rysunek szkicu.
            ShowSketch();
        }
    }

    /// <summary>The tool of the bar.</summary>
    // Wybrane narzędzie.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CircuitTool Tool
    {
        // Odczyt.
        get => _tool;
        // Zapis.
        set
        {
            // Bez zmiany nic.
            if (_tool == value)
            {
                // Koniec.
                return;
            }

            // Narzędzie.
            _tool = value;
            // Przerwany przewód.
            _wireFrom = null;
            // Kursor: krzyżyk przy wstawianiu i przewodzie.
            Cursor = value == CircuitTool.Select ? Cursors.Default : Cursors.Cross;
            // Powiadomienie.
            ToolChanged?.Invoke(this, EventArgs.Empty);
            // Przerysowanie.
            Invalidate();
        }
    }

    /// <summary>Presses the mouse at the point: places an element, starts a wire, a drag or a selection rectangle.</summary>
    // Wciśnięcie myszy w punkcie.
    public void PressAt(Point point)
    {
        // Bez edytora nic.
        if (_editor is not { } editor)
        {
            // Koniec.
            return;
        }

        // Położenie.
        _pointer = point;
        // Punkt rysunku.
        LayoutPoint at = new(point.X, point.Y);
        // Narzędzie wstawia element.
        if (CircuitTools.PartOf(Tool) is { } kind)
        {
            // Wstawienie.
            string placed = editor.Place(kind, at);
            // Powiadomienie okna (okno wartości).
            PartPlaced?.Invoke(this, new PartPlacedEventArgs(placed));
            // Koniec.
            return;
        }

        // Końcówka: początek przewodu.
        if (editor.TerminalAt(at) is { } terminal)
        {
            // Zapamiętujemy.
            _wireFrom = terminal;
        }
        // Narzędzie przewodu poza końcówką: nic.
        else if (Tool == CircuitTool.Wire)
        {
            // Koniec.
            return;
        }
        // Element: zaznaczamy (gdy nie jest zaznaczony) i przeciągamy.
        else if (editor.ElementAt(at) is { } name)
        {
            // Nowe zaznaczenie, gdy kliknięto poza nim.
            if (!editor.SelectedElements.Contains(name))
            {
                // Sam element.
                editor.Select([name], []);
            }

            // Początek przeciągania.
            _dragFrom = point;
        }
        // Przewód: zaznaczamy i przeciągamy.
        else if (editor.WireAt(at) is { } wire)
        {
            // Nowe zaznaczenie, gdy kliknięto poza nim.
            if (!editor.SelectedWires.Contains(wire))
            {
                // Sam przewód.
                editor.Select([], [wire]);
            }

            // Początek przeciągania.
            _dragFrom = point;
        }
        // Puste miejsce: prostokąt zaznaczenia.
        else
        {
            // Bez zaznaczenia.
            editor.Select([], []);
            // Róg prostokąta.
            _boxFrom = point;
        }

        // Przerysowanie.
        Invalidate();
    }

    /// <summary>Moves the mouse to the point (the preview of the wire, the drag or the rectangle).</summary>
    // Ruch myszy.
    public void MoveTo(Point point)
    {
        // Położenie.
        _pointer = point;
        // Podgląd tylko w trakcie gestu.
        if (_wireFrom is not null || _dragFrom is not null || _boxFrom is not null)
        {
            // Przerysowanie.
            Invalidate();
            // Koniec.
            return;
        }

        // Równanie elementu pod myszą.
        string text = _editor is { } editor && editor.ElementAt(new(point.X, point.Y)) is { } name && editor.Sketch.Find(name) is SketchPart part ? PartEquation.Of(part.Part) : string.Empty;
        // Bez zmiany nic.
        if (text != HoverText)
        {
            // Nowy tekst.
            HoverText = text;
            // Dymek.
            _hint.SetToolTip(this, text);
        }
    }

    /// <summary>A right click at the point: selects the element there and asks the window for its menu; true when there was one.</summary>
    // Prawy przycisk w punkcie.
    public bool MenuAt(Point point)
    {
        // Element pod myszą.
        if (_editor is not { } editor || editor.ElementAt(new(point.X, point.Y)) is not { } name)
        {
            // Brak.
            return false;
        }

        // Zaznaczenie elementu.
        editor.Select([name], []);
        // Przerysowanie.
        Invalidate();
        // Prośba o menu.
        PartMenuRequested?.Invoke(this, new PartMenuEventArgs(name, point));
        // Było.
        return true;
    }

    /// <summary>Releases the mouse at the point: ends the wire, the drag or the rectangle.</summary>
    // Puszczenie myszy.
    public void ReleaseAt(Point point)
    {
        // Bez edytora nic.
        if (_editor is not { } editor)
        {
            // Koniec.
            return;
        }

        // Położenie.
        _pointer = point;
        // Punkt rysunku.
        LayoutPoint at = new(point.X, point.Y);
        // Koniec przewodu.
        if (_wireFrom is { } from)
        {
            // Inna końcówka: połączenie.
            if (editor.TerminalAt(at) is { } to && to != from)
            {
                // Przewód do końcówki.
                editor.Connect(from, to);
            }
            // Daleko od początku: przewód do punktu (np. na inny przewód).
            else if (editor.Sketch.PointOf(from) is { } start && Math.Abs(start.X - at.X) + Math.Abs(start.Y - at.Y) > CircuitEditor.Tolerance)
            {
                // Przewód do punktu.
                editor.ConnectTo(from, at);
            }
        }
        // Koniec przeciągania.
        else if (_dragFrom is { } drag)
        {
            // Przesunięcie zaznaczenia.
            editor.MoveSelection(point.X - drag.X, point.Y - drag.Y);
        }
        // Koniec prostokąta.
        else if (_boxFrom is { } box)
        {
            // Zaznaczenie w prostokącie.
            editor.SelectIn(new(box.X, box.Y), at);
        }

        // Koniec gestu.
        (_wireFrom, _dragFrom, _boxFrom) = (null, null, null);
        // Przerysowanie.
        Invalidate();
    }

    /// <summary>Handles a key of the canvas: the letters of the tools, Esc, Space (turn) and Delete; true when handled.</summary>
    // Klawisz płótna.
    public bool PressKey(Keys key)
    {
        // Bez edytora albo z modyfikatorem nic.
        if (_editor is not { } editor || (key & Keys.Modifiers) != Keys.None)
        {
            // Nieobsłużony.
            return false;
        }

        // Klawisz bez modyfikatorów.
        switch (key)
        {
            // Esc: zaznaczanie i koniec gestu.
            case Keys.Escape:
                // Narzędzie zaznaczania.
                Tool = CircuitTool.Select;
                // Koniec gestu.
                (_wireFrom, _dragFrom, _boxFrom) = (null, null, null);
                // Przerysowanie.
                Invalidate();
                // Obsłużony.
                return true;
            // Spacja: obrót.
            case Keys.Space:
                // Obrót zaznaczenia.
                editor.RotateSelection();
                // Obsłużony.
                return true;
            // Delete: usunięcie.
            case Keys.Delete:
                // Usunięcie zaznaczenia.
                editor.DeleteSelection();
                // Obsłużony.
                return true;
        }

        // Litera narzędzia.
        if (key is >= Keys.A and <= Keys.Z && CircuitTools.OfKey((char)key) is { } tool)
        {
            // Narzędzie.
            Tool = tool;
            // Obsłużony.
            return true;
        }

        // Nieobsłużony.
        return false;
    }

    /// <inheritdoc/>
    // Wciśnięcie myszy.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Argument musi być podany.
        ArgumentNullException.ThrowIfNull(e);
        // Baza.
        base.OnMouseDown(e);
        // Klawisze trafiają na płótno.
        _ = Focus();
        // Lewy przycisk.
        if (e.Button == MouseButtons.Left)
        {
            // Gest.
            PressAt(e.Location);
        }
        // Prawy przycisk: menu elementu.
        else if (e.Button == MouseButtons.Right)
        {
            // Menu.
            _ = MenuAt(e.Location);
        }
    }

    /// <inheritdoc/>
    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Argument musi być podany.
        ArgumentNullException.ThrowIfNull(e);
        // Baza.
        base.OnMouseMove(e);
        // Podgląd.
        MoveTo(e.Location);
    }

    /// <inheritdoc/>
    // Puszczenie myszy.
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Argument musi być podany.
        ArgumentNullException.ThrowIfNull(e);
        // Baza.
        base.OnMouseUp(e);
        // Lewy przycisk.
        if (e.Button == MouseButtons.Left)
        {
            // Koniec gestu.
            ReleaseAt(e.Location);
        }
    }

    /// <inheritdoc/>
    // Klawisz.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Argument musi być podany.
        ArgumentNullException.ThrowIfNull(e);
        // Baza.
        base.OnKeyDown(e);
        // Obsłużony klawisz nie idzie dalej.
        if (PressKey(e.KeyData))
        {
            // Obsłużony.
            e.Handled = true;
        }
    }

    /// <inheritdoc/>
    // Spacja, Esc i Delete trafiają do płótna.
    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Space or Keys.Escape or Keys.Delete || base.IsInputKey(keyData);

    /// <inheritdoc/>
    // Zwalnia dymek.
    protected override void Dispose(bool disposing)
    {
        // Przy jawnym zwalnianiu.
        if (disposing)
        {
            // Dymek.
            _hint.Dispose();
        }

        // Baza.
        base.Dispose(disposing);
    }

    // Zmiana szkicu: nowy rysunek.
    private void Editor_Changed(object? sender, EventArgs e) => ShowSketch();

    // Rysunek ze szkicu edytora.
    private void ShowSketch()
    {
        // Rysunek szkicu, gdy coś na nim jest.
        if (_editor is { } editor)
        {
            // Rysunek.
            Drawing = editor.Sketch.Elements.IsEmpty && editor.Sketch.Wires.IsEmpty ? null : CircuitLayout.Of(editor.Sketch);
        }

        // Przerysowanie.
        Invalidate();
    }

    // Zaznaczenie, wolne końcówki i podgląd gestu.
    private void DrawEditing(Graphics graphics)
    {
        // Bez edytora nic.
        if (_editor is not { } editor)
        {
            // Koniec.
            return;
        }

        // Pióro akcentu.
        using Pen accent = new(_palette.Accent, 2);
        // Pióro podglądu (kreskowane).
        using Pen preview = new(_palette.Accent, 1) { DashStyle = DashStyle.Dash };
        // Zaznaczone elementy: ramka wokół ciała.
        foreach (SketchElement element in editor.Sketch.Elements.Where(element => editor.SelectedElements.Contains(element.Name)))
        {
            // Prostokąt.
            (int left, int top, int width, int height) = element.Body;
            // Ramka.
            graphics.DrawRectangle(accent, left - 4, top - 4, width + 8, height + 8);
        }

        // Zaznaczone przewody: kolor akcentu.
        foreach (SketchWire wire in editor.Sketch.Wires.Where(wire => editor.SelectedWires.Contains(wire.Id)))
        {
            // Odcinek.
            graphics.DrawLine(accent, wire.From.X, wire.From.Y, wire.To.X, wire.To.Y);
        }

        // Wolne końcówki: małe kółka (tu zaczyna się przewód).
        foreach (LayoutPoint terminal in FreeTerminals(editor.Sketch))
        {
            // Kółko.
            graphics.DrawEllipse(accent, terminal.X - 3, terminal.Y - 3, 6, 6);
        }

        // Podgląd przewodu.
        if (_wireFrom is { } from && editor.Sketch.PointOf(from) is { } start)
        {
            // Koniec na siatce.
            LayoutPoint end = CircuitEditor.Snap(new(_pointer.X, _pointer.Y));
            // Każdy odcinek drogi.
            foreach (SketchWire piece in CircuitEditor.Route(editor.Sketch, start, end))
            {
                // Odcinek.
                graphics.DrawLine(preview, piece.From.X, piece.From.Y, piece.To.X, piece.To.Y);
            }
        }

        // Podgląd przeciągania: ramki w nowym miejscu.
        if (_dragFrom is { } drag)
        {
            // Każdy zaznaczony element.
            foreach (SketchElement element in editor.Sketch.Elements.Where(element => editor.SelectedElements.Contains(element.Name)))
            {
                // Prostokąt.
                (int left, int top, int width, int height) = element.Body;
                // Ramka przesunięta.
                graphics.DrawRectangle(preview, left + _pointer.X - drag.X, top + _pointer.Y - drag.Y, width, height);
            }
        }

        // Prostokąt zaznaczenia.
        if (_boxFrom is { } box)
        {
            // Ramka.
            graphics.DrawRectangle(preview, Math.Min(box.X, _pointer.X), Math.Min(box.Y, _pointer.Y), Math.Abs(_pointer.X - box.X), Math.Abs(_pointer.Y - box.Y));
        }
    }

    // Końcówki, których nic nie dotyka.
    private static IEnumerable<LayoutPoint> FreeTerminals(CircuitSketch sketch)
    {
        // Wszystkie końcówki.
        LayoutPoint[] terminals = [.. sketch.Elements.SelectMany(element => element.Terminals)];
        // Bez przewodu i bez drugiej końcówki w tym miejscu.
        return terminals.Where(point => !sketch.Wires.Any(wire => wire.Contains(point)) && terminals.Count(other => other == point) == 1);
    }
}
