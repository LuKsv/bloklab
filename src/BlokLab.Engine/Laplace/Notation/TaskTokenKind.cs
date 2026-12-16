namespace BlokLab.Engine.Laplace.Notation;

/// <summary>Kind of a <see cref="TaskToken"/> of a Laplace task written "like on paper" (docs/DSL.md §10).</summary>
public enum TaskTokenKind
{
    /// <summary>A non-negative number: integer, decimal with a point or a comma (<c>0,5</c>, <c>2.75</c>) or a fraction sign (<c>½</c>, <c>⅔</c>).</summary>
    Number,

    /// <summary>The time variable <c>t</c> or the transform variable <c>s</c>.</summary>
    Variable,

    /// <summary>The name of an unknown function or a parameter: one letter, optional digits and subscript (<c>x</c>, <c>x1</c>, <c>i_L</c>, <c>ω</c>).</summary>
    Name,

    /// <summary>A function: <c>e</c>, <c>exp</c>, <c>sin</c>, <c>cos</c>, <c>sinh</c>, <c>cosh</c>, <c>sqrt</c>, and the names the parser must reject (<c>ln</c>, <c>log</c>, <c>tan</c>, <c>cot</c>).</summary>
    Function,

    /// <summary>The constant <c>π</c> (<c>pi</c>).</summary>
    Pi,

    /// <summary>The unit step: <c>1</c>, <c>u</c> or <c>h</c> directly before <c>(t</c> (the parentheses are separate tokens).</summary>
    UnitStep,

    /// <summary>The Dirac impulse: <c>δ</c>, <c>delta</c> or <c>d</c> directly before <c>(t</c>.</summary>
    Delta,

    /// <summary>A run of primes (<c>'</c>, <c>′</c>, <c>″</c>, <c>‴</c>); <see cref="TaskToken.Order"/> is their count.</summary>
    Prime,

    /// <summary>A Leibniz derivative <c>dx/dt</c>, <c>d2x/dt2</c>, <c>d^2x/dt^2</c>, <c>d/dt</c> (empty <see cref="TaskToken.Name"/>).</summary>
    Derivative,

    /// <summary>The time <c>0+</c> (<c>0⁺</c>) before a closing parenthesis.</summary>
    ZeroPlus,

    /// <summary>The time <c>0-</c> (<c>0⁻</c>) before a closing parenthesis.</summary>
    ZeroMinus,

    /// <summary>The Laplace transform operator <c>L</c> or <c>ℒ</c> before a bracket.</summary>
    Laplace,

    /// <summary>The inverse transform operator <c>L^-1</c>, <c>L-1</c>, <c>ℒ⁻¹</c>.</summary>
    InverseLaplace,

    /// <summary><c>+</c></summary>
    Plus,

    /// <summary><c>-</c> or <c>−</c>.</summary>
    Minus,

    /// <summary><c>*</c>, <c>·</c>, <c>×</c> or <c>∗</c>.</summary>
    Times,

    /// <summary><c>/</c></summary>
    Divide,

    /// <summary><c>^</c>, <c>**</c>; a superscript digit gives a caret followed by a number.</summary>
    Caret,

    /// <summary><c>(</c></summary>
    LeftParenthesis,

    /// <summary><c>)</c></summary>
    RightParenthesis,

    /// <summary><c>{</c> or <c>[</c></summary>
    LeftBracket,

    /// <summary><c>}</c> or <c>]</c></summary>
    RightBracket,

    /// <summary><c>=</c></summary>
    Equals,

    /// <summary><c>,</c></summary>
    Comma,

    /// <summary><c>;</c></summary>
    Semicolon,

    /// <summary>A line break (<c>\n</c>, <c>\r\n</c> or <c>\r</c>).</summary>
    NewLine,
}
