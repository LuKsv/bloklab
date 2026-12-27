// Biblioteki: kolekcje, liczby, tekst, wyrażenia regularne i błędy zapisu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// The <c>.zad</c> file (LWE-013): UTF-8 text with the first line <c># BlokLab zadania 1</c>, a title line <c>tytuł: …</c>,
/// settings (<c>postać: sin-cos</c>), then the tasks as the user writes them (numbers and headings as in
/// <see cref="TaskSetParser"/>), each optionally followed by lines <c>oczekiwane: …</c> as in <c>.blok</c>. Lines starting
/// with <c>#</c> are comments. A text without the first line is read as version 0 (a set typed or pasted by hand); a newer
/// version than this program knows is refused with a Polish message.
/// </summary>
// Odczyt i zapis plików .zad; klasa statyczna (generator wyrażeń wymaga partial).
public static partial class TaskFileFormat
{
    /// <summary>The version of the format this program writes.</summary>
    // Bieżąca wersja formatu.
    public const int Version = 1;

    /// <summary>The values of the setting <c>postać</c> the program knows (D28: e^(σt)(A cos ωt + B sin ωt)).</summary>
    // Znane wartości ustawienia „postać”.
    public static readonly ImmutableArray<string> Forms = ["sin-cos"];

    /// <summary>Reads <paramref name="text"/>; false with a Polish message and its place when the file is wrong.</summary>
    // Czyta plik .zad; przy błędzie zwraca opis z pozycją.
    public static bool TryRead(string text, [NotNullWhen(true)] out TaskFile? file, [NotNullWhen(false)] out ParseError? error)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Na razie brak.
        file = null;
        // Bez znacznika kolejności bajtów.
        text = text.TrimStart('﻿');
        // Tekst zadań: linie inne niż zadania zastąpione spacjami (pozycje zostają).
        var tasksText = new StringBuilder(text);
        // Wersja pliku (0: bez pierwszej linii).
        int version = 0;
        // Czy już była pierwsza niepusta linia.
        bool first = true;
        // Tytuł.
        string title = "";
        // Ustawienia.
        var settings = ImmutableSortedDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        // Oczekiwane wyniki z pozycją linii.
        var expected = new List<(int Position, string Value)>();
        // Każda linia…
        foreach ((int index, string line) in Lines(text))
        {
            // …bez spacji na brzegach…
            string trimmed = line.Trim();
            // …pusta linia…
            if (trimmed.Length == 0)
            {
                // …dalej.
                continue;
            }

            // …pierwsza linia z wersją…
            if (first && Header().Match(trimmed) is { Success: true } header)
            {
                // …wersja; błąd…
                if (!TryVersion(header.Groups[1].Value.Trim(), index, out version, out error))
                {
                    // …porażka.
                    return false;
                }
            }
            // …komentarz…
            else if (trimmed.StartsWith('#'))
            {
                // …pomijamy.
            }
            // …oczekiwany wynik…
            else if (ExpectedLine().Match(trimmed) is { Success: true } result)
            {
                // …zapamiętujemy.
                expected.Add((index, result.Groups[1].Value.Trim()));
            }
            // …ustawienie…
            else if (Setting().Match(trimmed) is { Success: true } setting)
            {
                // …klucz małymi literami…
                string key = setting.Groups[1].Value.ToLowerInvariant();
                // …wartość…
                string value = setting.Groups[2].Value.Trim();
                // …tytuł…
                if (key == "tytuł")
                {
                    // …zapamiętujemy.
                    title = value;
                }
                // …nieznana postać…
                else if (!Forms.Contains(value))
                {
                    // …błąd z listą znanych.
                    error = new ParseError(index + setting.Groups[2].Index + (line.Length - line.TrimStart().Length), $"Nieznana postać wyniku „{value}”. Można wpisać: {string.Join(", ", Forms)}.");
                    // …porażka.
                    return false;
                }
                // …postać.
                else
                {
                    // …zapamiętujemy.
                    settings[key] = value;
                }
            }
            // …treść zadań: zostaje.
            else
            {
                // …nie pierwsza.
                first = false;
                // …dalej.
                continue;
            }

            // Linia nie należy do zadań: spacje w jej miejscu.
            Blank(tasksText, index, line.Length);
            // Już nie pierwsza.
            first = false;
        }

        // Zadania.
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split(tasksText.ToString());
        // Brak zadań…
        if (tasks.Count == 0)
        {
            // …błąd.
            error = new ParseError(0, "W pliku nie ma żadnego zadania. Każde zadanie zacznij od numeru, np. „1.”, „2)” albo „Zad. 3”.");
            // …porażka.
            return false;
        }

