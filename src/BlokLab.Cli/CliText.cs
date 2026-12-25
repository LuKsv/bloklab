// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary>Polish texts printed by the command-line tool.</summary>
// Napisy narzędzia konsolowego (wszystkie po polsku w jednym miejscu).
public static class CliText
{
    // Opis użycia.
    public const string Usage = """
        BlokLab: rozwiązywanie schematów blokowych zapisanych w BlokScript (.blok).

        Użycie:
          bloklab help                 ten opis
          bloklab version              wersja programu
          bloklab check <plik.blok>    sprawdza plik: składnię i poprawność schematu
          bloklab solve <plik.blok> [opcje]
                                       transmitancje wszystkich par wejście → wyjście
          bloklab test <folder>        sprawdza linie „oczekiwane” we wszystkich plikach .blok (Mason i Cramer)

        Opcje solve:
          --para Y/U                   tylko transmitancja od wejścia U do wyjścia Y
          --format unicode|text|latex  postać wzorów (text wczytuje się z powrotem jako wyrażenie)
          --metoda mason|rownania|cramer|przeksztalcenia
                                       metoda rozwiązania (domyślnie mason)
          --szczegoly                  pełny opis rozwiązania krok po kroku
        """;

    // Wynik poprawny.
    public const string Ok = "OK";
    // Brak polecenia.
    public const string MissingCommand = "Podaj polecenie. Wpisz „bloklab help”, żeby zobaczyć listę poleceń.";
    // Nieznane polecenie.
    public const string UnknownCommand = "Nieznane polecenie „{0}”. Wpisz „bloklab help”, żeby zobaczyć listę poleceń.";
    // Brak pliku.
    public const string MissingFile = "Podaj plik .blok, np. „bloklab {0} examples/01-pojedyncza-petla.blok”.";
    // Za dużo argumentów.
    public const string TooManyArguments = "Za dużo argumentów: „{0}”. Wpisz „bloklab help”, żeby zobaczyć poprawną składnię.";
    // Nie ma pliku.
    public const string FileNotFound = "Nie znaleziono pliku „{0}”. Sprawdź ścieżkę.";
    // Błąd odczytu pliku.
    public const string FileUnreadable = "Nie udało się odczytać pliku „{0}”: {1}";
    // Zła para.
    public const string InvalidPair = "Opcja --para wymaga postaci WYJŚCIE/WEJŚCIE, np. „--para Y/U”.";
    // Zły format.
    public const string InvalidFormat = "Nieznany format „{0}”. Dostępne: unicode, text, latex.";
    // Nieznana opcja.
    public const string UnknownOption = "Nieznana opcja „{0}”. Wpisz „bloklab help”, żeby zobaczyć listę opcji.";
    // Zła metoda.
    public const string InvalidMethod = "Nieznana metoda „{0}”. Dostępne: mason, rownania, cramer, przeksztalcenia.";
    // To nie wyjście.
    public const string NotAnOutput = "{0} nie jest wyjściem schematu. Wyjścia: {1}.";
    // To nie wejście.
    public const string NotAnInput = "{0} nie jest wejściem schematu. Wejścia: {1}.";
    // Układ osobliwy.
    public const string Singular = "Układ jest osobliwy, więc nie można wyznaczyć transmitancji.";
    // Dopisek o podstawieniu.
    public const string AfterSubstitution = "(po podstawieniu wartości)";
    // Brak folderu w argumentach.
    public const string MissingFolder = "Podaj folder z plikami .blok, np. „bloklab test examples”.";
    // Nie ma folderu.
    public const string FolderNotFound = "Nie znaleziono folderu „{0}”. Sprawdź ścieżkę.";
    // Brak plików .blok.
    public const string NoBlokFiles = "W folderze „{0}” nie ma plików .blok.";
    // Nieczytelny plik.
    public const string Unreadable = "Nie udało się odczytać pliku.";
    // Brak linii „oczekiwane”.
    public const string NoExpectations = "Plik nie ma żadnej linii „oczekiwane”, więc nie ma czego sprawdzić.";
    // Niezgodny wynik testu.
    public const string TestMismatch = "{0} ({1}): oczekiwane {2}, a wyszło {3}.";
    // Krótko: osobliwy.
    public const string SingularShort = "układ osobliwy";
    // Podsumowanie z błędami.
    public const string TestSummaryFailed = "{0}/{1} OK, pliki z błędami: {2}.";
    // Liczba błędów.
    public const string ErrorCount = "Błędy w pliku {0}: {1}.";
}
