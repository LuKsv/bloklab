namespace BlokLab.Editing.Equations;

/// <summary>
/// Greek letters by their names, for typing them from the keyboard: <c>\zeta</c> and a space give ζ; the longer names
/// (<c>omega</c>, <c>lambda</c>) work also without the backslash. A name with a capital letter gives the capital letter.
/// </summary>
public static class GreekLetters
{
    /// <summary>The names and the letters, in the order of the alphabet.</summary>
    public static IReadOnlyList<(string Name, char Letter)> All { get; } =
    [
        ("alpha", 'α'), ("beta", 'β'), ("gamma", 'γ'), ("delta", 'δ'), ("epsilon", 'ε'), ("zeta", 'ζ'), ("eta", 'η'),
        ("theta", 'θ'), ("lambda", 'λ'), ("mu", 'μ'), ("nu", 'ν'), ("xi", 'ξ'), ("pi", 'π'), ("rho", 'ρ'), ("sigma", 'σ'),
        ("tau", 'τ'), ("phi", 'φ'), ("psi", 'ψ'), ("omega", 'ω'),
        ("Gamma", 'Γ'), ("Delta", 'Δ'), ("Theta", 'Θ'), ("Lambda", 'Λ'), ("Sigma", 'Σ'), ("Phi", 'Φ'), ("Psi", 'Ψ'), ("Omega", 'Ω'),
    ];

    /// <summary>The letter named <paramref name="name"/>; with <paramref name="backslash"/> false only names of four letters or more count.</summary>
    public static char? Find(string name, bool backslash)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (!backslash && name.Length < 4)
        {
            return null;
        }

        foreach ((string known, char letter) in All)
        {
            if (string.Equals(known, name, StringComparison.Ordinal))
            {
                return letter;
            }
        }

        return null;
    }
}
