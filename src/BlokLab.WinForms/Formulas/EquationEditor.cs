// Biblioteki: atrybuty projektanta i analizy kodu, grafika, kultura; potem przestrzenie nazw projektu.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Globalization;
using BlokLab.Editing.Equations;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// An equation field like the equation editor of Word: the formula is drawn as it looks on paper while it is typed.
/// <c>/</c> (or the button „a/b”) makes a fraction with the bar, and the numerator and the denominator can be clicked or
/// reached with the arrows; <c>^</c> raises the exponent; empty places are dotted squares. The content lives in an
/// <see cref="EquationDocument"/>; <see cref="Text"/> is its text for the parser (<c>(a)/(b)</c>, <c>^(n)</c>).
/// </summary>
// Edytor wzorów (ułamki, potęgi, kursor); dziedziczy po Control i realizuje IThemed.
public sealed class EquationEditor : Control, IThemed
{
    // Nazwy funkcji pisane prosto.
    private static readonly HashSet<string> FunctionNames = new(StringComparer.Ordinal) { "sin", "cos", "sinh", "cosh", "exp" };

    // Dokument wzoru (logika w Editing).
    private readonly EquationDocument _document = new();
    // Czcionki według rozmiaru i kursywy.
    private readonly Dictionary<(int Size, bool Italic), Font> _fonts = [];
    // Zegar migania kursora.
    private readonly System.Windows.Forms.Timer _blink = new() { Interval = 530 };
    // Ułożenie wzoru.
    private Frame _frame = new();
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Przewinięcie w poziomie.
    private float _scroll;
    // Szerokość treści.
    private float _contentWidth;
    // Czy pole jest podświetlone.
    private bool _lit;
    // Czy kursor jest widoczny.
    private bool _caretShown = true;
    // Miejsce błędu.
    private EquationCaret? _error;
    // Początek zaznaczania myszą.
    private EquationCaret? _dragStart;

