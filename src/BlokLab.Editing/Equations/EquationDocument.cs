// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>
/// An equation edited like in the equation editor of Word: typed characters go into rows, <c>/</c> makes a fraction with
/// a bar (what stands before it becomes the numerator), <c>^</c> makes a raised exponent, the arrows walk into and out of
/// the numerator, the denominator and the exponent. The text for the parser comes from <see cref="ToText"/>
/// (<c>(a)/(b)</c>, <c>^(n)</c>); <see cref="Load"/> reads such a text back (exponents are raised again, <c>a/b</c> gets its bar).
/// </summary>
// Dokument edytora wzorów: drzewo wierszy, kursor, zaznaczenie, pisanie i historia cofania.
public sealed class EquationDocument
{
    // The denominators and exponents made by typing „/” and „^”: there, a sign at the end leaves the place, as in Word.
    private readonly HashSet<EquationRow> _typedPlaces = [];

    // True while the caret stays where typing left it; a move by an arrow or a click turns leaving the place off.
    private bool _typing;
    // Kursor.
    private EquationCaret _caret;

    // The other end of the selection in the row of the caret; null without a selection.
    private int? _anchor;

    // The fraction or exponent selected by Backspace at the start of its first place: the next Backspace writes it inline.
    private EquationNode? _armed;

    // A change that keeps the text but not the look (a fraction written inline) is still a step of undo.
    private bool _keepStep;

    // Undo and redo: the text and the place of the caret before every change (typed characters of a word are one change).
    private const int HistoryLimit = 200;
    // Historia cofania (migawki tekstu).
    private readonly List<Snapshot> _undo = [];
    // Historia ponawiania.
    private readonly List<Snapshot> _redo = [];
    // Głębokość zagnieżdżonych zmian.
    private int _changeDepth;
    // Czy migawka bieżącej zmiany już trafiła do historii.
    private bool _pushed;
    // Czy ostatnia zmiana była pisaniem (kolejne litery łączymy w jeden wpis).
    private bool _lastWasTyping;

    /// <summary>An empty equation with the caret at its start.</summary>
    // Konstruktor: pusty wzór.
    public EquationDocument()
    {
        // Główny wiersz bez właściciela.
        Root = new EquationRow(null);
        // Kursor na początku.
        Caret = new EquationCaret(Root, 0);
    }

    /// <summary>Raised after every change of the content (not after a move of the caret).</summary>
    // Zdarzenie: wzór się zmienił.
    public event EventHandler? Changed;

    /// <summary>The whole equation.</summary>
    // Główny wiersz wzoru.
    public EquationRow Root { get; }

    /// <summary>The cursor.</summary>
    // Kursor; ustawienie kasuje stan pisania i zaznaczenie.
    public EquationCaret Caret
    {
        // Odczyt.
        get => _caret;
        // Zapis tylko wewnątrz klasy.
        private set
        {
            // Nowa pozycja.
            _caret = value;
            // Koniec pisania w miejscu.
            _typing = false;
            // Bez kotwicy zaznaczenia.
            _anchor = null;
            // Bez „uzbrojonego” kasowania.
            _armed = null;
        }
    }

    /// <summary>The selected part of the row of the caret (Shift+arrows, a drag, a double click, Ctrl+A); null without one.</summary>
    // Zaznaczenie od kotwicy do kursora albo null.
    public EquationSelection? Selection => _anchor is int anchor && anchor != Caret.Index
        ? new EquationSelection(Caret.Row, Math.Min(anchor, Caret.Index), Math.Max(anchor, Caret.Index))
        : null;

    /// <summary>What Ctrl+C copies: the selection, or the whole equation without one, as on paper (<c>1/2</c>, <c>e^(-t)</c>).</summary>
    // Tekst do schowka: zaznaczenie albo cały wzór.
    public string CopyText()
    {
        // Brak zaznaczenia…
        if (Selection is not { } selection)
        {
            // …cały wzór.
            return Root.PlainText();
        }

        // Budowniczy tekstu.
        var text = new System.Text.StringBuilder();
        // Dla każdego zaznaczonego węzła…
        for (int i = selection.Start; i < selection.End; i++)
        {
            // …dopisujemy jego tekst.
            selection.Row.Items[i].WritePlain(text);
        }

        // Gotowy tekst.
        return text.ToString();
    }

    /// <summary>Shift+→: the selection grows by the element after the caret (in the same row).</summary>
    // Shift+→: rozszerza zaznaczenie w prawo.
    public void ExtendRight() => ExtendTo(Math.Min(Caret.Index + 1, Caret.Row.Items.Count));

    /// <summary>Shift+←: the selection grows by the element before the caret.</summary>
    // Shift+←: rozszerza w lewo.
    public void ExtendLeft() => ExtendTo(Math.Max(Caret.Index - 1, 0));

    /// <summary>Shift+Home: the selection to the start of the row.</summary>
    // Shift+Home: do początku.
    public void ExtendHome() => ExtendTo(0);

    /// <summary>Shift+End: the selection to the end of the row.</summary>
    // Shift+End: do końca.
    public void ExtendEnd() => ExtendTo(Caret.Row.Items.Count);

    /// <summary>Ctrl+A: the whole equation.</summary>
    // Ctrl+A: zaznacza wszystko.
    public void SelectAll() => Select(new EquationSelection(Root, 0, Root.Items.Count));

    /// <summary>Selects <paramref name="selection"/>; the caret stands at its end.</summary>
    // Zaznacza podany fragment.
    public void Select(EquationSelection selection)
    {
        // Wiersz nie może być null.
        ArgumentNullException.ThrowIfNull(selection.Row);
        // Początek w granicach.
        int start = Math.Clamp(selection.Start, 0, selection.Row.Items.Count);
        // Koniec w granicach.
        int end = Math.Clamp(selection.End, start, selection.Row.Items.Count);
        // Kursor na końcu.
        Caret = new EquationCaret(selection.Row, end);
        // Kotwica na początku.
        _anchor = start;
    }

    /// <summary>A drag of the mouse from <paramref name="start"/> to <paramref name="end"/>: within the row where it started.</summary>
    // Zaznacza od jednego miejsca do drugiego (przeciąganie myszą).
    public void SelectBetween(EquationCaret start, EquationCaret end)
    {
        // Wiersz nie może być null.
        ArgumentNullException.ThrowIfNull(start.Row);
        // Pozycja końca w wierszu początku.
        int index = end.Row == start.Row ? end.Index : IndexIn(start.Row, end, start.Index);
        // Kursor na końcu.
        Caret = start with { Index = Math.Clamp(index, 0, start.Row.Items.Count) };
        // Kotwica na początku.
        _anchor = Math.Clamp(start.Index, 0, start.Row.Items.Count);
    }

