# LDZ — Dział „Transformata Laplace’a” (okno Forms)

Cel: pierwszy dział na ekranie startowym. Student wpisuje zadanie tak, jak jest w zbiorze („Znaleźć oryginał dla F(s) = …”, „Rozwiązać równanie różniczkowe …”), widzi je od razu ładnie złożone i dostaje rozwiązanie krok po kroku jak na zajęciach: nazwa reguły, wzór ogólny → podstawienie → wynik, pozycja z tablicy transformat, wynik sprawdzony trzema metodami, wykres i PDF.
Kolejność działów (D23): Laplace → układy elektryczne → układy mechaniczne → reszta (schematy blokowe, charakterystyki czasowe i częstotliwościowe).
Dokumenty: docs/MATH.md §12 (powstaje w LTR-001), docs/UX.md §9–§11, docs/DECISIONS.md D23. Silnik: kategorie LWE, LAL, LTR, LRR, LWZ.

- [x] **LDZ-001** Ekran startowy: kolejność działów i nowa karta „Transformata Laplace’a” — M14
  Zrób: `StartSection.Laplace` z ikoną (`SectionIcons`: ℒ ze strzałką f(t) ⇄ F(s)) i opisem w `Ui.cs`; kolejność kart w `SectionRegistry.Default`: Transformata Laplace’a, Układy elektryczne, Układy mechaniczne, Schematy blokowe, Charakterystyki czasowe, Charakterystyki częstotliwościowe (skróty 1–6 według tej kolejności); usuń z `Ui.SectionsLead` zdanie „Zacznij od schematów blokowych.” i nie wskazuj żadnego działu jako „pierwszego” (np. „Wybierz dział, w którym chcesz rozwiązać zadanie.”). Karta Laplace’a na razie „wkrótce”, dopóki nie ma okna (LDZ-002).
  Gotowe, gdy: testy kolejności rejestru, numerów skrótów i braku słów „Zacznij od schematów” w `Ui.cs`; nowe wzorce migawek ekranu działów zatwierdzone przez użytkownika (BLOKLAB_UPDATE_SNAPSHOTS=1). Sprawdź: ekran działów w jasnym i ciemnym motywie.

- [x] **LDZ-002** Okno działu `LaplaceForm` na ramie `SectionShell` — M14 — po: LDZ-001
  Zrób: okno dziedziczące po `SectionShell` (projektant, `LaplaceForm.Designer.cs`): menu Plik / Edycja / Zadanie / Widok / Pomoc, pasek narzędzi, po lewej lista rodzajów zadań, w środku pole zadania z podglądem wzoru, po prawej panel rozwiązania; karta Laplace’a na ekranie startowym otwiera to okno; „Zmień dział…” wraca do ekranu działów.
  Gotowe, gdy: testy (karta otwiera okno, każda kontrolka ma nazwę dostępności, motyw stosuje się do całego okna). Sprawdź: pusty dział otwiera się z ekranu startowego.

- [x] **LDZ-003** Rodzaje zadań w panelu narzędzi — M14 — po: LDZ-002
  Zrób: podpisane przyciski z ikonami: „Oryginał F(s) → f(t)”, „Transformata f(t) → F(s)”, „Równanie różniczkowe”, „Układ równań”, „Splot”, „Wartość początkowa i końcowa”; wybór wstawia do pola szablon zadania z zaznaczonym miejscem do wpisania; rodzaje bez silnika są wyszarzone z podpowiedzią „wkrótce”; skróty Alt+1…6.
  Gotowe, gdy: testy (szablon trafia do pola, kursor w pierwszym miejscu do wpisania, niedostępne nic nie robią).

- [x] **LDZ-004** Pole zadania z podglądem na żywo — M14 — po: LDZ-002, LWE-005
  Zrób: kontrolka `TaskInputBox`: wielowierszowe pole (czcionka o stałej szerokości, numery linii zadań) i pod nim podgląd wzoru (`MathView`) odświeżany po 150 ms od ostatniego klawisza; błąd zapisu podkreślony falką w miejscu z `ParseError` i opisany pod podglądem po polsku; Ctrl+Enter rozwiązuje.
  Gotowe, gdy: testy (poprawny wpis daje podgląd, błąd daje komunikat i zakres podkreślenia, opóźnienie liczone przez wstrzykiwany zegar). Sprawdź: wpisz `y'' + 4y' + 13y = 0, y(0)=1, y'(0)=0` i zobacz ułamki pochodnych w podglądzie.

