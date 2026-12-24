// Przestrzeń nazw edycji schematu.
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw płótna schematu.
namespace BlokLab.WinForms.Canvas;

/// <summary>
/// The edit box shown under a block after a double click (the website's <c>.block-edit-panel</c>): the text
/// „name = value”, the formula as typed, or the Polish message with the wrong place marked.
/// Enter commits, Escape cancels; <see cref="DiagramCanvas"/> owns it.
/// </summary>
// Okienko edycji bloku pod blokiem; dziedziczy po Control i realizuje interfejs IThemed (motyw).
public sealed class BlockEditBox : Control, IThemed
{
    // Stan edytora.
    private readonly EditorState _editor;
    // Bieżąca paleta kolorów.
    private ThemePalette _palette = Theme.Light;

    /// <summary>An edit box for the block <paramref name="blockId"/> of <paramref name="editor"/>, filled with its current name and value.</summary>
    // Konstruktor: okienko dla bloku o podanym id.
    public BlockEditBox(EditorState editor, string blockId)
    {
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Id edytowanego bloku.
        BlockId = blockId;
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.EditorBlockEditLabel;
        // Rola: okno dialogowe.
        AccessibleRole = AccessibleRole.Dialog;
        // Pole tekstowe.
        Field = new FieldBox();
        // Jego nazwa dla czytników ekranu.
        Field.Input.AccessibleName = Ui.EditorBlockEditLabel;
        // Etykieta komunikatu o błędzie (na początku ukryta).
        Message = new Label { AutoSize = false, AccessibleRole = AccessibleRole.Alert, Visible = false };
        // Podgląd wzoru.
        Preview = new MathView { AccessibleName = Ui.EditorBlockEditPreview, Block = false };
        // Dodajemy kontrolki.
        Controls.AddRange([Field, Message, Preview]);

        // Edytowany blok.
        BlockElement block = (BlockElement)_editor.Diagram.Elements.Single(element => element.Id == blockId);
        // Tekst „nazwa = wartość” albo sama nazwa.
        Field.Input.Text = block.Value is null ? block.Name : $"{block.Name} = {block.Value}";
        // Zmiana tekstu odświeża podgląd.
        Field.Input.TextChanged += (_, _) => ShowDraft(Draft);
        // Obsługa klawiszy.
        Field.Input.KeyDown += OnInputKeyDown;
        // Pierwszy podgląd.
        ShowDraft(Draft);
    }

    /// <summary>Raised when Enter committed the edit successfully.</summary>
    // Zdarzenie: zatwierdzono.
    public event EventHandler? Committed;

    /// <summary>Raised when Escape cancelled the edit.</summary>
    // Zdarzenie: anulowano.
    public event EventHandler? Cancelled;

    /// <summary>The edited block.</summary>
    // Id edytowanego bloku.
    public string BlockId { get; }

    /// <summary>The text field „name = value”.</summary>
    // Pole tekstowe.
    public FieldBox Field { get; }

    /// <summary>The message about a mistake (hidden when the text is correct).</summary>
    // Komunikat o błędzie.
    public Label Message { get; }

    /// <summary>The formula as typed.</summary>
    // Podgląd wzoru.
    public MathView Preview { get; }

    /// <summary>The current text, parsed against the diagram.</summary>
    // Bieżący tekst przetworzony względem schematu.
    public BlockEditDraft Draft => BlockEditDraft.Parse(_editor.Diagram, BlockId, Field.Input.Text, Ui.ExpressionDivideByZero);

    /// <summary>Commits the text as one undoable change; on a mistake shows the message and stays open.</summary>
    // Zatwierdza tekst jako jedną zmianę (z cofaniem).
    public bool Commit()
    {
        // Bieżący szkic.
        BlockEditDraft draft = Draft;
        // Edytor przyjął zmianę…
        if (_editor.CommitBlockEdit(BlockId, draft, out string? error))
        {
            // …zdarzenie…
            Committed?.Invoke(this, EventArgs.Empty);
            // …sukces.
            return true;
        }

        // Błąd: pokazujemy komunikat edytora albo błąd szkicu.
        ShowDraft(draft.IsValid ? draft with { Preview = draft.Preview with { Error = error, ErrorPosition = null } } : draft);
        // Okienko zostaje otwarte.
        return false;
    }

