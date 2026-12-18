using System.Text;

namespace BlokLab.Editing.Equations;

/// <summary>
/// An equation edited like in the equation editor of Word: typed characters go into rows, <c>/</c> makes a fraction with
/// a bar (what stands before it becomes the numerator), <c>^</c> makes a raised exponent, the arrows walk into and out of
/// the numerator, the denominator and the exponent. The text for the parser comes from <see cref="ToText"/>
/// (<c>(a)/(b)</c>, <c>^(n)</c>); <see cref="Load"/> reads such a text back (exponents are raised again, <c>a/b</c> gets its bar).
/// </summary>
public sealed class EquationDocument
{
    // The denominators and exponents made by typing „/” and „^”: there, a sign at the end leaves the place, as in Word.
    private readonly HashSet<EquationRow> _typedPlaces = [];

    // True while the caret stays where typing left it; a move by an arrow or a click turns leaving the place off.
    private bool _typing;
    private EquationCaret _caret;

    // The other end of the selection in the row of the caret; null without a selection.
    private int? _anchor;

    // The fraction or exponent selected by Backspace at the start of its first place: the next Backspace writes it inline.
    private EquationNode? _armed;

    // A change that keeps the text but not the look (a fraction written inline) is still a step of undo.
    private bool _keepStep;

    // Undo and redo: the text and the place of the caret before every change (typed characters of a word are one change).
    private const int HistoryLimit = 200;
    private readonly List<Snapshot> _undo = [];
    private readonly List<Snapshot> _redo = [];
    private int _changeDepth;
    private bool _pushed;
    private bool _lastWasTyping;

    /// <summary>An empty equation with the caret at its start.</summary>
    public EquationDocument()
    {
        Root = new EquationRow(null);
        Caret = new EquationCaret(Root, 0);
    }

    /// <summary>Raised after every change of the content (not after a move of the caret).</summary>
    public event EventHandler? Changed;

    /// <summary>The whole equation.</summary>
    public EquationRow Root { get; }

    /// <summary>The cursor.</summary>
    public EquationCaret Caret
    {
        get => _caret;
        private set
        {
            _caret = value;
            _typing = false;
            _anchor = null;
            _armed = null;
        }
    }

    /// <summary>The selected part of the row of the caret (Shift+arrows, a drag, a double click, Ctrl+A); null without one.</summary>
    public EquationSelection? Selection => _anchor is int anchor && anchor != Caret.Index
        ? new EquationSelection(Caret.Row, Math.Min(anchor, Caret.Index), Math.Max(anchor, Caret.Index))
        : null;

    /// <summary>What Ctrl+C copies: the selection, or the whole equation without one, as on paper (<c>1/2</c>, <c>e^(-t)</c>).</summary>
    public string CopyText()
    {
        if (Selection is not { } selection)
        {
            return Root.PlainText();
        }

        var text = new System.Text.StringBuilder();
        for (int i = selection.Start; i < selection.End; i++)
        {
            selection.Row.Items[i].WritePlain(text);
        }

        return text.ToString();
    }

    /// <summary>Shift+→: the selection grows by the element after the caret (in the same row).</summary>
    public void ExtendRight() => ExtendTo(Math.Min(Caret.Index + 1, Caret.Row.Items.Count));

    /// <summary>Shift+←: the selection grows by the element before the caret.</summary>
    public void ExtendLeft() => ExtendTo(Math.Max(Caret.Index - 1, 0));

    /// <summary>Shift+Home: the selection to the start of the row.</summary>
    public void ExtendHome() => ExtendTo(0);

    /// <summary>Shift+End: the selection to the end of the row.</summary>
    public void ExtendEnd() => ExtendTo(Caret.Row.Items.Count);

    /// <summary>Ctrl+A: the whole equation.</summary>
    public void SelectAll() => Select(new EquationSelection(Root, 0, Root.Items.Count));

