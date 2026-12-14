using System.Drawing.Drawing2D;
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
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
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
        rememberCheckBox.Checked = store.RememberLogin;
        Theme.Apply(this, palette);
        logInErrorLabel.ForeColor = createErrorLabel.ForeColor = palette.HlReplaced;
        Color onGradient = palette.IsDark ? palette.Text : palette.AccentText;
        titleLabel.ForeColor = noteLabel.ForeColor = onGradient;
        strengthBar.TrackColor = Color.FromArgb(70, palette.TextMuted);
        strengthLabel.ForeColor = palette.TextMuted;
        ShowStrength();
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

    /// <summary>The "Zapamiętaj login" box.</summary>
    public CheckBox RememberBox => rememberCheckBox;

    /// <summary>The "Pokaż hasło" box of the selected tab.</summary>
    public CheckBox ShowPasswordBox => LogInTabSelected ? logInShowCheckBox : createShowCheckBox;

    /// <summary>How strong the new password looks (the bar of the "Załóż konto" tab).</summary>
    public PasswordStrengthLevel Strength => PasswordStrength.Evaluate(createPasswordTextBox.Text);

    /// <summary>The fill of the strength bar, 0 to 1.</summary>
    public double StrengthFraction => strengthBar.Value;

    /// <summary>The text under the strength bar (empty while no password is typed).</summary>
    public string StrengthText => strengthLabel.Text;

    /// <summary>The message under the fields of the selected tab (empty when there is none).</summary>
    public string ErrorText => (LogInTabSelected ? logInErrorLabel : createErrorLabel).Text;

    /// <summary>The button of the selected tab.</summary>
    public Button SubmitButton => LogInTabSelected ? logInButton : createButton;

    /// <summary>Logs in with the fields of the first tab; true and the window closes on success.</summary>
    public bool TryLogIn()
    {
        AccountResult result = _store.LogIn(logInLoginTextBox.Text, logInPasswordTextBox.Text, rememberCheckBox.Checked);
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

        AccountResult result = _store.Create(createLoginTextBox.Text, createPasswordTextBox.Text, rememberCheckBox.Checked);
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

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        ThemeLook look = ThemeLook.For(_palette);
        using var brush = new LinearGradientBrush(ClientRectangle, look.GradientFrom, look.GradientTo, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color glyph = _palette.IsDark ? _palette.Text : _palette.AccentText;
        int side = LogicalToDeviceUnits(64);
        BrandMark.Draw(e.Graphics, new RectangleF((ClientSize.Width - side) / 2F, LogicalToDeviceUnits(22), side, side), BrandStyle.Mono, glyph);
    }

    // The bar and the word under the new password.
    private void ShowStrength()
    {
        PasswordStrengthLevel level = Strength;
        strengthBar.Value = PasswordStrength.Fraction(level);
        strengthBar.FillColor = level switch
        {
            PasswordStrengthLevel.Weak => _palette.ErrorText,
            PasswordStrengthLevel.Fair => _palette.HlAffected,
            PasswordStrengthLevel.Good => _palette.Accent,
            _ => _palette.HlNew,
        };
        strengthLabel.Text = level == PasswordStrengthLevel.Empty ? string.Empty : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.AccountStrengthFormat, PasswordStrength.Label(level));
    }

    private void createPasswordTextBox_TextChanged(object? sender, EventArgs e) => ShowStrength();

    // Both "Pokaż hasło" boxes act together: they show or hide all the password fields.
    private void showCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        bool show = ((CheckBox)sender!).Checked;
        logInShowCheckBox.Checked = createShowCheckBox.Checked = show;
        logInPasswordTextBox.UseSystemPasswordChar = createPasswordTextBox.UseSystemPasswordChar = createRepeatTextBox.UseSystemPasswordChar = !show;
    }

    private void logInButton_Click(object? sender, EventArgs e) => TryLogIn();

    private void createButton_Click(object? sender, EventArgs e) => TryCreate();

    // Enter submits the tab that is open.
    private void tabControl_SelectedIndexChanged(object? sender, EventArgs e)
    {
        AcceptButton = LogInTabSelected ? logInButton : createButton;
        Theme.Apply(this, _palette);
    }
}
