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
    private Bitmap? _original;   // as loaded (and turned)
    private Bitmap? _straight;   // _original levelled, when "Wyprostuj" is on
    private Bitmap? _processed;  // BaseImage with the lighting and contrast improved, when "Popraw" is on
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

        rotateLeftButton.Font = rotateRightButton.Font = new Font(Theme.UiFontFamily, 11F);
        AllowDrop = DropSupport.Available;
        pictureBox.AllowDrop = DropSupport.Available;
        foreach (Control target in new Control[] { this, pictureBox })
        {
            target.DragEnter += (_, e) => e.Effect = PhotoDrop.FirstFile(e.Data) is null ? DragDropEffects.None : DragDropEffects.Copy;
            target.DragDrop += (_, e) => Drop(e.Data);
        }

        consentCheckBox.CheckedChanged += (_, _) => UpdateRecognize();
        keyTextBox.TextChanged += (_, _) => UpdateRecognize();
        UpdateRecognize();
        Palette = palette;
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>Raised when a diagram was recognised (and again by „Otwórz w edytorze”).</summary>
    public event EventHandler<RecognizedDiagram>? DiagramRecognized;

    /// <summary>Raised when the user picks a place from the uncertain list; the argument is the element name or null.</summary>
    public event EventHandler<string?>? UncertainSelected;

    /// <summary>Raised when the user confirms an uncertain place; the argument is the element name (null when the place has none).</summary>
    public event EventHandler<string?>? UncertainConfirmed;

    private readonly HashSet<int> _confirmed = [];

    /// <summary>The recognised diagram of the last run, or null.</summary>
    [Browsable(false)]
    public RecognizedDiagram? Result => _result;

    /// <summary>The photo as shown (after turning), or null before one was loaded.</summary>
    [Browsable(false)]
    public Bitmap? Image => _straight ?? _original;

    // The picture the crop refers to.
    private Bitmap? BaseImage => _straight ?? _original;

    /// <summary>A copy of the picture the last recognition was made from (cropped as sent), or null.</summary>
    [Browsable(false)]
    public Bitmap? SentPicture => _sent is null ? null : new Bitmap(_sent);

    private Bitmap? _sent;

    /// <summary>The picture that is sent (before cropping): the photo with the chosen improvements; null before one was loaded.</summary>
    [Browsable(false)]
    public Bitmap? Prepared => _processed ?? BaseImage;

    /// <summary>Improve the contrast and even out the lighting before sending.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ImproveQuality
    {
        get => improveCheckBox.Checked;
        set => improveCheckBox.Checked = value;
    }

    /// <summary>Level a tilted page before sending.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool StraightenPhoto
    {
        get => straightenCheckBox.Checked;
        set => straightenCheckBox.Checked = value;
    }

    /// <summary>Show the picture as it will be sent instead of the photo.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowPreview
    {
        get => previewCheckBox.Checked;
        set => previewCheckBox.Checked = value;
    }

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

    /// <summary>Loads the first file of what was dropped on the window or on the picture; false when it held no file.</summary>
    public bool Drop(IDataObject? data)
    {
        if (PhotoDrop.FirstFile(data) is not string dropped)
        {
            return false;
        }

        LoadImage(dropped);
        return true;
    }

    /// <summary>The picture area (it shows the hint while there is no photo).</summary>
    [Browsable(false)]
    public CropBox PictureArea => pictureBox;

    /// <summary>The „Zatwierdź zaznaczone” button.</summary>
    [Browsable(false)]
    public Button ConfirmButton => confirmButton;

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
        if (_original is null)
        {
            return;
        }

        SetImage(PhotoImage.Rotate(_original, clockwise));
    }

    /// <summary>
    /// Recognises the diagram (what „Rozpoznaj schemat” does): checks the photo, the consent and the key, sends the picture and shows the result.
    /// Returns null (with the reason in <see cref="Status"/>) when nothing was recognised.
    /// </summary>
    public async Task<RecognizedDiagram?> RecognizeAsync()
    {
        if (BaseImage is null)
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
        Bitmap part = PhotoImage.Crop(Prepared!, pictureBox.Selection);
        _sent?.Dispose();
        _sent = part;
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
            _sent?.Dispose();
            _original?.Dispose();
            _straight?.Dispose();
            _processed?.Dispose();
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void SetImage(Bitmap bitmap)
    {
        Bitmap? old = _original;
        _original = bitmap;
        old?.Dispose();
        rotateLeftButton.Enabled = rotateRightButton.Enabled = true;
        Rebuild(keepCrop: false);
        UpdateRecognize();
    }

    // Makes the straightened and improved pictures from the original according to the three boxes and shows the right one.
    private void Rebuild(bool keepCrop)
    {
        if (_original is null)
        {
            return;
        }

        Rectangle? crop = keepCrop ? pictureBox.Selection : null;
        _straight?.Dispose();
        _processed?.Dispose();
        _straight = straightenCheckBox.Checked ? PhotoEnhance.Straighten(_original) : null;
        _processed = improveCheckBox.Checked ? PhotoEnhance.Improve(BaseImage!) : null;
        pictureBox.Image = previewCheckBox.Checked ? Prepared : BaseImage;
        pictureBox.Selection = crop;
    }

    private void optionChanged(object? sender, EventArgs e) => Rebuild(keepCrop: sender == improveCheckBox || sender == previewCheckBox);

    // „Rozpoznaj schemat” works only with a photo, the consent and a key (and not while it already runs).
    private void UpdateRecognize() =>
        recognizeButton.Enabled = _cancellation is null && BaseImage is not null && ConsentGiven && !string.IsNullOrWhiteSpace(ApiKey);

    private void SetBusy(bool busy)
    {
        recognizeButton.Enabled = !busy && BaseImage is not null && ConsentGiven && !string.IsNullOrWhiteSpace(ApiKey);
        chooseButton.Enabled = !busy;
        rotateLeftButton.Enabled = rotateRightButton.Enabled = !busy && _original is not null;
        cancelButton.Enabled = busy;
        if (busy)
        {
            statusLabel.Text = Ui.PhotoStatusWorking;
        }
    }

    private void ShowUncertain(RecognizedDiagram diagram)
    {
        uncertainList.Items.Clear();
        _confirmed.Clear();
        confirmButton.Enabled = false;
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

    /// <summary>Confirms the place chosen in the list (what „Zatwierdź zaznaczone” does): it gets a tick and the main window drops its mark.</summary>
    public bool ConfirmSelected()
    {
        if (_result is null || uncertainList.SelectedIndex is not (>= 0 and int index) || index >= _result.Uncertain.Length || !_confirmed.Add(index))
        {
            return false;
        }

        uncertainList.Items[index] = Ui.PhotoConfirmedMark + _result.Uncertain[index].Text;
        confirmButton.Enabled = false;
        UncertainConfirmed?.Invoke(this, _result.Uncertain[index].ElementName);
        return true;
    }

    private void confirmButton_Click(object? sender, EventArgs e) => ConfirmSelected();

    private void uncertainList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        confirmButton.Enabled = uncertainList.SelectedIndex >= 0 && !_confirmed.Contains(uncertainList.SelectedIndex);
        if (_result is not null && uncertainList.SelectedIndex is >= 0 and int index && index < _result.Uncertain.Length)
        {
            UncertainSelected?.Invoke(this, _result.Uncertain[index].ElementName);
        }
    }
}
