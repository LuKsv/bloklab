using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A text field as on the website: rounded, with padding, a focus ring, a red border when the content is wrong
/// (<c>aria-invalid</c>) and a wavy mark under the character an error refers to.
/// </summary>
public sealed class FieldBox : Control, IThemed
{
    private ThemePalette _palette = Theme.Light;
    private bool _invalid;
    private int? _markPosition;

    /// <summary>An empty field.</summary>
    public FieldBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false); // Tab goes straight to the text box inside
        Input = new TextBox { BorderStyle = BorderStyle.None };
        Input.GotFocus += (_, _) => Invalidate();
        Input.LostFocus += (_, _) => Invalidate();
        Input.TextChanged += (_, _) => Invalidate();
        Controls.Add(Input);
    }

    /// <summary>The text box inside.</summary>
    public TextBox Input { get; }

    /// <summary>Whether the content is wrong (red border).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Invalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            Invalidate();
        }
    }

    /// <summary>The character to mark with a wavy line (may equal the text length: the place after the end), or null.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MarkPosition
    {
        get => _markPosition;
        set
        {
            _markPosition = value;
            Invalidate();
        }
    }

    private int PaddingX => LogicalToDeviceUnits(Theme.Space(3));

    private int PaddingY => LogicalToDeviceUnits(Theme.Space(2)) + 2;

    /// <summary>The height that fits the text box and the padding.</summary>
    public int PreferredHeight => Input.PreferredHeight + (2 * PaddingY);

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.Bg;
        Input.BackColor = palette.Surface;
        Input.ForeColor = palette.Text;
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        Input.SetBounds(PaddingX, PaddingY, Math.Max(0, Width - (2 * PaddingX)), Input.PreferredHeight);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Input.Focus();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Input.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        (Color border, float width) = _invalid ? (_palette.HlReplaced, 2F)
            : Input.Focused ? (_palette.Focus, 2F)
            : (_palette.Border, 1F);
        RoundedRectangle.Paint(g, ClientRectangle, LogicalToDeviceUnits(Theme.Radius), _palette.Surface, border, LogicalToDeviceUnits(1) * width);

        if (_markPosition is int position && Input.IsHandleCreated)
        {
            (float left, float right) = CharacterSpan(position);
            float y = Input.Bottom + 1;
            RoundedRectangle.Wave(g, _palette.HlReplaced, Input.Left + left, Input.Left + right, y, LogicalToDeviceUnits(2), LogicalToDeviceUnits(1) * 1.5F);
        }
    }

    // The horizontal span of the character at position (after the end: a space-wide place), relative to the text box.
    private (float Left, float Right) CharacterSpan(int position)
    {
        string text = Input.Text;
        float space = TextRenderer.MeasureText("m", Input.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        if (text.Length == 0)
        {
            return (0, space);
        }

        if (position < text.Length)
        {
            float left = Input.GetPositionFromCharIndex(position).X;
            float right = position + 1 < text.Length
                ? Input.GetPositionFromCharIndex(position + 1).X
                : left + TextRenderer.MeasureText(text[position].ToString(), Input.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            return (left, Math.Max(right, left + 2));
        }

        float last = Input.GetPositionFromCharIndex(text.Length - 1).X;
        float end = last + TextRenderer.MeasureText(text[^1].ToString(), Input.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        return (end + 1, end + 1 + space);
    }
}
