namespace BlokLab.Web;

/// <summary>All user-facing texts of the web app (Polish). Components never contain literal UI strings.</summary>
public static class Ui
{
    // Application
    public const string AppName = "BlokLab";
    public const string HomeLinkLabel = "BlokLab: strona główna";
    public const string MainMenuLabel = "Menu główne";
    public const string RepositoryUrl = "https://github.com/LuKsv/bloklab";
    public const string IssuesUrl = RepositoryUrl + "/issues/new";

    // Theme switch (top bar)
    public const string ThemeLabel = "Motyw";
    public const string ThemeSystem = "systemowy";
    public const string ThemeLight = "jasny";
    public const string ThemeDark = "ciemny";
    public const string ThemeToggleTitle = "Zmień motyw: systemowy, jasny, ciemny";

    // Error in a page (ErrorBoundary)
    public const string ErrorTitle = "Coś poszło nie tak. Twoja praca jest bezpieczna.";
    public const string ErrorHint = "Kliknij „Spróbuj ponownie”. Jeśli błąd się powtarza, skopiuj szczegóły i zgłoś problem.";
    public const string ErrorRetry = "Spróbuj ponownie";
    public const string ErrorReport = "Zgłoś problem na GitHubie";
    public const string ErrorDetailsSummary = "Szczegóły techniczne (do zgłoszenia błędu)";
    public const string ErrorDetailsLabel = "Szczegóły błędu do skopiowania";

    // Formulas (MathView)
    public const string CopyAsText = "Kopiuj jako tekst";
    public const string CopyAsLatex = "Kopiuj jako LaTeX";
    public const string Copied = "Skopiowano.";
    public const string CopyFailed = "Nie udało się skopiować. Zaznacz wzór i naciśnij Ctrl+C.";

    // Footer
    public const string FooterVersion = "wersja";
    public const string FooterCommit = "commit";
    public const string FooterCommitTitle = "Zobacz ten commit na GitHubie";

    // Home page ("/")
    public const string HomePageTitle = "BlokLab: schematy blokowe krok po kroku";
    public const string HomeHeading = "Schematy blokowe krok po kroku";
    public const string HomeLead =
        "Narysuj schemat blokowy, a BlokLab przekształci go krok po kroku, tak jak na zajęciach z automatyki, " +
        "i policzy transmitancję dokładnie, symbolicznie.";
    public const string HomeFeaturesHeading = "Co znajdziesz w BlokLab";
    public const string HomeFeatureSteps = "Przekształcenia schematu z nazwą reguły, wzorem i rysunkiem po każdym kroku.";
    public const string HomeFeatureCheck = "Wynik sprawdzony niezależnie: wzorem Masona i metodą równań.";
    public const string HomeFeatureBrowser = "Wszystko w przeglądarce, bez instalacji i bez serwera.";
    public const string HomeStatus = "Aplikacja jest w budowie. Edytor schematów pojawi się w kolejnych wersjach.";

    // Not found page
    public const string NotFoundPageTitle = "Nie ma takiej strony · BlokLab";
    public const string NotFoundHeading = "Nie ma takiej strony";
    public const string NotFoundText = "Sprawdź adres albo wróć na stronę główną.";
    public const string NotFoundHomeLink = "Wróć na stronę główną";
}
