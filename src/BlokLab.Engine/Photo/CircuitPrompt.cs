// Biblioteki: niezmienne tablice i budowanie tekstu.
using System.Collections.Immutable;
using System.Text;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// The instruction for the model that reads an electrical circuit from a photo (ELE-015): the rules of the circuit text
/// (<see cref="Electrical.CircuitScript"/>), the marker of uncertain places and the tasks 2–5 of the set as examples.
/// </summary>
// Polecenie dla modelu: obwód ze zdjęcia na zapis tekstowy.
public static class CircuitPrompt
{
    /// <summary>The examples: tasks 2–5 of the set (docs/STYL.md §5), the description of the drawing and the right answer.</summary>
    // Przykłady z zadań 2–5.
    public static ImmutableArray<PromptExample> Examples { get; } =
    [
        // Zadanie 2.
        new("Źródło napięcia e(t) = u₀(1 − e^(−t/RC)), szeregowo rezystor R i kondensator C do masy; wyjście: napięcie na kondensatorze u_C, kondensator na początku nienaładowany.",
            "e 1 0\nR 1 2\nC 2 0\ne(t) = u0*(1 - e^(-t/(R*C)))\nwyjście: uC\nuC(0) = 0\npolicz: równanie, transmitancja, odpowiedź\n"),
        // Zadanie 3.
        new("Źródło e(t) = u₀e^(−t/RC), szeregowo kondensator C i rezystor R do masy; wyjście: napięcie na rezystorze u_R.",
            "e 1 0\nC 1 2\nR 2 0\ne(t) = u0*e^(-t/(R*C))\nwyjście: uR\nuC(0) = 0\npolicz: równanie, transmitancja, odpowiedź\n"),
        // Zadanie 4.
        new("Źródło stałe e = 5 V, szeregowo cewka L i rezystor R; wyjście: u_R. Na zdjęciu nie widać, czy przy źródle jest 5 V, czy 3 V; przyjęto 5.",
            "e 1 0\nL 1 2\nR 2 0\ne(t) = 5\nwyjście: uR\niL(0) = 0\npolicz: równanie, transmitancja, odpowiedź\n# niepewne: e: nieczytelna wartość źródła, przyjęto 5 V\n"),
        // Zadanie 5.
        new("Szeregowo: źródło e, kondensator C, rezystor R, cewka L do masy; wyjście: u_R; pytanie o transmitancję i równania stanu.",
            "e 1 0\nC 1 2\nR 2 3\nL 3 0\nwyjście: uR\npolicz: transmitancja, stan\n"),
    ];

    /// <summary>The whole instruction (rules, then the examples).</summary>
    // Cały tekst polecenia.
    public static string Text { get; } = Build();

    // Składa polecenie.
    private static string Build()
    {
        // Tekst.
        StringBuilder text = new();
        // Zadanie modelu.
        text.AppendLine("Na zdjęciu jest zadanie z obwodem elektrycznym (rezystory, cewki, kondensatory, źródła). Przepisz obwód i treść zadania na zapis tekstowy obwodu i odpowiedz WYŁĄCZNIE tym zapisem, bez opisu i bez znaczników markdown.");
        // Odstęp.
        text.AppendLine();
        // Nagłówek zasad.
        text.AppendLine("Zasady zapisu (jedna instrukcja w wierszu):");
        // Elementy.
        text.AppendLine("- Element: nazwa, węzeł plus, węzeł minus i opcjonalnie wartość: `R1 1 2`, `C 2 0 1/2`. Pierwsza litera nazwy to rodzaj: R rezystor, L cewka, C kondensator, e źródło napięcia, j źródło prądu.");
        // Węzły.
        text.AppendLine("- Węzły to liczby; masa (dolny przewód, symbol uziemienia) ma numer 0. Dla źródła napięcia pierwszy węzeł to biegun plus.");
        // Nazwy.
        text.AppendLine("- Nazwy bierz z rysunku (R, R1, C2, …). Wartość wpisz tylko wtedy, gdy jest liczbą na rysunku; inaczej zostaw sam symbol.");
        // Wymuszenie.
        text.AppendLine("- Wymuszenie: `e(t) = u0*(1 - e^(-t/(R*C)))`, `e(t) = 5`. Zmienna czasu to t, potęga e to `e^(…)`, mnożenie `*`.");
        // Wyjście.
        text.AppendLine("- Wyjście: `wyjście: uC` (napięcie elementu), `wyjście: i(L)` (prąd elementu) albo `wyjście: u(2,0)` (napięcie między węzłami).");
        // Warunki początkowe.
        text.AppendLine("- Warunki początkowe tylko podane w treści: `uC(0) = 0`, `iL(0) = 0`.");
        // Pytania.
        text.AppendLine("- O co pyta zadanie: `policz: równanie, transmitancja, odpowiedź, stan` (wybierz te, o które pyta treść).");
        // Miejsca niepewne.
        text.AppendLine($"- Gdy czegoś nie jesteś pewien (nieczytelna wartość, niejasne połączenie, nazwa), wybierz najbardziej prawdopodobną wersję i dopisz osobny wiersz `{DiagramPrompt.UncertainMarker} nazwa elementu: co jest niepewne i co przyjęto`.");
        // Bez rozwiązywania.
        text.AppendLine("- Nie rozwiązuj zadania i nie upraszczaj obwodu: tylko go przepisujesz.");
        // Odstęp.
        text.AppendLine();
        // Nagłówek przykładów.
        text.AppendLine("Przykłady (opis rysunku, potem poprawna odpowiedź):");
        // Każdy przykład.
        for (int index = 0; index < Examples.Length; index++)
        {
            // Odstęp.
            text.AppendLine();
            // Opis.
            text.AppendLine($"Przykład {index + 1}: {Examples[index].Description}");
            // Początek kodu.
            text.AppendLine("```");
            // Zapis.
            text.Append(Examples[index].Script.TrimEnd('\n'));
            // Koniec wiersza.
            text.AppendLine();
            // Koniec kodu.
            text.AppendLine("```");
        }

        // Odstęp.
        text.AppendLine();
        // Przypomnienie.
        text.AppendLine("W swojej odpowiedzi nie używaj znaczników ``` ani żadnych zdań; sam zapis obwodu.");
        // Tekst z końcami linii \n.
        return text.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