    /// <summary>A double click: the word or the number at <paramref name="place"/> (letters, digits and the decimal point).</summary>
    // Zaznacza słowo (dwuklik).
    public void SelectWordAt(EquationCaret place)
    {
        // Wiersz nie może być null.
        ArgumentNullException.ThrowIfNull(place.Row);
        // Węzły wiersza.
        IReadOnlyList<EquationNode> items = place.Row.Items;
        // Czy węzeł jest częścią słowa (litera, cyfra, kropka, podkreślenie).
        static bool Word(EquationNode node) => node is EquationSymbol { Value: var c } && (char.IsLetterOrDigit(c) || c is '.' or '_');
        // Pozycja w granicach.
        int start = Math.Clamp(place.Index, 0, items.Count);
        // Klik tuż za słowem…
        if (start < items.Count && !Word(items[start]) && start > 0 && Word(items[start - 1]))
        {
            // …cofamy się na nie.
            start--;
        }

        // Nie słowo…
        if (start >= items.Count || !Word(items[start]))
        {
            // …zaznaczamy jeden znak…
            Select(new EquationSelection(place.Row, start, Math.Min(start + 1, items.Count)));
            // …i koniec.
            return;
        }

        // Koniec słowa.
        int end = start;
        // Cofamy początek do początku słowa…
        while (start > 0 && Word(items[start - 1]))
        {
            // …o znak.
            start--;
        }

        // Przesuwamy koniec do końca słowa…
        while (end < items.Count && Word(items[end]))
        {
            // …o znak.
            end++;
        }

        // Zaznaczamy słowo.
        Select(new EquationSelection(place.Row, start, end));
    }

    // Where a place in another row lies in row: around the element of row that contains it (after it when it is right of the anchor).
    private static int IndexIn(EquationRow row, EquationCaret place, int anchor)
    {
        // Wiersz miejsca.
        EquationRow? current = place.Row;
        // Pozycja.
        int index = place.Index;
        // Idziemy w górę drzewa do szukanego wiersza…
        while (current is not null && current != row)
        {
            // …brak właściciela…
            if (current.Owner is not { Parent: { } parent } owner)
            {
                // …koniec wiersza.
                return row.Items.Count;
            }

            // Pozycja węzła-właściciela w rodzicu.
            int at = parent.IndexOf(owner);
            // Przed albo za nim, zależnie od kotwicy.
            index = parent == row && at < anchor ? at : at + 1;
            // Wyżej.
            current = parent;
        }

        // Pozycja.
        return index;
    }

    // Rozszerza zaznaczenie do pozycji.
    private void ExtendTo(int index)
    {
        // Kotwica (istniejąca albo bieżący kursor).
        int anchor = _anchor ?? Caret.Index;
        // Przesuwamy kursor.
        Caret = Caret with { Index = index };
        // Przywracamy kotwicę (setter ją skasował).
        _anchor = anchor;
    }

    // Takes the selected elements out of their row; the caret stands where they were.
    private List<EquationNode> TakeSelection()
    {
        // Brak zaznaczenia…
        if (Selection is not { } selection)
        {
            // …pusta lista.
            return [];
        }

        // Wycięte węzły.
        var taken = new List<EquationNode>();
        // Dla każdego zaznaczonego…
        for (int i = selection.Start; i < selection.End; i++)
        {
            // …wyjmujemy z wiersza.
            taken.Add(selection.Row.RemoveAt(selection.Start));
        }

        // Kursor w miejscu wycięcia.
        Caret = new EquationCaret(selection.Row, selection.Start);
        // Wycięte węzły.
        return taken;
    }

    /// <summary>True when nothing is typed.</summary>
    // Czy wzór jest pusty.
    public bool IsEmpty => Root.Items.Count == 0;

    /// <summary>True when a numerator, a denominator or an exponent is still empty (a dotted square on the screen).</summary>
    // Czy jest puste miejsce (np. pusty licznik).
    public bool HasEmptyPlace => AllRows().Any(row => row.Owner is not null && row.Items.Count == 0);

    /// <summary>The equation in the notation of the parser (docs/DSL.md §10).</summary>
    // Wzór jako tekst dla parsera.
    public string ToText()
    {
        // Budowniczy.
        var text = new StringBuilder();
        // Główny wiersz pisze cały tekst.
        Root.WriteText(text);
        // Gotowy tekst.
        return text.ToString();
    }

    /// <summary>
    /// The place of the character <paramref name="position"/> of <see cref="ToText"/> (e.g. the position of a parse error):
    /// the caret before the element that wrote it, inside a numerator, a denominator or an exponent when it comes from there.
    /// A position past the end gives the end of the equation.
    /// </summary>
    // Kursor odpowiadający pozycji w tekście (do pokazania błędu).
    public EquationCaret CaretAt(int position)
    {
        // Mapa: znak tekstu → kursor.
        var map = new List<EquationCaret>();
        // Wypełniamy mapę.
        Root.MapText(map);
        // Przed początkiem, w środku albo na końcu.
        return position < 0 ? new EquationCaret(Root, 0)
            : position < map.Count ? map[position]
            : new EquationCaret(Root, Root.Items.Count);
    }

    /// <summary>The element that wrote the character <paramref name="position"/> of <see cref="ToText"/>; null past the end.</summary>
    // Węzeł odpowiadający pozycji w tekście.
    public EquationNode? NodeAt(int position) =>
        CaretAt(position) is var caret && caret.Index < caret.Row.Items.Count ? caret.Row.Items[caret.Index] : null;

    /// <summary>The number of lines of the equation (1 + the new lines of the main row).</summary>
    // Liczba linii.
    public int LineCount => 1 + Root.Items.Count(item => item is EquationSymbol { Value: EquationSymbol.LineBreak });

    /// <summary>
    /// Starts a new line at the caret (Shift+Enter, LDZ-036) when the caret is in the main row; inside a fraction or an
    /// exponent there is no new line.
    /// </summary>
    /// <returns>True when the line was started.</returns>
    // Nowa linia w miejscu kursora.
    public bool NewLine()
    {
        // Kursor w ułamku albo w wykładniku…
        if (Caret.Row != Root)
        {
            // …nic.
            return false;
        }

        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Zastępuje zaznaczenie.
        TakeSelection();
        // Znak nowej linii.
        Root.Insert(Caret.Index, new EquationSymbol(EquationSymbol.LineBreak));
        // Kursor na początku nowej linii.
        Caret = Caret with { Index = Caret.Index + 1 };
        // Powiadamiamy.
        OnChanged();
        // Nowa linia.
        return true;
    }

    /// <summary>Replaces the content by <paramref name="text"/>; the caret goes to the end.</summary>
    // Wczytuje wzór z tekstu.
    public void Load(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Czyścimy wzór.
        Root.Clear();
        // Zapominamy wpisane miejsca.
        _typedPlaces.Clear();
        // Kursor na początku.
        Caret = new EquationCaret(Root, 0);
        // Czytamy tekst do drzewa.
        Read(text, Root, 0);
        // Kursor na końcu.
        Caret = new EquationCaret(Root, Root.Items.Count);
        // Powiadamiamy.
        OnChanged();
    }

    /// <summary>
    /// The index in <see cref="Root"/> of the first comma or semicolon outside parentheses (where the initial conditions
    /// typed after the equation start); null when there is none.
    /// </summary>
    // Pozycja przecinka, od którego zaczynają się warunki początkowe (poza nawiasami).
    public int? ConditionsStart()
    {
        // Głębokość nawiasów.
        int depth = 0;
        // Dla każdego węzła głównego wiersza…
        for (int i = 0; i < Root.Items.Count; i++)
        {
            // …według znaku…
            switch (Root.Items[i])
            {
                // Nawias otwierający…
                case EquationSymbol { Value: '(' }:
                    // …głębiej…
                    depth++;
                    // …dalej.
                    break;
                // Nawias zamykający…
                case EquationSymbol { Value: ')' }:
                    // …płycej…
                    depth--;
                    // …dalej.
                    break;
                // Przecinek, średnik albo nowa linia poza nawiasami…
                case EquationSymbol { Value: ',' or ';' or EquationSymbol.LineBreak } when depth == 0:
                    // …to początek warunków.
                    return i;
            }
        }

        // Brak warunków.
        return null;
    }

