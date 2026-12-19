using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Photo;

/// <summary>
/// A picture shown to fit the control with a rectangle that can be drawn with the mouse, moved and resized by its handles.
/// The rectangle is kept in pixels of the picture; without one the whole picture counts.
/// </summary>
public sealed class CropBox : Control
{
    private const int HandleSize = 9;
    private const int MinSide = 16;

    private Bitmap? _image;
    private Rectangle? _selection;
    private Drag _drag = Drag.None;
    private Point _dragStart;
    private Rectangle _dragOrigin;

    private enum Drag { None, Create, Move, Left, Right, Top, Bottom, TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>A box that paints on its own and takes the mouse.</summary>
    public CropBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        DoubleClick += (_, _) => ClearSelection();
    }

    /// <summary>The hint drawn in a dashed frame while there is no picture.</summary>
    [Localizable(true)]
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? string.Empty;
            Invalidate();
        }
    }

    private string _emptyText = string.Empty;

    /// <summary>Raised when the rectangle changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>The picture; the owner disposes it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? Image
    {
        get => _image;
        set
        {
            _image = value;
            ClearSelection();
            Invalidate();
        }
    }

    /// <summary>The chosen rectangle in picture pixels, or null when the whole picture is meant.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rectangle? Selection
    {
        get => _selection;
        set
        {
            _selection = value is { } rect && _image is not null ? Clamp(rect) : null;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Removes the rectangle.</summary>
    public void ClearSelection() => Selection = null;

    /// <summary>The place of the picture inside the control (the picture fitted, centred).</summary>
    public RectangleF ImageBounds
    {
        get
        {
            if (_image is null)
            {
                return RectangleF.Empty;
            }

            float scale = Math.Min((float)ClientSize.Width / _image.Width, (float)ClientSize.Height / _image.Height);
            float width = _image.Width * scale;
            float height = _image.Height * scale;
            return new RectangleF((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height);
        }
    }

    /// <summary>Picture pixels of a point of the control (not clamped).</summary>
    public PointF ToImage(Point point)
    {
        RectangleF bounds = ImageBounds;
        float scale = bounds.Width / (_image?.Width ?? 1);
        return scale <= 0 ? PointF.Empty : new PointF((point.X - bounds.X) / scale, (point.Y - bounds.Y) / scale);
    }

    /// <summary>The rectangle in control coordinates.</summary>
    public RectangleF ToControl(Rectangle rect)
    {
        RectangleF bounds = ImageBounds;
        float scale = bounds.Width / (_image?.Width ?? 1);
        return new RectangleF(bounds.X + (rect.X * scale), bounds.Y + (rect.Y * scale), rect.Width * scale, rect.Height * scale);
    }

    /// <summary>Keeps a rectangle inside the picture and at least a few pixels wide.</summary>
    public Rectangle Clamp(Rectangle rect)
    {
        int width = _image?.Width ?? 0;
        int height = _image?.Height ?? 0;
        int left = Math.Clamp(rect.Left, 0, Math.Max(0, width - MinSide));
        int top = Math.Clamp(rect.Top, 0, Math.Max(0, height - MinSide));
        int right = Math.Clamp(rect.Right, left + Math.Min(MinSide, width), width);
        int bottom = Math.Clamp(rect.Bottom, top + Math.Min(MinSide, height), height);
        return Rectangle.FromLTRB(left, top, right, bottom);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_image is null || e.Button != MouseButtons.Left)
        {
            return;
        }

        _drag = _selection is { } rect ? HitTest(e.Location, rect) : Drag.None;
        if (_drag == Drag.None)
        {
            _drag = Drag.Create;
        }

        _dragStart = Point.Round(ToImage(e.Location));
        _dragOrigin = _selection ?? new Rectangle(_dragStart, Size.Empty);
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_image is null)
        {
            return;
        }

        if (_drag == Drag.None)
        {
            Cursor = _selection is { } rect ? CursorFor(HitTest(e.Location, rect)) : Cursors.Cross;
            return;
        }

        Point now = Point.Round(ToImage(e.Location));
        now = new Point(Math.Clamp(now.X, 0, _image.Width), Math.Clamp(now.Y, 0, _image.Height));
        Rectangle o = _dragOrigin;
        int dx = now.X - _dragStart.X;
        int dy = now.Y - _dragStart.Y;
        Rectangle result = _drag switch
        {
            Drag.Create => Rectangle.FromLTRB(Math.Min(_dragStart.X, now.X), Math.Min(_dragStart.Y, now.Y), Math.Max(_dragStart.X, now.X), Math.Max(_dragStart.Y, now.Y)),
            Drag.Move => new Rectangle(Math.Clamp(o.X + dx, 0, _image.Width - o.Width), Math.Clamp(o.Y + dy, 0, _image.Height - o.Height), o.Width, o.Height),
            Drag.Left => Rectangle.FromLTRB(Math.Min(now.X, o.Right - MinSide), o.Top, o.Right, o.Bottom),
            Drag.Right => Rectangle.FromLTRB(o.Left, o.Top, Math.Max(now.X, o.Left + MinSide), o.Bottom),
            Drag.Top => Rectangle.FromLTRB(o.Left, Math.Min(now.Y, o.Bottom - MinSide), o.Right, o.Bottom),
            Drag.Bottom => Rectangle.FromLTRB(o.Left, o.Top, o.Right, Math.Max(now.Y, o.Top + MinSide)),
            Drag.TopLeft => Rectangle.FromLTRB(Math.Min(now.X, o.Right - MinSide), Math.Min(now.Y, o.Bottom - MinSide), o.Right, o.Bottom),
            Drag.TopRight => Rectangle.FromLTRB(o.Left, Math.Min(now.Y, o.Bottom - MinSide), Math.Max(now.X, o.Left + MinSide), o.Bottom),
            Drag.BottomLeft => Rectangle.FromLTRB(Math.Min(now.X, o.Right - MinSide), o.Top, o.Right, Math.Max(now.Y, o.Top + MinSide)),
            _ => Rectangle.FromLTRB(o.Left, o.Top, Math.Max(now.X, o.Left + MinSide), Math.Max(now.Y, o.Top + MinSide)),
        };
        if (result.Width >= 1 && result.Height >= 1 && (_drag != Drag.Create || (result.Width >= MinSide && result.Height >= MinSide)))
        {
            Selection = result;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag == Drag.Create && _selection is { } rect && (rect.Width < MinSide || rect.Height < MinSide))
        {
            ClearSelection();
        }

        _drag = Drag.None;
        Capture = false;
    }

    private Drag HitTest(Point point, Rectangle selection)
    {
        RectangleF r = ToControl(selection);
        bool nearLeft = Math.Abs(point.X - r.Left) <= HandleSize;
        bool nearRight = Math.Abs(point.X - r.Right) <= HandleSize;
        bool nearTop = Math.Abs(point.Y - r.Top) <= HandleSize;
        bool nearBottom = Math.Abs(point.Y - r.Bottom) <= HandleSize;
        bool insideX = point.X >= r.Left - HandleSize && point.X <= r.Right + HandleSize;
        bool insideY = point.Y >= r.Top - HandleSize && point.Y <= r.Bottom + HandleSize;
        if (nearLeft && nearTop) { return Drag.TopLeft; }
        if (nearRight && nearTop) { return Drag.TopRight; }
        if (nearLeft && nearBottom) { return Drag.BottomLeft; }
        if (nearRight && nearBottom) { return Drag.BottomRight; }
        if (nearLeft && insideY) { return Drag.Left; }
        if (nearRight && insideY) { return Drag.Right; }
        if (nearTop && insideX) { return Drag.Top; }
        if (nearBottom && insideX) { return Drag.Bottom; }
        return r.Contains(point) ? Drag.Move : Drag.None;
    }

    private static Cursor CursorFor(Drag drag) => drag switch
    {
        Drag.Move => Cursors.SizeAll,
        Drag.Left or Drag.Right => Cursors.SizeWE,
        Drag.Top or Drag.Bottom => Cursors.SizeNS,
        Drag.TopLeft or Drag.BottomRight => Cursors.SizeNWSE,
        Drag.TopRight or Drag.BottomLeft => Cursors.SizeNESW,
        _ => Cursors.Cross,
    };

    private void PaintEmpty(Graphics g)
    {
        if (_emptyText.Length == 0)
        {
            return;
        }

        int inset = LogicalToDeviceUnits(12);
        Rectangle frame = Rectangle.Inflate(ClientRectangle, -inset, -inset);
        if (frame.Width <= 0 || frame.Height <= 0)
        {
            return;
        }

        using var pen = new Pen(Color.FromArgb(140, ForeColor), LogicalToDeviceUnits(2)) { DashStyle = DashStyle.Dash };
        g.DrawRectangle(pen, frame);
        TextRenderer.DrawText(g, _emptyText, Font, frame, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        if (_image is null)
        {
            PaintEmpty(g);
            return;
        }

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        RectangleF bounds = ImageBounds;
        g.DrawImage(_image, bounds);
        if (_selection is not { } selection)
        {
            return;
        }

        RectangleF r = ToControl(selection);
        using var shade = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
        g.FillRectangle(shade, bounds.Left, bounds.Top, bounds.Width, r.Top - bounds.Top);
        g.FillRectangle(shade, bounds.Left, r.Bottom, bounds.Width, bounds.Bottom - r.Bottom);
        g.FillRectangle(shade, bounds.Left, r.Top, r.Left - bounds.Left, r.Height);
        g.FillRectangle(shade, r.Right, r.Top, bounds.Right - r.Right, r.Height);
        using var grid = new Pen(Color.FromArgb(150, 255, 255, 255));
        for (int i = 1; i < 3; i++)
        {
            g.DrawLine(grid, r.Left + (r.Width * i / 3), r.Top, r.Left + (r.Width * i / 3), r.Bottom);
            g.DrawLine(grid, r.Left, r.Top + (r.Height * i / 3), r.Right, r.Top + (r.Height * i / 3));
        }

        using var frame = new Pen(Color.FromArgb(255, 33, 150, 243), 2);
        g.DrawRectangle(frame, r.X, r.Y, r.Width, r.Height);
        using var fill = new SolidBrush(Color.White);
        foreach (PointF p in new[] { new PointF(r.Left, r.Top), new PointF(r.Right, r.Top), new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Bottom), new PointF(r.Left + (r.Width / 2), r.Top), new PointF(r.Left + (r.Width / 2), r.Bottom), new PointF(r.Left, r.Top + (r.Height / 2)), new PointF(r.Right, r.Top + (r.Height / 2)) })
        {
            var box = new RectangleF(p.X - (HandleSize / 2f), p.Y - (HandleSize / 2f), HandleSize, HandleSize);
            g.FillRectangle(fill, box);
            g.DrawRectangle(frame, box.X, box.Y, box.Width, box.Height);
        }
    }
}
