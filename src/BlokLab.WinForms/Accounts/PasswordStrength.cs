// Przestrzeń nazw kont.
namespace BlokLab.WinForms.Accounts;

/// <summary>How strong a password looks (shown as a bar under the field when an account is created).</summary>
// Wyliczenie: siła hasła.
public enum PasswordStrengthLevel
{
    /// <summary>Nothing typed yet.</summary>
    // Puste.
    Empty,

    /// <summary>Too short or too simple.</summary>
    // Słabe.
    Weak,

    /// <summary>Acceptable, but easy to improve.</summary>
    // Średnie.
    Fair,

    /// <summary>Good.</summary>
    // Dobre.
    Good,

    /// <summary>Long and mixed.</summary>
    // Silne.
    Strong,
}

/// <summary>A rough, local judgement of a password: length, kinds of characters, repeats and runs. Nothing leaves the computer.</summary>
// Ocena siły hasła (klasa statyczna).
public static class PasswordStrength
{
    /// <summary>The level of <paramref name="password"/>.</summary>
    // Ocenia hasło.
    public static PasswordStrengthLevel Evaluate(string password)
    {
        // Hasło nie może być null.
        ArgumentNullException.ThrowIfNull(password);
        // Puste…
        if (password.Length == 0)
        {
            // …puste.
            return PasswordStrengthLevel.Empty;
        }

        // Za krótkie…
        if (password.Length < AccountStore.MinimumPasswordLength)
        {
            // …słabe.
            return PasswordStrengthLevel.Weak;
        }

        // Rodzaje znaków.
        int kinds = (password.Any(char.IsLower) ? 1 : 0)
            + (password.Any(char.IsUpper) ? 1 : 0)
            + (password.Any(char.IsDigit) ? 1 : 0)
            + (password.Any(character => !char.IsLetterOrDigit(character)) ? 1 : 0);
        // Punkty.
        int points = kinds + (password.Length >= 8 ? 1 : 0) + (password.Length >= 12 ? 1 : 0);
        // Mało różnych znaków albo ciąg…
        if (password.Distinct().Count() <= 2 || IsRun(password))
        {
            // …najwyżej 2.
            points = Math.Min(points, 2);
        }

        // Siła według punktów.
        return points switch
        {
            // Słabe.
            <= 2 => PasswordStrengthLevel.Weak,
            // Średnie.
            3 => PasswordStrengthLevel.Fair,
            // Dobre.
            4 => PasswordStrengthLevel.Good,
            // Silne.
            _ => PasswordStrengthLevel.Strong,
        };
    }

    /// <summary>The bar fill for <paramref name="level"/>, 0 to 1.</summary>
    // Długość paska.
    public static double Fraction(PasswordStrengthLevel level) => (int)level / 4.0;

    /// <summary>The Polish word for <paramref name="level"/> (empty for none).</summary>
    // Napis siły.
    public static string Label(PasswordStrengthLevel level) => level switch
    {
        // Słabe.
        PasswordStrengthLevel.Weak => Ui.PasswordWeak,
        // Średnie.
        PasswordStrengthLevel.Fair => Ui.PasswordFair,
        // Dobre.
        PasswordStrengthLevel.Good => Ui.PasswordGood,
        // Silne.
        PasswordStrengthLevel.Strong => Ui.PasswordStrong,
        // Brak.
        _ => string.Empty,
    };

    // 123456, abcdef, 654321: every character one step from the previous.
    private static bool IsRun(string password) =>
        password.Length > 1
        && (Enumerable.Range(1, password.Length - 1).All(i => password[i] - password[i - 1] == 1)
            || Enumerable.Range(1, password.Length - 1).All(i => password[i - 1] - password[i] == 1));
}