    /// <summary>Removes the end of the equation from <paramref name="index"/> of <see cref="Root"/> (and the spaces before it) as one step of undo.</summary>
    // Usuwa koniec wzoru od pozycji.
    public void RemoveEndFrom(int index)
    {
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Pozycja w granicach.
        int start = Math.Clamp(index, 0, Root.Items.Count);
        // Usuwamy też spacje przed nią…
        while (start > 0 && Root.Items[start - 1] is EquationSymbol { Value: ' ' })
        {
            // …cofamy się.
            start--;
        }

        // Dopóki coś zostało za pozycją…
        while (Root.Items.Count > start)
        {
            // …usuwamy.
            Root.RemoveAt(start);
        }

        // Kursor na końcu.
        Caret = new EquationCaret(Root, start);
        // Powiadamiamy.
        OnChanged();
    }

    /// <summary>Puts the caret at <paramref name="caret"/> (a place in a row of this equation).</summary>
    // Przenosi kursor.
    public void MoveTo(EquationCaret caret)
    {
        // Wiersz nie może być null.
        ArgumentNullException.ThrowIfNull(caret.Row);
        // Pozycja w granicach.
        Caret = caret with { Index = Math.Clamp(caret.Index, 0, caret.Row.Items.Count) };
    }

    /// <summary>
    /// Types one character: <c>/</c> makes a fraction, <c>^</c> an exponent, anything else (also a space, which separates
    /// names such as <c>K 1(t)</c>) is inserted. As in Word, at the end of a denominator or an exponent made by typing
    /// <c>/</c> or <c>^</c> (without an open parenthesis) the signs <c>+ − = , ;</c> and the space leave it and are typed
    /// after it: <c>x'/2+x</c> is (x′)/(2) + x, <c>e^-2t + 1</c> is e^(−2t) + 1.
    /// </summary>
    // Wpisuje znak z klawiatury.
    public void Type(char character)
    {
        // Czy trwa pisanie w miejscu.
        bool typing = _typing;
        // Tabulator i Enter…
        if (character is '\t' or '\r' or '\n')
        {
            // …pomijamy.
            return;
        }

        // The letters and digits of one word are one change; a space, „/”, „^” or a replaced selection starts a new one.
        using IDisposable change = Change(typing: Selection is null && character is not (' ' or '/' or '^'));
        // Jest zaznaczenie…
        if (Selection is { } selected)
        {
            // …nawias otwierający…
            if (character == '(')
            {
                // As in code editors: the selection goes into parentheses.
                selected.Row.Insert(selected.End, new EquationSymbol(')'));
                // …nawias przed zaznaczeniem…
                selected.Row.Insert(selected.Start, new EquationSymbol('('));
                // …kursor za zamknięciem…
                Caret = new EquationCaret(selected.Row, selected.End + 2);
                // …powiadamiamy…
                OnChanged();
                // …koniec.
                return;
            }

            // …kreska ułamkowa…
            if (character == '/')
            {
                // The selection becomes the numerator.
                EquationFraction made = Wrap(selected.Row, selected.Start, selected.End);
                // …kursor w mianowniku…
                Caret = new EquationCaret(made.Denominator, 0);
                // …to miejsce jest wpisywane…
                _typedPlaces.Add(Caret.Row);
                // …powiadamiamy…
                OnChanged();
                // …pisanie trwa…
                _typing = true;
                // …koniec.
                return;
            }

            // Inny znak zastępuje zaznaczenie.
            TakeSelection();
            // Pisanie zaczyna się od nowa.
            typing = false;
        }

        // Według znaku…
        switch (character)
        {
            // Kreska ułamkowa…
            case '/':
                // …ułamek z poprzednim argumentem jako licznikiem…
                MakeFraction(takeOperand: true);
                // …kursor w mianowniku…
                if (Caret.Row.Owner is EquationFraction fraction && Caret.Row == fraction.Denominator)
                {
                    // …to miejsce jest wpisywane.
                    _typedPlaces.Add(Caret.Row);
                }
                // Koniec przypadku.
                break;
            // Daszek…
            case '^':
                // …potęga…
                InsertPower();
                // …wykładnik jest wpisywany.
                _typedPlaces.Add(Caret.Row);
                // Koniec przypadku.
                break;
            // Nawias, który sam się zamyka…
            case '(' when ClosesItself():
                // …otwierający…
                InsertSymbol('(');
                // …i zamykający za kursorem…
                Caret.Row.Insert(Caret.Index, new EquationSymbol(')'));
                // …powiadamiamy.
                OnChanged();
                // Koniec przypadku.
                break;
            // Spacja po nazwie greckiej litery zamienia ją na literę…
            case ' ' when ReplaceGreekName():
                // …koniec przypadku.
                break;
            // Nawias zamykający, gdy następny już jest zamykający…
            case ')' when Next is EquationSymbol { Value: ')' } && Balanced(Caret.Row):
                // The closing parenthesis is already there: it is stepped over.
                Caret = Caret with { Index = Caret.Index + 1 };
                // Koniec przypadku.
                break;
            // Inne znaki…
            default:
                // …gdy znak wychodzi z miejsca (np. + po wykładniku)…
                while (typing && LeavesThePlace(character))
                {
                    // …węzeł miejsca…
                    EquationNode owner = Caret.Row.Owner!;
                    // …jego wiersz…
                    EquationRow parent = owner.Parent!;
                    // …kursor za węzłem.
                    Caret = new EquationCaret(parent, parent.IndexOf(owner) + 1);
                }

                // Wstawiamy znak.
                InsertSymbol(character);
                // Powiadamiamy.
                OnChanged();
                // Koniec przypadku.
                break;
        }

        // Pisanie trwa.
        _typing = true;
    }

    // \zeta or omega before the caret, typed with a space after it, becomes ζ or ω (the space is not typed).
    private bool ReplaceGreekName()
    {
        // Wiersz i pozycja kursora.
        (EquationRow row, int index) = Caret;
        // Początek nazwy.
        int start = index;
        // Cofamy się po literach…
        while (start > 0 && row.Items[start - 1] is EquationSymbol { Value: var c } && char.IsAsciiLetter(c))
        {
            // …o znak.
            start--;
        }

        // Brak liter…
        if (start == index)
        {
            // …nic.
            return false;
        }

        // Czy przed nazwą jest ukośnik (\alpha).
        bool backslash = start > 0 && row.Items[start - 1] is EquationSymbol { Value: '\\' };
        // Bez ukośnika, ale po podkreśleniu (indeks)…
        if (!backslash && start > 0 && row.Items[start - 1] is EquationSymbol { Value: '_' })
        {
            // …nie zamieniamy.
            return false;
        }

        // Nazwa z liter.
        string name = string.Concat(row.Items.Skip(start).Take(index - start).Cast<EquationSymbol>().Select(symbol => symbol.Value));
        // Nie jest grecką literą…
        if (GreekLetters.Find(name, backslash) is not { } letter)
        {
            // …nic.
            return false;
        }

        // Pierwszy znak do usunięcia.
        int first = backslash ? start - 1 : start;
        // Usuwamy nazwę…
        for (int i = first; i < index; i++)
        {
            // …znak po znaku.
            row.RemoveAt(first);
        }

        // Wstawiamy literę.
        row.Insert(first, new EquationSymbol(letter));
        // Kursor za nią.
        Caret = new EquationCaret(row, first + 1);
        // Powiadamiamy.
        OnChanged();
        // Zamieniono.
        return true;
    }

