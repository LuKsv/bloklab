// Biblioteka grafiki; potem przestrzeń nazw motywów.
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw kont.
namespace BlokLab.WinForms.Accounts;

/// <summary>
/// The first window of the app (D15): log in or create an account. Built in the Visual Studio form designer
/// (<c>LoginForm.Designer.cs</c>); this file holds the behaviour. Errors appear under the fields in Polish.
/// </summary>
// Okno logowania i zakładania konta; klasa częściowa, dziedziczy po Form.
public partial class LoginForm : Form
{
    // Magazyn kont.
    private readonly AccountStore _store;
    // Paleta.
    private readonly ThemePalette _palette;

    /// <summary>A window for the accounts of this computer (also what the designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public LoginForm()
        : this(AccountStore.ForCurrentUser(), Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A window for the accounts in <paramref name="store"/>, in <paramref name="palette"/>.</summary>
    // Główny konstruktor.
    public LoginForm(AccountStore store, ThemePalette palette)
    {
        // Magazyn nie może być null.
        ArgumentNullException.ThrowIfNull(store);
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Bez migotania.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Magazyn.
        _store = store;
        // Paleta.
        _palette = palette;
        // Ikona.
        Icon = AppIcon.Load();

        // The last login is offered again; the cursor then waits in the password field.
        string? last = store.LastLogin;
        // Jest ostatni login…
        if (last is not null)
        {
            // …wpisujemy.
            logInLoginTextBox.Text = last;
        }

        // Fokus.
        ActiveControl = last is null ? logInLoginTextBox : logInPasswordTextBox;
        // Enter loguje.
        AcceptButton = logInButton;
        // Pamiętanie.
        rememberCheckBox.Checked = store.RememberLogin;
        // Motyw.
        Theme.Apply(this, palette);
        // Kolor błędów.
        logInErrorLabel.ForeColor = createErrorLabel.ForeColor = palette.HlReplaced;
        // Tor paska siły.
        strengthBar.TrackColor = Color.FromArgb(70, palette.TextMuted);
        // Kolor napisu siły.
        strengthLabel.ForeColor = palette.TextMuted;
        // Siła hasła.
        ShowStrength();
        // Bez błędu logowania.
        ShowError(logInErrorLabel, null);
        // Bez błędu zakładania.
        ShowError(createErrorLabel, null);
    }

    /// <summary>The login of the account the user logged in with (or created), or null until then.</summary>
    // Zalogowany login.
    public string? LoggedInLogin { get; private set; }

    /// <summary>The "Zaloguj" tab is selected (false: "Załóż konto").</summary>
    // Atrybut: projektant tego nie zapisuje (czy zakładka logowania).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool LogInTabSelected
    {
        // Odczyt.
        get => tabControl.SelectedTab == logInPage;
        // Zapis.
        set => tabControl.SelectedTab = value ? logInPage : createPage;
    }

    /// <summary>The login field of the selected tab.</summary>
    // Pole loginu.
    public TextBox LoginBox => LogInTabSelected ? logInLoginTextBox : createLoginTextBox;

    /// <summary>The password field of the selected tab.</summary>
    // Pole hasła.
    public TextBox PasswordBox => LogInTabSelected ? logInPasswordTextBox : createPasswordTextBox;

    /// <summary>The repeated-password field (on the "Załóż konto" tab).</summary>
    // Pole powtórzenia.
    public TextBox RepeatBox => createRepeatTextBox;

    /// <summary>The "Zapamiętaj login" box.</summary>
    // Pamiętaj login.
    public CheckBox RememberBox => rememberCheckBox;

    /// <summary>The "Pokaż hasło" box of the selected tab.</summary>
    // Pokaż hasło.
    public CheckBox ShowPasswordBox => LogInTabSelected ? logInShowCheckBox : createShowCheckBox;

    /// <summary>How strong the new password looks (the bar of the "Załóż konto" tab).</summary>
    // Siła hasła.
    public PasswordStrengthLevel Strength => PasswordStrength.Evaluate(createPasswordTextBox.Text);

    /// <summary>The fill of the strength bar, 0 to 1.</summary>
    // Długość paska siły.
    public double StrengthFraction => strengthBar.Value;

    /// <summary>The text under the strength bar (empty while no password is typed).</summary>
    // Napis siły.
    public string StrengthText => strengthLabel.Text;

    /// <summary>The message under the fields of the selected tab (empty when there is none).</summary>
    // Komunikat błędu.
    public string ErrorText => (LogInTabSelected ? logInErrorLabel : createErrorLabel).Text;

    /// <summary>The button of the selected tab.</summary>
    // Przycisk zatwierdzenia.
    public Button SubmitButton => LogInTabSelected ? logInButton : createButton;

    /// <summary>Logs in with the fields of the first tab; true and the window closes on success.</summary>
    // Próbuje zalogować.
    public bool TryLogIn()
    {
        // Logowanie.
        AccountResult result = _store.LogIn(logInLoginTextBox.Text, logInPasswordTextBox.Text, rememberCheckBox.Checked);
        // Koniec.
        return Finish(result, logInErrorLabel, logInPasswordTextBox);
    }

    /// <summary>Creates the account from the fields of the second tab and logs in; true and the window closes on success.</summary>
    // Próbuje założyć konto.
    public bool TryCreate()
    {
        // Różne hasła…
        if (createPasswordTextBox.Text != createRepeatTextBox.Text)
        {
            // …komunikat…
            ShowError(createErrorLabel, Ui.AccountRepeatDifferent);
            // …fokus…
            createRepeatTextBox.Focus();
            // …porażka.
            return false;
        }

        // Zakładanie.
        AccountResult result = _store.Create(createLoginTextBox.Text, createPasswordTextBox.Text, rememberCheckBox.Checked);
        // Koniec.
        return Finish(result, createErrorLabel, createLoginTextBox);
    }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw.
        Theme.Apply(this, _palette);
    }

