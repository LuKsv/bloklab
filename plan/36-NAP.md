# NAP — Naprawy po audycie (2026-12-17)

Cel: usunąć błędy i niedoróbki znalezione w przeglądzie całego programu (silnik Laplace’a na ponad 150 równaniach, edytor wzorów, zrzuty wszystkich okien w obu motywach, 32 przykłady schematów, testy, kod). Każdy krok opisuje, co jest źle (dowód z przeglądu) i jak to poprawić. Kolejność: najpierw poprawność matematyczna, potem stabilność testów, wygoda wpisywania, okno Laplace’a, okno schematów, pozostałe okna, porządek w kodzie i dokumentach.
Zasady: AGENTS.md (poprawność matematyczna ponad wszystko, D20/D22 dla przewodów, napisy w `Ui.cs`, wzorce Approved tylko za zgodą użytkownika). Kroki dotyczą obecnego kodu (`OdeParser`, `OdeSolver`, `EquationEditor`, okna Forms); ogólne kroki z LTR/LRR zostają i mogą z nich korzystać.

## A. Poprawność matematyczna (Laplace)

- [x] **NAP-001** Warunek w innym punkcie niż 0 nie może być cicho brany za x(0) — M14
  Zrób: dziś `x' + x = 0, x(1) = 2` daje wynik 2e^(−t), czyli warunek z t = 1 jest traktowany jak x(0). `OdeParser` ma przyjmować tylko punkt 0, 0+, 0⁺, 0- i 0⁻; inny punkt zgłasza po polsku: „Program rozwiązuje zagadnienie początkowe: warunki podaj w t = 0, np. x(0) = 2.” z pozycją liczby.
  Gotowe, gdy: testy parsera (x(1), x(2), x'(1/2), x(-1) dają komunikat; x(0), x(0+), x(0⁺), x(0-) przechodzą); test okna: komunikat pod podglądem i brak rozwiązania.

- [x] **NAP-002** Potęga potęgi: `e^t^2` to e^(t²), nie e^(2t) — M14
  Zrób: dziś `e^t^2` jest czytane jak (e^t)^2 i rozwiązywane jako e^(2t). Na kartce wykładnik potęgi jest prawostronnie łączny. W tokenizerze/parserze i w `EquationDocument.Load` przyjmij łączność prawostronną (a^b^c = a^(b^c)); dla e^(t²) parser zgłasza istniejący komunikat o wykładniku a·t. Dopisz regułę do docs/DSL.md §10.
  Gotowe, gdy: testy parsera (`e^t^2` → błąd wykładnika, `t^2^1` → t², `2^3^2` = 512) i edytora (Load wstawia wykładnik w wykładniku); żaden istniejący wzorzec się nie zmienia.

- [x] **NAP-003** Ułamek za nawiasem funkcji: rysunek musi zgadzać się z obliczeniem — M14
  Zrób: pisząc `sin(t)/2` albo `1(t)/2`, edytor bierze do licznika tylko `(t)`, więc rysuje sin(t/2), a parser liczy ½·sin t. `OperandStart` w `EquationDocument` ma brać razem z nawiasem nazwę funkcji przed nim (sin, cos, sinh, cosh, exp, e^…, 1, δ) i wszystkie czynniki bez operatora (`2sin(t)`). To samo przy wczytywaniu tekstu.
  Gotowe, gdy: testy (`sin(t)/2` → licznik sin(t), `2sin(3t)/5` → licznik 2sin(3t), `1(t)/2` → licznik 1(t), `(t+1)/2` jak dotąd); dla każdego przypadku tekst z `ToText` i rysunek oznaczają to samo (test: parser z `ToText` daje to samo drzewo co tekst wpisany ręcznie).

- [x] **NAP-004** Domyślne warunki zerowe pokazane jako założenie — M14
  Zrób: gdy użytkownik nie poda warunku, krok „Dane” pokazuje „x(0⁺) = 0”, jakby był dany. Dopisz w kroku i w polu warunku uwagę „(nie podano, przyjmujemy 0)”; w oknie puste pole ma szary napis „0 (domyślnie)”.
  Gotowe, gdy: test silnika (tekst kroku zawiera uwagę tylko dla warunków niepodanych) i test okna (napis zastępczy pola).

- [x] **NAP-005** Założenia o parametrach wypisane konkretnie — M14
  Zrób: przy `x' + a x = e^(-b t)` wynik 1/(a − b)·(…) jest prawdziwy tylko dla a ≠ b, a krok „Dane” mówi ogólnie „zakładamy, że wyrażenia, przez które dzielimy, nie są zerem”. `OdeSolver` zbiera mianowniki zależne od parametrów (z rozkładu i współczynników) i wypisuje je w kroku: „Zakładamy: a ≠ b, R ≠ 0, L ≠ 0.” (czynniki nierozkładalne, posortowane, bez powtórzeń).
  Gotowe, gdy: testy (RL: R ≠ 0, L ≠ 0; e^(−bt): a ≠ b; oscylator: ω ≠ 0); kolejność stała.

- [x] **NAP-006** Druga metoda sprawdzenia widoczna w krokach — M14
  Zrób: nagłówek mówi „Zgodne metody: warunki początkowe, podstawienie do równania”, ale krok „Sprawdzenie” pokazuje tylko warunki początkowe. Dopisz w kroku 8 podstawienie wyniku do równania (pochodne, lewa strona po uproszczeniu = prawa strona), jak na zajęciach; nagłówek popraw na „Sprawdzone: warunki początkowe i podstawienie do równania” (bez dziwnego „ℒ{x(t)} = X(s)” na końcu).
  Gotowe, gdy: test (dla 5 przykładów z menu krok sprawdzenia zawiera linię lewej strony równą prawej); wzorce tekstów zatwierdzone przez użytkownika, jeśli się zmieniają.

- [x] **NAP-007** Limit rzędu równania — M14
  Zrób: `x'''''''''''''''''''''' + x = 0` (rząd 23) jest przyjmowane, okno robi 23 pola warunków, a silnik może liczyć bardzo długo. Ustal limit (np. rząd 8) w `OdeParser` z komunikatem „Program rozwiązuje równania do rzędu 8. Sprawdź liczbę primów.”; zapisz limit w docs/DSL.md §10.
  Gotowe, gdy: testy (rząd 8 przechodzi, rząd 9 komunikat); test wydajności rzędu 8 < 1 s.

- [x] **NAP-008** Rezonans: wielokrotne pary zespolone w `OdeSolver` — M14
  Zrób: `x'' + x = sin(t)`, `x'' + 4x = cos(2t)`, `x'' + 9x = sin(3t)`, `x'''' + 2x'' + x = 0`, `x'' + 2x' + 5x = e^(−t) sin(2t)` kończą się komunikatem „rezonans”. Dodaj odwrotną transformatę (s² + ω²)^−2 i ((s + a)² + ω²)^−2 (wzory z tablicy: t·sin, t·cos, sin − ωt·cos) z krokami w stylu zajęć; wynik z t·sin(ωt). Postać wyniku zgodna z D24 i docs/STYL.md. Ogólny krok w LRR-012.
  Gotowe, gdy: testy dla 5 równań z dowodu: wynik spełnia równanie i warunki (podstawienie dokładne) oraz zgadza się z symulacją numeryczną; komunikatu „rezonans” nie ma dla rzędu ≤ 4.

- [x] **NAP-009** Pierwiastki niewymierne (decyzja: postać wyniku) — M14
  Zrób: `x'' + 2x = 0` (ω = √2), `x'' + 3x = 1`, `x'' + x' + x = 0` (ω = √3/2), `x''' + x = 0`, `x''' − x = 1`, `x'' + 0,001x = 0` dziś się nie rozwiązują. Przedstaw 2–3 opcje (dokładnie z √: liczby a + b√d w `Algebra`; postać z √ tylko w wyświetlaniu, liczenie w ciele rozszerzonym; przybliżenie dziesiętne z uwagą) z rekomendacją; po wyborze zrób dla trójmianów kwadratowych i biegunów rzeczywistych postaci ±√d. Decyzję zapisz w docs/DECISIONS.md. Powiązane: LTR-016.
  Gotowe, gdy: decyzja zapisana; 6 równań z dowodu ma wynik sprawdzony podstawieniem (dokładnie albo z jawną dokładnością) i numerycznie.

- [x] **NAP-010** Oscylator z parametrami: ω = √(k/m) wprowadzane samo — M14 — po: NAP-009
  Zrób: `m x'' + k x = 0` i `m x'' + b x' + k x = F` kończą się komunikatem „wprowadź nowy parametr ω”. Dla trójmianu as² + c (a, c parametry) program sam wprowadza ω² = c/a z uwagą „oznaczmy ω = √(k/m)”, a wynik zapisuje przez ω; dla postaci `x'' + 2ζω x' + ω² x` (klasyczny człon II rzędu) rozpoznaje ζ i ω i rozwiązuje przypadek ζ < 1 z ω_d = ω√(1 − ζ²) (z założeniem 0 < ζ < 1 w kroku „Dane”).
  Gotowe, gdy: testy (oba równania z dowodu i postać z ζ dają wynik; po podstawieniu liczb zgodny z rozwiązaniem liczbowym); założenia wypisane (NAP-005).

- [x] **NAP-011** Iloczyny w wymuszeniu: t·sin, sin·cos, sin² — M14
  Zrób: `x'' + x = t sin(t)`, `y' + y = sin(t) cos(t)`, `y' + y = sin(t)^2` dają „takiego iloczynu nie ma w tablicy”. Dodaj do tablicy t·sin ωt, t·cos ωt, tⁿ·e^(at)·sin/cos oraz przekształcenie sin·cos = ½ sin 2t, sin² = ½ − ½ cos 2t, cos² = ½ + ½ cos 2t jako krok z nazwą wzoru trygonometrycznego.
  Gotowe, gdy: testy (3 równania z dowodu i 4 transformaty z tablicy sprawdzone pochodną/podstawieniem); krok pokazuje użyty wzór.

- [x] **NAP-012** Skok opóźniony 1(t − τ) i impuls δ(t) w równaniach — M14 — po: NAP-008
  Zrób: `y' + y = 1(t-1)` i `y' + y = δ(t)` dają „jeszcze nie rozwiązuje”. Dodaj e^(−sτ) w X(s) i wynik z 1(t − τ) (twierdzenie o przesunięciu) oraz ℒ{δ} = 1 z uwagą o skoku warunku w 0⁺. Ogólne kroki: LTR-017, LRR-013.
  Gotowe, gdy: testy (oba równania, wynik sprawdzony przedziałami i numerycznie); docs/DSL.md uzupełnione.

## B. Komunikaty i zapis zadań

- [x] **NAP-013** Podwójne „==” i inne literówki z dokładnym komunikatem — M14
  Zrób: `x' + x == 0` daje „Po lewej stronie „=” czegoś brakuje”, co myli. Rozpoznaj „==” („Wpisz jeden znak =”), `x(t)'` („Zapisz pochodną jako x'(t) albo x'”), `x'(0)` w środku równania („Warunek początkowy oddziel przecinkiem od równania”), `1e5` („Zapis 1e5 nie jest obsługiwany: wpisz 100000”), samo `e` („e to liczba niewymierna, jak π…”).
  Gotowe, gdy: test na każdy przypadek z dokładnym tekstem i pozycją.

- [x] **NAP-014** Operator d/dt przed funkcją — M14
  Zrób: `d/dt x + x = 0` (w edytorze ułamek d nad dt) daje komunikat o dzieleniu. Rozpoznaj `d/dt x`, `d/dt(x)` i `d²/dt² x` jako pochodną (także z drzewa ułamka edytora) albo daj komunikat z podpowiedzią „Zapisz dx/dt albo x'”.
  Gotowe, gdy: testy parsera i edytora (wpisanie d/dt x rozwiązuje się jak x').

- [x] **NAP-015** Klamry {} jako nawiasy w wykładniku — M14
  Zrób: wklejenie `3e^{-2t}` (zapis jak w LaTeX) daje w edytorze `3e^(){-2t}` i błąd nawiasu. `EquationDocument.Load` (i tokenizer) traktują `^{…}` jak `^(…)`; inne klamry dają komunikat „Użyj zwykłych nawiasów ( ).”
  Gotowe, gdy: testy (`e^{-2t}`, `t^{2}` wczytują się jako wykładniki; `{x}` daje komunikat).

- [x] **NAP-016** Druga litera jako parametr: ostrzeżenie zamiast zgadywania — M14
  Zrób: `x' + y = 0` rozwiązuje się jako −y·t (y jest parametrem), choć student zwykle myli niewiadome. Gdy parametr jest jedną małą literą typową dla funkcji (x, y, z, u, v, w, i, q), pokaż pod podglądem ostrzeżenie „y traktuję jako stałą. Jeśli to funkcja, zapisz y(t) albo y′ (wtedy to układ równań).”
  Gotowe, gdy: test (ostrzeżenie dla x' + y = 0, brak dla L i' + R i = E).

- [x] **NAP-017** Pozycja błędu wskazana w edytorze wzorów — M14
  Zrób: `ParseError.Position` liczy znaki tekstu z `ToText` (np. `(1)/(2)`), a nie to, co widać. Dodaj w `EquationDocument` mapowanie pozycji tekstu na miejsce w drzewie; `EquationEditor` podkreśla falką element z błędem (kolor `HlReplaced`) i klik w komunikat przenosi tam kursor. Powiązane: LDZ-004.
  Gotowe, gdy: testy mapowania (pozycje w ułamku, wykładniku, po spacji) i testy kontrolki (falka pod właściwym elementem).

## C. Edytor wzorów (wygoda pisania)

- [x] **NAP-018** Wyjście z mianownika i wykładnika przy pisaniu jak w Wordzie — M14
  Zrób: dziś po `/` albo `^` wszystko, co się dalej pisze, trafia do mianownika lub wykładnika: `x'/2+x=1` daje x′/(2+x=1) i błąd, `t/2+1` daje t/(2+1). Jak w Wordzie: w prostym mianowniku/wykładniku (bez nawiasu otwartego) znak `+`, `−` (nie na początku), `=`, `,`, `;` i spacja kończą ułamek/wykładnik i są wpisywane za nim; w nawiasie zostają w środku. Dokumentuj w podpowiedzi.
  Gotowe, gdy: testy (`x'/2+x=1` → (x′)/(2) + x = 1; `e^-2t + 1` → e^(−2t) + 1; `e^(-2t+1)` zostaje w wykładniku; `(t+1)/(2+s)` bez zmian) i test okna, że każde z równań się rozwiązuje.

- [x] **NAP-019** Zaznaczanie w edytorze wzorów — M14
  Zrób: nie da się zaznaczyć fragmentu. Dodaj zaznaczenie w obrębie wiersza: Shift+strzałki, Shift+Home/End, przeciąganie myszą, dwuklik (słowo/liczba), Ctrl+A (całe równanie); zaznaczenie podświetlone kolorem akcentu; pisanie zastępuje zaznaczenie, Backspace/Delete je usuwa, `/` i przycisk a/b robią ułamek z zaznaczenia (zaznaczenie do licznika), nawias z przybornika obejmuje zaznaczenie.
  Gotowe, gdy: testy modelu (`EquationDocument.Selection`) i kontrolki (rysowanie zaznaczenia, zastępowanie).

- [x] **NAP-020** Cofnij i ponów w edytorze wzorów — M14 — po: NAP-019
  Zrób: Ctrl+Z / Ctrl+Y (i Ctrl+Shift+Z) nie działają. Historia zmian w `EquationDocument` (migawki tekstu i kursora, łączenie wpisywanych znaków w jedną zmianę, limit 200); menu Edycja okna Laplace’a dostaje Cofnij/Ponów z tymi skrótami.
  Gotowe, gdy: testy (pisanie słowa cofa się jednym krokiem, ułamek z przybornika osobnym, ponów po cofnij, nowa zmiana czyści ponów).

- [x] **NAP-021** Kopiuj, wytnij, wklej bez błędów schowka — M14 — po: NAP-019
  Zrób: `EquationEditor` woła `Clipboard.SetText/GetText` bezpośrednio, więc zajęty schowek wyrzuca wyjątek i okno „Coś poszło nie tak”; na pustym polu Ctrl+C wkłada do schowka spację. Użyj `WindowsClipboard` (z obsługą błędu i komunikatem na pasku), kopiuj zaznaczenie (albo całość bez zaznaczenia), dodaj Ctrl+X i menu kontekstowe (Wytnij, Kopiuj, Wklej, Zaznacz wszystko, Wyczyść); kopiowany tekst w zapisie „jak na kartce” (`1/2`, `e^(-t)`), nie `(1)/(2)`.
  Gotowe, gdy: testy z wstrzykniętym schowkiem (błąd schowka nie wyrzuca wyjątku, pusty nie kopiuje spacji, Ctrl+X usuwa zaznaczenie, tekst kopiowany ma postać ładną).

- [x] **NAP-022** Skoki o słowo i usuwanie słowa — M14
  Zrób: brakuje Ctrl+←/→ (przez liczbę, nazwę, ułamek jako całość) i Ctrl+Backspace/Ctrl+Delete.
  Gotowe, gdy: testy modelu dla każdego skrótu w wierszu głównym i w ułamku.

- [x] **NAP-023** Spacje i operatory: jeden odstęp, nie dwa — M14
  Zrób: wpisane spacje obok `+`, `=` dodają drugi odstęp, więc „x″  +  4x′” jest rozstrzelone, a kilka spacji daje dziurę. Przy rysowaniu pomiń szerokość spacji sąsiadującej z operatorem i łącz kolejne spacje w jedną; tekst dla parsera bez zmian.
  Gotowe, gdy: test układu (szerokość „x + 1” wpisanego ze spacjami = bez spacji; `K 1(t)` dalej ma odstęp).

- [x] **NAP-024** Primy jak w druku: x″ i x‴ zamiast dwóch osobnych kresek — M14
  Zrób: dwa i trzy apostrofy rysują się jako dwa/trzy osobne znaki ′ z odstępem. Rysuj ″ i ‴ (jeden znak, ściśle przy literze); w podglądzie i w rozwiązaniu (`MathView`) primy mają stać tuż przy literze, nie jak odległy wykładnik.
  Gotowe, gdy: testy układu (szerokość x″ < szerokość x′′ z dwóch znaków); migawka podglądu zatwierdzona.

- [x] **NAP-025** Pole nie skacze przy pierwszym ułamku — M14
  Zrób: po wstawieniu ułamka pole rośnie, a wszystko pod nim (podpowiedź, podgląd, warunki) przesuwa się w dół. Ustal minimalną wysokość pola na jeden poziom ułamka (licznik + mianownik) i rośnij dopiero przy ułamku w ułamku.
  Gotowe, gdy: test (wysokość pola z jednym ułamkiem = wysokość pustego pola).

- [x] **NAP-026** Długie równanie: widać, że coś jest poza polem — M14
  Zrób: przy długim równaniu pole przewija się w bok bez znaku, że część jest ukryta. Dodaj zanikanie przy krawędzi i strzałkę po stronie ukrytej części (klik przewija); kółko myszy z Shift przewija w bok. Rozważ zawijanie na drugi wiersz po przecinku warunków.
  Gotowe, gdy: testy (wskaźnik pojawia się tylko, gdy treść jest szersza niż pole; przewijanie kółkiem).

- [x] **NAP-027** Podpowiedź w pustym polu widoczna także z kursorem — M14
  Zrób: okno otwiera się z kursorem w polu, a podpowiedź „np. x'' + 4x' + 13x = 0” jest rysowana tylko bez fokusu, więc nikt jej nie widzi. Rysuj ją zawsze, gdy pole jest puste (z kursorem przed nią).
  Gotowe, gdy: test rysowania (pusty z fokusem: tekst podpowiedzi jest na bitmapie).

- [x] **NAP-028** Rozbicie ułamka bez utraty treści — M14
  Zrób: Backspace przy ułamku z treścią tylko wchodzi do środka; nie da się zamienić ułamka z powrotem na zwykły tekst. Backspace na początku licznika (pierwszy raz zaznacza cały ułamek, drugi raz) zamienia ułamek na `(licznik)/(mianownik)` w jednej linii; to samo dla wykładnika.
  Gotowe, gdy: testy modelu (rozbicie ułamka i wykładnika, cofnij przywraca).

- [x] **NAP-029** Nawias zamyka się sam — M14
  Zrób: wpisanie `(` nie dodaje `)`, a brak nawiasu daje błąd dopiero przy rozwiązaniu. Jak w edytorach: `(` wstawia parę z kursorem w środku, wpisanie `)` przed istniejącym nawiasem tylko go przeskakuje, Backspace za pustą parą usuwa obie.
  Gotowe, gdy: testy (pisanie `sin(3t)` daje dokładnie jedną parę; `(()` w tekście wklejonym nie jest poprawiane).

- [x] **NAP-030** Więcej liter greckich i funkcji w przyborniku — M14
  Zrób: przybornik ma tylko ω, α, τ; z klawiatury nie da się wpisać ζ, β, λ, φ, σ, Ω ani sinh/cosh. Dodaj przycisk „α β …” z listą liter (ζ, β, γ, δ, λ, μ, φ, σ, ψ, Ω) i skróty tekstowe (`\zeta` + spacja → ζ, `omega` + spacja → ω), oraz przyciski sinh, cosh. Nazwy w `Ui.cs`, podpowiedzi z odpowiednikiem klawiaturowym.
  Gotowe, gdy: testy (lista wstawia literę, zamiana `\zeta␣`), test UiText.

- [x] **NAP-031** Czytnik ekranu czyta wzór po ludzku — M14
  Zrób: `EditorAccessible.Value` zwraca tekst parsera z nawiasami „(1)/(2)”. Zwracaj czytelny opis („x bis plus 4 x prim … jedna druga”) z `TextFormatter` albo prosty zapis „1/2”; nazwa miejsca z kursorem („licznik”, „mianownik”, „wykładnik”) w `AccessibleDescription`.
  Gotowe, gdy: test dostępności (wartość bez „)/(”, opis miejsca kursora).

## D. Okno „Transformata Laplace’a”

- [x] **NAP-032** Warunki w równaniu i w polach: jedno źródło prawdy — M14
  Zrób: przy `x' + x = 0, x(0) = 1` wartość wpisana w pole (np. 5) jest po cichu nadpisywana jedynką z równania przy „Rozwiąż”, a warunki widać dwa razy. Wybierz zachowanie: warunki wpisane po przecinku przenoszą się do pól i znikają z równania (z animacją i komunikatem na pasku), a dalej edytuje się je w polach; pola mają pierwszeństwo.
  Gotowe, gdy: testy (przeniesienie, pole nie jest nadpisywane, cofnij przywraca tekst); test z dowodu daje wynik 5e^(−t).

- [x] **NAP-033** Pola warunków jako mały edytor wzorów — M14 — po: NAP-032
  Zrób: pola warunków to zwykłe TextBoxy (inna czcionka, ułamek tylko jako 1/2). Użyj `EquationEditor` w wersji jednowierszowej (bez przybornika), z tym samym wyglądem, Enter rozwiązuje, Tab przechodzi dalej.
  Gotowe, gdy: testy (ułamek w polu, parametry, Enter i Tab).

- [x] **NAP-034** Lewy panel przewija się i nie ucina „Rozwiąż” — M14
  Zrób: w oknie 800 × 560 przycisk „Rozwiąż (Enter)” jest ucięty, a przy równaniu rzędu 3 i więcej pola warunków wychodzą poza okno. Lewy panel z `AutoScroll` (przewijanie kółkiem), przycisk „Rozwiąż” przyklejony na dole panelu.
  Gotowe, gdy: test (przy 800 × 560 i rzędzie 4 przycisk jest w całości widoczny, ostatnie pole osiągalne przewinięciem).

- [x] **NAP-035** Szerokość paneli do zmiany i zapamiętana — M14
  Zrób: lewy panel ma stałą szerokość ~480 px także w oknie 1920 px; rozwiązanie w małym oknie jest ściśnięte. Rozdzielacz do przeciągania (min. 360 px po obu stronach), proporcja, rozmiar i położenie okna Laplace’a zapisane w ustawieniach (jak okno schematów).
  Gotowe, gdy: testy (zapis i odczyt ustawień, minimalne szerokości).

- [x] **NAP-036** Przycisk „Rozwiąż” nieaktywny przy pustym albo błędnym równaniu — M14
  Zrób: „Rozwiąż (Enter)” i pozycja menu są aktywne przy pustym polu i przy błędzie; klik daje tylko komunikat. Wyszarz je, gdy pole jest puste, ma puste miejsca albo błąd parsera (z podpowiedzią dlaczego).
  Gotowe, gdy: test (stan przycisku dla pustego, błędnego, poprawnego).

- [x] **NAP-037** Pusty „Podgląd” i porządek lewego panelu — M14
  Zrób: przy pustym polu nagłówek „Podgląd (tak program rozumie równanie)” stoi nad niczym; napis o warunkach ma inne wcięcie niż nagłówek. Ukryj nagłówek podglądu bez treści, wyrównaj wszystkie opisy do tej samej lewej krawędzi (`Theme.Space`).
  Gotowe, gdy: test (nagłówek ukryty przy pustym polu); migawka okna zatwierdzona.

- [x] **NAP-038** Pasek narzędzi z jednym napisem „Rozwiąż” — M14
  Zrób: pod menu jest osobny pasek z samym słowem „Rozwiąż” (wygląda na błąd). Zrób pasek jak w oknie schematów: ikony z podpisami Nowe, Otwórz, Zapisz, Cofnij, Ponów, przycisk akcentowy „Rozwiąż”, albo usuń pasek.
  Gotowe, gdy: test (pasek ma ikony z nazwami dostępności albo nie istnieje); migawka.

- [x] **NAP-039** Menu okna Laplace’a: brakujące pozycje — M14 — po: NAP-020, NAP-021
  Zrób: Plik ma tylko „Zmień dział” i „Zakończ”, Edycja tylko „Wyczyść zadanie”, Pomoc tylko „O dziale”; „Rozwiąż” nie ma skrótu w menu. Dodaj: Plik → Zapisz rozwiązanie jako PDF…, Drukuj…, Kopiuj wynik; Edycja → Cofnij, Ponów, Wytnij, Kopiuj, Wklej, Zaznacz wszystko; Zadanie → Rozwiąż (Enter, F5), Wyczyść; Pomoc → Skróty klawiszowe (F1), Zgłoś problem. Pozycje bez silnika (PDF) zależą od LDZ-018: do tego czasu ukryte.
  Gotowe, gdy: testy menu (kolejność, skróty, każda pozycja działa albo jest ukryta).

- [x] **NAP-040** Okno skrótów dla działu Laplace’a — M14 — po: NAP-039
  Zrób: okno „Skróty klawiszowe” zna tylko skróty płótna schematów. Rejestr skrótów działu Laplace’a (pisanie wzorów: `/`, `^`, strzałki, Enter, Ctrl+Z…), okno skrótów otwierane F1 z tego działu pokazuje ten rejestr.
  Gotowe, gdy: test (F1 w oknie Laplace’a pokazuje skróty edytora wzorów).

- [x] **NAP-041** Nagłówki kroków większe niż treść — M14
  Zrób: w rozwiązaniu nagłówki „1. Dane”, „2. Rozpiszemy…” są pisane mniejszą czcionką (~9 pt) niż tekst kroku (~13 pt), więc hierarchia jest odwrócona. Nagłówek kroku według skali pisma `ThemeLook.TypeScale` (lead/heading), tekst body; tytuł „Równanie różniczkowe rzędu 2” największy.
  Gotowe, gdy: test (rozmiar czcionki nagłówka > treści); migawka panelu rozwiązania zatwierdzona.

- [x] **NAP-042** Wynik nie powtarza się dwa razy — M14
  Zrób: na końcu rozwiązania jest „7. Wynik” w ramce, a pod „8. Sprawdzenie” jeszcze raz karta „Wynik” z tym samym wzorem. Zostaw jedno: wynik w ramce w kroku 7 i przypięty pasek wyniku u góry panelu (z kopiowaniem), bez drugiej karty na dole.
  Gotowe, gdy: test (wzór wyniku występuje raz w treści i raz w pasku u góry).

- [x] **NAP-043** „Dane” w zapisie użytkownika — M14
  Zrób: krok „Dane” pokazuje równanie już przekształcone: `1(t)` zamienione na 1, `½(z′ + z)` rozpisane na ½z′ + ½z. Pokaż najpierw równanie tak, jak je wpisano (z 1(t), z nawiasem), a przekształcenie jako osobną linię „po uporządkowaniu”.
  Gotowe, gdy: testy (oba przykłady z dowodu); wzorce tekstów zatwierdzone.

- [x] **NAP-044** Ładniejsze współczynniki przy parametrach — M14
  Zrób: dla `x' + a x = sin(ωt)` rozkład ma „(−ω/(a² + ω²)·s + aω/(a² + ω²))/(s² + ω²)”, a wynik powtarza 1/(a² + ω²) trzy razy. Wyłącz wspólny czynnik przed nawias (w rozkładzie i w wyniku: 1/(a² + ω²)·(ω e^(−at) − ω cos ωt + a sin ωt)); kolejność składników jak w przypadku liczbowym (najpierw stała i zanikające, potem drgania).
  Gotowe, gdy: testy postaci (wspólny czynnik wyłączony, kolejność stała); równoważność z dotychczasowym wynikiem.

- [x] **NAP-045** Zmiana motywu w oknie Laplace’a — M14
  Zrób: sprawdź i popraw, żeby przełączenie motywu (ustawienia, motyw systemowy) przemalowało całe okno: pole wzoru, przybornik, pola warunków, panel rozwiązania i podpowiedzi; dziś motyw ustawia się tylko przy otwarciu.
  Gotowe, gdy: test (zmiana palety w trakcie zmienia kolory wszystkich kontrolek, także `EquationEditor`).

- [x] **NAP-046** Ustawienia: „zawsze otwieraj” dla każdego działu i bez uciętego napisu — M14
  Zrób: w oknie Ustawienia ostatni napis jest ucięty („…bez ekranu wyb”) i dotyczy tylko „Schematów blokowych”, choć jest już dział Laplace’a. Napis z nazwą zapamiętanego działu (albo lista działów), zawijany; okno ustawień dostępne także z okna Laplace’a.
  Gotowe, gdy: testy (napis mieści się w oknie, dla Laplace’a pokazuje jego nazwę).

## E. Okno schematów blokowych

- [x] **NAP-047** Pasek wersji nad płótnem jest ucięty — M14
  Zrób: nad płótnem widać tylko „…owiedź” i „Sprawdź”: zakładki wersji i „Mój krok” są poza widokiem, a „Podpowiedź” obcięta (`StepCheckBar` w zbyt wąskim albo przesuniętym obszarze). Pasek ma zaczynać się przy lewej krawędzi płótna, mieścić wszystkie przyciski (zawijanie) i nie zasłaniać schematu; przy pustym schemacie może być ukryty.
  Gotowe, gdy: test (wszystkie przyciski paska są w całości w obszarze płótna przy 900 × 600 i 1280 × 800); migawka.

- [x] **NAP-048** Nagłówek „Rozwiązanie” niewidoczny przy pustym schemacie — M14
  Zrób: przy pustym schemacie w prawym panelu widać tylko kawałek nagłówka „Rozwiązanie” (ucięty/zasłonięty). Pokaż pełny nagłówek i pusty stan („Narysuj schemat i naciśnij Ctrl+Enter”).
  Gotowe, gdy: test (nagłówek widoczny w całości przy pustym schemacie).

- [x] **NAP-049** Przykład 07: przewód po krawędzi bloku G₂ — M14
  Zrób: w oknie schematów przykład 07 ma przewód biegnący po górnej krawędzi bloku G₂ i pionowy odcinek wzdłuż jego lewej krawędzi (D20). Popraw `AutoLayout`/router dla schematu startowego (nie tylko w krokach) i rozszerz `StepWireOverlapTests` (albo nowy test) na układ startowy wszystkich przykładów: żaden odcinek nie leży na krawędzi ani we wnętrzu bloku (z marginesem).
  Gotowe, gdy: nowy test dla 32 przykładów zielony; wzorce układów zatwierdzone przez użytkownika, jeśli się zmieniają.

- [x] **NAP-050** Przewód przez podpis bloku (przykład 25) — M14 — po: NAP-049
  Zrób: w przykładzie 25 poziomy przewód przecina podpis „G4” nad blokiem. Podpisy bloków (nazwy nad blokiem) są przeszkodą dla routera jak blok; test sprawdza też podpisy.
  Gotowe, gdy: test (żaden przewód nie przecina prostokąta podpisu w 32 przykładach).

- [x] **NAP-051** Objazdy dookoła wyjścia (przykłady 11 i 26) — M14 — po: NAP-049
  Zrób: w przykładzie 11 sprzężenie od G₂ do H₁ idzie w górę nad G₃, za wyjście Y i w dół; w 26 tor G₃ obchodzi wyjście Y dookoła. Router ma karać trasy wychodzące poza prostokąt schematu za wyjściem i wybierać krótszą trasę pod spodem; dopisz miarę „długość przewodów” do testu jakości układu.
  Gotowe, gdy: test (łączna długość przewodów 11 i 26 mniejsza niż dziś, żaden przewód nie wychodzi na prawo od wyjścia).

- [x] **NAP-052** Przewód tuż przy innym przewodzie (przykład 31) — M14 — po: NAP-049
  Zrób: w przykładzie 31 przewód od V schodzi do sumatora tuż nad przewodem Σ → G₁ (kilka pikseli). Minimalny odstęp równoległych przewodów i wejść sumatora (np. pół kratki), wejścia z góry rozłożone na różne miejsca obwodu.
  Gotowe, gdy: test odstępów (≥ pół kratki) dla 32 przykładów.

- [x] **NAP-053** Czytelne transmitancje w blokach liczbowych — M14
  Zrób: w przykładach 09, 12, 13, 20, 25, 30 wzór w bloku (np. 1/(s + 1)) jest malutki i nieczytelny, a podpis G1 nad blokiem duży. Wzór w bloku ma mieć co najmniej rozmiar zwykłego tekstu (blok rośnie na szerokość wzoru), strzałka kierunku nie zabiera miejsca wzorowi.
  Gotowe, gdy: test (wysokość cyfr wzoru w bloku ≥ 70% wysokości nazwy bloku przy powiększeniu 100%); migawki zatwierdzone.

- [x] **NAP-054** Ciasne sprzężenie jednostkowe pod blokami — M14 — po: NAP-049
  Zrób: w przykładach 09, 12, 30 przewód sprzężenia jednostkowego biegnie tuż pod dolną krawędzią bloków. Minimalny odstęp od bloku (np. 1 kratka) dla przewodów równoległych do krawędzi.
  Gotowe, gdy: test odstępu od bloków ≥ 1 kratka dla 32 przykładów.

- [x] **NAP-055** Małe okno: schemat za mały, wzory nieczytelne — M14
  Zrób: w oknie 900 × 600 schemat 07 jest dopasowany do bardzo małej skali (podpisy ~5 px). Ustal minimalną skalę dopasowania (np. 75%) z przewijaniem płótna zamiast dalszego zmniejszania; panel rozwiązania może się zwinąć do ikony, gdy okno jest wąskie.
  Gotowe, gdy: test (skala po dopasowaniu ≥ minimalnej, przewijanie dostępne).

- [x] **NAP-056** Zakładki rozwiązania mieszczą się w jednym rzędzie — M14
  Zrób: w oknie 1280 px zakładki „Wynik, Krok po kroku, Mason, Równania, Liczbowo” zawijają się do dwóch rzędów. Węższe zakładki (segmentowany pasek) albo przewijanie w poziomie, jeden rząd od 1024 px.
  Gotowe, gdy: test (jeden rząd przy szerokości panelu z domyślnego układu).

- [x] **NAP-077** Kroki przekształceń na stałym torze głównym — M14
  Zrób: rysunki kroków (to, co widzi użytkownik, `ClearerLayout`) układane wokół jednego toru głównego od wejścia do wyjścia liczonej transmitancji: tor w jednym prostym rzędzie, każdy element toru ma jedną kolumnę przez całe rozwiązanie, nowy blok staje w miejscu pierwszego zastąpionego, wejście i wyjście się nie ruszają; pętla, której pionowy przewód szedłby przez blok innej pętli, idzie na drugą stronę toru i zostaje po swojej stronie w kolejnych krokach (`StepSpineLayout`, `AutoLayout` z kotwicami).
  Gotowe, gdy: testy `StepSpineLayoutTests` dla 32 przykładów (wejście i wyjście w miejscu, tor prosty, kolumny stałe, D20 na rysunkach z programu).

- [x] **NAP-078** Pętla szersza niż odcinek toru (przykład 25) — M14 — po: NAP-077
  Zrób: w krokach 2–6 przykładu 25 łańcuch sprzężenia 5 → G4 → 3 → G5 → … jest szerszy niż odcinek toru między węzłem 5 a sumatorem 4, więc przewody owijają się wokół G4 i wychodzą za wyjście. Odcinek toru głównego między początkiem i końcem pętli ma się rozsunąć tak, żeby łańcuch zmieścił się pod nim (kolumny `StepSpineLayout`).
  Gotowe, gdy: test (w krokach 32 przykładów żaden blok pętli nie wystaje poza odcinek toru między jej końcami, żaden przewód nie wychodzi na prawo od wyjścia).

- [!] **NAP-079** Kopia bloku na gałęzi, nie na torze głównym (decyzja) — M14 — po: NAP-077
  Zrób: przy przenoszeniu odgałęzienia przed blok (przykład 11, krok 1) program przenosi gałąź prowadzącą do wyjścia Y, więc kopia G_z1 staje na torze głównym, a G₃ schodzi do pętli z H₂. Czytelniej: przenosić gałąź pętli (do H₂), żeby G₃ został na torze, a kopia była w pętli. Zmienia zatwierdzony tekst kroków 11 (`Approved/11.steps.txt`), więc wymaga zgody użytkownika.
  Gotowe, gdy: decyzja użytkownika; po zgodzie reguła woli gałąź, która nie prowadzi do wyjścia, i wzorce zatwierdzone.
  Blokada: czeka na decyzję użytkownika: (A) przenosić gałąź pętli (do H₂), G₃ zostaje na torze, zmiana `Approved/11.steps.txt` (zalecane); (B) zostawić jak jest.

- [!] **NAP-080** Przewód dochodzi do portu wzdłuż krawędzi własnego bloku — M14 — po: NAP-049
  Zrób: gdy wejście bloku jest zajęte z przodu, wyszukiwarka tras dochodzi do portu wzdłuż krawędzi tego bloku (np. przykład 22, kroki 2–4: przewód do H₁ sunie po jego prawej krawędzi). Przewód ma dochodzić do portu prostopadle; reguła krawędzi z NAP-049 obejmuje też bloki, które przewód łączy (poza samym portem).
  Gotowe, gdy: test (na rysunkach kroków i w układzie startowym 32 przykładów żaden przewód nie biegnie po krawędzi żadnego bloku).
  Blokada: w układzie startowym 07 i 11 blok H₂ stoi pod węzłem P1, więc każda trasa P1 → H₁ albo biegnie 1 jednostkę od bloków (łamie NAP-054), albo zjeżdża wzdłuż krawędzi H₁ (to, co zabrania ten krok). Potrzebna zmiana układu startowego (pętla H₂ nad torem, jak w krokach, `clearVerticals`), która zmienia zatwierdzony `Approved/layout-07.txt`: decyzja użytkownika.

- [x] **NAP-081** Przewody różnych sygnałów stykają się na rysunkach kroków — M14 — po: NAP-052
  Zrób: na rysunkach kroków (to, co pokazuje program) przewód kończy się na przewodzie innego sygnału albo w tym samym punkcie (np. 02 E/U krok 2: pętla H₁ schodzi wzdłuż własnej krawędzi do wejścia sumatora, w które wchodzi przewód od G_z1; podobnie 10, 14, 15, 19, 23, 25). Test `WireSpacingTests.Problems` rozszerzony na rysunki kroków.
  Gotowe, gdy: test (na rysunkach kroków 32 przykładów żaden przewód nie kończy się na przewodzie innego sygnału).

## F. Pozostałe okna

- [x] **NAP-057** Pola kodu: czcionka o stałej szerokości zamiast Cambria Math — M14
  Zrób: w oknach „Tekst” i „Zadania” pole BlokScript/danych ma czcionkę Cambria Math: ogromne odstępy między wierszami (~70 px), pogrubiony szeryf, widać 2 linie. Użyj Consolas (fallback Courier New) w rozmiarze body, z numerami wierszy jak w polu skryptu okna schematów.
  Gotowe, gdy: test (czcionka pól to font o stałej szerokości, w polu wysokości 180 px mieści się ≥ 8 wierszy).

- [x] **NAP-058** Marginesy pól: nie przy samej krawędzi okna — M14
  Zrób: w oknach Ćwiczenia, Zadania, Tekst, Obwody, Zdjęcie pola tekstowe i listy stykają się z lewą krawędzią okna (x ≈ 8 px), a etykiety i przyciski mają margines 22 px. Wspólny margines z `Theme.Space` dla wszystkich kontrolek tych okien; pola nie szersze niż czytelna szerokość (np. 720 px).
  Gotowe, gdy: test (lewa krawędź każdej kontrolki ≥ margines strony w 5 oknach).

- [x] **NAP-059** Pierwsze pole w „Obwody” bez ramki — M14
  Zrób: pole „Ramię szeregowe Z₁” jest rysowane bez górnej ramki (inaczej niż pole Z₂). Ten sam styl ramki dla obu pól (i we wszystkich oknach).
  Gotowe, gdy: test (oba pola mają ten sam `BorderStyle` i wysokość); migawka.

- [x] **NAP-060** Ćwiczenia: pusty stan i lista poziomu — M14
  Zrób: przed „Nowe zadanie” okno ma dużą pustą plamę; lista „Poziom” jest wyżej niż etykieta i ma kropkowaną ramkę fokusu. Pokaż w pustym miejscu podpowiedź („Wybierz poziom i naciśnij Nowe zadanie”), wyrównaj etykietę i listę do jednej linii bazowej, lista w stylu motywu.
  Gotowe, gdy: test (napis pustego stanu, wyrównanie środków etykiety i listy ±2 px).

- [x] **NAP-061** Zdjęcie: pusty obszar i przyciski bez zdjęcia — M14
  Zrób: przed wyborem zdjęcia duży pusty obszar bez wskazówki; „Rozpoznaj schemat” i „Otwórz w edytorze” wyglądają na aktywne; „Zatwierdź zaznaczone” ma inną wysokość niż sąsiednie przyciski; ikony obrotu są malutkie. Dodaj pusty stan z przeciąganiem pliku („Przeciągnij zdjęcie tutaj albo kliknij Wybierz zdjęcie”), wyszarz przyciski bez zdjęcia/zgody/klucza, wyrównaj wysokości, większe ikony.
  Gotowe, gdy: testy (stany przycisków, przeciągnięcie pliku ładuje zdjęcie, równe wysokości).

- [x] **NAP-062** Zgłoś problem: test menu Pomoc — M14
  Zrób: test `HelpMenu_HasTheShortcutsItem_BeforeAbout` jest stale czerwony od UX-047 (w menu Pomoc doszło „Zgłoś problem…”). Ustal kolejność menu Pomoc (Witaj, Skróty, Zgłoś problem, O projekcie) w docs/UX.md i popraw test na tę kolejność.
  Gotowe, gdy: test zielony i zgodny z docs/UX.md.

- [x] **NAP-063** Okno skrótów: przycisk „Zamknij” i ucięty ostatni wiersz — M14
  Zrób: przycisk „Zamknij” jest wysoki jak cały pasek (~55 px), a ostatni widoczny wiersz listy jest przecięty. Zwykła wysokość przycisku, lista kończy się pełnym wierszem, wyszukiwanie skrótu (pole „Szukaj”).
  Gotowe, gdy: test (wysokość przycisku = wysokość standardowa; filtr zawęża listę).

- [x] **NAP-064** Okno ustawień: układ w dwóch kolumnach — M14
  Zrób: okno ustawień jest wąskie i bardzo wysokie (7 grup jedna pod drugą), napisy się nie mieszczą. Dwie kolumny (Wygląd | Rozwiązania i start), szerokość ≥ 560 px, wszystko widoczne bez przewijania przy 768 px wysokości ekranu.
  Gotowe, gdy: test (wysokość okna ≤ 640 px, żaden napis nie jest ucięty: `GetPreferredSize` ≤ szerokość).

## G. Ekrany startowe (po zmianie tła)

- [!] **NAP-065** Nowe zrzuty ekranów startowych (wymaga użytkownika) — M14
  Zrób: po zmianie tła na jednolite (D25) migawki `splash-*`, `login-*`, `sections-*` się różnią. Pokaż użytkownikowi nowe obrazy i po akceptacji zapisz wzorce (BLOKLAB_UPDATE_SNAPSHOTS=1).
  Gotowe, gdy: użytkownik zatwierdził obrazy; testy migawek zielone.
  Blokada: czeka na użytkownika: trzeba obejrzeć nowe migawki splash/login/sections i je zatwierdzić (BLOKLAB_UPDATE_SNAPSHOTS=1).

- [x] **NAP-066** Migawki niezależne od wygładzania czcionek — M14
  Zrób: `EmptyState_LooksAsApproved` nie przechodzi, choć obraz wygląda identycznie (różnica tylko w wygładzaniu ClearType na tej maszynie). Rysuj migawki z ustalonym `TextRenderingHint` (AntiAlias bez ClearType) albo porównuj z tolerancją jasności; opisz w docs/TESTING.md.
  Gotowe, gdy: testy migawek przechodzą na tej maszynie przy włączonym i wyłączonym ClearType (zmiana ustawienia w teście).

- [!] **NAP-067** Logowanie: pusta przestrzeń w karcie — M14
  Zrób: w karcie logowania pod „Pokaż hasło / Zapamiętaj login” jest pusty pas (~60 px) przed przyciskiem, a pod przyciskiem drugi. Wyrównaj odstępy według `Theme.Space`, miejsce na komunikat błędu tylko wtedy, gdy jest błąd.
  Gotowe, gdy: test (odstęp od ostatniego pola do przycisku = Space(4) bez błędu); migawka.
  Blokada: zmienia migawki login-* (Approved), które użytkownik musi obejrzeć i zatwierdzić; zrobić razem z NAP-065.

## H. Testy i stabilność

- [x] **NAP-068** Testy WinForms bez wyścigu w `KeysConverter` — M14
  Zrób: pełny przebieg testów WinForms losowo pada na „An item with the same key has already been added” w `KeysConverter.AddLocalizedKeyNames` (WinForms buduje słownik nazw klawiszy przy pierwszym napisie skrótu w menu; testy w równoległych klasach robią to naraz). Rozgrzej `KeysConverter` raz na starcie zestawu testów (moduł inicjalizujący) albo wyłącz równoległość dla klas tworzących menu; sprawdź `ShadowPainter.Cache` (statyczny `Dictionary` bez blokady) pod kątem tego samego.
  Gotowe, gdy: 5 pełnych przebiegów testów WinForms z rzędu bez tego błędu.

- [x] **NAP-069** Testy WinForms nie zawieszają się i liczba testów się nie zmienia — M14 — po: NAP-068
  Zrób: pełny przebieg raz kończy się po 8 testach, raz po 25, raz po 452, a czasem wisi do limitu czasu. Znajdź test, który zawiesza host (okno modalne, `ShowDialog`, `MessageBox`, pętla `DoEvents`) przez `--blame-hang-timeout 60s`, usuń przyczynę (wstrzykiwane okna dialogowe), dodaj limit czasu do `dotnet test` w docs/TESTING.md.
  Gotowe, gdy: 5 pełnych przebiegów z tą samą liczbą testów, bez zawieszenia, w < 5 min.

- [x] **NAP-070** Pliki `.received` nie lądują w złym miejscu — M14
  Zrób: przy budowaniu z innym `BaseOutputPath` testy Engine szukają wzorców obok wyjścia i zapisują `.received` w `tests/BlokLab.WinForms.Tests/Approved` (i padają). Ścieżkę folderu Approved licz od pliku źródłowego testu (`[CallerFilePath]`) albo od katalogu repozytorium, nie od `AppContext.BaseDirectory`; `.received.*` dopisz do `.gitignore`.
  Gotowe, gdy: testy Engine przechodzą przy `-p:BaseOutputPath=...`; `.received` trafiają obok właściwego wzorca.

- [x] **NAP-071** Testy losowe: edytor wzorów ↔ parser — M14 — po: NAP-018
  Zrób: test własności ze stałym ziarnem: losowe równania (pochodne, ułamki, potęgi, funkcje, parametry) → wpisywanie znak po znaku w `EquationDocument` → `ToText` → parser daje to samo drzewo co tekst bezpośrednio; przy błędzie wypisuje ziarno i najmniejszy przypadek.
  Gotowe, gdy: 2000 przypadków zielonych; znalezione rozbieżności naprawione albo zapisane jako nowe kroki.

- [x] **NAP-072** Test zbiorczy równań z przeglądu — M14
  Zrób: plik testowy z ~150 równaniami z tego przeglądu (poprawne, nieobsługiwane, błędne) i oczekiwanym wynikiem albo komunikatem; nowa obsługa (NAP-008…012) przesuwa przypadki z „nieobsługiwane” do „rozwiązane”.
  Gotowe, gdy: test zielony; każdy rozwiązany przypadek sprawdzony podstawieniem.

## I. Porządek w kodzie i dokumentach

- [x] **NAP-073** `double` poza `Numeric` w Engine — M14
  Zrób: zasada mówi „w części symbolicznej Engine nie ma double”, a `double` jest w `Criteria/ParameterBound`, `ParameterConditions`, `ParameterSets`, `Frequency/Bode*`, `GainCrossover`, `NyquistPlot`, `Diagrams/Layout/ViewportTransform`. Przenieś części liczbowe do przestrzeni `Numeric` (albo zostaw z wpisem w docs/DECISIONS.md, dlaczego są liczbowe) i dodaj test architektury wykrywający `double` poza dozwolonymi przestrzeniami.
  Gotowe, gdy: test architektury zielony; lista wyjątków w DECISIONS.md.

- [x] **NAP-074** Dokumenty o dziale Laplace’a i edytorze wzorów — M14
  Zrób: docs/OOP.md, docs/ARCHITECTURE.md, docs/GLOSSARY.md i docs/TESTING.md nie wspominają działu Laplace’a, `EquationDocument` (Editing) ani `EquationEditor` (własna kontrolka rysowana w `OnPaint`, model drzewa węzłów: dziedziczenie `EquationNode` → symbol/ułamek/potęga). Dopisz je (dobry przykład programowania obiektowego na zajęcia).
  Gotowe, gdy: każdy z 4 dokumentów ma sekcję z odnośnikami do plików; nazwy zgodne ze słownikiem.

- [x] **NAP-075** docs/UX.md: okno Laplace’a — M14
  Zrób: docs/UX.md nie opisuje obecnego okna Laplace’a (przybornik, edytor wzorów, warunki, menu Przykłady, skróty). Dopisz sekcję jako źródło prawdy dla kolejnych kroków LDZ.
  Gotowe, gdy: sekcja w UX.md zgodna z oknem (test UiText sprawdza, że wymienione napisy istnieją w `Ui.cs`).

- [ ] **NAP-076** Przegląd z użytkownikiem po naprawach (wymaga użytkownika) — M14 — po: NAP-018, NAP-032, NAP-047, NAP-049
  Zrób: krótka lista do sprawdzenia w Visual Studio (F5): pisanie równań z ułamkami i wykładnikami, warunki, okno schematów z przykładami 07, 11, 25, 26, 31; zebrane uwagi trafiają jako nowe kroki NAP.
  Gotowe, gdy: użytkownik przeszedł listę; uwagi zapisane w planie.

- [x] **NAP-082** Ułamek w wykładniku potęgi t: zły komunikat o nawiasie — M14 — po: NAP-072
  Zrób: `x' + x = t^(1/2)` daje „Brakuje nawiasu zamykającego „)””, choć nawiasy są sparowane (znalezione w teście zbiorczym NAP-072, wiersz `no?`). Komunikat ma mówić, że wykładnik potęgi musi być liczbą całkowitą do 20 (jak dla `2^t`), z miejscem błędu na wykładniku.
  Gotowe, gdy: test (komunikat jak wyżej); wiersz w `OdeCorpus.txt` zmieniony z `no?` na `no` z tym komunikatem.