    // Węzeł za kursorem albo null.
    private EquationNode? Next => Caret.Index < Caret.Row.Items.Count ? Caret.Row.Items[Caret.Index] : null;

    // „(” gets its „)” when nothing stands right after it that it could open (the end, a sign, a closing parenthesis).
    private bool ClosesItself() => Next is null or EquationSymbol { Value: ')' or '+' or '-' or '−' or '=' or ',' or ';' or ' ' };

    // Czy nawiasy w wierszu są zrównoważone.
    private static bool Balanced(EquationRow row) =>
        row.Items.OfType<EquationSymbol>().Sum(symbol => symbol.Value switch { '(' => 1, ')' => -1, _ => 0 }) == 0;

    // A sign typed at the end of a simple typed place (nothing open in it, not its first character) ends the place.
    private bool LeavesThePlace(char character)
    {
        // Wiersz i pozycja kursora.
        (EquationRow row, int index) = Caret;
        // Miejsce nie wpisywane, puste albo kursor nie na końcu…
        if (!_typedPlaces.Contains(row) || index == 0 || index != row.Items.Count
            || character is not ('+' or '-' or '−' or '=' or ',' or ';' or ' '))
        {
            // …znak nie wychodzi.
            return false;
        }

        // Ile nawiasów jest otwartych.
        int open = row.Items.OfType<EquationSymbol>().Sum(symbol => symbol.Value switch { '(' => 1, ')' => -1, _ => 0 });
        // Wychodzi, gdy nawiasy zamknięte i jest wyżej rodzic.
        return open <= 0 && row.Owner?.Parent is not null;
    }

    /// <summary>Types a text (pasted or from a button): <c>a/b</c> becomes a fraction with a bar, <c>^</c> raises the exponent.</summary>
    // Wpisuje tekst (np. wklejony).
    public void TypeText(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Zastępuje zaznaczenie.
        TakeSelection();
        // Czytamy tekst w miejscu kursora.
        Caret = Caret with { Index = Read(text, Caret.Row, Caret.Index) };
        // Powiadamiamy.
        OnChanged();
    }

    /// <summary>
    /// Inserts a template of the toolbox: the characters, with the caret where <paramref name="slot"/> stands
    /// (e.g. <c>sin(▯)</c> puts the caret between the parentheses).
    /// </summary>
    // Wstawia szablon (np. przycisk funkcji) z zaznaczeniem w miejscu znaku slot.
    public void InsertTemplate(string template, char slot)
    {
        // Szablon nie może być null.
        ArgumentNullException.ThrowIfNull(template);
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Pozycja miejsca.
        int place = template.IndexOf(slot, StringComparison.Ordinal);
        // Tekst przed miejscem.
        string before = place < 0 ? template : template[..place];
        // Tekst za miejscem (bez kolejnych znaków miejsca).
        string after = place < 0 ? "" : template[(place + 1)..].Replace(slot.ToString(), "", StringComparison.Ordinal);
        // Wycinamy zaznaczenie.
        List<EquationNode> selected = TakeSelection();
        // Wpisujemy początek.
        TypeText(before);
        // Wstawiamy zaznaczenie z powrotem…
        foreach (EquationNode node in selected)
        {
            // The selection goes into the slot: „( )” around it, sin(…) of it.
            Caret.Row.Insert(Caret.Index, node);
            // …kursor za nim.
            Caret = Caret with { Index = Caret.Index + 1 };
        }

        // Zapamiętujemy kursor.
        EquationCaret caret = Caret;
        // Wpisujemy koniec.
        TypeText(after);
        // Kursor: za szablonem, gdy było zaznaczenie, inaczej w miejscu.
        Caret = selected.Count > 0 ? Caret : caret;
    }

    /// <summary>An empty fraction at the caret; the caret goes into the numerator (the button „a/b”).</summary>
    // Wstawia ułamek.
    public void InsertFraction()
    {
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Jest zaznaczenie…
        if (Selection is { } selected)
        {
            // …zaznaczenie staje się licznikiem…
            EquationFraction made = Wrap(selected.Row, selected.Start, selected.End);
            // …kursor w mianowniku…
            Caret = new EquationCaret(made.Denominator, 0);
            // …powiadamiamy…
            OnChanged();
            // …koniec.
            return;
        }

        // Ułamek bez brania argumentu.
        MakeFraction(takeOperand: false);
    }

    /// <summary>An empty exponent at the caret; the caret goes into it.</summary>
    // Wstawia potęgę.
    public void InsertPower()
    {
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Usuwamy zaznaczenie.
        TakeSelection();
        // Nowa potęga.
        var power = new EquationPower();
        // Wstawiamy ją.
        Caret.Row.Insert(Caret.Index, power);
        // Kursor w wykładniku.
        Caret = new EquationCaret(power.Exponent, 0);
        // Powiadamiamy.
        OnChanged();
    }

    /// <summary>The arrow right: over a character, into a fraction or an exponent, out at the end of a place.</summary>
    // Strzałka w prawo.
    public void MoveRight()
    {
        // Wiersz i pozycja.
        (EquationRow row, int index) = Caret;
        // Jest coś za kursorem…
        if (index < row.Items.Count)
        {
            // …następny węzeł…
            EquationNode next = row.Items[index];
            // …wchodzimy do niego albo przeskakujemy…
            Caret = next.Rows.Count > 0 ? new EquationCaret(next.Rows[0], 0) : Caret with { Index = index + 1 };
            // …koniec.
            return;
        }

        // Główny wiersz (brak właściciela)…
        if (row.Owner is not { Parent: { } parent } owner)
        {
            // …nic.
            return;
        }

        // Numer wiersza w węźle-właścicielu.
        int place = IndexOfRow(owner, row);
        // Następny wiersz węzła (licznik → mianownik) albo wyjście za węzeł.
        Caret = place + 1 < owner.Rows.Count
            ? new EquationCaret(owner.Rows[place + 1], 0)
            : new EquationCaret(parent, parent.IndexOf(owner) + 1);
    }