    // Kończy: błąd albo zamknięcie okna.
    private bool Finish(AccountResult result, Label errorLabel, TextBox focusOnError)
    {
        // Błąd…
        if (!result.Succeeded)
        {
            // …komunikat…
            ShowError(errorLabel, result.Error);
            // …fokus…
            focusOnError.Focus();
            // …porażka.
            return false;
        }

        // Login.
        LoggedInLogin = result.Login;
        // Wynik okna.
        DialogResult = DialogResult.OK;
        // Zamykamy.
        Close();
        // Sukces.
        return true;
    }

    // Pokazuje komunikat.
    private static void ShowError(Label label, string? message)
    {
        // Tekst.
        label.Text = message ?? string.Empty;
        // Nazwa dla czytników ekranu.
        label.AccessibleName = message;
    }

    // Tło.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Wygląd.
        ThemeLook look = ThemeLook.For(_palette);
        // Pędzel.
        using var brush = new SolidBrush(look.Backdrop);
        // Wypełniamy.
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    // The bar and the word under the new password.
    private void ShowStrength()
    {
        // Siła.
        PasswordStrengthLevel level = Strength;
        // Długość paska.
        strengthBar.Value = PasswordStrength.Fraction(level);
        // Kolor według siły.
        strengthBar.FillColor = level switch
        {
            // Słabe.
            PasswordStrengthLevel.Weak => _palette.ErrorText,
            // Średnie.
            PasswordStrengthLevel.Fair => _palette.HlAffected,
            // Dobre.
            PasswordStrengthLevel.Good => _palette.Accent,
            // Silne.
            _ => _palette.HlNew,
        };
        // Napis.
        strengthLabel.Text = level == PasswordStrengthLevel.Empty ? string.Empty : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.AccountStrengthFormat, PasswordStrength.Label(level));
    }

    // Zmiana hasła: siła.
    private void createPasswordTextBox_TextChanged(object? sender, EventArgs e) => ShowStrength();

    // Both "Pokaż hasło" boxes act together: they show or hide all the password fields.
    private void showCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        // Stan.
        bool show = ((CheckBox)sender!).Checked;
        // Oba pola razem.
        logInShowCheckBox.Checked = createShowCheckBox.Checked = show;
        // Wszystkie pola haseł.
        logInPasswordTextBox.UseSystemPasswordChar = createPasswordTextBox.UseSystemPasswordChar = createRepeatTextBox.UseSystemPasswordChar = !show;
    }

    // Klik „Zaloguj”.
    private void logInButton_Click(object? sender, EventArgs e) => TryLogIn();

    // Klik „Załóż konto”.
    private void createButton_Click(object? sender, EventArgs e) => TryCreate();

    // Enter submits the tab that is open.
    private void tabControl_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Przycisk Enter.
        AcceptButton = LogInTabSelected ? logInButton : createButton;
        // Motyw.
        Theme.Apply(this, _palette);
    }
}
