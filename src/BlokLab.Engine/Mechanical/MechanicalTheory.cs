// Biblioteki: kolekcje niezmienne, wzory i teoria.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Theory;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>The theory of the mechanical section (MEC-008, docs/MATH.md §14): parts, d’Alembert's principle, transfer, response, state.</summary>
// Wstęp teoretyczny działu mechanicznego.
public static class MechanicalTheory
{
    /// <summary>The sections of the theory.</summary>
    // Sekcje teorii.
    public static ImmutableArray<TheorySection> Sections { get; } =
    [
        // Elementy.
        new("elements", "Elementy układu mechanicznego",
            // Opis.
            "Sprężyna działa siłą proporcjonalną do wydłużenia, tłumik siłą proporcjonalną do różnicy prędkości końców, masa opiera się przyspieszeniu. Uwalniamy od więzów: każdy element zastępujemy siłą działającą na punkty.",
            // Wzory.
            [Equation("F_k", "k·Δx"), Equation("F_b", "b·Δẋ"), Equation("F_m", "m·ẍ")],
            // Bez wyprowadzeń i przykładu.
            [], null),
        // Zasada d'Alemberta.
        new("motion", "Równanie ruchu (zasada d’Alemberta)",
            // Opis.
            "Dla każdej masy suma sił działających na nią jest równa masie razy przyspieszenie. Punkt bez masy jest w równowadze: suma sił jest zerem. Pręt przy małych kątach: punkt na ramieniu l przesuwa się o y = φ·l.",
            // Wzory.
            [Equation("m·ḧ", "ΣF"), Equation("ΣF", "0 (punkt bez masy)"), Equation("y", "φ·l")],
            // Bez wyprowadzeń i przykładu.
            [], null),
        // Transmitancja.
        new("transfer", "Transmitancja operatorowa",
            // Opis.
            "Przy zerowych warunkach początkowych pochodna przechodzi w mnożenie przez s. Transmitancja to stosunek transformaty wyjścia do transformaty wejścia.",
            // Wzory.
            [Equation("ℒ{ẏ}", "sY(s)"), Equation("ℒ{ÿ}", "s²Y(s)"), Equation("G(s)", "Y(s)/X(s)")],
            // Bez wyprowadzeń i przykładu.
            [], null),
        // Odpowiedź.
        new("response", "Odpowiedź na wymuszenie",
            // Opis.
            "Transformatę wymuszenia bierzemy z tablicy, transformata wyjścia to transmitancja razy transformata wymuszenia; wynik dostajemy z rozkładu na ułamki proste i tablicy.",
            // Wzory.
            [Equation("Y(s)", "G(s)·X(s)"), Equation("y(t)", "ℒ⁻¹{Y(s)}")],
            // Bez wyprowadzeń i przykładu.
            [], null),
        // Równania stanu.
        new("state", "Równania stanu",
            // Opis.
            "Zmienne stanu to położenia i prędkości mas (x₁ = h, x₂ = ḣ). Pochodne zmiennych stanu wyznaczamy z równań ruchu.",
            // Wzory.
            [Equation("ẋ", "A·x + B·u"), Equation("y", "C·x + D·u"), Equation("G(s)", "C(sI − A)⁻¹B + D")],
            // Bez wyprowadzeń i przykładu.
            [], null),
    ];

    /// <summary>The section with the id.</summary>
    // Sekcja po identyfikatorze.
    public static TheorySection Section(string id) => Sections.First(section => section.Id == id);

    // Równanie z napisów.
    private static MathNode Equation(params string[] sides) => MathNode.EquationOf(sides.Select(side => (MathNode)new MathNode.Text(side)));
}
