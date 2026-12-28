// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.Engine.Photo;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>
/// The „Wczytaj ze zdjęcia” window: choose a JPG or PNG, turn it, agree to sending it, give the API key and recognise the diagram.
/// The recognised diagram is handed to the main window (<see cref="DiagramRecognized"/>) to be edited like any other; this window
/// stays open next to it with the photo and the list of places the model was unsure about.
/// </summary>
// Okno zdjęcia zadania (rozpoznawanie schematu przez AI); klasa częściowa, dziedziczy po Form.
public sealed partial class PhotoForm : Form
{
    // Magazyn ustawień (albo brak).
    private readonly PhotoSettingsStore? _store;
    // Fabryka rozpoznawania (dla klucza).
    private readonly Func<string, IDiagramRecognizer> _recognizerFactory;
    private Bitmap? _original;   // as loaded (and turned)
    private Bitmap? _straight;   // _original levelled, when "Wyprostuj" is on
    private Bitmap? _processed;  // BaseImage with the lighting and contrast improved, when "Popraw" is on
    // Przerwanie rozpoznawania.
    private CancellationTokenSource? _cancellation;
    // Sposób odczytu zdjęcia (schemat albo obwód).
    private readonly PhotoReading _reading;
    // Wynik rozpoznania.
    private RecognizedScript? _result;