    /// <summary>Closes the box without changing the diagram.</summary>
    // Zamyka bez zmiany schematu.
    public void Cancel() => Cancelled?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Tło.
        BackColor = palette.Surface;
        // Kolor komunikatu.
        Message.ForeColor = palette.ErrorText;
        // Tło komunikatu.
        Message.BackColor = palette.ErrorBg;
        // Kolor wzoru.
        Preview.ForeColor = palette.Text;
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>The size that fits the field, the message and the preview.</summary>
    // Preferowany rozmiar okienka.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Margines.
        int pad = LogicalToDeviceUnits(Theme.Space(2));
        // Szerokość.
        int width = LogicalToDeviceUnits(260);
        // Wysokość: pole + treść + marginesy.
        int height = pad + Field.PreferredHeight + pad + ContentHeight(width - (2 * pad)) + pad;
        // Rozmiar.
        return new Size(width, height);
    }

    // Wysokość treści: komunikatu albo podglądu.
    private int ContentHeight(int width) => Message.Visible
        ? TextRenderer.MeasureText(Message.Text, Message.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak).Height + LogicalToDeviceUnits(4)
        : Math.Max(Preview.GetPreferredSize(Size.Empty).Height, LogicalToDeviceUnits(20));

    // Układ kontrolek (nadpisanie metody bazowej).
    protected override void OnLayout(LayoutEventArgs levent)
    {
        // Metoda bazowa.
        base.OnLayout(levent);
        // Margines.
        int pad = LogicalToDeviceUnits(Theme.Space(2));
        // Szerokość wnętrza.
        int inner = Math.Max(0, Width - (2 * pad));
        // Pole tekstowe na górze.
        Field.SetBounds(pad, pad, inner, Field.PreferredHeight);
        // Góra treści.
        int top = Field.Bottom + pad;
        // Komunikat.
        Message.SetBounds(pad, top, inner, ContentHeight(inner));
        // Podgląd w tym samym miejscu.
        Preview.SetBounds(pad, top, inner, ContentHeight(inner));
    }

    // Rysowanie ramki.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Pióro ramki.
        using var pen = new Pen(_palette.Border, LogicalToDeviceUnits(1));
        // Ramka.
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    // Fokus okienka…
    protected override void OnGotFocus(EventArgs e)
    {
        // …metoda bazowa…
        base.OnGotFocus(e);
        // …przechodzi do pola tekstowego.
        Field.Input.Focus();
    }

    // Klawisze pola tekstowego.
    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        // Enter…
        if (e.KeyCode == Keys.Enter)
        {
            // …zatwierdza…
            Commit();
            // …obsłużono.
            e.Handled = e.SuppressKeyPress = true;
        }
        // Esc…
        else if (e.KeyCode == Keys.Escape)
        {
            // …anuluje…
            Cancel();
            // …obsłużono.
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    // Pokazuje szkic: komunikat albo podgląd.
    private void ShowDraft(BlockEditDraft draft)
    {
        // Błąd szkicu.
        string? error = draft.Preview.Error;
        // Pole zaznaczone jako błędne.
        Field.Invalid = error is not null;
        // Miejsce błędu.
        Field.MarkPosition = draft.Preview.ErrorPosition;
        // Tekst komunikatu.
        Message.Text = error ?? "";
        // Komunikat widoczny przy błędzie.
        Message.Visible = error is not null;
        // Wzór, gdy bez błędu.
        Preview.Node = error is null ? draft.Preview.Typed : null;
        // Podgląd widoczny bez błędu.
        Preview.Visible = error is null;
        // Nowy rozmiar.
        Size = GetPreferredSize(Size.Empty);
        // Układ.
        PerformLayout();
        // Odświeżamy.
        Invalidate();
    }
}
