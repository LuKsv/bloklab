namespace BlokLab.Algebra.Display;

/// <summary>Spellings shared by the formatters of the function nodes (LAL-006).</summary>
internal static class FormulaWords
{
    /// <summary>The Laplace transform sign.</summary>
    public const string Laplace = "ℒ";

    /// <summary>The inverse Laplace transform sign.</summary>
    public const string InverseLaplace = "ℒ⁻¹";

    /// <summary>True for the names that are written in the upright operator style of every formatter.</summary>
    public static bool IsKnownFunction(string name) =>
        name is "sin" or "cos" or "sinh" or "cosh" or "exp" or Laplace or InverseLaplace;

    /// <summary>The marks ′ ″ ‴ for the orders 1…3, otherwise null.</summary>
    public static string? PrimeMarks(int order) => order switch
    {
        1 => "′",
        2 => "″",
        3 => "‴",
        _ => null,
    };
}