    /// <summary>
    /// A window in <paramref name="palette"/>; <paramref name="store"/> remembers the consent and the key, <paramref name="recognizerFactory"/>
    /// makes the recognizer for a key (the real one when null), <paramref name="reading"/> says what the photo shows (a block diagram when null).
    /// </summary>
    // Konstruktor.
    public PhotoForm(ThemePalette palette, PhotoSettingsStore? store = null, Func<string, IDiagramRecognizer>? recognizerFactory = null, PhotoReading? reading = null)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Magazyn.
        _store = store;
        // Fabryka (domyślnie przez sieć).
        _recognizerFactory = recognizerFactory ?? (key => new AnthropicRecognizer(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }, key));
        // Sposób odczytu (domyślnie schemat blokowy).
        _reading = reading ?? DiagramPhotoReading.Instance;
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Zdjęcie obwodu…
        if (_reading is CircuitPhotoReading)
        {
            // …tytuł okna…
            Text = Ui.ElectricalPhotoTitle;
            // …nagłówek…
            headingLabel.Text = Ui.ElectricalPhotoTitle;
            // …przycisk rozpoznania.
            recognizeButton.Text = Ui.ElectricalPhotoRecognize;
        }
        // Zdjęcie kartki z zadaniami (LDZ-025)…
        else if (_reading is TaskPhotoReading)
        {
            // …tytuł okna…
            Text = Ui.LaplacePhotoTitle;
            // …nagłówek…
            headingLabel.Text = Ui.LaplacePhotoTitle;
            // …przycisk rozpoznania.
            recognizeButton.Text = Ui.LaplacePhotoRecognize;
        }
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka nagłówka.
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        // Jest magazyn…
        if (store is not null)
        {
            // …wczytujemy…
            PhotoSettings saved = store.Load();
            // …zgoda…
            consentCheckBox.Checked = saved.ConsentGiven;
            // …klucz.
            keyTextBox.Text = saved.ApiKey ?? string.Empty;
        }

        // Czcionka przycisków obrotu.
        rotateLeftButton.Font = rotateRightButton.Font = new Font(Theme.UiFontFamily, 11F);
        // Upuszczanie na okno.
        AllowDrop = DropSupport.Available;
        // Upuszczanie na zdjęcie.
        pictureBox.AllowDrop = DropSupport.Available;
        // Dla okna i zdjęcia…
        foreach (Control target in new Control[] { this, pictureBox })
        {
            // …wejście: czy to plik…
            target.DragEnter += (_, e) => e.Effect = PhotoDrop.FirstFile(e.Data) is null ? DragDropEffects.None : DragDropEffects.Copy;
            // …upuszczenie wczytuje.
            target.DragDrop += (_, e) => Drop(e.Data);
        }

        // Zmiana zgody: stan przycisku.
        consentCheckBox.CheckedChanged += (_, _) => UpdateRecognize();
        // Zmiana klucza: stan przycisku.
        keyTextBox.TextChanged += (_, _) => UpdateRecognize();
        // Stan przycisku.
        UpdateRecognize();
        // Paleta.
        Palette = palette;
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>Raised when a diagram was recognised (and again by „Otwórz w edytorze”).</summary>
    // Zdarzenie: rozpoznano schemat.
    public event EventHandler<RecognizedDiagram>? DiagramRecognized;

    /// <summary>Raised when the photo was read, whatever it shows (a diagram or a circuit), and again by „Otwórz w edytorze”.</summary>
    // Zdarzenie: odczytano zdjęcie (schemat albo obwód).
    public event EventHandler<RecognizedScript>? ScriptRecognized;

    /// <summary>Raised when the user picks a place from the uncertain list; the argument is the element name or null.</summary>
    // Zdarzenie: wybrano niepewne miejsce.
    public event EventHandler<string?>? UncertainSelected;

    /// <summary>Raised when the user confirms an uncertain place; the argument is the element name (null when the place has none).</summary>
    // Zdarzenie: potwierdzono niepewne miejsce.
    public event EventHandler<string?>? UncertainConfirmed;

    // Potwierdzone miejsca.
    private readonly HashSet<int> _confirmed = [];

    /// <summary>The recognised diagram of the last run, or null.</summary>
    // Atrybut: projektant tego nie pokazuje (wynik).
    [Browsable(false)]
    public RecognizedDiagram? Result => _result as RecognizedDiagram;

    /// <summary>What the last run read (a diagram or a circuit), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (wynik dowolnego rodzaju).
    [Browsable(false)]
    public RecognizedScript? Recognized => _result;

    /// <summary>The photo as shown (after turning), or null before one was loaded.</summary>
    // Atrybut: projektant tego nie pokazuje (zdjęcie).
    [Browsable(false)]
    public Bitmap? Image => _straight ?? _original;

    // The picture the crop refers to.
    private Bitmap? BaseImage => _straight ?? _original;

    /// <summary>A copy of the picture the last recognition was made from (cropped as sent), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (wysłany obraz, kopia).
    [Browsable(false)]
    public Bitmap? SentPicture => _sent is null ? null : new Bitmap(_sent);

    // Wysłany obraz.
    private Bitmap? _sent;

    /// <summary>The picture that is sent (before cropping): the photo with the chosen improvements; null before one was loaded.</summary>
    // Atrybut: projektant tego nie pokazuje (przygotowany obraz).
    [Browsable(false)]
    public Bitmap? Prepared => _processed ?? BaseImage;

    /// <summary>Improve the contrast and even out the lighting before sending.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (popraw jakość).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ImproveQuality
    {
        // Odczyt.
        get => improveCheckBox.Checked;
        // Zapis.
        set => improveCheckBox.Checked = value;
    }

    /// <summary>Level a tilted page before sending.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (wyprostuj).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool StraightenPhoto
    {
        // Odczyt.
        get => straightenCheckBox.Checked;
        // Zapis.
        set => straightenCheckBox.Checked = value;
    }

    /// <summary>Show the picture as it will be sent instead of the photo.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (podgląd).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowPreview
    {
        // Odczyt.
        get => previewCheckBox.Checked;
        // Zapis.
        set => previewCheckBox.Checked = value;
    }

    /// <summary>The line with the state or the message.</summary>
    // Atrybut: projektant tego nie pokazuje (stan).
    [Browsable(false)]
    public string Status => statusLabel.Text;

    /// <summary>The consent box.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (zgoda).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ConsentGiven
    {
        // Odczyt.
        get => consentCheckBox.Checked;
        // Zapis.
        set => consentCheckBox.Checked = value;
    }

    /// <summary>The key in the box.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (klucz).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ApiKey
    {
        // Odczyt.
        get => keyTextBox.Text;
        // Zapis.
        set => keyTextBox.Text = value;
    }

    /// <summary>The texts of the uncertain list.</summary>
    // Atrybut: projektant tego nie pokazuje (niepewne miejsca).
    [Browsable(false)]
    public IReadOnlyList<string> UncertainTexts => [.. uncertainList.Items.Cast<object>().Select(item => item.ToString() ?? string.Empty)];

    /// <summary>The „Rozpoznaj schemat” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Rozpoznaj”).
    [Browsable(false)]
    public Button RecognizeButton => recognizeButton;

    /// <summary>The „Anuluj” button (enabled while recognising).</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Przerwij”).
    [Browsable(false)]
    public Button StopButton => cancelButton;

    /// <summary>The „Otwórz w edytorze” button (enabled when there is a result).</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Otwórz”).
    [Browsable(false)]
    public Button OpenButton => openButton;

    /// <summary>The rectangle (in picture pixels) that is sent, or null when the whole photo is.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (przycięcie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rectangle? CropRectangle
    {
        // Odczyt.
        get => pictureBox.Selection;
        // Zapis.
        set => pictureBox.Selection = value;
    }

    /// <summary>Loads the first file of what was dropped on the window or on the picture; false when it held no file.</summary>
    // Upuszczenie pliku; zwraca, czy był plik.
    public bool Drop(IDataObject? data)
    {
        // Brak pliku…
        if (PhotoDrop.FirstFile(data) is not string dropped)
        {
            // …fałsz.
            return false;
        }

        // Wczytujemy.
        LoadImage(dropped);
        // Sukces.
        return true;
    }

    /// <summary>The picture area (it shows the hint while there is no photo).</summary>
    // Atrybut: projektant tego nie pokazuje (obszar zdjęcia).
    [Browsable(false)]
    public CropBox PictureArea => pictureBox;

    /// <summary>The „Zatwierdź zaznaczone” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Potwierdź”).
    [Browsable(false)]
    public Button ConfirmButton => confirmButton;

    /// <summary>Loads a JPG or PNG file into the preview; a Polish message when it cannot be read, otherwise null.</summary>
    // Wczytuje zdjęcie z pliku; zwraca komunikat błędu albo null.
    public string? LoadImage(string path)
    {
        // Wczytujemy.
        Bitmap? bitmap = PhotoImage.Load(path, out string? error);
        // Błąd…
        if (bitmap is null)
        {
            // …komunikat…
            statusLabel.Text = error!;
            // …zwracamy.
            return error;
        }

        // Zdjęcie.
        SetImage(bitmap);
        // Nazwa pliku.
        pathLabel.Text = Path.GetFileName(path);
        // Stan.
        statusLabel.Text = Ui.PhotoStatusLoaded;
        // Bez błędu.
        return null;
    }

    /// <summary>Takes a picture that is already in memory (a screenshot from the clipboard); the window owns it afterwards.</summary>
    // Wczytuje obraz (np. ze schowka).
    public void LoadBitmap(Bitmap bitmap)
    {
        // Obraz nie może być null.
        ArgumentNullException.ThrowIfNull(bitmap);
        // Zdjęcie.
        SetImage(bitmap);
        // Źródło.
        pathLabel.Text = Ui.PhotoFromClipboard;
        // Stan.
        statusLabel.Text = Ui.PhotoStatusLoaded;
    }

    /// <summary>Turns the photo by 90 degrees.</summary>
    // Obraca zdjęcie.
    public void Rotate(bool clockwise)
    {
        // Brak zdjęcia…
        if (_original is null)
        {
            // …koniec.
            return;
        }

        // Obrócone.
        SetImage(PhotoImage.Rotate(_original, clockwise));
    }

    /// <summary>
    /// Recognises the diagram (what „Rozpoznaj schemat” does): checks the photo, the consent and the key, sends the picture and shows the result.
    /// Returns null (with the reason in <see cref="Status"/>) when nothing was recognised.
    /// </summary>
    // Rozpoznaje schemat (asynchronicznie); dla obwodu wynik jest w Recognized.
    public async Task<RecognizedDiagram?> RecognizeAsync() => await ReadAsync() as RecognizedDiagram;

    /// <summary>Reads the photo like <see cref="RecognizeAsync"/>, whatever it shows; null (with the reason in <see cref="Status"/>) when nothing was read.</summary>
    // Odczytuje zdjęcie (asynchronicznie).
    public async Task<RecognizedScript?> ReadAsync()
    {
        // Brak zdjęcia…
        if (BaseImage is null)
        {
            // …komunikat…
            statusLabel.Text = Ui.PhotoNeedImage;
            // …null.
            return null;
        }

        // Brak zgody…
        if (!ConsentGiven)
        {
            // …komunikat…
            statusLabel.Text = Ui.PhotoNeedConsent;
            // …null.
            return null;
        }

        // Brak klucza…
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            // …komunikat…
            statusLabel.Text = Ui.PhotoNeedKey;
            // …null.
            return null;
        }

        // Zapis ustawień.
        _store?.Save(new PhotoSettings(true, ApiKey));
        // Przycięty obraz.
        Bitmap part = PhotoImage.Crop(Prepared!, pictureBox.Selection);
        // Stary wysłany.
        _sent?.Dispose();
        // Zapamiętujemy.
        _sent = part;
        // JPEG.
        byte[] jpeg = PhotoImage.ToJpeg(part);
        // Przerwanie.
        using var cancellation = new CancellationTokenSource();
        // Zapamiętujemy.
        _cancellation = cancellation;
        // Zajęte.
        SetBusy(true);
        // Próbujemy…
        try
        {
            // …rozpoznajemy…
            RecognizedScript diagram = await _reading.ReadAsync(_recognizerFactory(ApiKey), jpeg, "image/jpeg", cancellation.Token);
            // …wynik…
            _result = diagram;
            // …niepewne miejsca…
            ShowUncertain(diagram);
            // …stan…
            statusLabel.Text = diagram.WasCorrected ? Ui.PhotoStatusDoneCorrected : Ui.PhotoStatusDone;
            // …można otworzyć…
            openButton.Enabled = true;
            // …zdarzenia…
            Publish(diagram);
            // …wynik.
            return diagram;
        }
        // Przerwano…
        catch (OperationCanceledException)
        {
            // …stan…
            statusLabel.Text = Ui.PhotoStatusCancelled;
            // …null.
            return null;
        }
        // Błąd rozpoznania…
        catch (RecognitionException error)
        {
            // …komunikat…
            statusLabel.Text = error.Message;
            // …null.
            return null;
        }
        // Zawsze…
        finally
        {
            // …bez przerwania…
            _cancellation = null;
            // …wolne.
            SetBusy(false);
        }
    }

    /// <summary>Picks a place of the uncertain list (what a click on it does); the main window then selects its element.</summary>
    // Wybiera niepewne miejsce.
    public void SelectUncertain(int index) => uncertainList.SelectedIndex = index;

    /// <summary>Stops a running recognition.</summary>
    // Przerywa rozpoznawanie.
    public void CancelRecognition() => _cancellation?.Cancel();

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw.
        Theme.Apply(this, Palette);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przerywamy…
            _cancellation?.Cancel();
            // …wysłany obraz…
            _sent?.Dispose();
            // …oryginał…
            _original?.Dispose();
            // …prosty…
            _straight?.Dispose();
            // …poprawiony…
            _processed?.Dispose();
            // …ikona.
            Icon?.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // Ustawia zdjęcie.
    private void SetImage(Bitmap bitmap)
    {
        // Stare.
        Bitmap? old = _original;
        // Nowe.
        _original = bitmap;
        // Zwalniamy stare.
        old?.Dispose();
        // Obrót możliwy.
        rotateLeftButton.Enabled = rotateRightButton.Enabled = true;
        // Przebudowa bez przycięcia.
        Rebuild(keepCrop: false);
        // Stan przycisku.
        UpdateRecognize();
    }

    // Makes the straightened and improved pictures from the original according to the three boxes and shows the right one.
    private void Rebuild(bool keepCrop)
    {
        // Brak zdjęcia…
        if (_original is null)
        {
            // …koniec.
            return;
        }

        // Przycięcie (albo brak).
        Rectangle? crop = keepCrop ? pictureBox.Selection : null;
        // Stary prosty.
        _straight?.Dispose();
        // Stary poprawiony.
        _processed?.Dispose();
        // Wyprostowany.
        _straight = straightenCheckBox.Checked ? PhotoEnhance.Straighten(_original) : null;
        // Poprawiony.
        _processed = improveCheckBox.Checked ? PhotoEnhance.Improve(BaseImage!) : null;
        // Pokazany obraz.
        pictureBox.Image = previewCheckBox.Checked ? Prepared : BaseImage;
        // Przycięcie.
        pictureBox.Selection = crop;
    }

    // Zmiana opcji: przebudowa (przycięcie zostaje, gdy kąt bez zmian).
    private void optionChanged(object? sender, EventArgs e) => Rebuild(keepCrop: sender == improveCheckBox || sender == previewCheckBox);

    // „Rozpoznaj schemat” works only with a photo, the consent and a key (and not while it already runs).
    private void UpdateRecognize() =>
        recognizeButton.Enabled = _cancellation is null && BaseImage is not null && ConsentGiven && !string.IsNullOrWhiteSpace(ApiKey);

    // Zajęte albo wolne.
    private void SetBusy(bool busy)
    {
        // Przycisk „Rozpoznaj”.
        recognizeButton.Enabled = !busy && BaseImage is not null && ConsentGiven && !string.IsNullOrWhiteSpace(ApiKey);
        // Przycisk „Wybierz”.
        chooseButton.Enabled = !busy;
        // Przyciski obrotu.
        rotateLeftButton.Enabled = rotateRightButton.Enabled = !busy && _original is not null;
        // Przycisk „Przerwij”.
        cancelButton.Enabled = busy;
        // Zajęte…
        if (busy)
        {
            // …stan.
            statusLabel.Text = Ui.PhotoStatusWorking;
        }
    }

    // Pokazuje niepewne miejsca.
    private void ShowUncertain(RecognizedScript diagram)
    {
        // Czyścimy listę.
        uncertainList.Items.Clear();
        // Bez potwierdzonych.
        _confirmed.Clear();
        // Przycisk wyłączony.
        confirmButton.Enabled = false;
        // Dla każdego miejsca…
        foreach (UncertainPlace place in diagram.Uncertain)
        {
            // …dodajemy.
            uncertainList.Items.Add(place.Text);
        }
    }

    // Klik „Wybierz”.
    private void chooseButton_Click(object? sender, EventArgs e)
    {
        // Okno wyboru pliku.
        using var dialog = new OpenFileDialog { Title = Ui.PhotoChoose, Filter = Ui.PhotoFileFilter, CheckFileExists = true };
        // Wybrano…
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            // …wczytujemy.
            LoadImage(dialog.FileName);
        }
    }

    // Obrót w lewo.
    private void rotateLeftButton_Click(object? sender, EventArgs e) => Rotate(clockwise: false);

    // Obrót w prawo.
    private void rotateRightButton_Click(object? sender, EventArgs e) => Rotate(clockwise: true);

    // Klik „Rozpoznaj”.
    private async void recognizeButton_Click(object? sender, EventArgs e) => await RecognizeAsync();

    // Klik „Przerwij”.
    private void cancelButton_Click(object? sender, EventArgs e) => CancelRecognition();

    // Klik „Otwórz”.
    private void openButton_Click(object? sender, EventArgs e)
    {
        // Brak wyniku…
        if (_result is null)
        {
            // …komunikat…
            statusLabel.Text = Ui.PhotoNothingToOpen;
            // …koniec.
            return;
        }

        // Zdarzenia.
        Publish(_result);
    }

    // Zgłasza wynik: zawsze ScriptRecognized, a dla schematu także DiagramRecognized.
    private void Publish(RecognizedScript result)
    {
        // Zdarzenie ogólne.
        ScriptRecognized?.Invoke(this, result);
        // Schemat blokowy…
        if (result is RecognizedDiagram diagram)
        {
            // …zdarzenie schematu.
            DiagramRecognized?.Invoke(this, diagram);
        }
    }

    /// <summary>Confirms the place chosen in the list (what „Zatwierdź zaznaczone” does): it gets a tick and the main window drops its mark.</summary>
    // Potwierdza wybrane niepewne miejsce.
    public bool ConfirmSelected()
    {
        // Brak wyniku, wyboru albo już potwierdzone…
        if (_result is null || uncertainList.SelectedIndex is not (>= 0 and int index) || index >= _result.Uncertain.Length || !_confirmed.Add(index))
        {
            // …fałsz.
            return false;
        }

        // Znak potwierdzenia.
        uncertainList.Items[index] = Ui.PhotoConfirmedMark + _result.Uncertain[index].Text;
        // Przycisk wyłączony.
        confirmButton.Enabled = false;
        // Zdarzenie.
        UncertainConfirmed?.Invoke(this, _result.Uncertain[index].ElementName);
        // Sukces.
        return true;
    }

    // Klik „Potwierdź”.
    private void confirmButton_Click(object? sender, EventArgs e) => ConfirmSelected();

    // Zmiana wyboru na liście.
    private void uncertainList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Przycisk „Potwierdź”.
        confirmButton.Enabled = uncertainList.SelectedIndex >= 0 && !_confirmed.Contains(uncertainList.SelectedIndex);
        // Wybrano miejsce…
        if (_result is not null && uncertainList.SelectedIndex is >= 0 and int index && index < _result.Uncertain.Length)
        {
            // …zdarzenie.
            UncertainSelected?.Invoke(this, _result.Uncertain[index].ElementName);
        }
    }
}