- [x] **LDZ-005** Pasek symboli do szybkiego zapisu — M14 — po: LDZ-004
  Zrób: przyciski nad polem: pochodna (′, ″, d/dt), ułamek, potęga, e^( ), sin, cos, sinh, cosh, 1(t), δ(t), t, s, 0⁺, √; każdy wstawia tekst w miejscu kursora i ustawia kursor w środku nawiasu; podpowiedź z odpowiednikiem klawiaturowym (np. „' albo d/dt”).
  Gotowe, gdy: testy wstawiania (pusty, zaznaczony fragment zamieniany na argument, kursor w nawiasie).

- [x] **LDZ-006** Pierwsza wersja: oryginał F(s) → f(t) z obecnym silnikiem — M14 — po: LDZ-004, LWE-004
  Zrób: „Rozwiąż” dla rodzaju „Oryginał” wywołuje istniejący `PartialFractionsExplainer` i `InverseLaplace` (LAP-001…002) i pokazuje kroki w panelu rozwiązania (`StepCard`, `RichTextView`); błędy silnika jako komunikat po polsku; później kroki zastępuje pełny explainer z LTR-021.
  Gotowe, gdy: test (zadanie 1 z zestawu użytkownika daje f(t) = −6 + 2t + 6e^(−t/3)). Sprawdź: zadanie 1 i 2 z PDF.

- [x] **LDZ-007** Karta kroku Laplace’a: reguła, wzór ogólny, podstawienie, wynik — M14 — po: LDZ-006, LTR-023
  Zrób: `LaplaceStepCard` (dziedziczy wygląd `StepCard`): tytuł reguły, numer kroku, trzy wiersze „Wzór ogólny / Podstawiamy / Wynik” z łańcuchem równości wyrównanym do znaku „=” (LAL-007), odwołanie do pozycji tablicy (np. „T7”) lub własności („W3”) jako znaczek; zwijanie kroków pomocniczych (rachunki obok głównego toku).
  Gotowe, gdy: testy (kolejność wierszy, znaczek odwołania, zwinięty krok pomocniczy ma przycisk „Pokaż rachunek”).

- [x] **LDZ-008** Wyróżnianie tego, co się zmieniło — M14 — po: LDZ-007, LAL-008
  Zrób: część wzoru zmieniona w kroku (podstawiony warunek początkowy, nowy współczynnik, wynik residuum) rysowana kolorem `HlNew`, a znikająca część w poprzednim wierszu `HlReplaced`; dane z `MathNode.Highlight`; w wysokim kontraście podkreślenie zamiast koloru.
  Gotowe, gdy: testy renderera (wyróżniony fragment ma kolor z palety; w wysokim kontraście podkreślenie).

- [x] **LDZ-009** Tablica transformat w oknie — M14 — po: LDZ-007, LTR-001
  Zrób: okno niemodalne „Tablica transformat” (projektant): pozycje T1… i własności W1… z docs/MATH.md §12 jako wzory; kliknięcie znaczka „T7” w kroku otwiera tablicę i podświetla wiersz; wyszukiwanie po nazwie („sinus”, „opóźnienie”); F2 otwiera tablicę.
  Gotowe, gdy: testy (każda pozycja tablicy silnika ma wiersz, odwołanie podświetla właściwy wiersz).

- [x] **LDZ-010** Wynik w ramce i odznaka sprawdzeń — M14 — po: LDZ-007, LTR-021
  Zrób: na górze panelu wynik końcowy f(t)·1(t) (albo x(t)) w ramce jak w schematach blokowych (`ResultBanner`), pod nim odznaka „Sprawdzone 3 metodami” z listą (np. „ℒ{f} = F dokładnie”, „druga metoda rozkładu”, „symulacja, różnica < 10⁻⁹”); gdy metody się nie zgadzają, wyniku nie ma, jest komunikat o błędzie programu (jak `SolutionInconsistent`).
  Gotowe, gdy: testy (odznaka z listą metod; niezgodność ukrywa wynik).

- [x] **LDZ-011** Wykres rozwiązania — M14 — po: LDZ-010, LRR-010
  Zrób: zakładka „Wykres” w panelu rozwiązania: f(t) analitycznie (linia) i z symulacji (punkty), zakres czasu dobrany do najwolniejszego bieguna (5 stałych czasowych, a dla oscylacji co najmniej 3 okresy), kursor z odczytem wartości, wartości f(0⁺) i f(∞) zaznaczone; reużycie kontrolek z `Plots`.
  Gotowe, gdy: testy doboru zakresu (biegun −1/3 → około 15 s, oscylacja ω=3 → co najmniej 6,3 s) i zgodności punktów.

- [x] **LDZ-012** Równanie różniczkowe w oknie — M14 — po: LDZ-007, LRR-019
  Zrób: rodzaj „Równanie różniczkowe” korzysta z `OdeExplainer`: kroki od transformaty obu stron do x(t) i sprawdzenia; nad krokami zadanie przepisane ładnie (z warunkami początkowymi); przycisk „Rozwiąż metodą klasyczną” pokazuje drugi tok (LRR-011) obok.
  Gotowe, gdy: testy (zadania 3–6 z PDF użytkownika dają wyniki z LWZ-002). Sprawdź: zadanie 6 (oscylacje tłumione) z wykresem.

- [ ] **LDZ-013** Transformata prosta, splot i wartości graniczne w oknie — M14 — po: LDZ-007, LTR-009, LTR-019, LTR-020
  Zrób: pozostałe rodzaje z LDZ-003 dostają swoje explainery; dla wartości granicznych krok z warunkami stosowalności (bieguny sF(s) w lewej półpłaszczyźnie).
  Gotowe, gdy: testy (po jednym zadaniu każdego rodzaju, wyniki z LWZ).

- [x] **LDZ-014** Układy równań różniczkowych w oknie — M14 — po: LDZ-012, LRR-015
  Zrób: kilka równań w polu (każde w osobnej linii), kroki z macierzą układu w s i wzorami Cramera (`MathNode.Matrix`), wynik dla każdej niewiadomej osobno z wykresami na jednym wykresie.
  Gotowe, gdy: test układu 2×2 z wynikiem z LWZ-004.

- [x] **LDZ-015** Zestaw zadań: wiele zadań naraz — M14 — po: LDZ-012, LWE-009
  Zrób: wklejenie całego zestawu („1. F(s) = … 2. Y(s) = … Rozwiązać równania: 3. …”) rozpoznaje zadania i ich rodzaje; lista zadań po lewej (numer, rodzaj, stan: rozwiązane / błąd zapisu); „Rozwiąż wszystkie”; przechodzenie między zadaniami strzałkami.
  Gotowe, gdy: test (tekst zestawu z PDF użytkownika daje 6 zadań: 2 oryginały i 4 równania, wszystkie rozwiązane).

- [x] **LDZ-016** Przykłady w menu — M14 — po: LDZ-015, LWZ-002
  Zrób: Plik → Przykłady: „Zestaw 1 (z zajęć)” oraz grupy z LWZ (oryginały, równania 1. i 2. rzędu, układy, opóźnienia); wybór wczytuje zadanie do pola; pusty stan okna proponuje przykład (jak `EmptyStatePanel`).
  Gotowe, gdy: testy (każdy przykład wczytuje się i rozwiązuje bez błędu).

- [x] **LDZ-017** Zapis i otwieranie zadań — M14 — po: LDZ-015, LWE-013
  Zrób: Plik → Nowy / Otwórz / Zapisz / Zapisz jako (`.zad`), ostatnio otwierane, pytanie o niezapisane zmiany, autozapis kopii co 30 s i przywrócenie po awarii; tytuł okna z nazwą pliku i gwiazdką.
  Gotowe, gdy: testy round-trip zestawu i przywracania kopii (folder tymczasowy).

- [x] **LDZ-018** PDF z pełnym rozwiązaniem zestawu — M14 — po: LDZ-015, LDZ-011
  Zrób: Plik → Zapisz PDF: strona tytułowa (tytuł zestawu, data), dla każdego zadania treść, wszystkie kroki z wzorami (reużycie `Engine/Pdf`, `MathPdfLayout`), wynik w ramce, wykres; opcja „tylko wyniki” (ściąga do sprawdzenia); polskie znaki i wzory jak w oknie.
  Gotowe, gdy: testy (PDF ma tyle sekcji co zadań, każdy wzór złożony bez błędów, plik otwiera się w czytniku — nagłówek i liczba stron). Sprawdź: PDF zestawu 1.

- [x] **LDZ-019** Kopiowanie i druk — M14 — po: LDZ-018
  Zrób: Edycja → Kopiuj rozwiązanie (tekst Unicode, LaTeX, MathML do Worda), Kopiuj wynik, Kopiuj wykres (obraz); Plik → Drukuj i Podgląd wydruku z tym samym układem co PDF.
  Gotowe, gdy: testy zawartości schowka (atrapa) i liczby stron wydruku.

- [x] **LDZ-020** Poziom szczegółowości kroków — M14 — po: LDZ-012
  Zrób: przełącznik w pasku: „Krótko” (tylko główne kroki), „Jak na zajęciach” (domyślnie), „Bardzo szczegółowo” (każde przekształcenie algebraiczne, np. sprowadzanie do wspólnego mianownika i rachunek residuum w całości); zapamiętany w ustawieniach; PDF używa wybranego poziomu.
  Gotowe, gdy: testy (liczba kroków rośnie z poziomem, wynik ten sam, ustawienie zapisane).

- [x] **LDZ-021** Ustawienia postaci wyniku — M14 — po: LDZ-012, LTR-002
  Zrób: Widok → Postać wyniku: wariant z decyzji LTR-002 (np. „e^(at)(A cos ωt + B sin ωt)” albo „C e^(at) sin(ωt + φ)”), „ułamki zwykłe / dziesiętne”, „z 1(t) / dla t ≥ 0”; zmiana przelicza tylko wyświetlanie.
  Gotowe, gdy: testy (ta sama funkcja w obu postaciach jest równoważna — sprawdzenie przez transformatę).

- [x] **LDZ-022** Tryb ćwiczeń: sprawdź mój wynik — M14 — po: LDZ-012, LWZ-007, LRR-021
  Zrób: Zadanie → Ćwiczenia: zadanie z generatora (poziom: łatwy / średni / trudny), pole „Twój wynik f(t) = …”, „Sprawdź”: równoważność przez transformatę (dokładnie), przy błędzie diagnoza z LRR-021 („zgubiony warunek x(0)”, „zły znak residuum przy s = −2”) i przycisk „Pokaż rozwiązanie”; licznik poprawnych w sesji.
  Gotowe, gdy: testy (poprawny wynik w innej, równoważnej postaci jest uznany; trzy typowe błędy dają właściwą diagnozę).

- [x] **LDZ-023** Sprawdź mój krok — M14 — po: LDZ-022
  Zrób: użytkownik wpisuje wynik pośredni (X(s) po transformacie obu stron, współczynniki rozkładu A, B, C, postać po dopełnieniu do kwadratu); program porównuje z krokiem z rozwiązania i odpowiada „dobrze” albo wskazuje różnicę; nie zdradza następnego kroku.
  Gotowe, gdy: testy dla trzech rodzajów kroków (dobrze, błąd z diagnozą, zapis niezrozumiały — polski komunikat).

- [x] **LDZ-024** Podpowiedź — M14 — po: LDZ-023
  Zrób: przycisk „Podpowiedź” mówi, co zrobić dalej (nazwa reguły i wzór ogólny), bez podstawienia i wyniku; trzy poziomy podpowiedzi przy kolejnych kliknięciach.
  Gotowe, gdy: testy (podpowiedź nie zawiera wyniku kroku).

- [x] **LDZ-025** Zdjęcie zadania → tekst zadania (AI) — M14 — po: LDZ-015, WIN-046
  Zrób: Plik → Z obrazu…: zdjęcie lub PDF strony zadań (jak plik użytkownika) wysyłane przez istniejący klient (`IDiagramRecognizer` uogólniony do `ITaskRecognizer`) z poleceniem „przepisz zadania w zapisie BlokLab” (przykłady z LWE-012); wynik trafia do pola zadania do poprawienia, niepewne miejsca podświetlone; klucz jak w WIN-046.
  Gotowe, gdy: test na atrapie AI (odpowiedź z 6 zadaniami wypełnia zestaw; błąd sieci daje polski komunikat). Sprawdź: zdjęcie strony z zadaniami.

- [x] **LDZ-026** Skróty, pomoc działu i pierwsze uruchomienie — M14 — po: LDZ-015
  Zrób: okno skrótów działu (F1), krótkie powitanie działu przy pierwszym otwarciu (3 slajdy: jak wpisać zadanie, jak czytać kroki, ćwiczenia), Pomoc → „Jak zapisywać zadania” z tabelą zapisu z LWE-001.
  Gotowe, gdy: testy (każdy skrót z okna działa; powitanie pokazuje się raz).

- [x] **LDZ-027** Wygląd i dostępność działu — M14 — po: LDZ-012
  Zrób: ciemny motyw, wysoki kontrast, 100–200% DPI bez ucinania, praca samą klawiaturą (Tab po polach, kroki czytane przez czytnik ekranu jako tekst ze wzorem w zapisie mówionym, np. „x od t równa się dwa e do minus dwa t”).
  Gotowe, gdy: testy (motywy, nazwy dostępności, zapis mówiony wzoru dla 5 przykładów).

- [x] **LDZ-028** Migawki okna działu — M14 — po: LDZ-027
  Zrób: migawki (`WindowSnapshotTests`) okna z rozwiązanym zadaniem 6 w jasnym i ciemnym motywie oraz okna tablicy transformat.
  Gotowe, gdy: wzorce zatwierdzone przez użytkownika, testy zielone.

- [x] **LDZ-029** Wydajność działu — M14 — po: LDZ-015
  Zrób: zadanie do 10. stopnia rozwiązane i narysowane < 1 s; zestaw 20 zadań < 5 s (rozwiązywanie w tle, okno nie zamarza, przycisk „Anuluj”); długie listy kroków rysowane tylko w widocznej części.
  Gotowe, gdy: testy czasu (z zapasem na wolny komputer) i test anulowania.

- [x] **LDZ-030** Dokumentacja działu — M14 — po: LDZ-018
  Zrób: docs/UX.md §12 „Dział Transformata Laplace’a” (makieta okna, interakcje, skróty), docs/OOP.md (nowe klasy: `LaplaceForm`, `TaskInputBox`, `LaplaceStepCard`, `ITaskRecognizer`), README (opis działu, zrzut).
  Gotowe, gdy: test istnienia wskazanych klas (`OopDocumentTests`) i linków.

- [!] **LDZ-031** Przegląd działu z użytkownikiem (wymaga użytkownika) — M14 — po: LDZ-018, LDZ-022
  Zrób: użytkownik rozwiązuje w programie swoje zestawy z zajęć i ogląda PDF; uwagi trafiają do plan/INBOX.md, agent rozpisuje poprawki jako nowe kroki LDZ/LTR/LRR.
  Gotowe, gdy: lista uwag zapisana w plan/INBOX.md.
  Blokada: potrzebny przegląd przez użytkownika: rozwiąż w programie swoje zestawy z zajęć (także tryb Zadanie → Ćwiczenia) i obejrzyj PDF, potem podaj uwagi (wpiszę je do plan/INBOX.md i rozpiszę jako kroki).

- [x] **LDZ-037** Zeszyt w oknie: widok i przełącznik — M14 — po: LDZ-012, LTR-025, LTR-027
  Zrób: widok „Zeszyt” w oknie działu: nagłówek „Zadanie N”, dane wzorem, zapowiedzi metody jako zwykły tekst, linie rachunku jedna pod drugą bez kart i numerów, „Wynik” w ramce, „Uwagi”, „Sprawdzenie” z werdyktami; Widok → „Zeszyt” / „Karty kroków”, wybór zapamiętany w ustawieniach okna (domyślnie karty, dopóki użytkownik nie zatwierdzi nowych migawek).
  Gotowe, gdy: testy (kolejność bloków dla zadań 1 i 5, ramka wyniku, przełącznik zapamiętany).

- [x] **LDZ-038** Zeszyt w PDF — M14 — po: LDZ-037, LDZ-018
  Zrób: PDF zestawu w układzie „Zeszyt” (te same bloki co w oknie), gdy w oknie wybrano zeszyt.
  Gotowe, gdy: testy (bloki PDF dla zadań 1–6 w kolejności z docs/STYL.md, ramka wyniku).

- [x] **LDZ-032** Układ rozwiązania „jak w zeszycie” — M14 — po: LDZ-012, LTR-025, LTR-027, LDZ-037, LDZ-038
  Zrób: widok rozwiązania w toku z docs/STYL.md, a nie jako lista kart: nagłówek „Zadanie N”, zadanie przepisane wzorem i „f(t) = ?”, kolejne linie rachunku jedna pod drugą (łańcuch „=” i „⇒”), zapowiedzi metody („Zastosujemy metodę residuów: s₁ = 0, n₁ = 2 …”, „Rozpiszemy każdy element po kolei”), przekreślenia skracanych czynników, wynik w ramce, „Uwagi”, „Sprawdzenie” z „zgodne z warunkiem początkowym”; przełącznik „Zeszyt / Karty kroków”; ten sam układ w PDF.
  Gotowe, gdy: testy (dla zadań 1–6 kolejność i treść bloków jak w docs/STYL.md; ramka wyniku; przełącznik zapamiętany). Sprawdź: zadania 1–6 obok rozwiązań odręcznych użytkownika.

- [x] **LDZ-033** Opcja „Wstęp teoretyczny” w oknie i w PDF — M14 — po: LDZ-032, LTR-029, LDZ-018
  Zrób: pole wyboru „Dodaj wstęp teoretyczny” i lista poziomu („Same wzory”, „Wzory z wyjaśnieniem”, „Z wyprowadzeniami”, „Pełny”) w pasku rozwiązania; wstęp zwijany nad rozwiązaniem; w PDF zestawu wstęp raz na początku (wspólny dla wszystkich zadań) albo przy każdym zadaniu — do wyboru w oknie zapisu PDF; ustawienie zapamiętane.
  Gotowe, gdy: testy (wstęp pojawia się i znika, PDF ma rozdział „Wstęp teoretyczny” z wzorami, wariant „raz na początku” nie powtarza treści). Sprawdź: PDF zestawu 1 z pełnym wstępem.

- [x] **LDZ-034** Okno „Teoria” i odnośniki „dlaczego?” — M14 — po: LDZ-009, LTR-028
  Zrób: Pomoc → „Teoria transformaty Laplace’a” (F3): okno z rozdziałami kompendium (spis treści po lewej, wzory i wyprowadzenia po prawej, wyszukiwanie), połączone z oknem tablicy; przy każdym kroku rozwiązania mały odnośnik „dlaczego?” otwierający właściwy rozdział (np. przy ℒ[dz/dt] rozdział „Transformata pochodnej” z wyprowadzeniem).
  Gotowe, gdy: testy (każdy rodzaj kroku ma rozdział, odnośnik otwiera właściwy, wyszukiwanie znajduje „residuum”, „splot”, „pochodna”).

- [!] **LDZ-035** Karty, odznaka i „dlaczego?” w rozwiązaniu równania (wymaga użytkownika) — M14 — po: LDZ-010, LDZ-034
  Zrób: rozwiązanie równania różniczkowego pokazuje kroki jako `LaplaceStepCard` (jak „znajdź oryginał”), odznakę „Sprawdzone N metodami” pod wynikiem i odnośniki „dlaczego?”; to zmienia obraz okna, więc wymaga zatwierdzenia nowego wzorca `laplace-solution-light` przez użytkownika.
  Gotowe, gdy: testy (karty, odznaka i odnośniki w rozwiązaniu równania) i nowy wzorzec zatwierdzony przez użytkownika.
  Blokada: zmienia obraz okna rozwiązania równania; potrzebna zgoda użytkownika na nowy wzorzec laplace-solution-light

- [x] **LDZ-036** Kilka linii w polu równania — M14 — po: LDZ-014
  Zrób: Shift+Enter w polu równania okna Laplace’a wstawia nową linię (układ równań i warunki w osobnych liniach, jak na kartce); Enter dalej rozwiązuje; podgląd wzoru pokazuje linie jedna pod drugą.
  Gotowe, gdy: testy (układ 2×2 wpisany w dwóch liniach daje ten sam wynik co po średnikach).

- [x] **LDZ-039** Dane oryginału jak w zadaniu — M14 — po: LDZ-032
  Zrób: w kroku „Dane” szukania oryginału funkcja przepisana tak, jak ją wpisano (2/(s²(3s+1)), a nie 2/(3s³ + s²)), także w sprawdzeniu ℒ[f(t)]; nazwa oryginału z nazwy transformaty (Y(s) → y(t), X(s) → x(t)), jak w docs/STYL.md §1 i §4.
  Gotowe, gdy: testy (zadania 1–2 zestawu 1: dane w postaci z zadania, zadanie 2 z y(t) w krokach i w wyniku).
