// Biblioteki: niezmienne tablice i budowanie tekstu.
using System.Collections.Immutable;
using System.Text;

// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>
/// The instruction sent to the model together with the photo of a task: read the block diagram and answer with BlokScript only
/// (docs/DSL.md). The model only recognises the drawing; every result is computed later by the deterministic engine.
/// </summary>
// Instrukcja dla modelu: zasady BlokScript i przykłady.
public static class DiagramPrompt
{
    /// <summary>The marker the model puts in a comment before a place it is not sure about.</summary>
    // Znacznik miejsca niepewnego w odpowiedzi.
    public const string UncertainMarker = "# niepewne:";

    /// <summary>The examples quoted in the instruction; each script is valid BlokScript.</summary>
    // Przykłady: opis rysunku i poprawny zapis.
    public static ImmutableArray<PromptExample> Examples { get; } =
    [
        new("Jedna pętla: wejście U, suma S1, blok G1, wyjście Y; z wyjścia sprzężenie zwrotne ujemne przez blok H1 z powrotem do sumy.",
            "wejścia: U\nwyjścia: Y\n\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n"),
        new("Dwie gałęzie równoległe: sygnał U rozgałęzia się do bloków G1 i G2, ich wyjścia dodają się w sumie S1 i dają Y.",
            "wejścia: U\nwyjścia: Y\n\nU -> P1 -> G1 -> S1 -> Y\nP1 -> G2 -> S1\n"),
        new("Zakłócenie Z wchodzi do drugiej sumy za blokiem G1; bloki mają podane wartości G1 = 10/(s+1) i H1 = 2. Przy sumie S1 nie widać znaku przy sprzężeniu, więc przyjęto minus.",
            "wejścia: U, Z\nwyjścia: Y\n\nU -> S1 -> G1 -> S2 -> G2 -> P1 -> Y\nZ -> S2\nP1 -> H1 -> -S1\n\nG1 = 10/(s+1)\nH1 = 2\n# niepewne: S1: nie widać znaku przy sprzężeniu zwrotnym, przyjęto minus\n"),
    ];

    /// <summary>The whole instruction, with the rules and the examples.</summary>
    // Gotowa instrukcja.
    public static string Text { get; } = Build();

    // Składa instrukcję.
    private static string Build()
    {
        // Tekst instrukcji.
        StringBuilder text = new();
        // Zadanie.
        text.AppendLine("Na zdjęciu jest zadanie z automatyki ze schematem blokowym (jak w Simulinku). Przepisz sam schemat na BlokScript i odpowiedz WYŁĄCZNIE kodem BlokScript, bez komentarza, bez opisu i bez znaczników markdown.");
        // Pusta linia.
        text.AppendLine();
        // Nagłówek zasad.
        text.AppendLine("Zasady BlokScript:");
        // Zasada: wejścia i wyjścia.
        text.AppendLine("- Pierwsze wiersze: `wejścia: U, Z` i `wyjścia: Y` (nazwy z rysunku).");
        // Zasada: łańcuchy połączeń.
        text.AppendLine("- Każde połączenie to łańcuch ze strzałkami: `U -> S1 -> G1 -> P1 -> Y`. Strzałka `->` łączy wyjście elementu z wejściem następnego.");
        // Zasada: nazwy.
        text.AppendLine("- Nazwy: litera i opcjonalne cyfry albo `_indeks`: `G1`, `H2`, `K_p`. Nie wymyślaj nazw, jeśli są na rysunku; inaczej nadaj kolejne `G1`, `G2`, `H1`, …");
        // Zasada: sumatory i znaki.
        text.AppendLine("- Sumator nazywaj `S1`, `S2`, … Znak wejścia ujemnego stawiaj przed nazwą sumatora: `P1 -> H1 -> -S1`. Znak plus można pominąć.");
        // Zasada: rozgałęzienia.
        text.AppendLine("- Punkt rozgałęzienia sygnału nazywaj `P1`, `P2`, … i wypisz po jednym łańcuchu na każdą gałąź wychodzącą z niego: `P1 -> H1 -> -S1`.");
        // Zasada: wartości bloków.
        text.AppendLine("- Wartość bloku zapisz tylko wtedy, gdy jest na rysunku: `G1 = 10/(s+1)`. Używaj `s` jako zmiennej, `*`, `/`, `^` i nawiasów. Gdy blok ma tylko nazwę (G1), nie wpisuj wartości.");
        // Zasada: bez wyniku.
        text.AppendLine("- Nie dodawaj wiersza `oczekiwane`. Nie liczysz transmitancji i nie upraszczasz schematu: tylko go przepisujesz.");
        // Zasada: miejsca niepewne.
        text.AppendLine($"- Gdy czegoś nie jesteś pewien (nieczytelny znak, niewidoczna strzałka, niejasna nazwa), wybierz najbardziej prawdopodobną wersję i dopisz w osobnym wierszu komentarz `{UncertainMarker} nazwa elementu: co jest niepewne i co przyjęto`.");
        // Pusta linia.
        text.AppendLine();
        // Nagłówek przykładów.
        text.AppendLine("Przykłady (opis rysunku, potem poprawna odpowiedź):");
        // Każdy przykład.
        for (int index = 0; index < Examples.Length; index++)
        {
            // Pusta linia.
            text.AppendLine();
            // Opis przykładu.
            text.AppendLine($"Przykład {index + 1}: {Examples[index].Description}");
            // Początek kodu.
            text.AppendLine("```");
            // Kod przykładu.
            text.Append(Examples[index].Script.TrimEnd('\n'));
            // Koniec linii.
            text.AppendLine();
            // Koniec kodu.
            text.AppendLine("```");
        }

        // Pusta linia.
        text.AppendLine();
        // Polecenie: sam kod.
        text.AppendLine("W swojej odpowiedzi nie używaj znaczników ``` ani żadnych zdań; sam kod BlokScript.");
        // Jednolite końce linii.
        return text.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
