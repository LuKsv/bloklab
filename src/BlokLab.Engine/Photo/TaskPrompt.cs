// Biblioteki: kolekcje i tekst.
using System.Collections.Immutable;
using System.Text;

// Przestrzeń nazw odczytu ze zdjęcia.
namespace BlokLab.Engine.Photo;

/// <summary>
/// The instruction for reading a page of tasks on the Laplace transform from a photo (LDZ-025): „przepisz zadania w zapisie
/// BlokLab”, numbered as on the page, with examples of the notation (set 1, docs/STYL.md §4).
/// </summary>
// Polecenie dla modelu: zadania ze zdjęcia.
public static class TaskPrompt
{
    /// <summary>The examples: a description of a page and the right answer.</summary>
    // Przykłady.
    public static ImmutableArray<PromptExample> Examples { get; } =
    [
        // Oryginały i równania jak w zestawie 1.
        new("Kartka „Zestaw 1”: znaleźć oryginały F(s) = 2/(s²(3s+1)) i Y(s) = 2/((s+2)(s−3)²); rozwiązać ½(dz/dt + z) = e^(−t), z(0⁺) = 2 oraz y″ + 4y′ + 13y = 0, y(0⁺) = 1, y′(0⁺) = 0.",
            "Znaleźć oryginał:\n1. F(s) = 2/(s^2(3s+1))\n2. Y(s) = 2/((s+2)(s-3)^2)\nRozwiązać równania różniczkowe:\n3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2\n4. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0\n"),
        // Układ równań i niepewna cyfra.
        new("Dwa zadania: równanie x′ + 2x = 1(t), x(0) = 0 i układ x′ = y, y′ = −x z x(0) = 1, y(0) = 0. W pierwszym nie widać, czy jest 2x, czy 3x; przyjęto 2.",
            "1. x' + 2x = 1(t), x(0+) = 0\n2. x' = y; y' = -x, x(0+) = 1, y(0+) = 0\n# niepewne: 1: nieczytelny współczynnik przy x, przyjęto 2\n"),
    ];

    /// <summary>The whole instruction.</summary>
    // Całe polecenie.
    public static string Text { get; } = Build();

    // Składa polecenie.
    private static string Build()
    {
        // Tekst.
        StringBuilder text = new();
        // Co jest na zdjęciu i jak odpowiadać.
        text.AppendLine("Na zdjęciu jest kartka z zadaniami z transformaty Laplace’a (oryginały F(s), równania i układy równań różniczkowych). Przepisz zadania w zapisie BlokLab i odpowiedz WYŁĄCZNIE tym zapisem, bez opisu i bez znaczników markdown.");
        // Pusta linia.
        text.AppendLine();
        // Zasady.
        text.AppendLine("Zasady zapisu:");
        // Numery.
        text.AppendLine("- Każde zadanie w osobnym wierszu, z numerem jak na kartce: `1. …`, `2. …`. Polecenia nad grupą zadań (np. „Znaleźć oryginał:”) przepisz jako osobny wiersz zakończony dwukropkiem.");
        // Oryginały.
        text.AppendLine("- Oryginał: `F(s) = 2/(s^2(3s+1))`; potęga `^`, mnożenie można pominąć albo napisać `*`.");
        // Równania.
        text.AppendLine("- Równanie: `y'' + 4y' + 13y = 0` albo `dz/dt`; warunki po przecinkach: `y(0+) = 1, y'(0+) = 0`; skok jednostkowy `1(t)`, impuls `δ(t)`, `e^(-t)`, `sin(3t)`.");
        // Układy.
        text.AppendLine("- Układ równań: równania rozdzielone średnikiem w jednym zadaniu, warunki na końcu: `x' = y; y' = -x, x(0+) = 1, y(0+) = 0`.");
        // Niepewne.
        text.AppendLine($"- Gdy czegoś nie jesteś pewien (nieczytelna cyfra, znak, wykładnik), wybierz najbardziej prawdopodobną wersję i dopisz na końcu osobny wiersz `{DiagramPrompt.UncertainMarker} numer zadania: co jest niepewne i co przyjęto`.");
        // Bez rozwiązywania.
        text.AppendLine("- Nie rozwiązuj zadań i nie zmieniaj ich treści: tylko je przepisujesz.");
        // Pusta linia.
        text.AppendLine();
        // Przykłady.
        text.AppendLine("Przykłady (opis kartki, potem poprawna odpowiedź):");
        // Każdy przykład…
        for (int index = 0; index < Examples.Length; index++)
        {
            // …odstęp…
            text.AppendLine();
            // …opis…
            text.AppendLine($"Przykład {index + 1}: {Examples[index].Description}");
            // …odpowiedź w ramce.
            text.AppendLine("```").AppendLine(Examples[index].Script.TrimEnd('\n')).AppendLine("```");
        }

        // Polecenie.
        return text.ToString();
    }
}
