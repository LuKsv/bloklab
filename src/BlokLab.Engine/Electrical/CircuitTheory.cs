// Biblioteki: kolekcje niezmienne, wzory i teoria.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Theory;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The theory of the electrical department (ELE-008, docs/MATH.md §13) as sections for the introduction „Wstęp teoretyczny”:
/// the parts and Kirchhoff's laws, the operator transfer function, the input-output equation, the response and the state equations.
/// </summary>
// Teoria działu „Układy elektryczne”.
public static class CircuitTheory
{
    /// <summary>The sections in the order of the chapter.</summary>
    // Rozdziały w kolejności.
    public static ImmutableArray<TheorySection> Sections { get; } =
    [
        // §13.1 Elementy i prawa Kirchhoffa.
        new("elements", "Elementy i prawa Kirchhoffa",
            "Rezystor, cewka i kondensator mają liniowe równania; napięcie na elemencie biernym ma strzałkę przeciwną do prądu. Prawo prądowe: suma prądów wpływających do węzła jest równa sumie wypływających. Prawo napięciowe: suma napięć w oczku (ze znakami zgodnymi z obiegiem) jest równa zeru.",
            [Equation("u_R", "R·i_R"), Equation("u_L", "L·di_L/dt"), Equation("i_C", "C·du_C/dt"), Equation("Σ iₖ", "0 (węzeł)"), Equation("Σ uₖ", "0 (oczko)")],
            [], null),
        // §13.2 Transmitancja operatorowa.
        new("transfer", "Transmitancja operatorowa obwodu",
            "Przy zerowych warunkach początkowych każdy element zastępujemy impedancją operatorową, a źródło transformatą. Dla połączeń szeregowo-równoległych stosujemy dzielnik napięcia, dla pozostałych metodę potencjałów węzłowych.",
            [Equation("Z_R", "R"), Equation("Z_L", "sL"), Equation("Z_C", "1/(sC)"), Equation("G(s)", "U_wy(s)/E(s)", "Z_wy/(Z₁ + Z_wy)")],
            [], null),
        // §13.3 Równanie wejścia-wyjścia.
        new("equation", "Równanie różniczkowe wejścia-wyjścia",
            "Z praw Kirchhoffa i równań elementów eliminujemy wielkości pośrednie (prąd oczka). Równoważnie z transmitancji: mnożenie przez s przy zerowych warunkach to pochodna.",
            [Equation("G(s)", "L(s)/M(s)"), Equation("M(d/dt)y", "L(d/dt)e"), Equation("T·y′ + y", "k·e", "T = RC albo L/R (stała czasowa)")],
            [], null),
        // §13.4 Odpowiedź.
        new("response", "Odpowiedź obwodu na wymuszenie",
            "Równanie rozwiązujemy metodą operatorową. Warunek zerowy dotyczy zmiennych stanu (u_C(0⁻) = 0, i_L(0⁻) = 0), a wartości wyjścia w 0⁺ wynikają z obwodu: z twierdzenia o wartości początkowej.",
            [Equation("Y(s)", "G(s)·E(s)"), Equation("y(0⁺)", "lim sY(s) dla s → ∞"), Equation("u_C(0⁺)", "u_C(0⁻)"), Equation("i_L(0⁺)", "i_L(0⁻)")],
            [], null),
        // §13.5 Równania stanu.
        new("state", "Równania stanu obwodu",
            "Zmienne stanu to napięcia kondensatorów i prądy cewek. Prądy kondensatorów i napięcia cewek wyrażamy z praw Kirchhoffa przez zmienne stanu i wejście.",
            [Equation("C·du_C/dt", "i_C"), Equation("L·di_L/dt", "u_L"), Equation("ẋ", "A·x + B·u"), Equation("y", "C·x + D·u"), Equation("G(s)", "C(sI − A)⁻¹B + D")],
            [], null),
    ];

    /// <summary>The section with the given id.</summary>
    // Rozdział o danym identyfikatorze.
    public static TheorySection Section(string id) => Sections.First(section => section.Id == id);

    // Wzór z napisów.
    private static MathNode Equation(params string[] sides) => MathNode.EquationOf(sides.Select(side => (MathNode)new MathNode.Text(side)));
}
