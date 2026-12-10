using BlokLab.WinForms.Accounts;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Accounts;

public sealed class LoginFormTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-login-" + Guid.NewGuid().ToString("N"));

    private AccountStore Store => new(Path.Combine(_directory, "accounts.json"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void CreatingAnAccount_LogsIn_AndClosesTheWindow()
    {
        using LoginForm form = new(Store, Theme.Light);
        form.Show();
        form.LogInTabSelected = false;
        form.LoginBox.Text = "Ola_12";
        form.PasswordBox.Text = "tajne-haslo";
        form.RepeatBox.Text = "tajne-haslo";

        form.SubmitButton.PerformClick();

        Assert.Equal("Ola_12", form.LoggedInLogin);
        Assert.Equal(DialogResult.OK, form.DialogResult);
        Assert.True(Store.LogIn("Ola_12", "tajne-haslo").Succeeded);
    }

    [Fact]
    public void RepeatedPasswordThatDiffers_ShowsAMessage_AndCreatesNothing()
    {
        using LoginForm form = new(Store, Theme.Light);
        form.LogInTabSelected = false;
        form.LoginBox.Text = "Ola_12";
        form.PasswordBox.Text = "tajne-haslo";
        form.RepeatBox.Text = "inne-haslo";

        Assert.False(form.TryCreate());

        Assert.Equal(Ui.AccountRepeatDifferent, form.ErrorText);
        Assert.Empty(Store.Logins);
        Assert.Null(form.LoggedInLogin);
    }

    [Fact]
    public void LoggingIn_WithTheRightPassword_Succeeds_AndWithAWrongOne_ShowsAMessage()
    {
        Store.Create("Ola_12", "tajne-haslo");
        using LoginForm form = new(Store, Theme.Dark);

        form.LoginBox.Text = "Ola_12";
        form.PasswordBox.Text = "zle-haslo";
        Assert.False(form.TryLogIn());
        Assert.NotEmpty(form.ErrorText);
        Assert.Null(form.LoggedInLogin);

        form.PasswordBox.Text = "tajne-haslo";
        Assert.True(form.TryLogIn());
        Assert.Equal("Ola_12", form.LoggedInLogin);
    }

    [Fact]
    public void TheLastLogin_IsPrefilled()
    {
        Store.Create("Ola_12", "tajne-haslo");

        using LoginForm form = new(Store, Theme.Light);

        Assert.Equal("Ola_12", form.LoginBox.Text);
    }

    [Fact]
    public void Tabs_AndButtons_UseTheSharedTexts()
    {
        using LoginForm form = new(Store, Theme.Light);

        Assert.Equal(Ui.AccountLoginWindowTitle, form.Text);
        Assert.Equal(Ui.AccountLogInButton, form.SubmitButton.Text);
        form.LogInTabSelected = false;
        Assert.Equal(Ui.AccountCreateButton, form.SubmitButton.Text);
    }
}