    /// <summary>The arrow left: the mirror of <see cref="MoveRight"/>.</summary>
    // Strzałka w lewo.
    public void MoveLeft()
    {
        // Wiersz i pozycja.
        (EquationRow row, int index) = Caret;
        // Jest coś przed kursorem…
        if (index > 0)
        {
            // …poprzedni węzeł…
            EquationNode previous = row.Items[index - 1];
            // …wchodzimy na koniec jego ostatniego wiersza albo przeskakujemy…
            Caret = previous.Rows.Count > 0
                ? new EquationCaret(previous.Rows[^1], previous.Rows[^1].Items.Count)
                : Caret with { Index = index - 1 };
            // …koniec.
            return;
        }

        // Główny wiersz…
        if (row.Owner is not { Parent: { } parent } owner)
        {
            // …nic.
            return;
        }

        // Numer wiersza w węźle.
        int place = IndexOfRow(owner, row);
        // Poprzedni wiersz węzła albo wyjście przed węzeł.
        Caret = place > 0
            ? new EquationCaret(owner.Rows[place - 1], owner.Rows[place - 1].Items.Count)
            : new EquationCaret(parent, parent.IndexOf(owner));
    }

    /// <summary>The arrow up: from a denominator to its numerator.</summary>
    // Strzałka w górę (z mianownika do licznika).
    public void MoveUp() => MoveVertically(fromDenominator: true);

    /// <summary>The arrow down: from a numerator to its denominator.</summary>
    // Strzałka w dół (z licznika do mianownika).
    public void MoveDown() => MoveVertically(fromDenominator: false);

    /// <summary>
    /// Ctrl+→: over one word (a number or a name with its primes, a fraction or an exponent as a whole, one operator) and
    /// the spaces after it; at the end of a place out of it.
    /// </summary>
    // Ctrl+→: do końca słowa.
    public void MoveWordRight()
    {
        // Na końcu wiersza…
        if (Caret.Index == Caret.Row.Items.Count)
        {
            // …zwykły krok w prawo…
            MoveRight();
            // …koniec.
            return;
        }

        // Koniec słowa.
        Caret = Caret with { Index = WordEnd(Caret.Row, Caret.Index) };
    }

    /// <summary>Ctrl+←: the mirror of <see cref="MoveWordRight"/>.</summary>
    // Ctrl+←: do początku słowa.
    public void MoveWordLeft()
    {
        // Na początku wiersza…
        if (Caret.Index == 0)
        {
            // …zwykły krok w lewo…
            MoveLeft();
            // …koniec.
            return;
        }

        // Początek słowa.
        Caret = Caret with { Index = WordStart(Caret.Row, Caret.Index) };
    }

    /// <summary>Ctrl+Backspace: deletes the word before the caret (a selection when there is one).</summary>
    // Ctrl+Backspace: usuwa słowo w lewo.
    public void DeleteWordLeft()
    {
        // Bez zaznaczenia i nie na początku…
        if (Selection is null && Caret.Index > 0)
        {
            // …koniec słowa…
            int end = Caret.Index;
            // …kursor na początek słowa…
            Caret = Caret with { Index = WordStart(Caret.Row, end) };
            // …zaznaczenie do końca.
            _anchor = end;
        }

        // Usuwamy.
        Backspace();
    }

    /// <summary>Ctrl+Delete: deletes the word after the caret (a selection when there is one).</summary>
    // Ctrl+Delete: usuwa słowo w prawo.
    public void DeleteWordRight()
    {
        // Bez zaznaczenia i nie na końcu…
        if (Selection is null && Caret.Index < Caret.Row.Items.Count)
        {
            // …początek…
            int start = Caret.Index;
            // …kursor na koniec słowa…
            Caret = Caret with { Index = WordEnd(Caret.Row, start) };
            // …zaznaczenie od początku.
            _anchor = start;
        }

        // Usuwamy.
        Delete();
    }

    // Czy węzeł jest częścią słowa.
    private static bool IsWordPart(EquationNode node) =>
        node is EquationSymbol { Value: var c } && (char.IsLetterOrDigit(c) || c is '.' or '_' or '\'' or '′' or '″' or '‴');

    // Czy węzeł to spacja.
    private static bool IsSpace(EquationNode node) => node is EquationSymbol { Value: ' ' };

    // After the word at index and the spaces behind it.
    private static int WordEnd(EquationRow row, int index)
    {
        // Węzły wiersza.
        IReadOnlyList<EquationNode> items = row.Items;
        // Pozycja.
        int i = index;
        // W słowie…
        if (i < items.Count && IsWordPart(items[i]))
        {
            // …idziemy do jego końca…
            while (i < items.Count && IsWordPart(items[i]))
            {
                // …o znak.
                i++;
            }
        }
        // Inny znak (nie spacja)…
        else if (i < items.Count && !IsSpace(items[i]))
        {
            // …przeskakujemy go.
            i++;
        }

        // Pomijamy spacje…
        while (i < items.Count && IsSpace(items[i]))
        {
            // …o znak.
            i++;
        }

        // Koniec.
        return i;
    }

    // At the start of the word before index (the spaces before index skipped first).
    private static int WordStart(EquationRow row, int index)
    {
        // Węzły wiersza.
        IReadOnlyList<EquationNode> items = row.Items;
        // Pozycja.
        int i = index;
        // Pomijamy spacje w lewo…
        while (i > 0 && IsSpace(items[i - 1]))
        {
            // …o znak.
            i--;
        }

        // Przed nami słowo…
        if (i > 0 && IsWordPart(items[i - 1]))
        {
            // …idziemy do jego początku…
            while (i > 0 && IsWordPart(items[i - 1]))
            {
                // …o znak.
                i--;
            }
        }
        // Inny znak…
        else if (i > 0)
        {
            // …przeskakujemy go.
            i--;
        }

        // Początek.
        return i;
    }

    /// <summary>Home: the start of the current row.</summary>
    // Home: początek wiersza.
    public void MoveHome() => Caret = Caret with { Index = 0 };

    /// <summary>End: the end of the current row.</summary>
    // End: koniec wiersza.
    public void MoveEnd() => Caret = Caret with { Index = Caret.Row.Items.Count };

    /// <summary>
    /// Backspace: deletes the character before the caret; an empty fraction or exponent before it is deleted, a filled one
    /// is entered. At the start of a place the caret goes back (an empty fraction or exponent is deleted). At the start of
    /// a filled numerator or exponent the first Backspace selects the whole fraction or power and the second one writes it
    /// in one line, <c>(a)/(b)</c> or <c>e^(…)</c>, without losing anything.
    /// </summary>
    // Backspace: usuwa znak przed kursorem (ułamek najpierw zaznacza, potem rozbiera).
    public void Backspace()
    {
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Węzeł „uzbrojony” poprzednim Backspace.
        EquationNode? armed = _armed;
        // Zaznaczony uzbrojony węzeł…
        if (Selection is { Length: 1 } single && armed is not null && single.Row.Items[single.Start] == armed)
        {
            // …rozbieramy go na tekst w jednej linii…
            WriteInline(single.Row, single.Start);
            // …koniec.
            return;
        }

        // Kursor na początku pierwszego wiersza niepustego węzła…
        if (Caret is { Index: 0, Row.Owner: { Parent: { } owner } node } && !node.IsEmpty && node.Rows[0] == Caret.Row)
        {
            // …pozycja węzła…
            int position = owner.IndexOf(node);
            // …zaznaczamy cały węzeł…
            Select(new EquationSelection(owner, position, position + 1));
            // …uzbrajamy go…
            _armed = node;
            // …koniec.
            return;
        }

        // Jest zaznaczenie…
        if (Selection is not null)
        {
            // …usuwamy je…
            TakeSelection();
            // …powiadamiamy…
            OnChanged();
            // …koniec.
            return;
        }

        // Wiersz i pozycja.
        (EquationRow row, int index) = Caret;
        // Coś jest przed kursorem…
        if (index > 0)
        {
            // …poprzedni węzeł…
            EquationNode previous = row.Items[index - 1];
            // …niepusty węzeł z wierszami…
            if (previous.Rows.Count > 0 && !previous.IsEmpty)
            {
                // …wchodzimy do niego…
                MoveLeft();
                // …koniec.
                return;
            }

            // Pusta para nawiasów ()…
            if (previous is EquationSymbol { Value: '(' } && index < row.Items.Count && row.Items[index] is EquationSymbol { Value: ')' })
            {
                // An empty pair goes away at once.
                row.RemoveAt(index);
            }

            // …usuwamy znak przed kursorem…
            row.RemoveAt(index - 1);
            // …kursor w lewo…
            Caret = Caret with { Index = index - 1 };
            // …powiadamiamy…
            OnChanged();
            // …koniec.
            return;
        }

        // Na początku miejsca: usuwamy pusty węzeł albo idziemy w lewo.
        LeaveEmptyOrMove(MoveLeft);
    }

