// Biblioteki: liczby w zapisie niezależnym od kultury i wyrażenia regularne.
using System.Globalization;
using System.Text.RegularExpressions;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Splits a whole set typed or copied from a sheet into tasks (LWE-009): a task starts at its number („1.”, „2)”, „Zad. 3”,
/// „Zadanie 4.”) and goes on in the next lines up to an empty line, the next number or a heading; a heading („Znaleźć
/// oryginał:”, „Rozwiązać równania”) applies to the tasks after it up to the next heading. Remarks in parentheses and
/// ellipses with the number of an equation („… (1)”) are left out.
/// </summary>
// Podział zestawu na zadania; klasa statyczna (generator wyrażeń wymaga partial).
public static partial class TaskSetParser
{
    // Słowa w nawiasach, które są funkcjami, nie uwagami.
    private static readonly string[] Functions = ["sinh", "cosh", "sqrt", "delta", "arctan"];

    /// <summary>The tasks of <paramref name="text"/> in their order; empty when there is no numbered task.</summary>
    // Zadania zestawu po kolei.
    public static IReadOnlyList<SetTask> Split(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Wynik.
        var tasks = new List<SetTask>();
        // Bieżący nagłówek.
        string? heading = null;
        // Bieżące zadanie: numer, początek, koniec, linie.
        (int Number, int Start, int End, List<string> Lines)? open = null;
        // Każda linia z pozycją…
        foreach ((int index, string content) in Lines(text))
        {
            // …numer zadania na początku…
            Match number = Number().Match(content);
            // …jest numer…
            if (number.Success)
            {
                // …poprzednie zadanie gotowe…
                Close(tasks, open, heading, text);
                // …początek treści za numerem…
                int start = index + number.Length;
                // …nowe zadanie.
                open = (int.Parse(number.Groups["n"].Value, CultureInfo.InvariantCulture), start, index + content.TrimEnd().Length, [content[number.Length..]]);
            }
            // …pusta linia kończy zadanie…
            else if (content.Trim().Length == 0)
            {
                // …gotowe…
                Close(tasks, open, heading, text);
                // …brak otwartego.
                open = null;
            }
            // …nagłówek…
            else if (IsHeading(content))
            {
                // …poprzednie zadanie gotowe…
                Close(tasks, open, heading, text);
                // …brak otwartego…
                open = null;
                // …nowy nagłówek bez dwukropka.
                heading = content.Trim().TrimEnd(':').Trim();
            }
            // …dalszy ciąg otwartego zadania (np. kolejne równanie układu)…
            else if (open is { } task)
            {
                // …dopisujemy linię.
                task.Lines.Add(content);
                // …nowy koniec.
                open = task with { End = index + content.TrimEnd().Length };
            }
        }

        // Ostatnie zadanie.
        Close(tasks, open, heading, text);
        // Wynik.
        return tasks;
    }

    /// <summary>The task text without remarks in parentheses („(metodą residuów)”), ellipses and equation numbers („… (1)”).</summary>
    // Tekst zadania bez uwag i wielokropków.
    public static string Clean(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Wielokropki z numerem równania.
        string clean = Ellipsis().Replace(text, " ");
        // Uwagi w nawiasach (nawias ze słowem, które nie jest funkcją).
        clean = Group().Replace(clean, group => IsRemark(group.Groups[1].Value) ? " " : group.Value);
        // Każda linia bez nadmiaru spacji…
        IEnumerable<string> lines = clean.Split('\n').Select(line => Spaces().Replace(line, " ").Trim().TrimEnd(',', ';', ':').Trim());
        // …bez pustych.
        return string.Join("\n", lines.Where(line => line.Length > 0));
    }

    // Zamyka zadanie: czyści tekst i rozpoznaje rodzaj.
    private static void Close(List<SetTask> tasks, (int Number, int Start, int End, List<string> Lines)? open, string? heading, string text)
    {
        // Brak zadania…
        if (open is not { } task)
        {
            // …nic.
            return;
        }

        // Tekst bez uwag.
        string clean = Clean(string.Join("\n", task.Lines));
        // Początek pierwszego niebiałego znaku.
        int start = task.Start;
        // Pomijamy spacje za numerem…
        while (start < task.End && char.IsWhiteSpace(text[start]))
        {
            // …dalej.
            start++;
        }

        // Zadanie z rodzajem.
        tasks.Add(new SetTask(task.Number, clean, start, Math.Max(0, task.End - start), heading, TaskClassifier.Classify(clean, heading)));
    }

    // Czy linia jest nagłówkiem: bez „=”, wskazuje rodzaj zadań albo kończy się dwukropkiem.
    private static bool IsHeading(string line) =>
        !line.Contains('=', StringComparison.Ordinal) && (TaskClassifier.FromHeading(line).Count > 0 || line.TrimEnd().EndsWith(':'));

    // Czy treść nawiasu to uwaga słowna, a nie wyrażenie.
    private static bool IsRemark(string inside) =>
        Word().Matches(inside).Any(word => !Functions.Contains(word.Value.ToLowerInvariant()));

    // Linie tekstu z pozycją początku (bez znaków końca linii).
    private static IEnumerable<(int Index, string Content)> Lines(string text)
    {
        // Początek bieżącej linii.
        int start = 0;
        // Po kolei…
        for (int i = 0; i <= text.Length; i++)
        {
            // …koniec tekstu albo linii…
            if (i == text.Length || text[i] == '\n')
            {
                // …linia bez \r na końcu…
                yield return (start, text[start..i].TrimEnd('\r'));
                // …następna.
                start = i + 1;
            }
        }
    }

    // Numer zadania na początku linii: „1.”, „2)”, „Zad. 3”, „Zadanie 4:”.
    [GeneratedRegex(@"^\s*(?:Zad(?:anie)?\.?\s*(?<n>\d+)\s*[.):]?|(?<n>\d+)\s*[.)](?!\d))", RegexOptions.IgnoreCase)]
    private static partial Regex Number();

    // Wielokropek z opcjonalnym numerem równania.
    [GeneratedRegex(@"(?:…|\.{3})\s*(?:\(\d+\))?")]
    private static partial Regex Ellipsis();

    // Nawias bez nawiasów w środku.
    [GeneratedRegex(@"\(([^()]*)\)")]
    private static partial Regex Group();

    // Słowo z co najmniej czterech liter.
    [GeneratedRegex(@"\p{L}{4,}")]
    private static partial Regex Word();

    // Kilka spacji.
    [GeneratedRegex(@"[ \t]+")]
    private static partial Regex Spaces();
}