    /// <summary>Selects <paramref name="selection"/>; the caret stands at its end.</summary>
    public void Select(EquationSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection.Row);
        int start = Math.Clamp(selection.Start, 0, selection.Row.Items.Count);
        int end = Math.Clamp(selection.End, start, selection.Row.Items.Count);
        Caret = new EquationCaret(selection.Row, end);
        _anchor = start;
    }

    /// <summary>A drag of the mouse from <paramref name="start"/> to <paramref name="end"/>: within the row where it started.</summary>
    public void SelectBetween(EquationCaret start, EquationCaret end)
    {
        ArgumentNullException.ThrowIfNull(start.Row);
        int index = end.Row == start.Row ? end.Index : IndexIn(start.Row, end, start.Index);
        Caret = start with { Index = Math.Clamp(index, 0, start.Row.Items.Count) };
        _anchor = Math.Clamp(start.Index, 0, start.Row.Items.Count);
    }

    /// <summary>A double click: the word or the number at <paramref name="place"/> (letters, digits and the decimal point).</summary>
    public void SelectWordAt(EquationCaret place)
    {
        ArgumentNullException.ThrowIfNull(place.Row);
        IReadOnlyList<EquationNode> items = place.Row.Items;
        static bool Word(EquationNode node) => node is EquationSymbol { Value: var c } && (char.IsLetterOrDigit(c) || c is '.' or '_');
        int start = Math.Clamp(place.Index, 0, items.Count);
        if (start < items.Count && !Word(items[start]) && start > 0 && Word(items[start - 1]))
        {
            start--;
        }

        if (start >= items.Count || !Word(items[start]))
        {
            Select(new EquationSelection(place.Row, start, Math.Min(start + 1, items.Count)));
            return;
        }

        int end = start;
        while (start > 0 && Word(items[start - 1]))
        {
            start--;
        }

        while (end < items.Count && Word(items[end]))
        {
            end++;
        }

        Select(new EquationSelection(place.Row, start, end));
    }

    // Where a place in another row lies in row: around the element of row that contains it (after it when it is right of the anchor).
    private static int IndexIn(EquationRow row, EquationCaret place, int anchor)
    {
        EquationRow? current = place.Row;
        int index = place.Index;
        while (current is not null && current != row)
        {
            if (current.Owner is not { Parent: { } parent } owner)
            {
                return row.Items.Count;
            }

            int at = parent.IndexOf(owner);
            index = parent == row && at < anchor ? at : at + 1;
            current = parent;
        }

        return index;
    }

    private void ExtendTo(int index)
    {
        int anchor = _anchor ?? Caret.Index;
        Caret = Caret with { Index = index };
        _anchor = anchor;
    }

    // Takes the selected elements out of their row; the caret stands where they were.
    private List<EquationNode> TakeSelection()
    {
        if (Selection is not { } selection)
        {
            return [];
        }

        var taken = new List<EquationNode>();
        for (int i = selection.Start; i < selection.End; i++)
        {
            taken.Add(selection.Row.RemoveAt(selection.Start));
        }

        Caret = new EquationCaret(selection.Row, selection.Start);
        return taken;
    }

    /// <summary>True when nothing is typed.</summary>
    public bool IsEmpty => Root.Items.Count == 0;

    /// <summary>True when a numerator, a denominator or an exponent is still empty (a dotted square on the screen).</summary>
    public bool HasEmptyPlace => AllRows().Any(row => row.Owner is not null && row.Items.Count == 0);

    /// <summary>The equation in the notation of the parser (docs/DSL.md §10).</summary>
    public string ToText()
    {
        var text = new StringBuilder();
        Root.WriteText(text);
        return text.ToString();
    }

    /// <summary>
    /// The place of the character <paramref name="position"/> of <see cref="ToText"/> (e.g. the position of a parse error):
    /// the caret before the element that wrote it, inside a numerator, a denominator or an exponent when it comes from there.
    /// A position past the end gives the end of the equation.
    /// </summary>
    public EquationCaret CaretAt(int position)
    {
        var map = new List<EquationCaret>();
        Root.MapText(map);
        return position < 0 ? new EquationCaret(Root, 0)
            : position < map.Count ? map[position]
            : new EquationCaret(Root, Root.Items.Count);
    }

    /// <summary>The element that wrote the character <paramref name="position"/> of <see cref="ToText"/>; null past the end.</summary>
    public EquationNode? NodeAt(int position) =>
        CaretAt(position) is var caret && caret.Index < caret.Row.Items.Count ? caret.Row.Items[caret.Index] : null;

    /// <summary>Replaces the content by <paramref name="text"/>; the caret goes to the end.</summary>
    public void Load(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        using IDisposable change = Change(typing: false);
        Root.Clear();
        _typedPlaces.Clear();
        Caret = new EquationCaret(Root, 0);
        Read(text, Root, 0);
        Caret = new EquationCaret(Root, Root.Items.Count);
        OnChanged();
    }

    /// <summary>
    /// The index in <see cref="Root"/> of the first comma or semicolon outside parentheses (where the initial conditions
    /// typed after the equation start); null when there is none.
    /// </summary>
    public int? ConditionsStart()
    {
        int depth = 0;
        for (int i = 0; i < Root.Items.Count; i++)
        {
            switch (Root.Items[i])
            {
                case EquationSymbol { Value: '(' }:
                    depth++;
                    break;
                case EquationSymbol { Value: ')' }:
                    depth--;
                    break;
                case EquationSymbol { Value: ',' or ';' } when depth == 0:
                    return i;
            }
        }

        return null;
    }

    /// <summary>Removes the end of the equation from <paramref name="index"/> of <see cref="Root"/> (and the spaces before it) as one step of undo.</summary>
    public void RemoveEndFrom(int index)
    {
        using IDisposable change = Change(typing: false);
        int start = Math.Clamp(index, 0, Root.Items.Count);
        while (start > 0 && Root.Items[start - 1] is EquationSymbol { Value: ' ' })
        {
            start--;
        }

        while (Root.Items.Count > start)
        {
            Root.RemoveAt(start);
        }

        Caret = new EquationCaret(Root, start);
        OnChanged();
    }

    /// <summary>Puts the caret at <paramref name="caret"/> (a place in a row of this equation).</summary>
    public void MoveTo(EquationCaret caret)
    {
        ArgumentNullException.ThrowIfNull(caret.Row);
        Caret = caret with { Index = Math.Clamp(caret.Index, 0, caret.Row.Items.Count) };
    }

    /// <summary>
    /// Types one character: <c>/</c> makes a fraction, <c>^</c> an exponent, anything else (also a space, which separates
    /// names such as <c>K 1(t)</c>) is inserted. As in Word, at the end of a denominator or an exponent made by typing
    /// <c>/</c> or <c>^</c> (without an open parenthesis) the signs <c>+ − = , ;</c> and the space leave it and are typed
    /// after it: <c>x'/2+x</c> is (x′)/(2) + x, <c>e^-2t + 1</c> is e^(−2t) + 1.
    /// </summary>
    public void Type(char character)
    {
        bool typing = _typing;
        if (character is '\t' or '\r' or '\n')
        {
            return;
        }

        // The letters and digits of one word are one change; a space, „/”, „^” or a replaced selection starts a new one.
        using IDisposable change = Change(typing: Selection is null && character is not (' ' or '/' or '^'));
        if (Selection is { } selected)
        {
            if (character == '(')
            {
                // As in code editors: the selection goes into parentheses.
                selected.Row.Insert(selected.End, new EquationSymbol(')'));
                selected.Row.Insert(selected.Start, new EquationSymbol('('));
                Caret = new EquationCaret(selected.Row, selected.End + 2);
                OnChanged();
                return;
            }

            if (character == '/')
            {
                // The selection becomes the numerator.
                EquationFraction made = Wrap(selected.Row, selected.Start, selected.End);
                Caret = new EquationCaret(made.Denominator, 0);
                _typedPlaces.Add(Caret.Row);
                OnChanged();
                _typing = true;
                return;
            }

            TakeSelection();
            typing = false;
        }

        switch (character)
        {
            case '/':
                MakeFraction(takeOperand: true);
                if (Caret.Row.Owner is EquationFraction fraction && Caret.Row == fraction.Denominator)
                {
                    _typedPlaces.Add(Caret.Row);
                }
                break;
            case '^':
                InsertPower();
                _typedPlaces.Add(Caret.Row);
                break;
            case '(' when ClosesItself():
                InsertSymbol('(');
                Caret.Row.Insert(Caret.Index, new EquationSymbol(')'));
                OnChanged();
                break;
            case ' ' when ReplaceGreekName():
                break;
            case ')' when Next is EquationSymbol { Value: ')' } && Balanced(Caret.Row):
                // The closing parenthesis is already there: it is stepped over.
                Caret = Caret with { Index = Caret.Index + 1 };
                break;
            default:
                while (typing && LeavesThePlace(character))
                {
                    EquationNode owner = Caret.Row.Owner!;
                    EquationRow parent = owner.Parent!;
                    Caret = new EquationCaret(parent, parent.IndexOf(owner) + 1);
                }

                InsertSymbol(character);
                OnChanged();
                break;
        }

        _typing = true;
    }

    // \zeta or omega before the caret, typed with a space after it, becomes ζ or ω (the space is not typed).
    private bool ReplaceGreekName()
    {
        (EquationRow row, int index) = Caret;
        int start = index;
        while (start > 0 && row.Items[start - 1] is EquationSymbol { Value: var c } && char.IsAsciiLetter(c))
        {
            start--;
        }

        if (start == index)
        {
            return false;
        }

        bool backslash = start > 0 && row.Items[start - 1] is EquationSymbol { Value: '\\' };
        if (!backslash && start > 0 && row.Items[start - 1] is EquationSymbol { Value: '_' })
        {
            return false;
        }

        string name = string.Concat(row.Items.Skip(start).Take(index - start).Cast<EquationSymbol>().Select(symbol => symbol.Value));
        if (GreekLetters.Find(name, backslash) is not { } letter)
        {
            return false;
        }

        int first = backslash ? start - 1 : start;
        for (int i = first; i < index; i++)
        {
            row.RemoveAt(first);
        }

        row.Insert(first, new EquationSymbol(letter));
        Caret = new EquationCaret(row, first + 1);
        OnChanged();
        return true;
    }

    private EquationNode? Next => Caret.Index < Caret.Row.Items.Count ? Caret.Row.Items[Caret.Index] : null;

    // „(” gets its „)” when nothing stands right after it that it could open (the end, a sign, a closing parenthesis).
    private bool ClosesItself() => Next is null or EquationSymbol { Value: ')' or '+' or '-' or '−' or '=' or ',' or ';' or ' ' };

    private static bool Balanced(EquationRow row) =>
        row.Items.OfType<EquationSymbol>().Sum(symbol => symbol.Value switch { '(' => 1, ')' => -1, _ => 0 }) == 0;

    // A sign typed at the end of a simple typed place (nothing open in it, not its first character) ends the place.
    private bool LeavesThePlace(char character)
    {
        (EquationRow row, int index) = Caret;
        if (!_typedPlaces.Contains(row) || index == 0 || index != row.Items.Count
            || character is not ('+' or '-' or '−' or '=' or ',' or ';' or ' '))
        {
            return false;
        }

        int open = row.Items.OfType<EquationSymbol>().Sum(symbol => symbol.Value switch { '(' => 1, ')' => -1, _ => 0 });
        return open <= 0 && row.Owner?.Parent is not null;
    }

    /// <summary>Types a text (pasted or from a button): <c>a/b</c> becomes a fraction with a bar, <c>^</c> raises the exponent.</summary>
    public void TypeText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        using IDisposable change = Change(typing: false);
        TakeSelection();
        Caret = Caret with { Index = Read(text, Caret.Row, Caret.Index) };
        OnChanged();
    }

    /// <summary>
    /// Inserts a template of the toolbox: the characters, with the caret where <paramref name="slot"/> stands
    /// (e.g. <c>sin(▯)</c> puts the caret between the parentheses).
    /// </summary>
    public void InsertTemplate(string template, char slot)
    {
        ArgumentNullException.ThrowIfNull(template);
        using IDisposable change = Change(typing: false);
        int place = template.IndexOf(slot, StringComparison.Ordinal);
        string before = place < 0 ? template : template[..place];
        string after = place < 0 ? "" : template[(place + 1)..].Replace(slot.ToString(), "", StringComparison.Ordinal);
        List<EquationNode> selected = TakeSelection();
        TypeText(before);
        foreach (EquationNode node in selected)
        {
            // The selection goes into the slot: „( )” around it, sin(…) of it.
            Caret.Row.Insert(Caret.Index, node);
            Caret = Caret with { Index = Caret.Index + 1 };
        }

        EquationCaret caret = Caret;
        TypeText(after);
        Caret = selected.Count > 0 ? Caret : caret;
    }

    /// <summary>An empty fraction at the caret; the caret goes into the numerator (the button „a/b”).</summary>
    public void InsertFraction()
    {
        using IDisposable change = Change(typing: false);
        if (Selection is { } selected)
        {
            EquationFraction made = Wrap(selected.Row, selected.Start, selected.End);
            Caret = new EquationCaret(made.Denominator, 0);
            OnChanged();
            return;
        }

        MakeFraction(takeOperand: false);
    }

    /// <summary>An empty exponent at the caret; the caret goes into it.</summary>
    public void InsertPower()
    {
        using IDisposable change = Change(typing: false);
        TakeSelection();
        var power = new EquationPower();
        Caret.Row.Insert(Caret.Index, power);
        Caret = new EquationCaret(power.Exponent, 0);
        OnChanged();
    }

    /// <summary>The arrow right: over a character, into a fraction or an exponent, out at the end of a place.</summary>
    public void MoveRight()
    {
        (EquationRow row, int index) = Caret;
        if (index < row.Items.Count)
        {
            EquationNode next = row.Items[index];
            Caret = next.Rows.Count > 0 ? new EquationCaret(next.Rows[0], 0) : Caret with { Index = index + 1 };
            return;
        }

        if (row.Owner is not { Parent: { } parent } owner)
        {
            return;
        }

        int place = IndexOfRow(owner, row);
        Caret = place + 1 < owner.Rows.Count
            ? new EquationCaret(owner.Rows[place + 1], 0)
            : new EquationCaret(parent, parent.IndexOf(owner) + 1);
    }

    /// <summary>The arrow left: the mirror of <see cref="MoveRight"/>.</summary>
    public void MoveLeft()
    {
        (EquationRow row, int index) = Caret;
        if (index > 0)
        {
            EquationNode previous = row.Items[index - 1];
            Caret = previous.Rows.Count > 0
                ? new EquationCaret(previous.Rows[^1], previous.Rows[^1].Items.Count)
                : Caret with { Index = index - 1 };
            return;
        }

        if (row.Owner is not { Parent: { } parent } owner)
        {
            return;
        }

        int place = IndexOfRow(owner, row);
        Caret = place > 0
            ? new EquationCaret(owner.Rows[place - 1], owner.Rows[place - 1].Items.Count)
            : new EquationCaret(parent, parent.IndexOf(owner));
    }

    /// <summary>The arrow up: from a denominator to its numerator.</summary>
    public void MoveUp() => MoveVertically(fromDenominator: true);

    /// <summary>The arrow down: from a numerator to its denominator.</summary>
    public void MoveDown() => MoveVertically(fromDenominator: false);

    /// <summary>
    /// Ctrl+→: over one word (a number or a name with its primes, a fraction or an exponent as a whole, one operator) and
    /// the spaces after it; at the end of a place out of it.
    /// </summary>
    public void MoveWordRight()
    {
        if (Caret.Index == Caret.Row.Items.Count)
        {
            MoveRight();
            return;
        }

        Caret = Caret with { Index = WordEnd(Caret.Row, Caret.Index) };
    }

    /// <summary>Ctrl+←: the mirror of <see cref="MoveWordRight"/>.</summary>
    public void MoveWordLeft()
    {
        if (Caret.Index == 0)
        {
            MoveLeft();
            return;
        }

        Caret = Caret with { Index = WordStart(Caret.Row, Caret.Index) };
    }

    /// <summary>Ctrl+Backspace: deletes the word before the caret (a selection when there is one).</summary>
    public void DeleteWordLeft()
    {
        if (Selection is null && Caret.Index > 0)
        {
            int end = Caret.Index;
            Caret = Caret with { Index = WordStart(Caret.Row, end) };
            _anchor = end;
        }

        Backspace();
    }

    /// <summary>Ctrl+Delete: deletes the word after the caret (a selection when there is one).</summary>
    public void DeleteWordRight()
    {
        if (Selection is null && Caret.Index < Caret.Row.Items.Count)
        {
            int start = Caret.Index;
            Caret = Caret with { Index = WordEnd(Caret.Row, start) };
            _anchor = start;
        }

        Delete();
    }

    private static bool IsWordPart(EquationNode node) =>
        node is EquationSymbol { Value: var c } && (char.IsLetterOrDigit(c) || c is '.' or '_' or '\'' or '′' or '″' or '‴');

    private static bool IsSpace(EquationNode node) => node is EquationSymbol { Value: ' ' };

    // After the word at index and the spaces behind it.
    private static int WordEnd(EquationRow row, int index)
    {
        IReadOnlyList<EquationNode> items = row.Items;
        int i = index;
        if (i < items.Count && IsWordPart(items[i]))
        {
            while (i < items.Count && IsWordPart(items[i]))
            {
                i++;
            }
        }
        else if (i < items.Count && !IsSpace(items[i]))
        {
            i++;
        }

        while (i < items.Count && IsSpace(items[i]))
        {
            i++;
        }

        return i;
    }

    // At the start of the word before index (the spaces before index skipped first).
    private static int WordStart(EquationRow row, int index)
    {
        IReadOnlyList<EquationNode> items = row.Items;
        int i = index;
        while (i > 0 && IsSpace(items[i - 1]))
        {
            i--;
        }

        if (i > 0 && IsWordPart(items[i - 1]))
        {
            while (i > 0 && IsWordPart(items[i - 1]))
            {
                i--;
            }
        }
        else if (i > 0)
        {
            i--;
        }

        return i;
    }

    /// <summary>Home: the start of the current row.</summary>
    public void MoveHome() => Caret = Caret with { Index = 0 };

    /// <summary>End: the end of the current row.</summary>
    public void MoveEnd() => Caret = Caret with { Index = Caret.Row.Items.Count };

    /// <summary>
    /// Backspace: deletes the character before the caret; an empty fraction or exponent before it is deleted, a filled one
    /// is entered. At the start of a place the caret goes back (an empty fraction or exponent is deleted). At the start of
    /// a filled numerator or exponent the first Backspace selects the whole fraction or power and the second one writes it
    /// in one line, <c>(a)/(b)</c> or <c>e^(…)</c>, without losing anything.
    /// </summary>
    public void Backspace()
    {
        using IDisposable change = Change(typing: false);
        EquationNode? armed = _armed;
        if (Selection is { Length: 1 } single && armed is not null && single.Row.Items[single.Start] == armed)
        {
            WriteInline(single.Row, single.Start);
            return;
        }

        if (Caret is { Index: 0, Row.Owner: { Parent: { } owner } node } && !node.IsEmpty && node.Rows[0] == Caret.Row)
        {
            int position = owner.IndexOf(node);
            Select(new EquationSelection(owner, position, position + 1));
            _armed = node;
            return;
        }

        if (Selection is not null)
        {
            TakeSelection();
            OnChanged();
            return;
        }

        (EquationRow row, int index) = Caret;
        if (index > 0)
        {
            EquationNode previous = row.Items[index - 1];
            if (previous.Rows.Count > 0 && !previous.IsEmpty)
            {
                MoveLeft();
                return;
            }

            if (previous is EquationSymbol { Value: '(' } && index < row.Items.Count && row.Items[index] is EquationSymbol { Value: ')' })
            {
                // An empty pair goes away at once.
                row.RemoveAt(index);
            }

            row.RemoveAt(index - 1);
            Caret = Caret with { Index = index - 1 };
            OnChanged();
            return;
        }

        LeaveEmptyOrMove(MoveLeft);
    }

    /// <summary>Delete: the mirror of <see cref="Backspace"/> for the element after the caret.</summary>
    public void Delete()
    {
        using IDisposable change = Change(typing: false);
        if (Selection is not null)
        {
            TakeSelection();
            OnChanged();
            return;
        }

        (EquationRow row, int index) = Caret;
        if (index < row.Items.Count)
        {
            EquationNode next = row.Items[index];
            if (next.Rows.Count > 0 && !next.IsEmpty)
            {
                MoveRight();
                return;
            }

            row.RemoveAt(index);
            OnChanged();
            return;
        }

        LeaveEmptyOrMove(MoveRight);
    }

    /// <summary>Every place of the caret in the equation, row by row (for drawing and for clicks).</summary>
    public IEnumerable<EquationRow> AllRows()
    {
        var stack = new Stack<EquationRow>();
        stack.Push(Root);
        while (stack.Count > 0)
        {
            EquationRow row = stack.Pop();
            yield return row;
            foreach (EquationNode node in row.Items.Reverse())
            {
                foreach (EquationRow inner in node.Rows.Reverse())
                {
                    stack.Push(inner);
                }
            }
        }
    }

    // Replaces the fraction or the power at row[index] by its content in one line: (numerator)/(denominator), ^(exponent).
    private void WriteInline(EquationRow row, int index)
    {
        EquationNode node = row.RemoveAt(index);
        var line = new List<EquationNode>();
        if (node is EquationFraction fraction)
        {
            AddGroup(line, fraction.Numerator, IsBareNumerator(fraction.Numerator));
            line.Add(new EquationSymbol('/'));
            AddGroup(line, fraction.Denominator, fraction.Denominator.Items.Count == 1);
        }
        else
        {
            line.Add(new EquationSymbol('^'));
            AddGroup(line, node.Rows[0], node.Rows[0].Items.Count == 1);
        }

        for (int i = 0; i < line.Count; i++)
        {
            row.Insert(index + i, line[i]);
        }

        Caret = new EquationCaret(row, index);
        _keepStep = true;
        OnChanged();
    }

    // The items of place, in parentheses unless bare.
    private static void AddGroup(List<EquationNode> line, EquationRow place, bool bare)
    {
        if (!bare)
        {
            line.Add(new EquationSymbol('('));
        }

        while (place.Items.Count > 0)
        {
            line.Add(place.RemoveAt(0));
        }

        if (!bare)
        {
            line.Add(new EquationSymbol(')'));
        }
    }

    // 2x/3 reads as (2x)/3: a numerator of letters and digits needs no parentheses.
    private static bool IsBareNumerator(EquationRow numerator) =>
        numerator.Items.All(item => item is EquationSymbol { Value: var c } && (char.IsLetterOrDigit(c) || c is '\'' or '.'));

    private void InsertSymbol(char character)
    {
        Caret.Row.Insert(Caret.Index, new EquationSymbol(character));
        Caret = Caret with { Index = Caret.Index + 1 };
    }

    // „/” after 2x or after (a + b) takes it as the numerator (without the outer parentheses) and puts the caret below.
    private void MakeFraction(bool takeOperand)
    {
        (EquationRow row, int index) = Caret;
        EquationFraction fraction = Wrap(row, takeOperand ? OperandStart(row, index) : index, index);
        Caret = new EquationCaret(fraction.Numerator.Items.Count > 0 ? fraction.Denominator : fraction.Numerator, 0);
        OnChanged();
    }

    // Moves row[start..end) into the numerator of a new fraction at start (outer parentheses dropped).
    private static EquationFraction Wrap(EquationRow row, int start, int end)
    {
        var fraction = new EquationFraction();
        var taken = new List<EquationNode>();
        for (int i = start; i < end; i++)
        {
            taken.Add(row.RemoveAt(start));
        }

        if (taken is [EquationSymbol { Value: '(' }, .., EquationSymbol { Value: ')' }])
        {
            taken = taken[1..^1];
        }

        foreach (EquationNode node in taken)
        {
            fraction.Numerator.Insert(fraction.Numerator.Items.Count, node);
        }

        row.Insert(start, fraction);
        return fraction;
    }

    // Where the operand before the caret starts: a group in parentheses, or a run of letters, digits, primes and exponents.
    private static int OperandStart(EquationRow row, int index)
    {
        if (index > 0 && row.Items[index - 1] is EquationSymbol { Value: ')' })
        {
            int depth = 0;
            for (int i = index - 1; i >= 0; i--)
            {
                if (row.Items[i] is EquationSymbol { Value: ')' })
                {
                    depth++;
                }
                else if (row.Items[i] is EquationSymbol { Value: '(' } && --depth == 0)
                {
                    // sin(t)/2, 2sin(3t)/5, 1(t)/2: the name of the function and the factors before it go with the parenthesis.
                    int first = i;
                    while (first > 0 && IsOperandPart(row.Items[first - 1]))
                    {
                        first--;
                    }

                    return first;
                }
            }

            return index;
        }

        int start = index;
        while (start > 0 && IsOperandPart(row.Items[start - 1]))
        {
            start--;
        }

        return start;
    }

    private static bool IsOperandPart(EquationNode node) => node switch
    {
        EquationPower or EquationFraction => true,
        EquationSymbol symbol => char.IsLetterOrDigit(symbol.Value) || symbol.Value is '\'' or '.' or '_' or '½' or '⅓' or '¼',
        _ => false,
    };

    private void MoveVertically(bool fromDenominator)
    {
        for (EquationRow? row = Caret.Row; row?.Owner is { } owner; row = owner.Parent)
        {
            if (owner is EquationFraction fraction && row == (fromDenominator ? fraction.Denominator : fraction.Numerator))
            {
                EquationRow target = fromDenominator ? fraction.Numerator : fraction.Denominator;
                Caret = new EquationCaret(target, Math.Min(Caret.Row == row ? Caret.Index : target.Items.Count, target.Items.Count));
                return;
            }
        }
    }

    private void LeaveEmptyOrMove(Action move)
    {
        if (Caret.Row.Owner is { Parent: { } parent } owner && owner.IsEmpty)
        {
            int position = parent.IndexOf(owner);
            parent.RemoveAt(position);
            Caret = new EquationCaret(parent, position);
            OnChanged();
            return;
        }

        move();
    }

    private static int IndexOfRow(EquationNode owner, EquationRow row)
    {
        for (int i = 0; i < owner.Rows.Count; i++)
        {
            if (owner.Rows[i] == row)
            {
                return i;
            }
        }

        return -1;
    }

    // Reads text into row from index: „^(…)” and „^2” become raised exponents; returns the index after the insert.
    private static int Read(string text, EquationRow row, int index)
    {
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c == '^' || (c == '*' && i + 1 < text.Length && text[i + 1] == '*'))
            {
                i += c == '^' ? 1 : 2;
                string exponent = ReadExponent(text, ref i);
                if (index > 0 && row.Items[index - 1] is EquationPower lower)
                {
                    // e^t^2 = e^(t^2): a tower of exponents is read from the right, as on paper.
                    Read("^(" + exponent + ")", lower.Exponent, lower.Exponent.Items.Count);
                    continue;
                }

                var power = new EquationPower();
                Read(exponent, power.Exponent, 0);
                row.Insert(index++, power);
                continue;
            }

            if (c == '/')
            {
                // a/b, (a + b)/(c + d), 1/s^2: the operands around the slash become the numerator and the denominator.
                i++;
                EquationFraction fraction = Wrap(row, OperandStart(row, index), index);
                index = row.IndexOf(fraction) + 1;
                Read(ReadDenominator(text, ref i), fraction.Denominator, 0);
                continue;
            }

            if (c is not ('\t' or '\r' or '\n'))
            {
                row.Insert(index++, new EquationSymbol(c));
            }

            i++;
        }

        return index;
    }

    // After „/”: a group in parentheses (without them), or a run of letters, digits and primes with its exponent.
    private static string ReadDenominator(string text, ref int i)
    {
        if (i < text.Length && text[i] == '(')
        {
            return ReadExponent(text, ref i);
        }

        int start = i;
        while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '\'' or '.' or '_'))
        {
            i++;
        }

        if (i > start && i < text.Length && text[i] == '^')
        {
            i++;
            ReadExponent(text, ref i);
        }

        return text[start..i];
    }

    // After „^”: a group in parentheses or in braces as in LaTeX (without them), or an optional sign with digits, or one letter.
    private static string ReadExponent(string text, ref int i)
    {
        if (i < text.Length && text[i] is '(' or '{')
        {
            (char open, char close) = text[i] == '(' ? ('(', ')') : ('{', '}');
            int depth = 0;
            for (int j = i; j < text.Length; j++)
            {
                depth += text[j] == open ? 1 : text[j] == close ? -1 : 0;
                if (depth == 0)
                {
                    string inner = text[(i + 1)..j];
                    i = j + 1;
                    return inner;
                }
            }

            string rest = text[(i + 1)..];
            i = text.Length;
            return rest;
        }

        int start = i;
        if (i < text.Length && text[i] is '-' or '−' or '+')
        {
            i++;
        }

        if (i < text.Length && char.IsLetter(text[i]))
        {
            i++;
        }
        else
        {
            while (i < text.Length && char.IsAsciiDigit(text[i]))
            {
                i++;
            }

            // e^-2t: the short exponent of e includes the time.
            if (i > start && i < text.Length && text[i] == 't' && start > 1 && text[start - 2] == 'e')
            {
                i++;
            }
        }

        return text[start..i];
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>True when there is a change to undo.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>True when there is an undone change to redo.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Ctrl+Z: goes back to the equation before the last change (with the caret where it was).</summary>
    public bool Undo() => Step(_undo, _redo);

    /// <summary>Ctrl+Y or Ctrl+Shift+Z: makes the last undone change again.</summary>
    public bool Redo() => Step(_redo, _undo);

    private bool Step(List<Snapshot> from, List<Snapshot> to)
    {
        if (from.Count == 0)
        {
            return false;
        }

        Snapshot target = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(Take());
        Restore(target);
        _lastWasTyping = false;
        return true;
    }

    // Starts a change: the state before it goes to the undo list (unless the typing of a word goes on); the end of the
    // outermost change drops the entry again when the text did not change (e.g. Backspace that only moved the caret).
    private IDisposable Change(bool typing)
    {
        if (_changeDepth++ == 0)
        {
            _pushed = !(typing && _lastWasTyping && _typing && _undo.Count > 0);
            if (_pushed)
            {
                _undo.Add(Take());
                if (_undo.Count > HistoryLimit)
                {
                    _undo.RemoveAt(0);
                }
            }

            _lastWasTyping = typing;
        }

        return new ChangeScope(this);
    }

    private void EndChange()
    {
        if (--_changeDepth > 0)
        {
            return;
        }

        bool keep = _keepStep;
        _keepStep = false;
        if (_pushed && !keep && _undo[^1].Text == ToText())
        {
            _undo.RemoveAt(_undo.Count - 1);
            return;
        }

        if (_pushed)
        {
            _redo.Clear();
        }
    }

    // The text and the caret as a path of positions from the whole equation down to its row.
    private Snapshot Take()
    {
        var path = new List<int>();
        EquationRow row = Caret.Row;
        while (row.Owner is { Parent: { } parent } owner)
        {
            path.Insert(0, owner.Rows.ToList().IndexOf(row));
            path.Insert(0, parent.IndexOf(owner));
            row = parent;
        }

        return new Snapshot(ToText(), [.. path], Caret.Index);
    }

    private void Restore(Snapshot snapshot)
    {
        Root.Clear();
        _typedPlaces.Clear();
        Read(snapshot.Text, Root, 0);
        EquationRow row = Root;
        int index = snapshot.Index;
        for (int i = 0; i + 1 < snapshot.Path.Length; i += 2)
        {
            if (snapshot.Path[i] >= row.Items.Count || snapshot.Path[i + 1] >= row.Items[snapshot.Path[i]].Rows.Count)
            {
                // The text read back has another shape: the caret goes to the end.
                (row, index) = (Root, Root.Items.Count);
                break;
            }

            row = row.Items[snapshot.Path[i]].Rows[snapshot.Path[i + 1]];
        }

        Caret = new EquationCaret(row, Math.Clamp(index, 0, row.Items.Count));
        OnChanged();
    }

    private sealed record Snapshot(string Text, int[] Path, int Index);

    private sealed class ChangeScope(EquationDocument document) : IDisposable
    {
        public void Dispose() => document.EndChange();
    }
}