        // Wyniki przypisane do zadań.
        var results = tasks.Select(_ => ImmutableArray.CreateBuilder<string>()).ToList();
        // Każdy wynik…
        foreach ((int position, string value) in expected)
        {
            // …ostatnie zadanie przed nim…
            int owner = -1;
            // …szukamy od początku…
            for (int i = 0; i < tasks.Count && tasks[i].Start < position; i++)
            {
                // …zadanie przed wynikiem.
                owner = i;
            }

            // …przed pierwszym zadaniem…
            if (owner < 0)
            {
                // …błąd.
                error = new ParseError(position, "Linia „oczekiwane” stoi przed pierwszym zadaniem. Wpisz ją pod zadaniem, którego dotyczy.");
                // …porażka.
                return false;
            }

            // …dopisujemy.
            results[owner].Add(value);
        }

        // Plik.
        file = new TaskFile(title, settings.ToImmutable(), [.. tasks.Select((task, i) => new FileTask(task, results[i].ToImmutable()))]) { SourceVersion = version };
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    /// <summary>Writes <paramref name="file"/> in the current version; <see cref="TryRead"/> reads it back to the same tasks.</summary>
    // Zapisuje zestaw jako tekst pliku .zad.
    public static string Write(TaskFile file)
    {
        // Plik nie może być null.
        ArgumentNullException.ThrowIfNull(file);
        // Tekst.
        var text = new StringBuilder();
        // Pierwsza linia z wersją.
        text.Append("# BlokLab zadania ").Append(Version.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        // Tytuł…
        if (file.Title.Length > 0)
        {
            // …linia.
            text.Append("tytuł: ").Append(file.Title).Append("\r\n");
        }

        // Ustawienia.
        foreach ((string key, string value) in file.Settings)
        {
            // …linia.
            text.Append(key).Append(": ").Append(value).Append("\r\n");
        }

        // Ostatni nagłówek.
        string? heading = null;
        // Każde zadanie…
        foreach (FileTask task in file.Tasks)
        {
            // …odstęp…
            text.Append("\r\n");
            // …nowy nagłówek…
            if (task.Task.Heading is { } next && next != heading)
            {
                // …linia z dwukropkiem.
                text.Append(next).Append(":\r\n");
            }

            // Zapamiętujemy nagłówek.
            heading = task.Task.Heading ?? heading;
            // Numer i treść (kolejne linie bez zmian).
            text.Append(task.Task.Number.ToString(CultureInfo.InvariantCulture)).Append(". ").Append(task.Task.Text.Replace("\n", "\r\n", StringComparison.Ordinal)).Append("\r\n");
            // Oczekiwane wyniki.
            foreach (string result in task.Expected)
            {
                // …linia.
                text.Append("oczekiwane: ").Append(result).Append("\r\n");
            }
        }

        // Wynik.
        return text.ToString();
    }

    // Numer wersji z pierwszej linii.
    private static bool TryVersion(string number, int position, out int version, [NotNullWhen(false)] out ParseError? error)
    {
        // Bez numeru: wersja 1.
        version = Version;
        // Bez błędu.
        error = null;
        // Brak numeru…
        if (number.Length == 0)
        {
            // …wersja 1.
            return true;
        }

        // Nie liczba…
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out version) || version < 1)
        {
            // …błąd.
            error = new ParseError(position, $"Nie rozumiem numeru wersji „{number}” w pierwszej linii. Pierwsza linia ma postać: # BlokLab zadania {Version}.");
            // …porażka.
            return false;
        }

        // Nowsza wersja…
        if (version > Version)
        {
            // …błąd.
            error = new ParseError(position, $"Ten plik zapisała nowsza wersja programu (format {version}), a ta zna format {Version}. Zaktualizuj BlokLab, żeby go otworzyć.");
            // …porażka.
            return false;
        }

        // Znana wersja.
        return true;
    }

    // Zastępuje linię spacjami (pozycje reszty tekstu bez zmian).
    private static void Blank(StringBuilder text, int index, int length)
    {
        // Każdy znak…
        for (int i = index; i < index + length; i++)
        {
            // …spacja.
            text[i] = ' ';
        }
    }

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

    // Pierwsza linia: „# BlokLab zadania 1”.
    [GeneratedRegex(@"^#\s*BlokLab\s+zadania\b(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Header();

    // Oczekiwany wynik: „oczekiwane: f(t) = …” albo „oczekiwane f(t) = …”.
    [GeneratedRegex(@"^oczekiwane\s*(?::|\s)\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ExpectedLine();

    // Ustawienie: „tytuł: …” albo „postać: …”.
    [GeneratedRegex(@"^(tytuł|postać)\s*:\s*(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Setting();
}
