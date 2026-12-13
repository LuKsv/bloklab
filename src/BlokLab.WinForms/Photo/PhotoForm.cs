using System.ComponentModel;
using BlokLab.Engine.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Photo;

/// <summary>
/// The „Wczytaj ze zdjęcia” window: choose a JPG or PNG, turn it, agree to sending it, give the API key and recognise the diagram.
/// The recognised diagram is handed to the main window (<see cref="DiagramRecognized"/>) to be edited like any other; this window
/// stays open next to it with the photo and the list of places the model was unsure about.
/// </summary>
public sealed partial class PhotoForm : Form
{
    private readonly PhotoSettingsStore? _store;
    private readonly Func<string, IDiagramRecognizer> _recognizerFactory;
    private Bitmap? _image;
    private CancellationTokenSource? _cancellation;
    private RecognizedDiagram? _result;

    /// <summary>A window in <paramref name="palette"/>; <paramref name="store"/> remembers the consent and the key, <paramref name="recognizerFactory"/> makes the recognizer for a key (the real one when null).</summary>
    public PhotoForm(ThemePalette palette, PhotoSettingsStore? store = null, Func<string, IDiagramRecognizer>? recognizerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _store = store;
        _recognizerFactory = recognizerFactory ?? (key => new AnthropicRecognizer(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }, key));
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        if (store is not null)
        {
            PhotoSettings saved = store.Load();
            consentCheckBox.Checked = saved.ConsentGiven;
            keyTextBox.Text = saved.ApiKey ?? string.Empty;
        }

        AllowDrop = true;
        DragEnter += (_, e) => e.Effect = PhotoDrop.FirstFile(e.Data) is null ? DragDropEffects.None : DragDropEffects.Copy;
        DragDrop += (_, e) => { if (PhotoDrop.FirstFile(e.Data) is string dropped) { LoadImage(dropped); } };
        Palette = palette;
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>Raised when a diagram was recognised (and again by „Otwórz w edytorze”).</summary>
    public event EventHandler<RecognizedDiagram>? DiagramRecognized;

    /// <summary>Raised when the user picks a place from the uncertain list; the argument is the element name or null.</summary>
    public event EventHandler<string?>? UncertainSelected;

    /// <summary>The recognised diagram of the last run, or null.</summary>
    [Browsable(false)]
    public RecognizedDiagram? Result => _result;

    /// <summary>The photo as shown (after turning), or null before one was loaded.</summary>
    [Browsable(false)]
    public Bitmap? Image => _image;

    /// <summary>The line with the state or the message.</summary>
    [Browsable(false)]
    public string Status => statusLabel.Text;

    /// <summary>The consent box.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ConsentGiven
    {
        get => consentCheckBox.Checked;
        set => consentCheckBox.Checked = value;
    }

    /// <summary>The key in the box.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ApiKey
    {
        get => keyTextBox.Text;
        set => keyTextBox.Text = value;
    }

    /// <summary>The texts of the uncertain list.</summary>
    [Browsable(false)]
    public IReadOnlyList<string> UncertainTexts => [.. uncertainList.Items.Cast<object>().Select(item => item.ToString() ?? string.Empty)];

    /// <summary>The „Rozpoznaj schemat” button.</summary>
    [Browsable(false)]
    public Button RecognizeButton => recognizeButton;

    /// <summary>The „Anuluj” button (enabled while recognising).</summary>
    [Browsable(false)]
    public Button StopButton => cancelButton;

    /// <summary>The „Otwórz w edytorze” button (enabled when there is a result).</summary>
    [Browsable(false)]
    public Button OpenButton => openButton;

    /// <summary>The rectangle (in picture pixels) that is sent, or null when the whole photo is.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rectangle? CropRectangle
    {
        get => pictureBox.Selection;
        set => pictureBox.Selection = value;
    }

    /// <summary>Loads a JPG or PNG file into the preview; a Polish message when it cannot be read, otherwise null.</summary>
    public string? LoadImage(string path)
    {
        Bitmap? bitmap = PhotoImage.Load(path, out string? error);
        if (bitmap is null)
        {
            statusLabel.Text = error!;
            return error;
        }

        SetImage(bitmap);
        pathLabel.Text = Path.GetFileName(path);
        statusLabel.Text = Ui.PhotoStatusLoaded;
        return null;
    }