    /// <summary>Delete: the mirror of <see cref="Backspace"/> for the element after the caret.</summary>
    // Delete: usuwa znak za kursorem.
    public void Delete()
    {
        // Jedna zmiana w historii.
        using IDisposable change = Change(typing: false);
        // Jest zaznaczenie…
        if (Selection is not null)
        {
            // …usuwamy je…
            TakeSelection();
            // …powiadamiamy…
            OnChanged();
            // …koniec.
            return;
        }

        // Wiersz i pozycja.
        (EquationRow row, int index) = Caret;
        // Coś jest za kursorem…
        if (index < row.Items.Count)
        {
            // …następny węzeł…
            EquationNode next = row.Items[index];
            // …niepusty węzeł z wierszami…
            if (next.Rows.Count > 0 && !next.IsEmpty)
            {
                // …wchodzimy do niego…
                MoveRight();
                // …koniec.
                return;
            }

            // Usuwamy znak.
            row.RemoveAt(index);
            // Powiadamiamy.
            OnChanged();
            // Koniec.
            return;
        }

        // Na końcu miejsca: usuwamy pusty węzeł albo idziemy w prawo.
        LeaveEmptyOrMove(MoveRight);
    }

    /// <summary>Every place of the caret in the equation, row by row (for drawing and for clicks).</summary>
    // Wszystkie wiersze drzewa (przejście w głąb stosem).
    public IEnumerable<EquationRow> AllRows()
    {
        // Stos wierszy.
        var stack = new Stack<EquationRow>();
        // Zaczynamy od głównego.
        stack.Push(Root);
        // Dopóki stos niepusty…
        while (stack.Count > 0)
        {
            // …zdejmujemy wiersz…
            EquationRow row = stack.Pop();
            // …zwracamy go…
            yield return row;
            // …dla każdego węzła (od końca, żeby kolejność była naturalna)…
            foreach (EquationNode node in row.Items.Reverse())
            {
                // …jego wiersze…
                foreach (EquationRow inner in node.Rows.Reverse())
                {
                    // …kładziemy na stos.
                    stack.Push(inner);
                }
            }
        }
    }

    // Replaces the fraction or the power at row[index] by its content in one line: (numerator)/(denominator), ^(exponent).
    private void WriteInline(EquationRow row, int index)
    {
        // Wyjmujemy węzeł.
        EquationNode node = row.RemoveAt(index);
        // Węzły w jednej linii.
        var line = new List<EquationNode>();
        // Ułamek…
        if (node is EquationFraction fraction)
        {
            // …licznik (w nawiasie, gdy złożony)…
            AddGroup(line, fraction.Numerator, IsBareNumerator(fraction.Numerator));
            // …kreska…
            line.Add(new EquationSymbol('/'));
            // …mianownik (w nawiasie, gdy złożony).
            AddGroup(line, fraction.Denominator, fraction.Denominator.Items.Count == 1);
        }
        // Potęga…
        else
        {
            // …daszek…
            line.Add(new EquationSymbol('^'));
            // …wykładnik.
            AddGroup(line, node.Rows[0], node.Rows[0].Items.Count == 1);
        }

        // Wstawiamy linię…
        for (int i = 0; i < line.Count; i++)
        {
            // …w miejsce węzła.
            row.Insert(index + i, line[i]);
        }

        // Kursor na początku.
        Caret = new EquationCaret(row, index);
        // Ten krok zostaje osobnym wpisem historii.
        _keepStep = true;
        // Powiadamiamy.
        OnChanged();
    }

    // The items of place, in parentheses unless bare.
    private static void AddGroup(List<EquationNode> line, EquationRow place, bool bare)
    {
        // Złożona grupa…
        if (!bare)
        {
            // …nawias otwierający.
            line.Add(new EquationSymbol('('));
        }

        // Przenosimy wszystkie węzły…
        while (place.Items.Count > 0)
        {
            // …z miejsca do linii.
            line.Add(place.RemoveAt(0));
        }

        // Złożona grupa…
        if (!bare)
        {
            // …nawias zamykający.
            line.Add(new EquationSymbol(')'));
        }
    }

    // 2x/3 reads as (2x)/3: a numerator of letters and digits needs no parentheses.
    private static bool IsBareNumerator(EquationRow numerator) =>
        numerator.Items.All(item => item is EquationSymbol { Value: var c } && (char.IsLetterOrDigit(c) || c is '\'' or '.'));

    // Wstawia znak w miejscu kursora.
    private void InsertSymbol(char character)
    {
        // Wstawiamy.
        Caret.Row.Insert(Caret.Index, new EquationSymbol(character));
        // Kursor za znakiem.
        Caret = Caret with { Index = Caret.Index + 1 };
    }

    // „/” after 2x or after (a + b) takes it as the numerator (without the outer parentheses) and puts the caret below.
    private void MakeFraction(bool takeOperand)
    {
        // Wiersz i pozycja.
        (EquationRow row, int index) = Caret;
        // Ułamek z argumentem przed kursorem jako licznikiem (albo pusty).
        EquationFraction fraction = Wrap(row, takeOperand ? OperandStart(row, index) : index, index);
        // Kursor w mianowniku, gdy licznik niepusty, inaczej w liczniku.
        Caret = new EquationCaret(fraction.Numerator.Items.Count > 0 ? fraction.Denominator : fraction.Numerator, 0);
        // Powiadamiamy.
        OnChanged();
    }

    // Moves row[start..end) into the numerator of a new fraction at start (outer parentheses dropped).
    private static EquationFraction Wrap(EquationRow row, int start, int end)
    {
        // Nowy ułamek.
        var fraction = new EquationFraction();
        // Węzły do licznika.
        var taken = new List<EquationNode>();
        // Wyjmujemy fragment…
        for (int i = start; i < end; i++)
        {
            // …z wiersza.
            taken.Add(row.RemoveAt(start));
        }

        // Fragment w nawiasie…
        if (taken is [EquationSymbol { Value: '(' }, .., EquationSymbol { Value: ')' }])
        {
            // …bez nawiasów.
            taken = taken[1..^1];
        }

        // Przenosimy węzły…
        foreach (EquationNode node in taken)
        {
            // …do licznika.
            fraction.Numerator.Insert(fraction.Numerator.Items.Count, node);
        }

        // Wstawiamy ułamek.
        row.Insert(start, fraction);
        // Ułamek.
        return fraction;
    }

