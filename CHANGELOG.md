# Zmiany

Wszystkie istotne zmiany w BlokLab. Format: [Keep a Changelog](https://keepachangelog.com/pl/1.1.0/), wersje: [SemVer](https://semver.org/lang/pl/).
Numer wersji jest w `Directory.Build.props` (`Version`); stopka aplikacji pokazuje wersję i commit, z którego zbudowano stronę.

## [Niewydane]

## [0.1.0] - 2026-12-08

Pierwsza wersja publiczna (tag `v0.1.0`). Na razie bez rozpowszechniania (docs/DECISIONS.md D14).

### Dodane
- Edytor schematów blokowych: paleta z ikonami (wejście, wyjście, blok, sumator, rozgałęzienie), skróty klawiszowe (`?` pokazuje listę), przeciąganie, łączenie przewodów, szybki łańcuch (U, G, S, Y) i szybkie sprzężenie (H), menu kontekstowe, zaznaczanie i usuwanie przewodów, cofnij i ponów, schowek z BlokScript.
- Przewody prowadzone same (linie prostopadłe, osobne tory sprzężeń, omijanie elementów) i auto-układ (przycisk „Uporządkuj”).
- Sprawdzanie schematu na żywo: niepodłączone porty, lista problemów, klik przenosi do elementu.
- Widok tekstowy BlokScript (Ctrl+E), zsynchronizowany z rysunkiem w obie strony; strona „Tekst” do rozwiązywania z tekstu.
- Rozwiązanie (Ctrl+Enter) w zakładkach: Wynik (wybór pary, wynik w symbolach i po podstawieniu wartości, kopiowanie jako tekst, LaTeX i MathML), Mason (ścieżki, pętle, pętle niestykające się, Δ, Δk; najechanie podświetla ścieżkę lub pętlę na schemacie), Równania (podstawianie krok po kroku i wzory Cramera z macierzą).
- Każdy wynik sprawdzony dwiema metodami (Mason i Cramer); przy niezgodności żaden wynik nie jest pokazywany.
- Przypadki brzegowe: układ osobliwy (Δ = 0, także dopiero po podstawieniu wartości), brak drogi (wynik 0), długie wzory przewijane w poziomie.
- 20 przykładów (strona „Przykłady”), w tym 5 zadań z kolokwium.
- Program w terminalu `BlokLab.Cli`: `check`, `solve` (formaty unicode, text, latex; metody mason, rownania, cramer), `test` (sprawdza oczekiwania w plikach `.blok`).
- Rozwiązanie .NET 10: projekty Algebra, Engine, Cli, Web (Blazor WebAssembly) i testy (xUnit v3).
- Wspólne ustawienia kompilacji (ostrzeżenia = błędy) i styl kodu sprawdzany w buildzie.
- CI na GitHub Actions: spójność planu, build, testy z podsumowaniem.
- Szkielet aplikacji: pasek górny, strona główna z opisem projektu, motyw jasny i ciemny.
- Publikacja na GitHub Pages: https://luksv.github.io/bloklab/
- Wersja i commit w stopce aplikacji.

### Znane braki
- Zakładka „Krok po kroku” (przekształcenia schematu z rysunkiem po każdym kroku) jeszcze nie działa.
- Nie ma jeszcze rozpoznawania schematu ze zdjęcia (kamień M8).
- Nie ma jeszcze wersji Windows Forms (kategoria WIN).
- Etykiety sygnałów na przewodach, obsługa dotyku i styl sumatora z zaczernionym polem są w planie (M7).
