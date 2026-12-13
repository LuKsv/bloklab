using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>Cropping the photo before it is sent: the rectangle of the box and the cut-out picture.</summary>
public sealed class CropTests
{
    private static CropBox Box(int width = 400, int height = 200)
    {
        var box = new CropBox { Size = new Size(400, 200), Image = new Bitmap(width, height) };
        return box;
    }

    [Fact]
    public void WithoutASelection_TheWholePictureIsCut()
    {
        using var source = new Bitmap(300, 200);

        using Bitmap whole = PhotoImage.Crop(source, null);

        Assert.Equal((300, 200), (whole.Width, whole.Height));
    }

    [Fact]
    public void ASelection_GivesAPieceOfThatSizeAndPosition()
    {
        using var source = new Bitmap(300, 200);
        for (int x = 0; x < 300; x++)
        {
            for (int y = 0; y < 200; y++)
            {
                source.SetPixel(x, y, x >= 100 && y >= 50 ? Color.Red : Color.White);
            }
        }

        using Bitmap piece = PhotoImage.Crop(source, new Rectangle(100, 50, 120, 80));

        Assert.Equal((120, 80), (piece.Width, piece.Height));
        Assert.Equal(Color.Red.ToArgb(), piece.GetPixel(0, 0).ToArgb());
    }

    [Fact]
    public void ASelectionPartlyOutside_IsCutToThePicture_AndAnEmptyOneMeansAll()
    {
        using var source = new Bitmap(100, 100);

        using Bitmap cut = PhotoImage.Crop(source, new Rectangle(80, 80, 100, 100));
        using Bitmap all = PhotoImage.Crop(source, new Rectangle(500, 500, 10, 10));

        Assert.Equal((20, 20), (cut.Width, cut.Height));
        Assert.Equal((100, 100), (all.Width, all.Height));
    }

    [Fact]
    public void DraggingWithTheMouse_MakesASelectionInPicturePixels()
    {
        using CropBox box = Box();   // 400x200 picture in a 400x200 box: scale 1

        Mouse(box, new Point(50, 40), new Point(250, 140));

        Assert.Equal(new Rectangle(50, 40, 200, 100), box.Selection);
    }

    [Fact]
    public void ATinyDrag_IsNotASelection_AndDoubleClickRemovesOne()
    {
        using CropBox box = Box();

        Mouse(box, new Point(50, 40), new Point(53, 42));
        Assert.Null(box.Selection);

        box.Selection = new Rectangle(10, 10, 100, 100);
        box.ClearSelection();
        Assert.Null(box.Selection);
    }

    [Fact]
    public void ADragOnACornerHandle_ResizesAndTheInsideMoves()
    {
        using CropBox box = Box();
        box.Selection = new Rectangle(100, 50, 100, 50);

        Mouse(box, new Point(200, 100), new Point(260, 130));   // bottom-right handle
        Assert.Equal(new Rectangle(100, 50, 160, 80), box.Selection);

        Mouse(box, new Point(150, 80), new Point(160, 90));     // inside: move
        Assert.Equal(new Rectangle(110, 60, 160, 80), box.Selection);
    }

    [Fact]
    public void TheSelection_NeverLeavesThePicture()
    {
        using CropBox box = Box();

        Mouse(box, new Point(300, 150), new Point(900, 900));

        Rectangle selection = box.Selection!.Value;
        Assert.True(selection.Right <= 400 && selection.Bottom <= 200);
    }

    [Fact]
    public void TheSelectionIsScaled_WhenThePictureIsShownSmaller()
    {
        using CropBox box = Box(800, 400);   // shown at half size

        Mouse(box, new Point(50, 40), new Point(250, 140));

        Assert.Equal(new Rectangle(100, 80, 400, 200), box.Selection);
    }

    [Fact]
    public void ANewPicture_ClearsTheSelection()
    {
        using CropBox box = Box();
        box.Selection = new Rectangle(10, 10, 100, 100);

        box.Image = new Bitmap(50, 50);

        Assert.Null(box.Selection);
    }

    [Fact]
    public async Task OnlyTheSelectedPiece_IsSent()
    {
        using var main = new MainForm(() => false);
        using var window = new PhotoForm(main.Palette, null, _ => new SizeRecorder());
        window.ConsentGiven = true;
        window.ApiKey = "k";
        window.LoadBitmap(new Bitmap(1000, 800));
        window.CropRectangle = new Rectangle(100, 100, 300, 200);

        await window.RecognizeAsync();

        using var sent = new Bitmap(new MemoryStream(SizeRecorder.LastImage!));
        Assert.Equal((300, 200), (sent.Width, sent.Height));
    }

    private sealed class SizeRecorder : BlokLab.Engine.Photo.IDiagramRecognizer
    {
        public static byte[]? LastImage { get; private set; }

        public Task<string> RecognizeAsync(BlokLab.Engine.Photo.RecognitionRequest request, CancellationToken cancellation)
        {
            LastImage = request.Image.ToArray();
            return Task.FromResult("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        }
    }

    private static void Mouse(CropBox box, Point from, Point to)
    {
        Invoke(box, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, from.X, from.Y, 0));
        Invoke(box, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 1, to.X, to.Y, 0));
        Invoke(box, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, to.X, to.Y, 0));
    }

    private static void Invoke(CropBox box, string method, MouseEventArgs args) =>
        typeof(CropBox).GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(box, [args]);
}
