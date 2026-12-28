// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>Kind of a <see cref="TaskToken"/> of a Laplace task written "like on paper" (docs/DSL.md §10).</summary>
// Rodzaje tokenów.
public enum TaskTokenKind
{
    /// <summary>A non-negative number: integer, decimal with a point or a comma (<c>0,5</c>, <c>2.75</c>) or a fraction sign (<c>½</c>, <c>⅔</c>).</summary>
    // Liczba.
    Number,

    /// <summary>The time variable <c>t</c> or the transform variable <c>s</c>.</summary>
    // Zmienna t albo s.
    Variable,

    /// <summary>The name of an unknown function or a parameter: one letter, optional digits and subscript (<c>x</c>, <c>x1</c>, <c>i_L</c>, <c>ω</c>).</summary>
    // Nazwa (parametr albo funkcja).
    Name,

    /// <summary>A function: <c>e</c>, <c>exp</c>, <c>sin</c>, <c>cos</c>, <c>sinh</c>, <c>cosh</c>, <c>sqrt</c>, and the names the parser must reject (<c>ln</c>, <c>log</c>, <c>tan</c>, <c>cot</c>).</summary>
    // Funkcja (sin, e…).
    Function,

    /// <summary>The constant <c>π</c> (<c>pi</c>).</summary>
    // π.
    Pi,

    /// <summary>The integral of an unknown from 0 to t: <c>∫x dt</c>, <c>∫₀ᵗ x(τ)dτ</c>, <c>∫_0^t x(τ)dτ</c>; <see cref="TaskToken.Name"/> is the function (LRR-016).</summary>
    // Całka ∫₀ᵗ x(τ)dτ.
    Integral,

    /// <summary>The unit step: <c>1</c>, <c>u</c> or <c>h</c> directly before <c>(t</c> (the parentheses are separate tokens).</summary>
    // Skok 1(t).
    UnitStep,

    /// <summary>The Dirac impulse: <c>δ</c>, <c>delta</c> or <c>d</c> directly before <c>(t</c>.</summary>
    // Impuls δ(t).
    Delta,

    /// <summary>A run of primes (<c>'</c>, <c>′</c>, <c>″</c>, <c>‴</c>); <see cref="TaskToken.Order"/> is their count.</summary>
    // Prim.
    Prime,

    /// <summary>A Leibniz derivative <c>dx/dt</c>, <c>d2x/dt2</c>, <c>d^2x/dt^2</c>, <c>d/dt</c> (empty <see cref="TaskToken.Name"/>).</summary>
    // Pochodna dx/dt.
    Derivative,

    /// <summary>The time <c>0+</c> (<c>0⁺</c>) before a closing parenthesis.</summary>
    // 0⁺.
    ZeroPlus,

    /// <summary>The time <c>0-</c> (<c>0⁻</c>) before a closing parenthesis.</summary>
    // 0⁻.
    ZeroMinus,

    /// <summary>The Laplace transform operator <c>L</c> or <c>ℒ</c> before a bracket.</summary>
    // ℒ.
    Laplace,

    /// <summary>The inverse transform operator <c>L^-1</c>, <c>L-1</c>, <c>ℒ⁻¹</c>.</summary>
    // ℒ⁻¹.
    InverseLaplace,

    /// <summary><c>+</c></summary>
    // Plus.
    Plus,

    /// <summary><c>-</c> or <c>−</c>.</summary>
    // Minus.
    Minus,

    /// <summary><c>*</c>, <c>·</c>, <c>×</c> or <c>∗</c>.</summary>
    // Razy.
    Times,

    /// <summary><c>/</c></summary>
    // Dzielenie.
    Divide,

    /// <summary><c>^</c>, <c>**</c>; a superscript digit gives a caret followed by a number.</summary>
    // Potęga.
    Caret,

    /// <summary><c>(</c></summary>
    // Nawias „(”.
    LeftParenthesis,

    /// <summary><c>)</c></summary>
    // Nawias „)”.
    RightParenthesis,

    /// <summary><c>{</c> or <c>[</c></summary>
    // Nawias „[”.
    LeftBracket,

    /// <summary><c>}</c> or <c>]</c></summary>
    // Nawias „]”.
    RightBracket,

    /// <summary><c>=</c></summary>
    // Znak „=”.
    Equals,

    /// <summary><c>,</c></summary>
    // Przecinek.
    Comma,

    /// <summary><c>;</c></summary>
    // Średnik.
    Semicolon,

    /// <summary>A line break (<c>\n</c>, <c>\r\n</c> or <c>\r</c>).</summary>
    // Koniec linii.
    NewLine,
}
