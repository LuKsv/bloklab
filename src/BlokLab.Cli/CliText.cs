namespace BlokLab.Cli;

/// <summary>Polish texts printed by the command-line tool.</summary>
public static class CliText
{
    public const string Usage = """
        BlokLab: rozwiązywanie schematów blokowych zapisanych w BlokScript (.blok).

        Użycie:
          bloklab help                 ten opis
          bloklab version              wersja programu
          bloklab check <plik.blok>    sprawdza plik: składnię i poprawność schematu
          bloklab solve <plik.blok> [opcje]
                                       transmitancje wszystkich par wejście → wyjście

        Opcje solve:
          --para Y/U                   tylko transmitancja od wejścia U do wyjścia Y
          --format unicode|text|latex  postać wzorów (text wczytuje się z powrotem jako wyrażenie)
          --metoda mason|rownania|cramer
                                       metoda rozwiązania (domyślnie mason)
          --szczegoly                  pełny opis rozwiązania krok po kroku
        """;

    public const string Ok = "OK";
    public const string MissingCommand = "Podaj polecenie. Wpisz „bloklab help”, żeby zobaczyć listę poleceń.";
    public const string UnknownCommand = "Nieznane polecenie „{0}”. Wpisz „bloklab help”, żeby zobaczyć listę poleceń.";
    public const string MissingFile = "Podaj plik .blok, np. „bloklab {0} examples/01-pojedyncza-petla.blok”.";
    public const string TooManyArguments = "Za dużo argumentów: „{0}”. Wpisz „bloklab help”, żeby zobaczyć poprawną składnię.";
    public const string FileNotFound = "Nie znaleziono pliku „{0}”. Sprawdź ścieżkę.";
    public const string FileUnreadable = "Nie udało się odczytać pliku „{0}”: {1}";
    public const string InvalidPair = "Opcja --para wymaga postaci WYJŚCIE/WEJŚCIE, np. „--para Y/U”.";
    public const string InvalidFormat = "Nieznany format „{0}”. Dostępne: unicode, text, latex.";
    public const string UnknownOption = "Nieznana opcja „{0}”. Wpisz „bloklab help”, żeby zobaczyć listę opcji.";
    public const string InvalidMethod = "Nieznana metoda „{0}”. Dostępne: mason, rownania, cramer.";
    public const string NotAnOutput = "{0} nie jest wyjściem schematu. Wyjścia: {1}.";
    public const string NotAnInput = "{0} nie jest wejściem schematu. Wejścia: {1}.";
    public const string Singular = "Układ jest osobliwy, więc nie można wyznaczyć transmitancji.";
    public const string AfterSubstitution = "(po podstawieniu wartości)";
    public const string ErrorCount = "Błędy w pliku {0}: {1}.";
}
