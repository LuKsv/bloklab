namespace BlokLab.Engine.Criteria;

/// <summary>The outcome of reading a characteristic polynomial: the polynomial or a Polish message.</summary>
public sealed record CharacteristicInput
{
    private CharacteristicInput(CharacteristicPolynomial? polynomial, string? error)
    {
        Polynomial = polynomial;
        Error = error;
    }

    /// <summary>The polynomial, or null when the input was wrong.</summary>
    public CharacteristicPolynomial? Polynomial { get; }

    /// <summary>What is wrong and how to fix it, or null.</summary>
    public string? Error { get; }

    /// <summary>Whether a polynomial was read.</summary>
    public bool IsValid => Polynomial is not null;

    internal static CharacteristicInput Ok(CharacteristicPolynomial polynomial) => new(polynomial, null);

    internal static CharacteristicInput Fail(string error) => new(null, error);
}