    // Where the operand before the caret starts: a group in parentheses, or a run of letters, digits, primes and exponents.
    private static int OperandStart(EquationRow row, int index)
    {
        // Przed kursorem nawias zamykający…
        if (index > 0 && row.Items[index - 1] is EquationSymbol { Value: ')' })
        {
            // …głębokość…
            int depth = 0;
            // …szukamy w lewo pasującego otwarcia…
            for (int i = index - 1; i >= 0; i--)
            {
                // …kolejne zamknięcie…
                if (row.Items[i] is EquationSymbol { Value: ')' })
                {
                    // …głębiej…
                    depth++;
                }
                // …pasujące otwarcie…
                else if (row.Items[i] is EquationSymbol { Value: '(' } && --depth == 0)
                {
                    // sin(t)/2, 2sin(3t)/5, 1(t)/2: the name of the function and the factors before it go with the parenthesis.
                    int first = i;
                    // …przed nawiasem może stać nazwa funkcji…
                    while (first > 0 && IsOperandPart(row.Items[first - 1]))
                    {
                        // …cofamy się.
                        first--;
                    }

                    // Początek argumentu.
                    return first;
                }
            }

            // Brak otwarcia: nic.
            return index;
        }

        // Początek argumentu.
        int start = index;
        // Cofamy się po częściach argumentu…
        while (start > 0 && IsOperandPart(row.Items[start - 1]))
        {
            // …o znak.
            start--;
        }

        // Początek.
        return start;
    }

    // Czy węzeł może być częścią argumentu ułamka.
    private static bool IsOperandPart(EquationNode node) => node switch
    {
        // Potęga i ułamek.
        EquationPower or EquationFraction => true,
        // Litery, cyfry, prim, kropka, podkreślenie i znaki ułamków.
        EquationSymbol symbol => char.IsLetterOrDigit(symbol.Value) || symbol.Value is '\'' or '.' or '_' or '½' or '⅓' or '¼',
        // Inne nie.
        _ => false,
    };

    // Przechodzi między licznikiem a mianownikiem.
    private void MoveVertically(bool fromDenominator)
    {
        // Idziemy w górę od wiersza kursora…
        for (EquationRow? row = Caret.Row; row?.Owner is { } owner; row = owner.Parent)
        {
            // …ułamek, z którego wychodzimy…
            if (owner is EquationFraction fraction && row == (fromDenominator ? fraction.Denominator : fraction.Numerator))
            {
                // …wiersz docelowy…
                EquationRow target = fromDenominator ? fraction.Numerator : fraction.Denominator;
                // …kursor w nim…
                Caret = new EquationCaret(target, Math.Min(Caret.Row == row ? Caret.Index : target.Items.Count, target.Items.Count));
                // …koniec.
                return;
            }
        }
    }

    // Usuwa pusty węzeł albo wykonuje ruch.
    private void LeaveEmptyOrMove(Action move)
    {
        // Kursor w pustym węźle…
        if (Caret.Row.Owner is { Parent: { } parent } owner && owner.IsEmpty)
        {
            // …jego pozycja…
            int position = parent.IndexOf(owner);
            // …usuwamy węzeł…
            parent.RemoveAt(position);
            // …kursor w jego miejscu…
            Caret = new EquationCaret(parent, position);
            // …powiadamiamy…
            OnChanged();
            // …koniec.
            return;
        }

        // Inaczej ruch.
        move();
    }

    // Numer wiersza w węźle.
    private static int IndexOfRow(EquationNode owner, EquationRow row)
    {
        // Dla każdego wiersza…
        for (int i = 0; i < owner.Rows.Count; i++)
        {
            // …szukany…
            if (owner.Rows[i] == row)
            {
                // …numer.
                return i;
            }
        }

        // Brak.
        return -1;
    }

    // Reads text into row from index: „^(…)” and „^2” become raised exponents; returns the index after the insert.
    private static int Read(string text, EquationRow row, int index)
    {
        // Pozycja w tekście.
        int i = 0;
        // Przechodzimy po tekście.
        while (i < text.Length)
        {
            // Bieżący znak.
            char c = text[i];
            // Potęga: ^ albo **…
            if (c == '^' || (c == '*' && i + 1 < text.Length && text[i + 1] == '*'))
            {
                // …pomijamy znak…
                i += c == '^' ? 1 : 2;
                // …czytamy wykładnik…
                string exponent = ReadExponent(text, ref i);
                // …poprzedni węzeł to już potęga…
                if (index > 0 && row.Items[index - 1] is EquationPower lower)
                {
                    // e^t^2 = e^(t^2): a tower of exponents is read from the right, as on paper.
                    Read("^(" + exponent + ")", lower.Exponent, lower.Exponent.Items.Count);
                    // …dalej.
                    continue;
                }

                // Nowa potęga…
                var power = new EquationPower();
                // …czytamy do niej wykładnik…
                Read(exponent, power.Exponent, 0);
                // …wstawiamy…
                row.Insert(index++, power);
                // …dalej.
                continue;
            }

            // Kreska ułamkowa…
            if (c == '/')
            {
                // a/b, (a + b)/(c + d), 1/s^2: the operands around the slash become the numerator and the denominator.
                i++;
                // …ułamek z argumentem przed…
                EquationFraction fraction = Wrap(row, OperandStart(row, index), index);
                // …pozycja za ułamkiem…
                index = row.IndexOf(fraction) + 1;
                // …czytamy mianownik…
                Read(ReadDenominator(text, ref i), fraction.Denominator, 0);
                // …dalej.
                continue;
            }

            // Nowa linia w głównym wierszu…
            if (c == EquationSymbol.LineBreak && row.Owner is null)
            {
                // …znak nowej linii.
                row.Insert(index++, new EquationSymbol(c));
            }
            // Zwykły znak (bez tabulatora i końca linii)…
            else if (c is not ('\t' or '\r' or '\n'))
            {
                // …wstawiamy.
                row.Insert(index++, new EquationSymbol(c));
            }

            // Następny znak.
            i++;
        }

        // Pozycja za wczytanym tekstem.
        return index;
    }

