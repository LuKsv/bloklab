using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Accounts;

/// <summary>
/// The first window of the app (D15): log in or create an account. Built in the Visual Studio form designer
/// (<c>LoginForm.Designer.cs</c>); this file holds the behaviour. Errors appear under the fields in Polish.
/// </summary>
public partial class LoginForm : Form
{
    private readonly AccountStore _store;
    private readonly ThemePalette _palette;

    /// <summary>A window for the accounts of this computer (also what the designer creates).</summary>
    public LoginForm()
        : this(AccountStore.ForCurrentUser(), Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A window for the accounts in <paramref name="store"/>, in <paramref name="palette"/>.</summary>
    public LoginForm(AccountStore store, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(palette);
        InitializeComponent();
        _store = store;
        _palette = palette;
        Icon = AppIcon.Load();

        // The last login is offered again; the cursor then waits in the password field.
        string? last = store.LastLogin;
        if (last is not null)
        {
            logInLoginTextBox.Text = last;
        }

        ActiveControl = last is null ? logInLoginTextBox : logInPasswordTextBox;
        AcceptButton = logInButton;
        Theme.Apply(this, palette);
        logInErrorLabel.ForeColor = createErrorLabel.ForeColor = palette.HlReplaced;
        ShowError(logInErrorLabel, null);
        ShowError(createErrorLabel, null);
    }

    /// <summary>The login of the account the user logged in with (or created), or null until then.</summary>
    public string? LoggedInLogin { get; private set; }

    /// <summary>The "Zaloguj" tab is selected (false: "Załóż konto").</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool LogInTabSelected
    {
        get => tabControl.SelectedTab == logInPage;
        set => tabControl.SelectedTab = value ? logInPage : createPage;
    }

    /// <summary>The login field of the selected tab.</summary>
    public TextBox LoginBox => LogInTabSelected ? logInLoginTextBox : createLoginTextBox;

    /// <summary>The password field of the selected tab.</summary>
    public TextBox PasswordBox => LogInTabSelected ? logInPasswordTextBox : createPasswordTextBox;

    /// <summary>The repeated-password field (on the "Załóż konto" tab).</summary>
    public TextBox RepeatBox => createRepeatTextBox;

    /// <summary>The message under the fields of the selected tab (empty when there is none).</summary>
    public string ErrorText => (LogInTabSelected ? logInErrorLabel : createErrorLabel).Text;

    /// <summary>The button of the selected tab.</summary>
    public Button SubmitButton => LogInTabSelected ? logInButton : createButton;

    /// <summary>Logs in with the fields of the first tab; true and the window closes on success.</summary>
    public bool TryLogIn()
    {
        AccountResult result = _store.LogIn(logInLoginTextBox.Text, logInPasswordTextBox.Text);
        return Finish(result, logInErrorLabel, logInPasswordTextBox);
    }

    /// <summary>Creates the account from the fields of the second tab and logs in; true and the window closes on success.</summary>
    public bool TryCreate()
    {
        if (createPasswordTextBox.Text != createRepeatTextBox.Text)
        {
            ShowError(createErrorLabel, Ui.AccountRepeatDifferent);
            createRepeatTextBox.Focus();
            return false;
        }

        AccountResult result = _store.Create(createLoginTextBox.Text, createPasswordTextBox.Text);
        return Finish(result, createErrorLabel, createLoginTextBox);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, _palette);
    }

    private bool Finish(AccountResult result, Label errorLabel, TextBox focusOnError)
    {
        if (!result.Succeeded)
        {
            ShowError(errorLabel, result.Error);
            focusOnError.Focus();
            return false;
        }

        LoggedInLogin = result.Login;
        DialogResult = DialogResult.OK;
        Close();
        return true;
    }

    private static void ShowError(Label label, string? message)
    {
        label.Text = message ?? string.Empty;
        label.AccessibleName = message;
    }

    private void logInButton_Click(object? sender, EventArgs e) => TryLogIn();

    private void createButton_Click(object? sender, EventArgs e) => TryCreate();

    // Enter submits the tab that is open.
    private void tabControl_SelectedIndexChanged(object? sender, EventArgs e) =>
        AcceptButton = LogInTabSelected ? logInButton : createButton;
}