    /// <summary>An empty field.</summary>
    // Konstruktor.
    public EquationEditor()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        // Fokus klawiszem Tab.
        TabStop = true;
        // Kursor tekstowy.
        Cursor = Cursors.IBeam;
        // Zmiana dokumentu…
        _document.Changed += (_, _) =>
        {
            // A change makes the old error place stale; the owner marks the new one after parsing again.
            _error = null;
            // …układamy na nowo…
            Arrange();
            // …zdarzenie zmiany tekstu.
            OnTextChanged(EventArgs.Empty);
        };
        // Menu podręczne.
        ContextMenuStrip = BuildMenu();
        // Miganie kursora…
        _blink.Tick += (_, _) =>
        {
            // …przełączamy…
            _caretShown = !_caretShown;
            // …odświeżamy.
            Invalidate();
        };
    }

    /// <summary>Raised when the clipboard is held by another program and nothing was copied.</summary>
    // Zdarzenie: nie udało się skopiować.
    public event EventHandler? CopyFailed;

    /// <summary>Copies text to the clipboard (false when it is busy); tests replace the Windows clipboard.</summary>
    // Atrybut: projektant tego nie zapisuje (zapis do schowka).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string, bool> CopyToClipboard { get; set; } = WindowsClipboard.SetText;

    /// <summary>Reads text from the clipboard (null when empty or busy); tests replace the Windows clipboard.</summary>
    // Atrybut: projektant tego nie zapisuje (odczyt ze schowka).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string?> ReadClipboard { get; set; } = WindowsClipboard.GetText;

    /// <summary>The content being edited.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (dokument).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EquationDocument Document => _document;

    /// <summary>The equation as text for the parser; setting it loads the text (exponents are raised again).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje; wartość może być null (tekst wzoru).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AllowNull]
    public override string Text
    {
        // Odczyt: tekst dokumentu.
        get => _document.ToText();
        // Zapis…
        set
        {
            // …wczytujemy…
            _document.Load(value ?? "");
            // …przewijamy do kursora.
            ScrollToCaret();
        }
    }

    /// <summary>The grey hint shown while the field is empty.</summary>
    // Atrybuty: kategoria wyglądu, wartość domyślna pusta (podpowiedź).
    [Category("Appearance")]
    [DefaultValue("")]
    public string Placeholder { get; set; } = "";

    /// <summary>Where the caret is drawn (relative to the control), for tests.</summary>
    // Atrybut: projektant tego nie pokazuje (położenie kursora).
    [Browsable(false)]
    public RectangleF CaretBounds => _frame.Slots.FirstOrDefault(slot => slot.Row == _document.Caret.Row && slot.Index == _document.Caret.Index) is { Row: not null } slot
        ? new RectangleF(slot.X - _scroll, slot.Top, 1, slot.Bottom - slot.Top)
        : RectangleF.Empty;

    /// <summary>The place of the error marked by <see cref="ShowErrorAt"/>; null when there is none.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (miejsce błędu).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EquationCaret? ErrorPlace => _error;

    /// <summary>Where the wavy underline of the error is drawn (relative to the control), empty without an error; for tests.</summary>
    // Atrybut: projektant tego nie pokazuje (obszar błędu).
    [Browsable(false)]
    public RectangleF ErrorBounds => ErrorSpan() is { } span ? span with { X = span.X - _scroll } : RectangleF.Empty;

    /// <summary>
    /// Underlines with a red wave the element that wrote the character <paramref name="position"/> of <see cref="Text"/>
    /// (the position of a parse error, <see cref="EquationDocument.CaretAt"/>); null takes the underline away.
    /// </summary>
    // Zaznacza miejsce błędu.
    public void ShowErrorAt(int? position)
    {
        // Miejsce w dokumencie albo brak.
        _error = position is int at ? _document.CaretAt(at) : null;
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>Puts the caret before the element with the error (what a click on the message does).</summary>
    // Przenosi kursor do błędu.
    public void GoToError()
    {
        // Jest błąd…
        if (_error is { } place)
        {
            // …kursor tam…
            _document.MoveTo(place);
            // …fokus…
            Focus();
            // …widoczny kursor.
            ShowCaret();
        }
    }

    /// <summary>Inserts an empty fraction at the caret and puts the caret into the numerator.</summary>
    // Wstawia ułamek.
    public void InsertFraction() => Edit(_document.InsertFraction);

    /// <summary>Inserts an empty exponent at the caret.</summary>
    // Wstawia potęgę.
    public void InsertPower() => Edit(_document.InsertPower);

    /// <summary>Ctrl+C: the selection (or the whole equation) as on paper; false when nothing was copied.</summary>
    // Kopiuje wzór.
    public bool Copy()
    {
        // Pusty…
        if (_document.IsEmpty)
        {
            // …fałsz.
            return false;
        }

        // Skopiowano…
        if (CopyToClipboard(_document.CopyText()))
        {
            // …sukces.
            return true;
        }

        // Zdarzenie błędu.
        CopyFailed?.Invoke(this, EventArgs.Empty);
        // Porażka.
        return false;
    }

    /// <summary>Ctrl+X: copies the selection and deletes it (nothing without a selection).</summary>
    // Wycina.
    public void Cut()
    {
        // Jest zaznaczenie i skopiowano…
        if (_document.Selection is not null && Copy())
        {
            // …usuwamy.
            Edit(_document.Backspace);
        }
    }

    /// <summary>Ctrl+V: the text of the clipboard at the caret (in place of the selection); nothing when the clipboard is busy.</summary>
    // Wkleja.
    public void Paste()
    {
        // Jest tekst w schowku…
        if (ReadClipboard() is { Length: > 0 } text)
        {
            // …wpisujemy.
            Edit(() => _document.TypeText(text));
        }
    }

    /// <summary>Ctrl+Z: the equation before the last change.</summary>
    // Cofnij.
    public void Undo() => Edit(() => _document.Undo());

    /// <summary>Ctrl+Y or Ctrl+Shift+Z: the last undone change again.</summary>
    // Ponów.
    public void Redo() => Edit(() => _document.Redo());

    /// <summary>Inserts characters with the caret at <paramref name="slot"/> (e.g. <c>sin(▯)</c>).</summary>
    // Wstawia szablon (np. funkcję).
    public void InsertTemplate(string template, char slot) => Edit(() => _document.InsertTemplate(template, slot));

    /// <summary>Where the selection is highlighted (relative to the control), empty without a selection; for tests.</summary>
    // Atrybut: projektant tego nie pokazuje (obszar zaznaczenia).
    [Browsable(false)]
    public RectangleF SelectionBounds => SelectionSpan() is { } span ? span with { X = span.X - _scroll } : RectangleF.Empty;

    /// <summary>Puts the caret at the place nearest to <paramref name="point"/> (what a click does).</summary>
    // Ustawia kursor w punkcie.
    public void PlaceCaret(Point point)
    {
        // Jest miejsce…
        if (PlaceAt(point) is { } place)
        {
            // …przenosimy…
            _document.MoveTo(place);
            // …widoczny kursor.
            ShowCaret();
        }
    }

    /// <summary>A drag of the mouse from <paramref name="start"/> to <paramref name="end"/>: selects in the row where it started.</summary>
    // Zaznacza między punktami.
    public void SelectBetween(Point start, Point end)
    {
        // Są oba miejsca…
        if (PlaceAt(start) is { } from && PlaceAt(end) is { } to)
        {
            // …zaznaczamy…
            _document.SelectBetween(from, to);
            // …widoczny kursor.
            ShowCaret();
        }
    }

    /// <summary>A double click at <paramref name="point"/>: the word or the number there.</summary>
    // Zaznacza słowo w punkcie.
    public void SelectWordAt(Point point)
    {
        // Jest miejsce…
        if (PlaceAt(point) is { } place)
        {
            // …zaznaczamy słowo…
            _document.SelectWordAt(place);
            // …widoczny kursor.
            ShowCaret();
        }
    }

    // The place of the caret nearest to the point.
    private EquationCaret? PlaceAt(Point point)
    {
        // Najlepsze miejsce.
        Slot? best = null;
        // Najmniejszy koszt.
        float bestCost = float.MaxValue;
        // Dla każdego miejsca kursora…
        foreach (Slot slot in _frame.Slots)
        {
            // …X…
            float x = slot.X - _scroll;
            // …odległość w pionie…
            float dy = point.Y < slot.Top ? slot.Top - point.Y : point.Y > slot.Bottom ? point.Y - slot.Bottom : 0;
            // …koszt (głębsze miejsca wygrywają)…
            float cost = (3 * dy) + Math.Abs(point.X - x) + (dy == 0 ? -slot.Depth * 0.5F : 0);
            // …mniejszy…
            if (cost < bestCost)
            {
                // …zapamiętujemy…
                bestCost = cost;
                // …miejsce.
                best = slot;
            }
        }

        // Miejsce albo null.
        return best is { } found ? new EquationCaret(found.Row, found.Index) : null;
    }

    /// <summary>The colours the field is painted in.</summary>
    // Atrybut: projektant tego nie pokazuje (paleta).
    [Browsable(false)]
    public ThemePalette Palette => _palette;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Odświeżamy.
        Invalidate();
    }

    // Klawisze obsługiwane przez edytor.
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        // Strzałki, Home, End, Backspace, Delete, Enter, Esc.
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.Back or Keys.Delete or Keys.Enter or Keys.Escape => true,
        // Inne jak zwykle.
        _ => base.IsInputKey(keyData),
    };

    /// <summary>True when the field keeps the key itself (Tab is not kept: it moves the focus on); for tests.</summary>
    // Czy edytor zatrzymuje klawisz.
    internal bool KeepsKey(Keys key) => IsInputKey(key);

    /// <summary>A key pressed in the field, as from the keyboard; for tests.</summary>
    // Wciśnięcie klawisza (do testów).
    internal void PressKey(Keys key) => OnKeyDown(new KeyEventArgs(key));

    // Wpisanie znaku z klawiatury (do testów).
    internal void PressChar(char key) => OnKeyPress(new KeyPressEventArgs(key));

    // Czy trwa zmiana z klawiatury.
    private bool _keyboard;

    /// <summary>True while a change made by a key is applied (the owner may then wait before parsing, LDZ-004).</summary>
    // Atrybut: projektant tego nie pokazuje (stan klawiatury).
    [Browsable(false)]
    public bool ChangingFromKeyboard => _keyboard;

    // Klawisz.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // Już obsłużony…
        if (e.Handled)
        {
            // …koniec.
            return;
        }

        // Akcja według klawisza i Ctrl.
        Action? action = (e.KeyCode, e.Control) switch
        {
            // Shift+Enter: nowa linia (układ równań i warunki jedna pod drugą).
            (Keys.Enter, false) when e.Shift => () => _document.NewLine(),
            // Ctrl+lewo: słowo w lewo.
            (Keys.Left, true) when !e.Shift => _document.MoveWordLeft,
            // Ctrl+prawo: słowo w prawo.
            (Keys.Right, true) when !e.Shift => _document.MoveWordRight,
            // Ctrl+Backspace: usuń słowo w lewo.
            (Keys.Back, true) => _document.DeleteWordLeft,
            // Ctrl+Delete: usuń słowo w prawo.
            (Keys.Delete, true) => _document.DeleteWordRight,
            // Shift+lewo: rozszerz zaznaczenie.
            (Keys.Left, _) when e.Shift => _document.ExtendLeft,
            // Shift+prawo: rozszerz zaznaczenie.
            (Keys.Right, _) when e.Shift => _document.ExtendRight,
            // Shift+Home: zaznacz do początku.
            (Keys.Home, _) when e.Shift => _document.ExtendHome,
            // Shift+End: zaznacz do końca.
            (Keys.End, _) when e.Shift => _document.ExtendEnd,
            // Ctrl+A: zaznacz wszystko.
            (Keys.A, true) => _document.SelectAll,
            // Ctrl+Shift+Z: ponów.
            (Keys.Z, true) when e.Shift => () => _document.Redo(),
            // Ctrl+Z: cofnij.
            (Keys.Z, true) => () => _document.Undo(),
            // Ctrl+Y: ponów.
            (Keys.Y, true) => () => _document.Redo(),
            // W lewo.
            (Keys.Left, _) => _document.MoveLeft,
            // W prawo.
            (Keys.Right, _) => _document.MoveRight,
            // W górę.
            (Keys.Up, _) => _document.MoveUp,
            // W dół.
            (Keys.Down, _) => _document.MoveDown,
            // Home.
            (Keys.Home, _) => _document.MoveHome,
            // End.
            (Keys.End, _) => _document.MoveEnd,
            // Backspace.
            (Keys.Back, _) => _document.Backspace,
            // Delete.
            (Keys.Delete, _) => _document.Delete,
            // Ctrl+V: wklej.
            (Keys.V, true) => Paste,
            // Ctrl+C: kopiuj.
            (Keys.C, true) => () => Copy(),
            // Ctrl+X: wytnij.
            (Keys.X, true) => Cut,
            // Inne: brak.
            _ => null,
        };
        // Jest akcja…
        if (action is not null)
        {
            // …wykonujemy…
            Typed(action);
            // …obsłużono…
            e.Handled = true;
            // …bez znaku.
            e.SuppressKeyPress = true;
        }
    }

    // Wpisany znak.
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyPress(e);
        // Nieobsłużony zwykły znak…
        if (!e.Handled && !char.IsControl(e.KeyChar))
        {
            // …wpisujemy…
            Typed(() => _document.Type(e.KeyChar));
            // …obsłużono.
            e.Handled = true;
        }
    }

    // Wciśnięcie myszy.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseDown(e);
        // Fokus.
        Focus();
        // Podwójny klik…
        if (e.Button == MouseButtons.Left && e.Clicks == 2)
        {
            // …zaznaczamy słowo…
            SelectWordAt(e.Location);
            // …bez przeciągania…
            _dragStart = null;
            // …koniec.
            return;
        }

        // Klik na strzałce przewijania…
        if (e.Button == MouseButtons.Left && ArrowAt(e.Location) is { } step)
        {
            // …przewijamy…
            ScrollBy(step);
            // …bez przeciągania…
            _dragStart = null;
            // …koniec.
            return;
        }

        // Kursor w punkcie.
        PlaceCaret(e.Location);
        // Początek zaznaczania.
        _dragStart = e.Button == MouseButtons.Left ? _document.Caret : null;
    }

    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseMove(e);
        // Kursor: dłoń nad strzałką, inaczej tekstowy.
        Cursor = e.Button == MouseButtons.None && ArrowAt(e.Location) is not null ? Cursors.Hand : Cursors.IBeam;
        // Przeciąganie…
        if (_dragStart is { } start && e.Button == MouseButtons.Left && PlaceAt(e.Location) is { } place)
        {
            // …zaznaczamy…
            _document.SelectBetween(start, place);
            // …widoczny kursor.
            ShowCaret();
        }
    }

    // Kółko myszy.
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseWheel(e);
        // Shift with the wheel moves the formula sideways, as in a text box with a long line.
        if ((ModifierKeys & Keys.Shift) == Keys.Shift)
        {
            // Przewijamy w bok.
            WheelSideways(e.Delta);
            // Zdarzenie z obsługą…
            if (e is HandledMouseEventArgs handled)
            {
                // …obsłużono.
                handled.Handled = true;
            }
        }
    }

    // Zwolnienie myszy.
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseUp(e);
        // Koniec przeciągania.
        _dragStart = null;
    }

    // Fokus.
    protected override void OnGotFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnGotFocus(e);
        // Miganie.
        _blink.Start();
        // Widoczny kursor.
        ShowCaret();
    }

    // Utrata fokusu.
    protected override void OnLostFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnLostFocus(e);
        // Bez migania.
        _blink.Stop();
        // Odświeżamy.
        Invalidate();
    }

    // Zmiana czcionki.
    protected override void OnFontChanged(EventArgs e)
    {
        // Metoda bazowa.
        base.OnFontChanged(e);
        // Czyścimy czcionki.
        ClearFonts();
        // Układamy na nowo.
        Arrange();
    }

    // Zmiana DPI.
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        // Metoda bazowa.
        base.OnDpiChangedAfterParent(e);
        // Czyścimy czcionki.
        ClearFonts();
        // Układamy na nowo.
        Arrange();
    }

    // Po utworzeniu uchwytu okna.
    protected override void OnHandleCreated(EventArgs e)
    {
        // Metoda bazowa.
        base.OnHandleCreated(e);
        // Układamy.
        Arrange();
    }

    // Zmiana rozmiaru.
    protected override void OnResize(EventArgs e)
    {
        // Metoda bazowa.
        base.OnResize(e);
        // Przewijamy do kursora.
        ScrollToCaret();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Grafika.
        Graphics g = e.Graphics;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Pole z ramką (podświetlone albo zwykłe).
        RoundedRectangle.Paint(g, ClientRectangle, LogicalToDeviceUnits(Theme.Radius), IsLit ? LitSurface() : _palette.Surface, Focused ? _palette.Focus : _palette.Border, LogicalToDeviceUnits(1) * (Focused ? 2F : 1F));
        // Wnętrze.
        Rectangle inner = Rectangle.Inflate(ClientRectangle, -LogicalToDeviceUnits(2), -LogicalToDeviceUnits(2));
        // Przycinamy.
        g.SetClip(inner);
        // Pokazujemy podpowiedź…
        if (ShowsPlaceholder)
        {
            // Drawn also with the caret in the field (the window opens so), a little after the caret.
            TextRenderer.DrawText(g, Placeholder, base.Font, new Point(SidePadding + LogicalToDeviceUnits(4), (Height - base.Font.Height) / 2), _palette.TextMuted, TextFormatFlags.NoPadding);
        }

        // Przewinięcie.
        g.TranslateTransform(-_scroll, 0);
        // Pióro kropkowane.
        using var dotted = new Pen(_palette.TextMuted, Math.Max(1, LogicalToDeviceUnits(1))) { DashStyle = DashStyle.Dot };
        // Dla każdego pustego miejsca…
        foreach (RectangleF box in _frame.Placeholders)
        {
            // …kropkowany prostokąt.
            g.DrawRectangle(dotted, box.X, box.Y, box.Width, box.Height);
        }

        // Jest zaznaczenie…
        if (SelectionSpan() is { } selection)
        {
            // …pędzel…
            using var highlight = new SolidBrush(Color.FromArgb(_palette.IsDark ? 110 : 70, _palette.Accent));
            // …tło zaznaczenia.
            g.FillRectangle(highlight, selection);
        }

        // Pędzel tekstu.
        using var bar = new SolidBrush(_palette.Text);
        // Dla każdej kreski ułamka…
        foreach (RectangleF line in _frame.Bars)
        {
            // …rysujemy.
            g.FillRectangle(bar, line);
        }

        // Dla każdego znaku…
        foreach (Glyph glyph in _frame.Glyphs)
        {
            // …rysujemy.
            TextRenderer.DrawText(g, glyph.Text, glyph.Font, new Point((int)Math.Round(glyph.X), (int)Math.Round(glyph.Top)), _palette.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoClipping | TextFormatFlags.PreserveGraphicsTranslateTransform | TextFormatFlags.PreserveGraphicsClipping);
        }

        // Jest błąd…
        if (ErrorSpan() is { } error)
        {
            // …falka.
            PaintWave(g, error);
        }

        // Bez przesunięcia.
        g.ResetTransform();
        // Zanikające boki ze strzałkami.
        PaintHiddenSides(g, inner);
        // Przesunięcie.
        g.TranslateTransform(-_scroll, 0);
        // Fokus i widoczny kursor…
        if (Focused && _caretShown && _frame.Slots.FirstOrDefault(slot => slot.Row == _document.Caret.Row && slot.Index == _document.Caret.Index) is { Row: not null } caret)
        {
            // …kreska kursora.
            g.FillRectangle(bar, caret.X, caret.Top, Math.Max(1.5F, LogicalToDeviceUnits(1) * 1.5F), caret.Bottom - caret.Top);
        }
    }

    // Własny obiekt dostępności.
    protected override AccessibleObject CreateAccessibilityInstance() => new EditorAccessible(this);

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …zegar…
            _blink.Dispose();
            // …menu…
            ContextMenuStrip?.Dispose();
            // …czcionki.
            ClearFonts();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // The menu of the right button: cut, copy, paste, select all, clear.
    private ContextMenuStrip BuildMenu()
    {
        // Menu.
        var menu = new ContextMenuStrip();
        // Wytnij.
        var cut = new ToolStripMenuItem(Ui.EquationMenuCut, null, (_, _) => Cut()) { ShortcutKeyDisplayString = "Ctrl+X" };
        // Kopiuj.
        var copy = new ToolStripMenuItem(Ui.ShortcutCopy, null, (_, _) => Copy()) { ShortcutKeyDisplayString = "Ctrl+C" };
        // Wklej.
        var paste = new ToolStripMenuItem(Ui.ShortcutPaste, null, (_, _) => Paste()) { ShortcutKeyDisplayString = "Ctrl+V" };
        // Zaznacz wszystko.
        var all = new ToolStripMenuItem(Ui.EquationMenuSelectAll, null, (_, _) => Edit(_document.SelectAll)) { ShortcutKeyDisplayString = "Ctrl+A" };
        // Wyczyść.
        var clear = new ToolStripMenuItem(Ui.EquationMenuClear, null, (_, _) => Edit(() =>
        {
            _document.SelectAll();
            _document.Delete();
        }));
        // Pozycje.
        menu.Items.AddRange([cut, copy, paste, new ToolStripSeparator(), all, clear]);
        // Przy otwarciu…
        menu.Opening += (_, _) =>
        {
            // …wytnij tylko przy zaznaczeniu…
            cut.Enabled = _document.Selection is not null;
            // …kopiuj i wyczyść tylko przy treści.
            copy.Enabled = clear.Enabled = !_document.IsEmpty;
        };
        // Menu.
        return menu;
    }

    /// <summary>The name of the place of the caret for screen readers: the equation, a numerator, a denominator or an exponent.</summary>
    // Atrybut: projektant tego nie pokazuje (nazwa miejsca kursora).
    [Browsable(false)]
    public string CaretPlaceName => _document.Caret.Row.Owner switch
    {
        // Licznik.
        EquationFraction fraction when _document.Caret.Row == fraction.Numerator => Ui.EquationPlaceNumerator,
        // Mianownik.
        EquationFraction => Ui.EquationPlaceDenominator,
        // Wykładnik.
        EquationPower => Ui.EquationPlaceExponent,
        // Wzór główny.
        _ => Ui.EquationPlaceMain,
    };

    /// <summary>True while the field is lit in the accent colour (a value has just been put into it).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (podświetlenie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLit
    {
        // Odczyt.
        get => _lit;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _lit = value;
            // …odświeżamy.
            Invalidate();
        }
    }

    // The surface with a quarter of the accent.
    private Color LitSurface()
    {
        // Mieszanie składowej.
        static int Mix(int surface, int accent) => surface + ((accent - surface) / 4);
        // Tło.
        Color surface = _palette.Surface;
        // Akcent.
        Color accent = _palette.Accent;
        // Mieszanka.
        return Color.FromArgb(Mix(surface.R, accent.R), Mix(surface.G, accent.G), Mix(surface.B, accent.B));
    }

    /// <summary>True when the hint is drawn: the field is empty, whether it has the caret or not.</summary>
    // Atrybut: projektant tego nie pokazuje (czy widać podpowiedź).
    [Browsable(false)]
    public bool ShowsPlaceholder => _document.IsEmpty && Placeholder.Length > 0;

    // Margines boczny.
    private int SidePadding => LogicalToDeviceUnits(Theme.Space(3));

    // Rozmiar wzoru w pikselach.
    private float BaseSize => base.Font.SizeInPoints * DeviceDpi / 72F;

    // Wykonuje edycję.
    private void Typed(Action action)
    {
        // Zmiana z klawiatury…
        _keyboard = true;
        // …próbujemy…
        try
        {
            // …edycja.
            Edit(action);
        }
        // Zawsze…
        finally
        {
            // …koniec zmiany z klawiatury.
            _keyboard = false;
        }
    }

    // Edycja z widocznym kursorem.
    private void Edit(Action action)
    {
        // Edycja.
        action();
        // Widoczny kursor.
        ShowCaret();
    }

    // Pokazuje kursor.
    private void ShowCaret()
    {
        // Widoczny.
        _caretShown = true;
        // Przewijamy do niego.
        ScrollToCaret();
        // Odświeżamy.
        Invalidate();
    }

    // Lays the formula out, grows the field to its height and keeps the caret in view.
    private void Arrange()
    {
        // Rozmiar.
        float size = BaseSize;
        // Mierzymy wzór.
        RowBox root = Measure(_document.Root, size);
        // Margines pionowy.
        int verticalPadding = LogicalToDeviceUnits(Theme.Space(2));
        // The field is as high as one level of a fraction from the start, so the first fraction does not move what is below.
        float content = Math.Max(root.Ascent + root.Descent, OneFractionHeight(size));
        // Wysokość.
        int height = (int)Math.Ceiling(content) + (2 * verticalPadding) + LogicalToDeviceUnits(4);
        // Nie mniej niż najmniejsza.
        int wanted = Math.Max(MinimumSize.Height, height);
        // Inna wysokość, a pole zadokowane u góry, u dołu albo wcale…
        if (wanted != Height && Dock is DockStyle.Top or DockStyle.Bottom or DockStyle.None)
        {
            // …zmieniamy.
            Height = wanted;
        }

        // Nowe ułożenie.
        var frame = new Frame();
        // Linia bazowa na środku.
        float baseline = ((Height - (root.Ascent + root.Descent)) / 2F) + root.Ascent;
        // Rozmieszczamy.
        root.Place(SidePadding, baseline, frame);
        // Zapamiętujemy.
        _frame = frame;
        // Szerokość treści.
        _contentWidth = root.Width + (2 * SidePadding);
        // Przewijamy do kursora.
        ScrollToCaret();
        // Odświeżamy.
        Invalidate();
    }

    // Przewija tak, żeby kursor był widoczny.
    private void ScrollToCaret()
    {
        // Brak miejsca kursora…
        if (_frame.Slots.FirstOrDefault(slot => slot.Row == _document.Caret.Row && slot.Index == _document.Caret.Index) is not { Row: not null } caret)
        {
            // …koniec.
            return;
        }

        // Prawa krawędź.
        float right = Width - SidePadding;
        // Kursor za prawą…
        if (caret.X - _scroll > right)
        {
            // …przewijamy w prawo.
            _scroll = caret.X - right;
        }
        // Kursor przed lewą…
        else if (caret.X - _scroll < SidePadding)
        {
            // …przewijamy w lewo.
            _scroll = Math.Max(0, caret.X - SidePadding);
        }

        // W granicach.
        _scroll = Math.Clamp(_scroll, 0, MaxScroll);
    }

    // Największe przewinięcie.
    private float MaxScroll => Math.Max(0, _contentWidth - Width);

    /// <summary>How far the formula is moved to the left (0 at its start).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (przewinięcie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float ScrollOffset => _scroll;

    /// <summary>True when a part of the formula is hidden behind the left edge.</summary>
    // Atrybut: projektant tego nie pokazuje (ukryte z lewej).
    [Browsable(false)]
    public bool IsCutOnTheLeft => _scroll > 0.5F;

    /// <summary>True when a part of the formula is hidden behind the right edge.</summary>
    // Atrybut: projektant tego nie pokazuje (ukryte z prawej).
    [Browsable(false)]
    public bool IsCutOnTheRight => _scroll < MaxScroll - 0.5F;

    /// <summary>The arrow at the left edge, clicked to see the hidden start (empty when nothing is hidden there).</summary>
    // Atrybut: projektant tego nie pokazuje (strzałka lewa).
    [Browsable(false)]
    public Rectangle LeftArrowBounds => IsCutOnTheLeft ? ArrowBounds(left: true) : Rectangle.Empty;

    /// <summary>The arrow at the right edge, clicked to see the hidden end (empty when nothing is hidden there).</summary>
    // Atrybut: projektant tego nie pokazuje (strzałka prawa).
    [Browsable(false)]
    public Rectangle RightArrowBounds => IsCutOnTheRight ? ArrowBounds(left: false) : Rectangle.Empty;

    /// <summary>Moves the formula sideways by a turn of the wheel (positive delta shows the start).</summary>
    // Przewija kółkiem w bok.
    public void WheelSideways(int delta) => ScrollBy(-delta / 120F * Step);

    // One click of an arrow or one notch of the wheel: a third of the field.
    private float Step => Math.Max(LogicalToDeviceUnits(24), Width / 3F);

    // Przewija o odległość.
    private void ScrollBy(float distance)
    {
        // Nowe przewinięcie w granicach.
        float wanted = Math.Clamp(_scroll + distance, 0, MaxScroll);
        // Zmiana…
        if (wanted != _scroll)
        {
            // …zapamiętujemy…
            _scroll = wanted;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Obszar strzałki.
    private Rectangle ArrowBounds(bool left)
    {
        // Szerokość.
        int width = LogicalToDeviceUnits(18);
        // Margines.
        int edge = LogicalToDeviceUnits(2);
        // Prostokąt przy krawędzi.
        return new Rectangle(left ? edge : Width - edge - width, edge, width, Height - (2 * edge));
    }

    // Krok strzałki pod punktem albo null.
    private float? ArrowAt(Point point) =>
        LeftArrowBounds.Contains(point) ? -Step
        : RightArrowBounds.Contains(point) ? Step
        : null;

    // A side with a hidden part fades into the background and shows a small arrow that points to it.
    private void PaintHiddenSides(Graphics g, Rectangle inner)
    {
        // Dla każdej strony…
        foreach ((Rectangle arrow, bool left) in new[] { (LeftArrowBounds, true), (RightArrowBounds, false) })
        {
            // …bez strzałki…
            if (arrow.IsEmpty)
            {
                // …pomijamy.
                continue;
            }

            // Szerokość zaniku.
            int fadeWidth = LogicalToDeviceUnits(36);
            // Obszar zaniku.
            var fade = new Rectangle(left ? inner.Left : inner.Right - fadeWidth, inner.Top, fadeWidth, inner.Height);
            // Kolor pełny.
            Color solid = _palette.Surface;
            // Kolor przezroczysty.
            Color clear = Color.FromArgb(0, solid);
            // Pędzel gradientu…
            using (var brush = new LinearGradientBrush(new Rectangle(fade.X - 1, fade.Y, fade.Width + 2, fade.Height), left ? solid : clear, left ? clear : solid, LinearGradientMode.Horizontal))
            {
                // …zanik.
                g.FillRectangle(brush, fade);
            }

            // Środek strzałki.
            float middleY = arrow.Top + (arrow.Height / 2F);
            // Połowa wysokości.
            float half = LogicalToDeviceUnits(4);
            // Czubek.
            float tipX = left ? arrow.Left + LogicalToDeviceUnits(5) : arrow.Right - LogicalToDeviceUnits(5);
            // Tył.
            float backX = left ? tipX + half : tipX - half;
            // Pióro.
            using var pen = new Pen(_palette.Accent, Math.Max(1.5F, LogicalToDeviceUnits(1) * 1.75F)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            // Strzałka.
            g.DrawLines(pen, [new PointF(backX, middleY - half), new PointF(tipX, middleY), new PointF(backX, middleY + half)]);
        }
    }

    // From the slot at the start of the selection to the slot at its end, as high as the row.
    private RectangleF? SelectionSpan()
    {
        // Brak zaznaczenia…
        if (_document.Selection is not { } selection)
        {
            // …null.
            return null;
        }

        // Miejsca początku i końca.
        Slot[] slots = [.. _frame.Slots.Where(slot => slot.Row == selection.Row && (slot.Index == selection.Start || slot.Index == selection.End))];
        // Brak…
        if (slots.Length < 2)
        {
            // …null.
            return null;
        }

        // Pierwsze.
        Slot first = slots.First(slot => slot.Index == selection.Start);
        // Ostatnie.
        Slot last = slots.First(slot => slot.Index == selection.End);
        // Góra.
        float top = Math.Min(first.Top, last.Top);
        // Dół.
        float bottom = Math.Max(first.Bottom, last.Bottom);
        // A fraction or an exponent inside: the highlight covers its whole height.
        var inner = new HashSet<EquationRow>();
        // Elementy do sprawdzenia.
        var pending = new Stack<EquationNode>(selection.Row.Items.Skip(selection.Start).Take(selection.Length));
        // Dopóki są…
        while (pending.Count > 0)
        {
            // …dla każdego wiersza w środku…
            foreach (EquationRow row in pending.Pop().Rows)
            {
                // …zapamiętujemy…
                inner.Add(row);
                // …dla każdego elementu…
                foreach (EquationNode node in row.Items)
                {
                    // …sprawdzamy dalej.
                    pending.Push(node);
                }
            }
        }

        // Dla miejsc w zagnieżdżonych wierszach…
        foreach (Slot slot in _frame.Slots.Where(slot => inner.Contains(slot.Row)))
        {
            // …góra…
            top = Math.Min(top, slot.Top);
            // …dół.
            bottom = Math.Max(bottom, slot.Bottom);
        }

        // Prostokąt.
        return RectangleF.FromLTRB(first.X, top, last.X, bottom);
    }

    // Under the element at the error place: from its slot to the next one; at the end of a row, a short piece after it.
    private RectangleF? ErrorSpan()
    {
        // Brak błędu…
        if (_error is not { } place)
        {
            // …null.
            return null;
        }

        // Miejsce początku.
        Slot? start = null;
        // Miejsce końca.
        Slot? end = null;
        // Dla miejsc w wierszu błędu…
        foreach (Slot slot in _frame.Slots.Where(slot => slot.Row == place.Row))
        {
            // …początek…
            if (slot.Index == place.Index)
            {
                // …zapamiętujemy…
                start = slot;
            }
            // …następne…
            else if (slot.Index == place.Index + 1)
            {
                // …zapamiętujemy.
                end = slot;
            }
        }

        // Brak początku…
        if (start is not { } from)
        {
            // …null.
            return null;
        }

        // Szerokość.
        float width = end is { } to ? to.X - from.X : BaseSize * 0.5F;
        // Prostokąt pod znakiem.
        return new RectangleF(from.X, from.Bottom - LogicalToDeviceUnits(2), Math.Max(width, LogicalToDeviceUnits(4)), LogicalToDeviceUnits(4));
    }

    // The wavy underline of a spelling error, in the colour of a replaced part.
    private void PaintWave(Graphics g, RectangleF span)
    {
        // Krok falki.
        float step = Math.Max(2F, LogicalToDeviceUnits(2));
        // Punkty.
        var points = new List<PointF>();
        // Dla kolejnych X…
        for (float x = span.Left, k = 0; x <= span.Right; x += step, k++)
        {
            // …na zmianę dół i góra.
            points.Add(new PointF(x, k % 2 == 0 ? span.Bottom : span.Top));
        }

        // Są co najmniej dwa punkty…
        if (points.Count > 1)
        {
            // …pióro…
            using var pen = new Pen(_palette.HlReplaced, Math.Max(1F, LogicalToDeviceUnits(1)));
            // …linia.
            g.DrawLines(pen, [.. points]);
        }
    }

    // Czcionka według rozmiaru i kursywy.
    private Font FontOf(float size, bool italic)
    {
        // Klucz.
        var key = ((int)Math.Round(size * 10), italic);
        // Brak w pamięci…
        if (!_fonts.TryGetValue(key, out Font? font))
        {
            // …nowa…
            font = new Font("Cambria", Math.Max(6F, size), italic ? FontStyle.Italic : FontStyle.Regular, GraphicsUnit.Pixel);
            // …zapamiętujemy.
            _fonts[key] = font;
        }

        // Czcionka.
        return font;
    }

    // Zwalnia czcionki.
    private void ClearFonts()
    {
        // Dla każdej…
        foreach (Font font in _fonts.Values)
        {
            // …zwalniamy.
            font.Dispose();
        }

        // Czyścimy.
        _fonts.Clear();
    }

    // Measuring: every row and element becomes a box with its width, the height above the baseline and below it.
    private RowBox Measure(EquationRow row, float size)
    {
        // Prostokąt wiersza.
        var box = new RowBox(row, size);
        // Litery pisane prosto.
        bool[] upright = UprightLetters(row);
        // Dla każdego elementu…
        for (int i = 0; i < row.Items.Count; i++)
        {
            // …prostokąt według rodzaju.
            box.Items.Add(row.Items[i] switch
            {
                EquationSymbol { Value: EquationSymbol.LineBreak } => new LineBreakBox(),
                EquationFraction fraction => MeasureFraction(fraction, size),
                EquationPower power => MeasurePower(power, size),
                EquationSymbol symbol => MeasureSymbol(row, i, symbol, size, upright[i]),
                _ => throw new InvalidOperationException("Unknown element."),
            });
        }

        // Kończymy wiersz.
        box.Finish();
        // Wiersz.
        return box;
    }

    // The height of a fraction of single characters (x over 2) with an exponent in it: the room kept for one level.
    private float OneFractionHeight(float size)
    {
        // Przykładowy ułamek.
        var sample = new EquationFraction();
        // Licznik: x.
        sample.Numerator.Insert(0, new EquationSymbol('x'));
        // Potęga.
        var power = new EquationPower();
        // Wykładnik: 2.
        power.Exponent.Insert(0, new EquationSymbol('2'));
        // Mianownik: s…
        sample.Denominator.Insert(0, new EquationSymbol('s'));
        // …do potęgi.
        sample.Denominator.Insert(1, power);
        // Mierzymy.
        Box box = MeasureFraction(sample, size);
        // Wysokość.
        return box.Ascent + box.Descent;
    }

    // Mierzy ułamek.
    private Box MeasureFraction(EquationFraction fraction, float size)
    {
        // Mniejszy rozmiar w środku.
        float inner = Math.Max(9F, size * 0.9F);
        // Prostokąt ułamka.
        return new FractionBox(Measure(fraction.Numerator, inner), Measure(fraction.Denominator, inner), size);
    }

    // Mierzy potęgę (mniejszy wykładnik).
    private Box MeasurePower(EquationPower power, float size) => new PowerBox(Measure(power.Exponent, Math.Max(8F, size * 0.68F)), size);

    // Mierzy znak.
    private GlyphBox MeasureSymbol(EquationRow row, int index, EquationSymbol symbol, float size, bool upright)
    {
        // Znak.
        char c = symbol.Value;
        // Poprzedni element.
        int previous = index - 1;
        // Pomijamy spacje…
        while (previous >= 0 && row.Items[previous] is EquationSymbol { Value: ' ' })
        {
            // …wstecz.
            previous--;
        }

        // Minus albo plus na początku: jednoargumentowy.
        bool unary = c is '-' or '+' && (previous < 0 || row.Items[previous] is EquationSymbol { Value: '(' or '=' or ',' or ';' or '^' });

        // Typed spaces next to an operator (which has its own gap) take no room, and a run of spaces is one gap: never two.
        bool collapsed = false;
        // Spacja…
        if (c == ' ')
        {
            // …początek ciągu spacji…
            int start = index;
            // …szukamy w lewo…
            while (start > 0 && row.Items[start - 1] is EquationSymbol { Value: ' ' })
            {
                // …wstecz.
                start--;
            }

            // …koniec ciągu…
            int end = index;
            // …szukamy w prawo…
            while (end + 1 < row.Items.Count && row.Items[end + 1] is EquationSymbol { Value: ' ' })
            {
                // …dalej.
                end++;
            }

            // …czy obok operatora…
            static bool Operator(EquationNode node) => node is EquationSymbol { Value: '+' or '-' or '−' or '=' or '*' or ',' or ';' };
            // …spacja zwinięta.
            collapsed = index != start || (start > 0 && Operator(row.Items[start - 1])) || (end + 1 < row.Items.Count && Operator(row.Items[end + 1]));
        }
        // Tekst i odstępy według znaku.
        (string text, float before, float after) = c switch
        {
            // Minus.
            '-' => ("−", unary ? 0 : 0.22F, unary ? 0.05F : 0.22F),
            // Plus.
            '+' => ("+", unary ? 0 : 0.22F, unary ? 0.05F : 0.22F),
            // Równa się.
            '=' => ("=", 0.28F, 0.28F),
            // Mnożenie: kropka.
            '*' => ("·", 0.1F, 0.1F),
            // Prim.
            '\'' => (Primes(row, index), 0, 0.02F),
            // Przecinek i średnik.
            ',' or ';' => (c.ToString(), 0, 0.4F),
            // Spacja.
            ' ' => ("", 0, collapsed ? 0 : 0.18F),
            // Inne.
            _ => (c.ToString(), 0, 0),
        };
        // Drugi i trzeci prim…
        if (c == '\'' && text.Length == 0)
        {
            // The second and third prime of ″ and ‴ are drawn by the first one.
            after = 0;
        }

        // Kursywa: litery, ale nie funkcje, e i π.
        bool italic = char.IsLetter(c) && !upright && c is not ('e' or 'π');
        // Czcionka.
        Font font = FontOf(size, italic);
        // Szerokość.
        float width = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding).Width;
        // Wysokość nad linią bazową.
        float ascent = font.FontFamily.GetCellAscent(font.Style) * font.Size / font.FontFamily.GetEmHeight(font.Style);
        // Prostokąt znaku.
        return new GlyphBox(text, font, width, size * before, size * after, ascent, size);
    }

    // Two or three apostrophes in a row are drawn as one mark, ″ or ‴, close to the letter; the rest of the run takes no room.
    private static string Primes(EquationRow row, int index)
    {
        // Czy to apostrof.
        static bool Prime(EquationNode node) => node is EquationSymbol { Value: '\'' };
        // Początek ciągu.
        int start = index;
        // Szukamy w lewo…
        while (start > 0 && Prime(row.Items[start - 1]))
        {
            // …wstecz.
            start--;
        }

        // Koniec ciągu.
        int end = index;
        // Szukamy w prawo…
        while (end + 1 < row.Items.Count && Prime(row.Items[end + 1]))
        {
            // …dalej.
            end++;
        }

        // Długość.
        int length = end - start + 1;
        // Więcej niż trzy…
        if (length > 3)
        {
            // …pojedynczy prim.
            return "′";
        }

        // Pierwszy rysuje znak, reszta nic.
        return index != start ? "" : length switch { 1 => "′", 2 => "″", _ => "‴" };
    }

    // Letters of sin, cos, sinh, cosh and exp stand upright, like on paper.
    private static bool[] UprightLetters(EquationRow row)
    {
        // Wynik.
        var upright = new bool[row.Items.Count];
        // Indeks.
        int i = 0;
        // Dopóki są elementy…
        while (i < row.Items.Count)
        {
            // …początek słowa…
            int start = i;
            // …litery…
            while (i < row.Items.Count && row.Items[i] is EquationSymbol { IsLetter: true })
            {
                // …dalej.
                i++;
            }

            // Jest słowo…
            if (i > start)
            {
                // …słowo…
                string word = string.Concat(row.Items.Skip(start).Take(i - start).Cast<EquationSymbol>().Select(s => s.Value));
                // …dla każdej funkcji…
                foreach (string name in FunctionNames)
                {
                    // …dla każdego wystąpienia…
                    for (int at = word.IndexOf(name, StringComparison.Ordinal); at >= 0; at = word.IndexOf(name, at + 1, StringComparison.Ordinal))
                    {
                        // …dla każdej litery…
                        for (int k = 0; k < name.Length; k++)
                        {
                            // …prosto.
                            upright[start + at + k] = true;
                        }
                    }
                }
            }
            // Inaczej…
            else
            {
                // …dalej.
                i++;
            }
        }

        // Wynik.
        return upright;
    }

    // Miejsce kursora: wiersz, indeks, położenie, głębokość.
    private readonly record struct Slot(EquationRow Row, int Index, float X, float Top, float Bottom, int Depth);

    // Znak do narysowania.
    private readonly record struct Glyph(string Text, Font Font, float X, float Top);

    // Ułożenie wzoru.
    private sealed class Frame
    {
        // Miejsca kursora.
        public List<Slot> Slots { get; } = [];

        // Znaki.
        public List<Glyph> Glyphs { get; } = [];

        // Kreski ułamków.
        public List<RectangleF> Bars { get; } = [];

        // Puste miejsca.
        public List<RectangleF> Placeholders { get; } = [];
    }

    // Abstrakcyjna klasa bazowa prostokąta; pochodne: znak, wiersz, ułamek, potęga.
    private abstract class Box
    {
        // Szerokość.
        public float Width { get; protected set; }

        // Wysokość nad linią bazową.
        public float Ascent { get; protected set; }

        // Wysokość pod linią bazową.
        public float Descent { get; protected set; }

        // Metoda abstrakcyjna: rozmieszcza (polimorfizm).
        public abstract void Place(float x, float baseline, Frame frame);
    }

    // Prostokąt znaku; dziedziczy po Box.
    private sealed class GlyphBox : Box
    {
        // Tekst.
        private readonly string _text;
        // Czcionka.
        private readonly Font _font;
        // Odstęp przed.
        private readonly float _before;
        // Wysokość czcionki nad linią.
        private readonly float _fontAscent;

        // Konstruktor.
        public GlyphBox(string text, Font font, float width, float before, float after, float fontAscent, float size)
        {
            // Tekst.
            _text = text;
            // Czcionka.
            _font = font;
            // Odstęp przed.
            _before = before;
            // Wysokość czcionki.
            _fontAscent = fontAscent;
            // Szerokość z odstępami.
            Width = before + width + after;
            // Nad linią.
            Ascent = size * 0.74F;
            // Pod linią.
            Descent = size * 0.24F;
        }

        // Rozmieszczenie: znak (nadpisanie metody abstrakcyjnej).
        public override void Place(float x, float baseline, Frame frame) =>
            frame.Glyphs.Add(new Glyph(_text, _font, x + _before, baseline - _fontAscent));
    }

    // Nowa linia: nic nie rysuje, wiersz zaczyna za nią następną linię; dziedziczy po Box.
    private sealed class LineBreakBox : Box
    {
        // Rozmieszczenie: nic (nadpisanie).
        public override void Place(float x, float baseline, Frame frame)
        {
        }
    }

    // Prostokąt wiersza; dziedziczy po Box.
    private sealed class RowBox(EquationRow row, float size) : Box
    {
        // Linie wiersza: elementy od Start do End (bez nowej linii), szerokość, wysokość nad i pod linią bazową.
        private readonly List<(int Start, int End, float Width, float Ascent, float Descent)> _lines = [];
        // Czy to puste miejsce.
        private bool _placeholder;

        // Odstęp między liniami.
        private float LineGap => size * 0.35F;

        // Elementy.
        public List<Box> Items { get; } = [];

        // Kończy pomiar.
        public void Finish()
        {
            // Pusty…
            if (Items.Count == 0)
            {
                // An empty place: a dotted square (the whole equation shows the hint instead).
                _placeholder = row.Owner is not null;
                // …szerokość…
                Width = _placeholder ? size * 0.62F : size * 0.1F;
                // …nad…
                Ascent = size * 0.74F;
                // …pod…
                Descent = size * 0.16F;
                // …koniec.
                return;
            }

            // Linie od nowa.
            _lines.Clear();
            // Początek bieżącej linii.
            int start = 0;
            // Każdy koniec linii (nowa linia albo koniec wiersza)…
            for (int i = 0; i <= Items.Count; i++)
            {
                // …nie koniec…
                if (i < Items.Count && Items[i] is not LineBreakBox)
                {
                    // …dalej.
                    continue;
                }

                // Elementy linii.
                List<Box> line = Items.GetRange(start, i - start);
                // Linia: szerokość i wysokości (pusta jak jeden znak).
                _lines.Add((start, i, line.Sum(item => item.Width), Math.Max(size * 0.74F, line.Count > 0 ? line.Max(item => item.Ascent) : 0), Math.Max(size * 0.24F, line.Count > 0 ? line.Max(item => item.Descent) : 0)));
                // Następna linia za nową linią.
                start = i + 1;
            }

            // Szerokość: najdłuższa linia.
            Width = _lines.Max(line => line.Width);
            // Nad: pierwsza linia.
            Ascent = _lines[0].Ascent;
            // Pod: pierwsza linia i wszystkie następne z odstępami.
            Descent = _lines[0].Descent + _lines.Skip(1).Sum(line => LineGap + line.Ascent + line.Descent);
        }

        // Rozmieszczenie wiersza (nadpisanie).
        public override void Place(float x, float baseline, Frame frame)
        {
            // Góra miejsc kursora.
            float top = baseline - (size * 0.82F);
            // Dół.
            float bottom = baseline + (size * 0.26F);
            // Puste miejsce…
            if (_placeholder)
            {
                // …kropkowany kwadrat…
                frame.Placeholders.Add(new RectangleF(x + (size * 0.06F), baseline - (size * 0.7F), size * 0.5F, size * 0.82F));
                // …miejsce kursora…
                frame.Slots.Add(new Slot(row, 0, x + (size * 0.12F), top, bottom, row.Depth));
                // …koniec.
                return;
            }

            // Linia bazowa bieżącej linii.
            float lineBaseline = baseline;
            // Każda linia…
            for (int k = 0; k < _lines.Count; k++)
            {
                // …następne niżej o poprzednią, odstęp i własną wysokość…
                if (k > 0)
                {
                    // …linia bazowa.
                    lineBaseline += _lines[k - 1].Descent + LineGap + _lines[k].Ascent;
                }

                // Góra miejsc kursora w linii.
                float lineTop = lineBaseline - (size * 0.82F);
                // Dół.
                float lineBottom = lineBaseline + (size * 0.26F);
                // Położenie od lewej.
                float position = x;
                // Dla każdego elementu linii…
                for (int i = _lines[k].Start; i < _lines[k].End; i++)
                {
                    // …miejsce kursora przed nim…
                    frame.Slots.Add(new Slot(row, i, position, lineTop, lineBottom, row.Depth));
                    // …element…
                    Items[i].Place(position, lineBaseline, frame);
                    // …następne.
                    position += Items[i].Width;
                }

                // Miejsce kursora na końcu linii (przed nową linią albo na końcu wiersza).
                frame.Slots.Add(new Slot(row, _lines[k].End, position, lineTop, lineBottom, row.Depth));
            }
        }
    }

    // Prostokąt ułamka; dziedziczy po Box.
    private sealed class FractionBox : Box
    {
        // Licznik.
        private readonly RowBox _numerator;
        // Mianownik.
        private readonly RowBox _denominator;
        // Oś.
        private readonly float _axis;
        // Odstęp.
        private readonly float _gap;
        // Grubość kreski.
        private readonly float _thickness;
        // Margines.
        private readonly float _pad;

        // Konstruktor.
        public FractionBox(RowBox numerator, RowBox denominator, float size)
        {
            // Licznik.
            _numerator = numerator;
            // Mianownik.
            _denominator = denominator;
            // Oś.
            _axis = size * 0.27F;
            // Odstęp.
            _gap = size * 0.1F;
            // Grubość.
            _thickness = Math.Max(1F, size * 0.055F);
            // Margines.
            _pad = size * 0.12F;
            // Szerokość.
            Width = Math.Max(numerator.Width, denominator.Width) + (2 * _pad);
            // Nad.
            Ascent = _axis + _gap + numerator.Descent + numerator.Ascent;
            // Pod.
            Descent = -_axis + _gap + denominator.Ascent + denominator.Descent;
        }

        // Rozmieszczenie ułamka (nadpisanie).
        public override void Place(float x, float baseline, Frame frame)
        {
            // Kreska.
            float bar = baseline - _axis;
            // Dodajemy kreskę.
            frame.Bars.Add(new RectangleF(x + (_pad * 0.5F), bar - (_thickness / 2), Width - _pad, _thickness));
            // Licznik nad.
            _numerator.Place(x + ((Width - _numerator.Width) / 2), bar - _gap - _numerator.Descent, frame);
            // Mianownik pod.
            _denominator.Place(x + ((Width - _denominator.Width) / 2), bar + _gap + _denominator.Ascent, frame);
        }
    }

    // Prostokąt potęgi; dziedziczy po Box.
    private sealed class PowerBox : Box
    {
        // Wykładnik.
        private readonly RowBox _exponent;
        // Podniesienie.
        private readonly float _shift;

        // Konstruktor.
        public PowerBox(RowBox exponent, float size)
        {
            // Wykładnik.
            _exponent = exponent;
            // Podniesienie.
            _shift = size * 0.42F;
            // Szerokość.
            Width = exponent.Width + (size * 0.06F);
            // Nad.
            Ascent = _shift + exponent.Ascent;
            // Pod.
            Descent = Math.Max(0, exponent.Descent - _shift);
        }

        // Rozmieszczenie wykładnika (nadpisanie).
        public override void Place(float x, float baseline, Frame frame) => _exponent.Place(x + 1, baseline - _shift, frame);
    }

    // Obiekt dostępności edytora; dziedziczy po ControlAccessibleObject.
    private sealed class EditorAccessible(EquationEditor owner) : ControlAccessibleObject(owner)
    {
        // Rola: tekst.
        public override AccessibleRole Role => AccessibleRole.Text;

        // As on paper (1/2, e^(-t)), not the notation of the parser with its extra parentheses.
        public override string? Value
        {
            // Odczyt.
            get => owner.Document.Root.PlainText();
            // Zapis.
            set => owner.Text = value ?? "";
        }

        // Where the caret is (numerator, denominator, exponent), then the description of the field.
        public override string Description =>
            string.Format(CultureInfo.CurrentCulture, Ui.EquationCaretPlaceFormat, owner.CaretPlaceName, owner.AccessibleDescription ?? "").TrimEnd();
    }
}
