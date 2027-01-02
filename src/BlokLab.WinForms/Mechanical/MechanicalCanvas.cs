// Biblioteki: rysowanie, projektant i rysunek układu.
using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.Editing.Mechanics;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu mechanicznego.
namespace BlokLab.WinForms.Mechanical;

/// <summary>
/// The drawing of a mechanical system (MEC-011): masses as rectangles, plates, springs as zigzags, dampers as a cylinder with a
/// piston, walls and the floor with hatching and the arrows of the displacements and of the input, drawn in <see cref="OnPaint"/>.
/// </summary>
// Płótno z rysunkiem układu mechanicznego (własna kontrolka rysowana w OnPaint).
public sealed class MechanicalCanvas : Control
{
    // Paleta kolorów.
    private ThemePalette _palette = Theme.Light;

    // Rysunek.
    private MechanicalLayout? _drawing;

    /// <summary>Creates the canvas.</summary>
    // Konstruktor: podwójne buforowanie.
    public MechanicalCanvas()
    {
        // Rysowanie bez migotania.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    /// <summary>The drawing, or null when the notation is not correct yet.</summary>
    // Rysunek układu.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MechanicalLayout? Drawing
    {
        // Odczyt.
        get => _drawing;
        // Zapis i odświeżenie.
        set
        {
            // Nowy rysunek.
            _drawing = value;
            // Odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The scale of the drawing fitted to the control.</summary>
    // Skala rysunku.
    [Browsable(false)]
    public float DrawingScale => Drawing is { } layout && layout.Width > 0 && layout.Height > 0 ? Math.Min(1.4F, Math.Min(Width / (float)layout.Width, Height / (float)layout.Height)) : 1F;

    /// <summary>Applies the colors of the theme.</summary>
    // Kolory motywu.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta musi być podana.
        ArgumentNullException.ThrowIfNull(palette);
        // Paleta.
        _palette = palette;
        // Tło.
        BackColor = palette.Surface;
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>The drawing as a bitmap of its own size (for the PDF).</summary>
    // Rysunek jako obraz.
    public Bitmap Render()
    {
        // Rozmiar rysunku.
        Size size = Drawing is { } layout ? new Size(Math.Max(1, layout.Width), Math.Max(1, layout.Height)) : new Size(Math.Max(1, Width), Math.Max(1, Height));
        // Obraz.
        Bitmap bitmap = new(size.Width, size.Height);
        // Grafika obrazu.
        using Graphics graphics = Graphics.FromImage(bitmap);
        // Tło.
        graphics.Clear(_palette.Surface);
        // Rysunek.
        Draw(graphics);
        // Obraz.
        return bitmap;
    }

    /// <inheritdoc/>
    // Rysowanie kontrolki.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Argument musi być podany.
        ArgumentNullException.ThrowIfNull(e);
        // Tło.
        base.OnPaint(e);
        // Skala.
        e.Graphics.ScaleTransform(DrawingScale, DrawingScale);
        // Rysunek.
        Draw(e.Graphics);
    }

    // Rysuje układ.
    private void Draw(Graphics graphics)
    {
        // Brak rysunku.
        if (Drawing is not { } layout)
        {
            // Podpowiedź.
            TextRenderer.DrawText(graphics, Ui.MechanicalCanvasEmpty, Font, new Rectangle(12, 12, Math.Max(1, Width - 24), Math.Max(1, Height - 24)), _palette.TextMuted, TextFormatFlags.WordBreak);
            // Koniec.
            return;
        }

        // Gładkie linie.
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Pióro linii.
        using Pen pen = new(_palette.Text, 2);
        // Cienkie pióro kreskowania.
        using Pen thin = new(_palette.TextMuted, 1);
        // Pędzel tekstu.
        using SolidBrush ink = new(_palette.Text);
        // Pędzel wypełnienia masy.
        using SolidBrush fill = new(_palette.Bg);
        // Czcionka podpisów.
        using Font caption = new(Theme.UiFontFamily, 10F);
        // Ściany.
        foreach (MechanicalWall wall in layout.Walls)
        {
            // Linia ściany.
            graphics.DrawLine(pen, wall.Start.X, wall.Start.Y, wall.End.X, wall.End.Y);
            // Kreskowanie.
            Hatch(graphics, thin, wall);
        }

        // Elementy.
        foreach (MechanicalLink link in layout.Links)
        {
            // Sprężyna albo tłumik.
            if (link.IsDamper)
            {
                // Tłumik.
                Damper(graphics, pen, link);
            }
            // Sprężyna.
            else
            {
                // Zygzak.
                Spring(graphics, pen, link);
            }

            // Środek elementu.
            PointF middle = new((link.Start.X + link.End.X) / 2F, (link.Start.Y + link.End.Y) / 2F);
            // Podpis nad elementem albo obok.
            PointF at = link.IsHorizontal ? new PointF(middle.X - 6, middle.Y - 30) : new PointF(middle.X + 10, middle.Y - 8);
            // Tekst.
            graphics.DrawString(link.Label, caption, ink, at);
        }

        // Masy i płytki.
        foreach (MechanicalBox box in layout.Boxes)
        {
            // Prostokąt.
            Rectangle rectangle = new(box.TopLeft.X, box.TopLeft.Y, box.Width, box.Height);
            // Wypełnienie.
            graphics.FillRectangle(fill, rectangle);
            // Obrys.
            graphics.DrawRectangle(pen, rectangle);
            // Podpis masy.
            if (box.IsMass)
            {
                // Rozmiar podpisu.
                SizeF size = graphics.MeasureString(box.Label, caption);
                // Podpis w środku.
                graphics.DrawString(box.Label, caption, ink, rectangle.X + ((rectangle.Width - size.Width) / 2), rectangle.Bottom - 22 - (size.Height / 2));
            }
        }

        // Strzałki.
        foreach (MechanicalArrow arrow in layout.Arrows)
        {
            // Pióro ze strzałką.
            using Pen arrowPen = new(arrow.IsInput ? _palette.Accent : _palette.Text, 1.6F) { CustomEndCap = new AdjustableArrowCap(4, 5) };
            // Linia.
            graphics.DrawLine(arrowPen, arrow.From.X, arrow.From.Y, arrow.To.X, arrow.To.Y);
            // Podpis za strzałką.
            graphics.DrawString(arrow.Label, caption, ink, arrow.To.X + 3, arrow.To.Y - 9);
        }
    }

    // Kreskowanie ściany po stronie odciętej.
    private static void Hatch(Graphics graphics, Pen pen, MechanicalWall wall)
    {
        // Długość ściany.
        int length = Math.Max(Math.Abs(wall.End.X - wall.Start.X), Math.Abs(wall.End.Y - wall.Start.Y));
        // Co 10 pikseli.
        for (int offset = 0; offset <= length; offset += 10)
        {
            // Ściana pionowa.
            if (wall.Start.X == wall.End.X)
            {
                // Punkt na ścianie.
                int y = Math.Min(wall.Start.Y, wall.End.Y) + offset;
                // Kreska ukośna na zewnątrz.
                graphics.DrawLine(pen, wall.Start.X, y, wall.Start.X + (wall.HatchX * 8), y + 8);
            }
            // Podłoże poziome.
            else
            {
                // Punkt na podłożu.
                int x = Math.Min(wall.Start.X, wall.End.X) + offset;
                // Kreska ukośna w dół.
                graphics.DrawLine(pen, x, wall.Start.Y, x - 8, wall.Start.Y + (wall.HatchY * 8));
            }
        }
    }

    // Sprężyna: proste końce i zygzak w środku.
    private static void Spring(Graphics graphics, Pen pen, MechanicalLink link)
    {
        // Kierunek i długość.
        (float dx, float dy) = (link.End.X - link.Start.X, link.End.Y - link.Start.Y);
        // Długość.
        float length = MathF.Sqrt((dx * dx) + (dy * dy));
        // Zbyt krótki.
        if (length < 1)
        {
            // Nic.
            return;
        }

        // Wektor jednostkowy wzdłuż i w poprzek.
        (float ux, float uy, float nx, float ny) = (dx / length, dy / length, -dy / length, dx / length);
        // Punkt wzdłuż z odchyleniem.
        PointF At(float along, float across) => new(link.Start.X + (ux * along) + (nx * across), link.Start.Y + (uy * along) + (ny * across));
        // Punkty łamanej.
        List<PointF> points = [At(0, 0), At(length * 0.2F, 0)];
        // Zęby zygzaka.
        const int Teeth = 8;
        // Każdy ząb.
        for (int tooth = 1; tooth <= Teeth; tooth++)
        {
            // Wierzchołek na przemian w górę i w dół.
            points.Add(At((length * 0.2F) + (length * 0.6F * (tooth - 0.5F) / Teeth), tooth % 2 == 0 ? 8 : -8));
        }

        // Proste zakończenie.
        points.Add(At(length * 0.8F, 0));
        // Koniec.
        points.Add(At(length, 0));
        // Łamana.
        graphics.DrawLines(pen, [.. points]);
    }

    // Tłumik: cylinder otwarty z jednej strony i tłok.
    private static void Damper(Graphics graphics, Pen pen, MechanicalLink link)
    {
        // Kierunek i długość.
        (float dx, float dy) = (link.End.X - link.Start.X, link.End.Y - link.Start.Y);
        // Długość.
        float length = MathF.Sqrt((dx * dx) + (dy * dy));
        // Zbyt krótki.
        if (length < 1)
        {
            // Nic.
            return;
        }

        // Wektor jednostkowy wzdłuż i w poprzek.
        (float ux, float uy, float nx, float ny) = (dx / length, dy / length, -dy / length, dx / length);
        // Punkt wzdłuż z odchyleniem.
        PointF At(float along, float across) => new(link.Start.X + (ux * along) + (nx * across), link.Start.Y + (uy * along) + (ny * across));
        // Pręt od początku do tłoka.
        graphics.DrawLine(pen, At(0, 0), At(length * 0.5F, 0));
        // Tłok.
        graphics.DrawLine(pen, At(length * 0.5F, -8), At(length * 0.5F, 8));
        // Cylinder: dno.
        graphics.DrawLine(pen, At(length * 0.65F, -11), At(length * 0.65F, 11));
        // Górna ścianka.
        graphics.DrawLine(pen, At(length * 0.35F, -11), At(length * 0.65F, -11));
        // Dolna ścianka.
        graphics.DrawLine(pen, At(length * 0.35F, 11), At(length * 0.65F, 11));
        // Pręt od cylindra do końca.
        graphics.DrawLine(pen, At(length * 0.65F, 0), At(length, 0));
    }
}
