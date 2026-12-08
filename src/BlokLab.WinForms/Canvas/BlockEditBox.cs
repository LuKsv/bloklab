using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Canvas;

/// <summary>
/// The edit box shown under a block after a double click (the website's <c>.block-edit-panel</c>): the text
/// „name = value”, the formula as typed, or the Polish message with the wrong place marked.
/// Enter commits, Escape cancels; <see cref="DiagramCanvas"/> owns it.
/// </summary>
public sealed class BlockEditBox : Control, IThemed
{
    private readonly EditorState _editor;
    private ThemePalette _palette = Theme.Light;

    /// <summary>An edit box for the block <paramref name="blockId"/> of <paramref name="editor"/>, filled with its current name and value.</summary>
    public BlockEditBox(EditorState editor, string blockId)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        BlockId = blockId;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleName = Ui.EditorBlockEditLabel;
        AccessibleRole = AccessibleRole.Dialog;
        Field = new FieldBox();
        Field.Input.AccessibleName = Ui.EditorBlockEditLabel;
        Message = new Label { AutoSize = false, AccessibleRole = AccessibleRole.Alert, Visible = false };
        Preview = new MathView { AccessibleName = Ui.EditorBlockEditPreview, Block = false };
        Controls.AddRange([Field, Message, Preview]);

        BlockElement block = (BlockElement)_editor.Diagram.Elements.Single(element => element.Id == blockId);
        Field.Input.Text = block.Value is null ? block.Name : $"{block.Name} = {block.Value}";
        Field.Input.TextChanged += (_, _) => ShowDraft(Draft);
        Field.Input.KeyDown += OnInputKeyDown;
        ShowDraft(Draft);
    }

    /// <summary>Raised when Enter committed the edit successfully.</summary>
    public event EventHandler? Committed;

    /// <summary>Raised when Escape cancelled the edit.</summary>
    public event EventHandler? Cancelled;

    /// <summary>The edited block.</summary>
    public string BlockId { get; }

    /// <summary>The text field „name = value”.</summary>
    public FieldBox Field { get; }

    /// <summary>The message about a mistake (hidden when the text is correct).</summary>
    public Label Message { get; }

    /// <summary>The formula as typed.</summary>
    public MathView Preview { get; }

    /// <summary>The current text, parsed against the diagram.</summary>
    public BlockEditDraft Draft => BlockEditDraft.Parse(_editor.Diagram, BlockId, Field.Input.Text, Ui.ExpressionDivideByZero);

    /// <summary>Commits the text as one undoable change; on a mistake shows the message and stays open.</summary>
    public bool Commit()
    {
        BlockEditDraft draft = Draft;
        if (_editor.CommitBlockEdit(BlockId, draft, out string? error))
        {
            Committed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        ShowDraft(draft.IsValid ? draft with { Preview = draft.Preview with { Error = error, ErrorPosition = null } } : draft);
        return false;
    }

    /// <summary>Closes the box without changing the diagram.</summary>
    public void Cancel() => Cancelled?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        Message.ForeColor = palette.ErrorText;
        Message.BackColor = palette.ErrorBg;
        Preview.ForeColor = palette.Text;
        Invalidate();
    }

    /// <summary>The size that fits the field, the message and the preview.</summary>
    public override Size GetPreferredSize(Size proposedSize)
    {
        int pad = LogicalToDeviceUnits(Theme.Space(2));
        int width = LogicalToDeviceUnits(260);
        int height = pad + Field.PreferredHeight + pad + ContentHeight(width - (2 * pad)) + pad;
        return new Size(width, height);
    }

    private int ContentHeight(int width) => Message.Visible
        ? TextRenderer.MeasureText(Message.Text, Message.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak).Height + LogicalToDeviceUnits(4)
        : Math.Max(Preview.GetPreferredSize(Size.Empty).Height, LogicalToDeviceUnits(20));

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        int pad = LogicalToDeviceUnits(Theme.Space(2));
        int inner = Math.Max(0, Width - (2 * pad));
        Field.SetBounds(pad, pad, inner, Field.PreferredHeight);
        int top = Field.Bottom + pad;
        Message.SetBounds(pad, top, inner, ContentHeight(inner));
        Preview.SetBounds(pad, top, inner, ContentHeight(inner));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(_palette.Border, LogicalToDeviceUnits(1));
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Field.Input.Focus();
    }

    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            Commit();
            e.Handled = e.SuppressKeyPress = true;
        }
        else if (e.KeyCode == Keys.Escape)
        {
            Cancel();
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    private void ShowDraft(BlockEditDraft draft)
    {
        string? error = draft.Preview.Error;
        Field.Invalid = error is not null;
        Field.MarkPosition = draft.Preview.ErrorPosition;
        Message.Text = error ?? "";
        Message.Visible = error is not null;
        Preview.Node = error is null ? draft.Preview.Typed : null;
        Preview.Visible = error is null;
        Size = GetPreferredSize(Size.Empty);
        PerformLayout();
        Invalidate();
    }
}
