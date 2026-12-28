// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>How the numbers of the result are shown (LDZ-021).</summary>
// Postać liczb w wyniku.
public enum ResultNumbers
{
    /// <summary>Exact fractions, e.g. ½ (the default).</summary>
    // Ułamki zwykłe.
    Fractions,

    /// <summary>Decimal fractions with three digits, e.g. 0,333.</summary>
    // Ułamki dziesiętne.
    Decimals,
}
