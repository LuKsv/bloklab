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
        """;

    public const string Ok = "OK";
    public const string MissingCommand = "Podaj polecenie. Wpisz „bloklab help”, żeby zobaczyć listę poleceń.";
    public const string UnknownCommand = "Nieznane polecenie „{0}”. Wpisz „bloklab help”, żeby zobaczyć listę poleceń.";
    public const string MissingFile = "Podaj plik .blok, np. „bloklab {0} examples/01-pojedyncza-petla.blok”.";
    public const string TooManyArguments = "Za dużo argumentów: „{0}”. Wpisz „bloklab help”, żeby zobaczyć poprawną składnię.";
    public const string FileNotFound = "Nie znaleziono pliku „{0}”. Sprawdź ścieżkę.";
    public const string FileUnreadable = "Nie udało się odczytać pliku „{0}”: {1}";
    public const string ErrorCount = "Błędy w pliku {0}: {1}.";
}