    // After „/”: a group in parentheses (without them), or a run of letters, digits and primes with its exponent.
    private static string ReadDenominator(string text, ref int i)
    {
        // Mianownik w nawiasie…
        if (i < text.Length && text[i] == '(')
        {
            // …czytamy jak wykładnik.
            return ReadExponent(text, ref i);
        }

        // Początek.
        int start = i;
        // Litery, cyfry i znaki nazwy…
        while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '\'' or '.' or '_'))
        {
            // …o znak.
            i++;
        }

        // Po nazwie potęga…
        if (i > start && i < text.Length && text[i] == '^')
        {
            // …pomijamy daszek…
            i++;
            // …i wykładnik.
            ReadExponent(text, ref i);
        }

        // Tekst mianownika.
        return text[start..i];
    }

    // After „^”: a group in parentheses or in braces as in LaTeX (without them), or an optional sign with digits, or one letter.
    private static string ReadExponent(string text, ref int i)
    {
        // W nawiasie…
        if (i < text.Length && text[i] is '(' or '{')
        {
            // …para nawiasów…
            (char open, char close) = text[i] == '(' ? ('(', ')') : ('{', '}');
            // …głębokość…
            int depth = 0;
            // …szukamy zamknięcia…
            for (int j = i; j < text.Length; j++)
            {
                // …liczymy głębokość…
                depth += text[j] == open ? 1 : text[j] == close ? -1 : 0;
                // …zamknięte…
                if (depth == 0)
                {
                    // …wnętrze…
                    string inner = text[(i + 1)..j];
                    // …pozycja za nawiasem…
                    i = j + 1;
                    // …zwracamy.
                    return inner;
                }
            }

            // Brak zamknięcia: reszta tekstu.
            string rest = text[(i + 1)..];
            // Koniec tekstu.
            i = text.Length;
            // Zwracamy.
            return rest;
        }

        // Początek wykładnika.
        int start = i;
        // Znak…
        if (i < text.Length && text[i] is '-' or '−' or '+')
        {
            // …pomijamy.
            i++;
        }

        // Litera (np. s^n)…
        if (i < text.Length && char.IsLetter(text[i]))
        {
            // …jedna litera.
            i++;
        }
        // Inaczej…
        else
        {
            // …cyfry…
            while (i < text.Length && char.IsAsciiDigit(text[i]))
            {
                // …o znak.
                i++;
            }

            // e^-2t: the short exponent of e includes the time.
            if (i > start && i < text.Length && text[i] == 't' && start > 1 && text[start - 2] == 'e')
            {
                // Pomijamy znak.
                i++;
            }
        }

        // Tekst wykładnika.
        return text[start..i];
    }

    // Powiadamia o zmianie.
    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>True when there is a change to undo.</summary>
    // Czy można cofnąć.
    public bool CanUndo => _undo.Count > 0;

    /// <summary>True when there is an undone change to redo.</summary>
    // Czy można ponowić.
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Ctrl+Z: goes back to the equation before the last change (with the caret where it was).</summary>
    // Ctrl+Z.
    public bool Undo() => Step(_undo, _redo);

    /// <summary>Ctrl+Y or Ctrl+Shift+Z: makes the last undone change again.</summary>
    // Ctrl+Y.
    public bool Redo() => Step(_redo, _undo);

    // Jeden krok historii: z jednej listy na drugą.
    private bool Step(List<Snapshot> from, List<Snapshot> to)
    {
        // Pusta lista…
        if (from.Count == 0)
        {
            // …fałsz.
            return false;
        }

        // Migawka do przywrócenia.
        Snapshot target = from[^1];
        // Usuwamy ją z listy.
        from.RemoveAt(from.Count - 1);
        // Bieżący stan na drugą listę.
        to.Add(Take());
        // Przywracamy.
        Restore(target);
        // Pisanie przerwane.
        _lastWasTyping = false;
        // Sukces.
        return true;
    }

    // Starts a change: the state before it goes to the undo list (unless the typing of a word goes on); the end of the
    // outermost change drops the entry again when the text did not change (e.g. Backspace that only moved the caret).
    private IDisposable Change(bool typing)
    {
        // Pierwsza (zewnętrzna) zmiana…
        if (_changeDepth++ == 0)
        {
            // …kolejna litera pisana dalej nie tworzy nowego wpisu…
            _pushed = !(typing && _lastWasTyping && _typing && _undo.Count > 0);
            // …nowy wpis…
            if (_pushed)
            {
                // …migawka stanu przed zmianą…
                _undo.Add(Take());
                // …za dużo wpisów…
                if (_undo.Count > HistoryLimit)
                {
                    // …usuwamy najstarszy.
                    _undo.RemoveAt(0);
                }
            }

            // Zapamiętujemy, czy to było pisanie.
            _lastWasTyping = typing;
        }

        // Obiekt kończący zmianę (using wywoła Dispose).
        return new ChangeScope(this);
    }

    // Kończy zmianę.
    private void EndChange()
    {
        // Zagnieżdżona zmiana…
        if (--_changeDepth > 0)
        {
            // …jeszcze nie koniec.
            return;
        }

        // Czy zostawić osobny wpis.
        bool keep = _keepStep;
        // Kasujemy flagę.
        _keepStep = false;
        // Nic się nie zmieniło…
        if (_pushed && !keep && _undo[^1].Text == ToText())
        {
            // …usuwamy pusty wpis…
            _undo.RemoveAt(_undo.Count - 1);
            // …koniec.
            return;
        }

        // Była zmiana…
        if (_pushed)
        {
            // …ponawianie traci sens.
            _redo.Clear();
        }
    }

    // The text and the caret as a path of positions from the whole equation down to its row.
    private Snapshot Take()
    {
        // Ścieżka do wiersza kursora (numery węzłów i wierszy).
        var path = new List<int>();
        // Od wiersza kursora…
        EquationRow row = Caret.Row;
        // …w górę drzewa…
        while (row.Owner is { Parent: { } parent } owner)
        {
            // …numer wiersza w węźle…
            path.Insert(0, owner.Rows.ToList().IndexOf(row));
            // …numer węzła w rodzicu…
            path.Insert(0, parent.IndexOf(owner));
            // …wyżej.
            row = parent;
        }

        // Migawka: tekst, ścieżka i pozycja kursora.
        return new Snapshot(ToText(), [.. path], Caret.Index);
    }

    // Przywraca migawkę.
    private void Restore(Snapshot snapshot)
    {
        // Czyścimy wzór.
        Root.Clear();
        // Zapominamy wpisane miejsca.
        _typedPlaces.Clear();
        // Czytamy tekst.
        Read(snapshot.Text, Root, 0);
        // Od głównego wiersza…
        EquationRow row = Root;
        // …pozycja kursora…
        int index = snapshot.Index;
        // …schodzimy po ścieżce…
        for (int i = 0; i + 1 < snapshot.Path.Length; i += 2)
        {
            // …ścieżka już nie pasuje…
            if (snapshot.Path[i] >= row.Items.Count || snapshot.Path[i + 1] >= row.Items[snapshot.Path[i]].Rows.Count)
            {
                // The text read back has another shape: the caret goes to the end.
                (row, index) = (Root, Root.Items.Count);
                // …przerywamy.
                break;
            }

            // Następny wiersz.
            row = row.Items[snapshot.Path[i]].Rows[snapshot.Path[i + 1]];
        }

        // Kursor w granicach.
        Caret = new EquationCaret(row, Math.Clamp(index, 0, row.Items.Count));
        // Powiadamiamy.
        OnChanged();
    }

    // Rekord wewnętrzny: migawka stanu do cofania.
    private sealed record Snapshot(string Text, int[] Path, int Index);

    // Klasa wewnętrzna: koniec zmiany przy Dispose (wzorzec using).
    private sealed class ChangeScope(EquationDocument document) : IDisposable
    {
        // Kończy zmianę.
        public void Dispose() => document.EndChange();
    }
}
