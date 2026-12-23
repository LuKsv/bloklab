// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>Spellings shared by the formatters of the function nodes (LAL-006).</summary>
// Wspólne napisy dla wszystkich sposobów wypisywania wzorów (klasa wewnętrzna biblioteki).
internal static class FormulaWords
{
    /// <summary>The Laplace transform sign.</summary>
    // Znak transformaty Laplace’a.
    public const string Laplace = "ℒ";

    /// <summary>The inverse Laplace transform sign.</summary>
    // Znak transformaty odwrotnej.
    public const string InverseLaplace = "ℒ⁻¹";

    /// <summary>True for the names that are written in the upright operator style of every formatter.</summary>
    // Czy nazwa to znana funkcja pisana prostą czcionką (sin, cos, …).
    public static bool IsKnownFunction(string name) =>
        name is "sin" or "cos" or "sinh" or "cosh" or "exp" or Laplace or InverseLaplace;

    /// <summary>The marks ′ ″ ‴ for the orders 1…3, otherwise null.</summary>
    // Znaki primów dla rzędu 1–3, inaczej null (wyższe rzędy pisze się inaczej).
    public static string? PrimeMarks(int order) => order switch
    {
        // Rząd 1: jeden prim.
        1 => "′",
        // Rząd 2: dwa primy.
        2 => "″",
        // Rząd 3: trzy primy.
        3 => "‴",
        // Wyższy rząd: brak znaku.
        _ => null,
    };
}
