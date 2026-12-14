namespace BlokLab.WinForms.Accounts;

/// <summary>How strong a password looks (shown as a bar under the field when an account is created).</summary>
public enum PasswordStrengthLevel
{
    /// <summary>Nothing typed yet.</summary>
    Empty,

    /// <summary>Too short or too simple.</summary>
    Weak,

    /// <summary>Acceptable, but easy to improve.</summary>
    Fair,

    /// <summary>Good.</summary>
    Good,

    /// <summary>Long and mixed.</summary>
    Strong,
}

/// <summary>A rough, local judgement of a password: length, kinds of characters, repeats and runs. Nothing leaves the computer.</summary>
public static class PasswordStrength
{
    /// <summary>The level of <paramref name="password"/>.</summary>
    public static PasswordStrengthLevel Evaluate(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        if (password.Length == 0)
        {
            return PasswordStrengthLevel.Empty;
        }

        if (password.Length < AccountStore.MinimumPasswordLength)
        {
            return PasswordStrengthLevel.Weak;
        }

        int kinds = (password.Any(char.IsLower) ? 1 : 0)
            + (password.Any(char.IsUpper) ? 1 : 0)
            + (password.Any(char.IsDigit) ? 1 : 0)
            + (password.Any(character => !char.IsLetterOrDigit(character)) ? 1 : 0);
        int points = kinds + (password.Length >= 8 ? 1 : 0) + (password.Length >= 12 ? 1 : 0);
        if (password.Distinct().Count() <= 2 || IsRun(password))
        {
            points = Math.Min(points, 2);
        }

        return points switch
        {
            <= 2 => PasswordStrengthLevel.Weak,
            3 => PasswordStrengthLevel.Fair,
            4 => PasswordStrengthLevel.Good,
            _ => PasswordStrengthLevel.Strong,
        };
    }

    /// <summary>The bar fill for <paramref name="level"/>, 0 to 1.</summary>
    public static double Fraction(PasswordStrengthLevel level) => (int)level / 4.0;

    /// <summary>The Polish word for <paramref name="level"/> (empty for none).</summary>
    public static string Label(PasswordStrengthLevel level) => level switch
    {
        PasswordStrengthLevel.Weak => Ui.PasswordWeak,
        PasswordStrengthLevel.Fair => Ui.PasswordFair,
        PasswordStrengthLevel.Good => Ui.PasswordGood,
        PasswordStrengthLevel.Strong => Ui.PasswordStrong,
        _ => string.Empty,
    };

    // 123456, abcdef, 654321: every character one step from the previous.
    private static bool IsRun(string password) =>
        password.Length > 1
        && (Enumerable.Range(1, password.Length - 1).All(i => password[i] - password[i - 1] == 1)
            || Enumerable.Range(1, password.Length - 1).All(i => password[i - 1] - password[i] == 1));
}