    /// <summary>Takes a picture that is already in memory (a screenshot from the clipboard); the window owns it afterwards.</summary>
    public void LoadBitmap(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        SetImage(bitmap);
        pathLabel.Text = Ui.PhotoFromClipboard;
        statusLabel.Text = Ui.PhotoStatusLoaded;
    }

    /// <summary>Turns the photo by 90 degrees.</summary>
    public void Rotate(bool clockwise)
    {
        if (_image is null)
        {
            return;
        }

        SetImage(PhotoImage.Rotate(_image, clockwise));
    }

    /// <summary>
    /// Recognises the diagram (what „Rozpoznaj schemat” does): checks the photo, the consent and the key, sends the picture and shows the result.
    /// Returns null (with the reason in <see cref="Status"/>) when nothing was recognised.
    /// </summary>
    public async Task<RecognizedDiagram?> RecognizeAsync()
    {
        if (_image is null)
        {
            statusLabel.Text = Ui.PhotoNeedImage;
            return null;
        }

        if (!ConsentGiven)
        {
            statusLabel.Text = Ui.PhotoNeedConsent;
            return null;
        }

        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            statusLabel.Text = Ui.PhotoNeedKey;
            return null;
        }

        _store?.Save(new PhotoSettings(true, ApiKey));
        using Bitmap part = PhotoImage.Crop(_image, pictureBox.Selection);
        byte[] jpeg = PhotoImage.ToJpeg(part);
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        SetBusy(true);
        try
        {
            RecognizedDiagram diagram = await PhotoRecognition.RecognizeAsync(_recognizerFactory(ApiKey), jpeg, "image/jpeg", cancellation.Token);
            _result = diagram;
            ShowUncertain(diagram);
            statusLabel.Text = diagram.WasCorrected ? Ui.PhotoStatusDoneCorrected : Ui.PhotoStatusDone;
            openButton.Enabled = true;
            DiagramRecognized?.Invoke(this, diagram);
            return diagram;
        }
        catch (OperationCanceledException)
        {
            statusLabel.Text = Ui.PhotoStatusCancelled;
            return null;
        }
        catch (RecognitionException error)
        {
            statusLabel.Text = error.Message;
            return null;
        }
        finally
        {
            _cancellation = null;
            SetBusy(false);
        }
    }

    /// <summary>Picks a place of the uncertain list (what a click on it does); the main window then selects its element.</summary>
    public void SelectUncertain(int index) => uncertainList.SelectedIndex = index;

    /// <summary>Stops a running recognition.</summary>
    public void CancelRecognition() => _cancellation?.Cancel();

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellation?.Cancel();
            _image?.Dispose();
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void SetImage(Bitmap bitmap)
    {
        Bitmap? old = _image;
        _image = bitmap;
        pictureBox.Image = bitmap;
        old?.Dispose();
        rotateLeftButton.Enabled = rotateRightButton.Enabled = true;
    }

    private void SetBusy(bool busy)
    {
        recognizeButton.Enabled = !busy;
        chooseButton.Enabled = !busy;
        rotateLeftButton.Enabled = rotateRightButton.Enabled = !busy && _image is not null;
        cancelButton.Enabled = busy;
        if (busy)
        {
            statusLabel.Text = Ui.PhotoStatusWorking;
        }
    }

    private void ShowUncertain(RecognizedDiagram diagram)
    {
        uncertainList.Items.Clear();
        foreach (UncertainPlace place in diagram.Uncertain)
        {
            uncertainList.Items.Add(place.Text);
        }
    }

    private void chooseButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Title = Ui.PhotoChoose, Filter = Ui.PhotoFileFilter, CheckFileExists = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadImage(dialog.FileName);
        }
    }

    private void rotateLeftButton_Click(object? sender, EventArgs e) => Rotate(clockwise: false);

    private void rotateRightButton_Click(object? sender, EventArgs e) => Rotate(clockwise: true);

    private async void recognizeButton_Click(object? sender, EventArgs e) => await RecognizeAsync();

    private void cancelButton_Click(object? sender, EventArgs e) => CancelRecognition();

    private void openButton_Click(object? sender, EventArgs e)
    {
        if (_result is null)
        {
            statusLabel.Text = Ui.PhotoNothingToOpen;
            return;
        }

        DiagramRecognized?.Invoke(this, _result);
    }

    private void uncertainList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_result is not null && uncertainList.SelectedIndex is >= 0 and int index && index < _result.Uncertain.Length)
        {
            UncertainSelected?.Invoke(this, _result.Uncertain[index].ElementName);
        }
    }
}
