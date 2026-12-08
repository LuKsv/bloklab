using System.ComponentModel;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A card with a heading and one block formula, as on the website (<c>.expression-result</c>); optionally with the
/// buttons “Kopiuj jako tekst” and “Kopiuj jako LaTeX” (the website's <c>MathView Copyable</c>).
/// </summary>
public sealed class ResultCard : Control, IThemed
{
    private readonly MutedLabel _title = new() { AutoSize = false };
    private readonly MathView _math = new() { Block = true, FitWidth = true };
    private readonly FlowLayoutPanel? _copyBar;
    private readonly Label? _status;
    private readonly Func<string, bool>? _copy;
    private ThemePalette _palette = Theme.Light;

    /// <summary>A card titled <paramref name="title"/>; with <paramref name="copy"/> it also has the copy buttons.</summary>
    public ResultCard(string title, Func<string, bool>? copy = null)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        _title.Text = title;
        _title.Font = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold);
        _math.AccessibleRole = AccessibleRole.Graphic;
        Controls.Add(_title);
        Controls.Add(_math);
        AccessibleName = title;
        AccessibleRole = AccessibleRole.Grouping;
        _copy = copy;
        if (copy is not null)
        {
            CopyTextButton = new Button { Text = Ui.CopyAsText, AutoSize = true, AccessibleName = Ui.CopyAsText };
            CopyLatexButton = new Button { Text = Ui.CopyAsLatex, AutoSize = true, AccessibleName = Ui.CopyAsLatex };
            CopyTextButton.Click += (_, _) => Copy(TextFormatter.Format);
            CopyLatexButton.Click += (_, _) => Copy(LatexFormatter.Format);
            _status = new Label { AutoSize = true, Margin = new Padding(Theme.Space(2), Theme.Space(1) + 2, 0, 0), AccessibleRole = AccessibleRole.StaticText };
            _copyBar = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = Padding.Empty };
            _copyBar.Controls.AddRange([CopyTextButton, CopyLatexButton, _status]);
            Controls.Add(_copyBar);
        }
    }

    /// <summary>The heading.</summary>
    public string Title => _title.Text;

    /// <summary>The formula shown, or null.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MathNode? Node
    {
        get => _math.Node;
        set
        {
            _math.Node = value;
            if (_status is not null)
            {
                _status.Text = "";
            }
        }
    }

    /// <summary>The formula view.</summary>
    public MathView MathView => _math;

    /// <summary>“Kopiuj jako tekst”, or null when the card cannot copy.</summary>
    public Button? CopyTextButton { get; }

    /// <summary>“Kopiuj jako LaTeX”, or null when the card cannot copy.</summary>
    public Button? CopyLatexButton { get; }

    /// <summary>What the last copy did (“Skopiowano.” or why not), empty before.</summary>
    public string CopyStatus => _status?.Text ?? "";

    private int Pad => LogicalToDeviceUnits(Theme.Space(4));

    /// <summary>Places the contents for <paramref name="width"/> pixels and returns the height of the card.</summary>
    public int Arrange(int width)
    {
        int inner = Math.Max(1, width - (2 * Pad));
        int y = Pad;
        int titleHeight = TextRenderer.MeasureText(_title.Text, _title.Font, new Size(inner, int.MaxValue), TextFormatFlags.WordBreak).Height;
        _title.SetBounds(Pad, y, inner, titleHeight);
        y += titleHeight + LogicalToDeviceUnits(Theme.Space(2));
        int mathHeight = _math.GetPreferredSize(Size.Empty).Height + LogicalToDeviceUnits(Theme.Space(3));
        _math.SetBounds(Pad, y, inner, mathHeight);
        y += mathHeight;
        if (_copyBar is not null)
        {
            y += LogicalToDeviceUnits(Theme.Space(2));
            Size bar = _copyBar.GetPreferredSize(new Size(inner, 0));
            int left = Pad + Math.Max(0, (inner - bar.Width) / 2);
            _copyBar.SetBounds(left, y, Math.Min(bar.Width, inner), bar.Height);
            y += bar.Height;
        }

        return y + Pad;
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.Bg;
        _title.BackColor = palette.Surface;
        _math.BackColor = palette.Surface;
        _math.ForeColor = palette.Text;
        if (_copyBar is not null && _status is not null)
        {
            _copyBar.BackColor = palette.Surface;
            _status.BackColor = palette.Surface;
            _status.ForeColor = palette.TextMuted;
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(BackColor);
        RoundedRectangle.Paint(e.Graphics, ClientRectangle, LogicalToDeviceUnits(Theme.Radius), _palette.Surface, _palette.Border, LogicalToDeviceUnits(1));
    }

    private void Copy(Func<MathNode, string> format)
    {
        if (_math.Node is not { } node || _copy is null || _status is null)
        {
            return;
        }

        _status.Text = _copy(format(node)) ? Ui.Copied : Ui.CopyFailedWindows;
    }
}
