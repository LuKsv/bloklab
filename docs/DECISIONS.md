# Decyzje projektowe

Każda decyzja: data, co wybraliśmy, dlaczego, co odrzuciliśmy. Nowe decyzje dopisuj na końcu (kroki oznaczone „(decyzja)” w planie).

## D1 (2026-12-02) C# i .NET 10, Blazor WebAssembly standalone
- **Wybór:** .NET 10 (LTS), Blazor WebAssembly bez serwera, hosting na GitHub Pages.
- **Dlaczego:** cała logika w C# (projekt na studia z C#), działa offline w przeglądarce, darmowy hosting, jeden link do udostępnienia.
- **Odrzucone:** Blazor Server (wymaga serwera), MAUI / WPF (trzeba instalować), JavaScript (to ma być projekt C#).

## D2 (2026-12-02) Własny silnik algebry zamiast gotowej biblioteki
- **Wybór:** własne `BigRational`, wielomiany wielu zmiennych i funkcje wymierne z NWD (`BlokLab.Algebra`).
- **Dlaczego:** pełna kontrola nad postacią wyniku i kolejnością wyrazów (jak w zeszycie), dokładność, mały rozmiar w przeglądarce, brak zależności o niepewnym wsparciu. Schematy blokowe potrzebują tylko funkcji wymiernych, więc zakres jest ograniczony.
- **Odrzucone:** AngouriMath, MathNet.Symbolics (słaba kontrola formy wyniku, rozmiar, niepewne utrzymanie).

## D3 (2026-12-02) Rdzeń bez AI
- **Wybór:** rozwiązywanie jest deterministyczne (Mason, równania, reguły przekształceń). AI tylko opcjonalnie do rozpoznawania zdjęć (M8).
- **Dlaczego:** pewność wyniku, działanie offline, zero kosztów na użytkownika, przewaga nad „zapytaj czat”.

## D4 (2026-12-02) Wzory w MathML, rysunki w SVG, bez bibliotek JS
- **Wybór:** MathML generowany w C#, schematy i wykresy jako SVG z komponentów Blazora.
- **Dlaczego:** mniej zależności, mniejszy rozmiar, pełna kontrola; MathML działa we wszystkich nowych przeglądarkach.

## D5 (2026-12-02) Plan krokowy i protokół GO
- **Wybór:** plan w `plan/*.md` (kategorie, kamienie milowe, zależności), agent AI robi jeden krok na polecenie „GO”, jeden krok = jeden commit.
- **Dlaczego:** małe, sprawdzalne porcje pracy; łatwy podział między kilka osób; postęp widać w repozytorium.

## D6 (2026-12-02) Licencja: do decyzji
- Na razie brak pliku licencji (wszystkie prawa zastrzeżone). Decyzja w kroku DEP-007 przed wydaniem 1.0.

## D7 (2026-12-02) `dotnet test` w trybie VSTest
- **Wybór:** projekty testów (xUnit v3) mają `IsTestingPlatformApplication=false` i działają przez `xunit.runner.visualstudio` + `Microsoft.NET.Test.Sdk` (VSTest). Każdy nowy projekt testów dostaje to samo ustawienie.
- **Dlaczego:** xUnit v3 4.x bez tego ustawienia przechodzi na Microsoft Testing Platform, a .NET 10 SDK wtedy odrzuca `dotnet test` w trybie VSTest. Polecenia z docs/TESTING.md, docs/DEV.md i CI (`dotnet test BlokLab.slnx --filter "Category!=Perf"`) działają bez zmian.
- **Odrzucone (na razie):** nowy tryb `dotnet test` (Microsoft Testing Platform, `"test": {"runner": ...}` w global.json): inna składnia filtrów (`--filter-not-trait`) i wybór rozwiązania (`--solution`), czyli zmiany w dokumentach i CI.

## D8 (2026-12-02) Kolejność wyrazów w przykładach z docs/MATH.md §7
- **Wybór:** obowiązuje reguła „stała, potem rosnący stopień, w obrębie stopnia porządek symboli”. Przykłady niezgodne z nią poprawiono: `1 + G2H2 + G1G2H1` (MATH.md §7 i krok ALG-021) oraz wynik przykładu Ogaty `1 + G1G2G3 − G1G2H1 + G2G3H2` (MATH.md §4.4).
- **Dlaczego:** przykład `1 + G1G2H1 + G2H2` stawiał wyraz stopnia 3 przed wyrazem stopnia 2, co przeczyło regule tuż obok. Reguła decyduje też o znaku („pierwszy wyraz w porządku wyświetlania”), więc musi być jednoznaczna. Decyzja użytkownika.
- Linie `oczekiwane` w `examples/` zostają bez zmian: porównujemy funkcje wymierne przez równoważność, nie napisy.

## D9 (2026-12-02) Współczynniki całkowite w liczniku i mianowniku razem
- **Wybór:** postać kanoniczna funkcji wymiernej ma całkowite współczynniki w liczniku i mianowniku, które wszystkie razem nie mają wspólnego dzielnika; znak ustala mianownik (MATH.md §7). Przykład: `(2G1)/(4G1H1) = 1/(2H1)`.
- **Dlaczego:** MATH.md §7 mówiło „współczynniki mianownika są całkowite i względnie pierwsze”, co dla `1/(2H1)` dawałoby `(1/2)/H1`, sprzeczne z przykładem kroku ALG-014. Postać bez ułamków w liczniku jest bliższa temu, co pisze student. Zgoda użytkownika na poprawki dokumentacji.

## D10 (2026-12-03) Dwa interfejsy do jednego silnika: strona Blazor i Windows Forms
- **Wybór:** oprócz strony Blazor powstaje aplikacja Windows Forms (`src/BlokLab.WinForms`, kategoria WIN w planie). Obie używają `Algebra`, `Engine` i wspólnego rdzenia edytora `BlokLab.Editing`. Wzory w Forms rysuje własny renderer GDI+ z `MathNode` (bez MathML).
- **Dlaczego:** na zajęciach pracuje się w Windows Forms, a strona jest wygodna do udostępniania. Cała matematyka i logika edytora jest w jednym miejscu, więc nie ma dwóch różnych wyników.
- **Konsekwencje:** logika edytora (stan, cofanie, skróty) nie może zostać w `Web`; wydziela ją WIN-001. Projekty Windows budują się na Windows (CI ma osobne zadanie). Napisy Forms są w `src/BlokLab.WinForms/Ui.cs`.
- **Odrzucone:** przepisanie wszystkiego tylko na Forms (traci się link do udostępniania i GitHub Pages); osobna kopia silnika dla Forms (ryzyko rozjazdu wyników).

## D11 (2026-12-03) Wersja Windows Forms jako bliźniak strony, demo już w M1
- **Wybór:** wersja Forms wygląda i działa jak strona: wspólne tokeny wyglądu (kolory, odstępy, czcionki) w docs/UX.md §9.1, te same ikony (pliki SVG strony dołączone do Forms jako zasoby), te same napisy, skróty i układ; testy pilnują zgodności kolorów i napisów. Wcześnie, w M1, powstaje demo: okno „Wyrażenie” (kroki WIN-020 do WIN-023), a przed wydaniem .exe jest osobny krok szlifu wyglądu (WIN-024).
- **Dlaczego:** wersja Forms jest na zajęcia, więc ma być dopracowana i ładna, a nie dodatkiem; użytkownik chce ją zobaczyć wcześnie. Wspólne tokeny i testy zgodności zamiast „na oko” sprawiają, że obie wersje się nie rozjadą.
- **Konsekwencje:** WEB-003 wpisuje wartości tokenów do docs/UX.md §9.1; szkielet projektu Forms i CI na Windows przechodzą z WIN-002 do WIN-020 (M1), a WIN-002 tylko podłącza `BlokLab.Editing`; renderer wzorów powstaje w dwóch etapach (WIN-022 w M1, WIN-003 w M3). Każdy krok WIN z interfejsem przechodzi listę kontrolną z docs/UX.md §9.5.
- **Odrzucone:** zostawienie Forms na M3 bez demo (użytkownik zobaczyłby okno dopiero po edytorze); osobny wygląd Forms w stylu klasycznego Windows (dwie różne aplikacje zamiast jednej).

## D12 (2026-12-06) Składnię pozycji z BlokScript sprawdza DSL-007
- **Wybór:** DSL-008 testuje wszystkie przykłady z docs/DSL.md poza pozycją `@Nazwa x,y [odwrócony]`. Ten przykład dochodzi do testów w DSL-007, razem ze składnią. Do tego czasu parser pomija linie `@…` bez błędu.
- **Dlaczego:** pozycje zależą od siatki układu (LAY-001, M3), a reszta dokumentu da się sprawdzić już w M2. Krok DSL-008 nie musi czekać na edytor.
- **Odrzucone:** przeniesienie DSL-007 przed LAY-001 (pozycje bez siatki nie mają jeszcze znaczenia).

## D13 (2026-12-07) LAY-003 testowany na pozycjach ustawionych ręcznie
- **Wybór:** kryterium LAY-003 sprawdza przykłady 03 i 07 z pozycjami ustawionymi w teście, a nie po auto-układzie.
- **Dlaczego:** auto-układ powstaje w LAY-006, który zależy od LAY-003, więc stare kryterium tworzyło cykl i blokowało cały tor LAY → EDI.
- **Odrzucone:** podział LAY-006 na dwa kroki (więcej zmian w planie, ten sam efekt).

## D14 (2026-12-08) Wersja 0.1.0 wydana, ale jeszcze nie rozpowszechniana
- **Wybór:** tag `v0.1.0` i wpis w CHANGELOG (lista funkcji i znanych braków). Strona zostaje pod tym samym adresem, ale użytkownik nie pokazuje jej jeszcze znajomym z roku, więc nie zbieramy na razie uwag w plan/INBOX.md.
- **Dlaczego:** decyzja użytkownika (DEP-003). Brakuje jeszcze przekształceń „krok po kroku” i rozpoznawania zdjęć, czyli tego, co ma być główną zaletą dla studentów.
- **Odrzucone:** pokazanie znajomym już teraz; odłożenie tagu do czasu zakładki „Krok po kroku”.

## D15 (2026-12-10) Konta w wersji Windows Forms są tylko lokalne
- **Wybór:** pierwsze okno wersji Forms to logowanie lub założenie konta (jak na zajęciach), ale konta leżą wyłącznie na tym komputerze (`%AppData%\BlokLab\accounts.json`): login, sól i skrót hasła PBKDF2-SHA256; żadnych danych nie wysyłamy przez sieć. Po zalogowaniu wybór działu (schematy blokowe, układy mechaniczne i elektryczne, charakterystyki), potem okno główne. Okna startowe powstają w projektancie formularzy Visual Studio (pliki `*.Designer.cs`).
- **Dlaczego:** użytkownik chce zakładać konto na początku programu i mieć formularze edytowalne w projektancie jak na zajęciach. Bez serwera nie ma gdzie trzymać wspólnych kont, a AGENTS.md zabrania wysyłania danych użytkownika bez decyzji.
- **Konsekwencje:** konto nie chroni przed osobą, która ma dostęp do plików komputera; to identyfikacja, nie zabezpieczenie. Strona (Blazor) zostaje bez kont. Konta „w chmurze” wymagałyby serwera i osobnej decyzji.
- **Odrzucone:** konta na serwerze (brak serwera, koszty, ochrona danych); hasło zapisane jawnie lub zwykłym skrótem bez soli.

## D16 (2026-12-10) Główny produkt: Windows Forms w Visual Studio, web później
- **Wybór:** BlokLab to projekt na zajęcia z programowania obiektowego w C#, więc głównym produktem jest program Windows Forms (`BlokLab.WinForms`), pisany i oglądany w Visual Studio 2026 z projektantem formularzy: każde okno ma plik `*.Designer.cs`, całe okno główne poza płótnem też. Wersja webowa (Blazor) zostaje i działa, ale nowe funkcje trafiają najpierw do Forms; web nadrabia później jako dodatek. Narzędzie planu (`plan.cs`) w obrębie kamienia milowego wybiera najpierw kroki WIN.
- **Dlaczego:** decyzja użytkownika; prowadzący nie podał wymagań, ale projekt ma pasować do przedmiotu (klasy, dziedziczenie, interfejsy, zdarzenia, projektant).
- **Konsekwencje:** płótno ze schematem pozostaje własną kontrolką rysowaną w GDI+ (projektant pokazuje je tylko jako prostokąt). Dokument docs/OOP.md wskazuje miejsca w kodzie dla każdego pojęcia obiektowego. Silnik (`Algebra`, `Engine`, `Editing`) bez zmian.
- **Odrzucone:** zostawienie weba jako głównej wersji; przepisanie całego programu tylko na kontrolki z projektanta (płótno i wzory wymagają rysowania w kodzie).

## D17 (2026-12-10) Wersja webowa zamrożona, wszystko w aplikacji Windows Forms
- **Wybór:** od teraz rozwijamy tylko program Windows Forms w Visual Studio (D16 zastąpiona). Strona Blazor zostaje w repozytorium i jej testy mają przechodzić, ale nie dostaje nowych funkcji; kategorie WEB, EDI, SOL i DEP nie wchodzą do kolejki GO (narzędzie `plan.cs` je pomija, a zależności od nich uznaje za spełnione). Kroki z innych kategorii, które opisują stronę (np. IO, QA, RED), robimy dla Forms; gdy brakuje odpowiednika, dopisujemy krok WIN.
- **Dlaczego:** decyzja użytkownika: projekt na programowanie obiektowe w C# ma być aplikacją okienkową, pokazywaną w projektancie formularzy; strona nie jest już potrzebna.
- **Konsekwencje:** logika wspólna (`Algebra`, `Engine`, `Editing`) zostaje bez zmian i nadal ma testy. Nowe funkcje edytora i panelu rozwiązania powstają w `BlokLab.WinForms`. Wdrożenie strony (DEP) wstrzymane.
- **Odrzucone:** usunięcie strony z repozytorium (traci się działający kod i testy, a nic to nie daje).

## D18 (2026-12-13) Rozpoznawanie zdjęć: model z obrazem przez API, klucz użytkownika (FOT-001)
- **Wybór:** program Forms wysyła zdjęcie do modelu z obsługą obrazu przez API Anthropic (Claude) z **kluczem API samego użytkownika**, zapisanym tylko na jego koncie Windows (chronionym DPAPI), nigdy w repozytorium. Dostawca stoi za interfejsem (`IDiagramRecognizer`), więc zmiana dostawcy to jedna klasa. Model odpowiada wyłącznie BlokScriptem (docs/DSL.md), niepewne miejsca jako komentarz `# niepewne: …`; dalej rozwiązuje deterministyczny silnik (D3).
- **Dlaczego:** nie ma serwera ani konta płatności projektu (D15), więc klucz użytkownika jest jedyną drogą bez kosztów dla projektu; zdjęcie wychodzi z komputera tylko po zgodzie użytkownika i tylko do dostawcy modelu. Koszt jednego rozpoznania zależy od cennika dostawcy (jedno zdjęcie to jedno wywołanie); tekst zgody i opis w aplikacji mówią, co jest wysyłane.
- **Konsekwencje:** bez klucza funkcja jest wyłączona, a reszta programu działa bez zmian; rozpoznanie może się mylić, więc po nim zawsze jest ekran sprawdzenia i zwykły edytor (WIN-047). Do testów używamy atrapy HTTP, bez prawdziwych wywołań.
- **Odrzucone:** własny serwer pośredniczący (koszty, utrzymanie, ochrona danych); lokalny model (rozmiar, jakość); klucz projektu w programie (wyciek).

## D19 (2026-12-13) Panel kroków zostaje, PDF dochodzi obok (WIN-044)
- **Wybór:** wariant B: zostaje panel kroków w oknie (użytkownikowi się podoba), a obok powstaje zapis pełnego rozwiązania do PDF (WIN-042, WIN-043). Priorytet: najpierw zdjęcie → schemat (WIN-045 do WIN-047), zaraz potem PDF.
- **Dlaczego:** decyzja użytkownika: kroki działają dobrze, PDF jest dodatkiem, a najważniejsze jest wczytywanie zdjęć.
- **Odrzucone:** tylko PDF bez panelu; odkładanie decyzji.


## D20 (2026-12-13) Zasada nadrzędna: żaden przewód nie leży na innym przewodzie
- **Wybór:** na każdym rysunku schematu, szczególnie w krokach przekształceń, przewody o różnych sygnałach nie leżą jeden na drugim i nie biegną przez elementy; wolno tylko przecięcie pod kątem prostym. Gdy trasa z wzorców łamie zasadę, `WireRouter` szuka nowej trasy po siatce (`WireSearch`); nowy element po kroku nie ląduje na węźle zaczepowym.
- **Dlaczego:** decyzja użytkownika: przy nałożonych liniach schemat w kroku jest nieczytelny.
- **Konsekwencje:** test `StepWireOverlapTests` sprawdza przed i po każdym kroku wszystkich przykładów; każda nowa reguła i każdy nowy układ musi go przechodzić. Przewody ustawione ręcznie przez użytkownika nie są zmieniane, ale inne omijają je.

## D21 (2026-12-14) Tożsamość wizualna: inżynierski błękit (UX-001)
- **Wybór:** wariant A. Akcent niebieski `#1f5fae` (jak w tabeli tokenów docs/UX.md §9.1), czcionka interfejsu Segoe UI, nagłówki Segoe UI Semibold, wzory Cambria Math. Znak programu: dwa bloki połączone strzałką, rysowany w kodzie (GDI+), w wersji jasnej, ciemnej i jednokolorowej.
- **Dlaczego:** decyzja użytkownika; spokojny, czytelny wygląd pasuje do skryptów i PDF-ów z zajęć, a kolory zgadzają się z tym, co już jest w programie.
- **Odrzucone:** grafitowy z zielenią (B), ciepły pomarańcz z Bahnschrift (C).

## D22 (2026-12-14) Przewody w krokach się nie krzyżują
Same przewody nie mogą leżeć na sobie (D20), ale ich krzyżowanie też utrudnia czytanie. Router najpierw szuka trasy bez skrzyżowań, a każdy krok jest rysowany w tym układzie (obecnym albo z `AutoLayout`), który ma mniej skrzyżowań. To zmienia tylko rysunek, nie wybór reguł ani tekst kroków. Nieuniknione skrzyżowania (np. przykład 07, krok 1) zostają pod kątem prostym; test `StepCrossingTests` dopuszcza ich razem najwyżej 3.

## D23 (2026-12-15) Kolejność działów: Laplace → elektryczne → mechaniczne → reszta
- **Wybór:** rozwój i ekran startowy idą w kolejności: dział „Transformata Laplace’a” (M14), „Układy elektryczne” (M15), „Układy mechaniczne” (M16), potem reszta: schematy blokowe (już są), charakterystyki czasowe i częstotliwościowe, połączenie działów (M17). Ekran startowy nie wskazuje żadnego działu jako „pierwszego” (bez „Zacznij od schematów blokowych”). Rozwiązania piszemy w toku z rozwiązań użytkownika (docs/STYL.md): metoda residuów ze wzorem z e^(st), „rozpiszemy każdy element po kolei”, wynik w ramce, uwagi, sprawdzenie.
- **Dlaczego:** decyzja użytkownika: tak idzie materiał na zajęciach (zestaw zadań z transformaty Laplace’a), a dział Laplace’a jest silnikiem dla obwodów i mechaniki (stany nieustalone, równania ruchu).
- **Konsekwencje:** teraz planujemy i robimy tylko dział Laplace’a (kategorie LDZ, LWE, LAL, LTR, LRR, LWZ). Działy elektryczny, mechaniczny i pozostałe rozpiszemy po kolei, dopiero gdy poprzedni będzie gotowy (decyzja użytkownika z 2026-12-15). Kategoria IO (zapis, linki, galeria w przeglądarce) i kroki webowe QA-003…007, QA-010, FOT-002…007 są zamrożone jak WEB (D17); ich odpowiedniki w Forms już są (WIN, UX).

## D24 (2026-12-15) Składnia zadań Laplace’a: „jak na kartce”
- **Wybór:** wariant A. Zadanie wpisuje się tak, jak zapisuje się je na kartce: primy i zapis Leibniza, `e^(-t)` i `exp(-t)`, mnożenie domyślne, warunki początkowe po przecinku lub średniku. Warianty B (tylko primy, `exp()`, jawne `*`) i C (jak w LaTeX) odrzucone.
- **Dlaczego:** decyzja użytkownika; student przepisuje zadanie z kartki bez uczenia się osobnego zapisu, a parser i tak zwraca jedno drzewo (`MathNode`), więc różne zapisy tego samego dają ten sam wynik.
- **Konsekwencje:** tabela zapisu w docs/DSL.md §10 jest źródłem prawdy dla tokenizera i parsera (LWE-002 i dalsze). Zapis niejednoznaczny parser zgłasza komunikatem po polsku, bez zgadywania.

## D25 (2026-12-17) Ekrany startowe bez niebieskiego tła
- **Wybór:** splash, logowanie, wybór działu i powitanie mają jednolite, spokojne tło programu (`ThemeLook.Backdrop`, jasne `#f6f7f9`, ciemne `#15181d`) zamiast niebieskiego gradientu z D21. Tekst w zwykłym kolorze, znak programu kolorowy, linki w kolorze linków.
- **Dlaczego:** decyzja użytkownika: niebieskie tło przy logowaniu i na ekranie działów się nie podoba.
- **Konsekwencje:** akcent niebieski z D21 zostaje (przyciski, znak, zaznaczenia); znika tylko tło. Zatwierdzone zrzuty ekranów startowych trzeba odświeżyć.

## D26 (2026-12-18) Pierwiastki niewymierne w równaniach: dokładnie z √
- **Wybór:** wariant „dokładnie z √”. Gdy bieguny X(s) są niewymierne (ω = √2, σ ± √5/2), wynik jest dokładny: liczby a + b√d (d bez kwadratów) liczone w `RationalFunction` z zarezerwowanym symbolem √d, z regułą (√d)² = d i usuwaniem pierwiastka z mianownika (`Surds`). Warianty „√ tylko w wyświetlaniu” i „przybliżenie dziesiętne” odrzucone.
- **Dlaczego:** decyzja użytkownika; priorytet poprawności matematycznej: wynik nadal sprawdzają dokładnie warunki początkowe, podstawienie do równania i transformata wyniku.
- **Konsekwencje:** program rozwiązuje trójmiany kwadratowe z niewymiernymi pierwiastkami (także kilka różnych √ naraz). Czynnik stopnia ≥ 3 bez pierwiastków wymiernych nadal daje komunikat. W kroku „Dane” pierwiastki nie są parametrami (nie ma dla nich założeń „≠ 0”).

## D27 (2026-12-20) Gdzie wolno liczyć na `double`
- **Wybór:** w Algebra i Engine `double` i `float` są tylko w przestrzeniach liczbowych i w kilku wyjątkach. Reszta (część symboliczna) liczy dokładnie na `BigRational`. Pilnuje tego test architektury `FloatingPointTests` (NAP-073), który ma tę samą listę.
  - `BlokLab.Algebra.Numeric`, `BlokLab.Engine.Numeric`: obliczenia liczbowe z założenia (pierwiastki, odpowiedź skokowa, druga metoda sprawdzenia).
  - `BlokLab.Engine.Frequency`: charakterystyki Bodego i Nyquista, przecięcia i zapasy stabilności odczytywane z wykresu (wartości przybliżone, rysowane i podpisywane w przybliżeniu).
  - `BlokLab.Engine.Criteria`: granice parametru w kryteriach stabilności; każda granica ma też dokładną wartość (`ParameterBound.Exact`), liczba służy tylko do porządku na osi i do wykresu.
  - `BlokLab.Engine.Pdf`: geometria strony PDF w punktach (współrzędne, rozmiary czcionek).
  - `BigRational`, `QuadraticSurd`: tylko zamiana na liczbę (`ToDouble`) do rysowania i sprawdzeń, nigdy do decyzji.
  - `ExactComplex`: przybliżony argument (`ApproximateArgument`) do rysowania.
  - `ViewportTransform`: przeliczenie siatki schematu na piksele ekranu.
- **Dlaczego:** zasada AGENTS.md §4 mówiła „bez `double` poza Numeric”, a w kodzie były uzasadnione wyjątki bez zapisu. Przenoszenie wykresów i geometrii strony do `Numeric` nie zmieniłoby obliczeń, a pomieszałoby przestrzenie nazw.
- **Konsekwencje:** nowy `double` poza tymi miejscami czerwieni test. Trzeba wtedy przenieść kod do `Numeric` albo dopisać tu powód (i do listy w teście).

## D28 (2026-12-21) Postać wyniku dla biegunów zespolonych i niewymiernych (LTR-002)
- **Wybór:** para biegunów zespolonych σ ± jω daje `e^(σt)(A cos ωt + B sin ωt)` (wariant A), np. zadanie 6: y(t) = e^(−2t)(cos 3t + ⅔ sin 3t). Bez postaci z amplitudą i fazą, ani w wyniku, ani w dopisku. Pierwiastki rzeczywiste niewymierne a ± b√d dają sumę wykładniczych z √ (jak z residuów, D26), np. A e^((−1+√2)t) + B e^((−1−√2)t), a nie e^(at)(A cosh bt + B sinh bt).
- **Dlaczego:** decyzja użytkownika. Postać A jest w większości zbiorów zadań i jest dokładna (faza wymagałaby arctg); suma wykładniczych wynika wprost z residuów, bez dodatkowego przeliczenia.
- **Konsekwencje:** docs/MATH.md §12.7 opisuje te postacie; `ToMathNode` funkcji czasu (LTR-003) i kroki dopełnienia do kwadratu (LTR-014) je stosują. Obecny dział Laplace’a już tak pisze wyniki.

## D29 (2026-12-23) Komentarz po polsku przy każdej linii programu (kategoria KOM)
- **Wybór:** każda linia kodu w `src/` (Algebra, Editing, Engine, WinForms, Cli; bez zamrożonej wersji webowej) dostaje komentarz `//` po polsku, który mówi, co ta linia robi i po co. Komentarz stoi w linii nad kodem; instrukcja na kilka linii ma jeden komentarz nad sobą, a krótkie linie mogą mieć komentarz na końcu. Pliki `*.Designer.cs` mają jeden komentarz na kontrolkę albo grupę ustawień. Istniejące komentarze XML `///` zostają po angielsku. Kod się nie zmienia: przed i po komentowaniu projekt kompiluje się do bajt w bajt takiej samej biblioteki (sprawdza to `tools/comments.cs`). Kroki KOM mają w kolejce GO pierwszeństwo przed resztą planu.
- **Dlaczego:** decyzja użytkownika. Na obronie trzeba wyjaśnić każdą linię kodu, a prowadzący zgodził się na komentarze w kodzie; po polsku, bo obrona jest po polsku. Zasada AGENTS.md §4 „komentarze po angielsku” nie dotyczy tych komentarzy.
- **Konsekwencje:** pliki są mniej więcej dwa razy dłuższe. Nowy kod w `src/` też dostaje komentarze po polsku przy każdej linii; `dotnet run tools/comments.cs -- check` pokazuje linie bez komentarza. Testów (`tests/`) to nie dotyczy.
- **Reguły sprawdzania (`tools/comments.cs check`):** linia ma komentarz, gdy komentarz `//` albo `/* */` stoi w linii bezpośrednio nad nią (komentarz XML `///` nie wystarcza, ale go nie przerywa) albo na jej końcu. Jeden komentarz obejmuje też: dalsze linie tej samej instrukcji (także linie zaczynające się od operatora, np. `?` i `:`), całą grupę dyrektyw `using`, wpisy tabeli danych (np. `['0'] = '₀',`), stałe `const` stojące jedna pod drugą (pusta linia kończy grupę) i metodę pod atrybutem. Każda inna linia potrzebuje własnego komentarza, więc mają go też `else`, `catch`, etykiety `case`, ramiona wyrażenia `switch` i elementy wyliczenia. Tekst w napisach (np. `"http://"`) nie liczy się jako komentarz. W plikach `*.Designer.cs` wystarczy komentarz co najwyżej co 15 linii kodu (jeden na kontrolkę albo grupę ustawień). `same <projekt>` kompiluje projekt z bieżących plików i z HEAD i porównuje biblioteki bajt po bajcie; `selftest` sprawdza same reguły na przykładach.


## D30 (2026-12-25) Dział „Układy elektryczne”: rysowanie obwodu i rozwiązania jak w zestawie (kategoria ELE)
- **Wybór:** drugi dział programu (po Laplace’ie, D23) to układy elektryczne w Windows Forms: obwód rysowany na płótnie (źródło e(t), R, L, C, przewody, strzałka napięcia wyjściowego) albo wpisany tekstem, a program liczy to, o co pyta zadanie: równanie różniczkowe wejścia-wyjścia, transmitancję operatorową, odpowiedź na zadane wymuszenie (metodą Laplace’a z działu M14), napięcia na pozostałych elementach i równania stanu z równaniem wyjścia. Nowy, ogólny model obwodu powstaje w `BlokLab.Engine.Electrical`; dzielnik napięcia z `BlokLab.Engine.Circuits` (RLC-001…005) zostaje bez zmian. Wzorcem są zadania 2–5 z zestawu „Zadania do samodzielnego rozwiązania” (docs/STYL.md §5). Zadania mechaniczne z tego zestawu (1, 6, 7) czekają na dział mechaniczny (INBOX).
- **Dlaczego:** decyzja użytkownika (2026-12-25): „zacznij robić plan na układy elektryczne, chcę żeby też się go budowało i rozwiązania tego typu”.
- **Konsekwencje:** kategoria ELE i kamień M16. Kroki ELE wybieramy poleceniem `GO ELE` (zwykłe GO bierze najpierw mniejsze kamienie). Nowy kod ma komentarze po polsku przy każdej linii (D29).

## D31 (2026-12-26) Kroki LRR, LWE i LDZ dopasowane do istniejącego kodu
- **Wybór:** kroki kategorii LRR, LWE i LDZ, które opisują rzeczy już zrobione w innych kategoriach (np. `LinearOde`, `OdeParser`, `OdeSolver` w `BlokLab.Engine.Laplace.Equations`), robimy na istniejącym kodzie: sprawdzamy kryteria kroku, dopisujemy brakujące testy i brakujące części w istniejących klasach. Nie zakładamy nowych przestrzeni nazw (np. `Laplace.Ode`) ani drugiego modelu obok istniejącego.
- **Dlaczego:** decyzja użytkownika (2026-12-26, wybór „Dopasuj do kodu”); podwójny kod trzeba by utrzymywać i bronić na zajęciach.
- **Konsekwencje:** nazwy klas i przestrzeni nazw w tych krokach traktujemy jako opis, nie jako polecenie. Gdy kryterium kroku wymaga czegoś, czego nie ma, dobudowujemy to w istniejących klasach, a gdy jest już spełnione, krok dostaje testy, które to pokazują.

## D32 (2026-12-28) Kryteria LTR-021 bez zależności cyklicznej
- **Wybór:** LTR-021 jest gotowy, gdy przechodzą testy na zadaniach 1–2 z docs/STYL.md §4 i na funkcjach z obecnych testów transformaty odwrotnej (każda zgodna trzema metodami). Zgodność wszystkich zadań wzorcowych sprawdza później LWZ-006.
- **Dlaczego:** decyzja użytkownika (2026-12-28). Dotychczasowe kryteria wymagały zadań z LWZ-002 i LWZ-003, a te kroki czekają na LTR-021, więc kolejka stała.
- **Konsekwencje:** blokada LTR-021 zdjęta, kryteria w planie zmienione; za nim wracają do kolejki LRR-006…, LDZ-007… i LWZ.

## D33 (2026-12-28) Przy przenoszeniu odgałęzienia przenosimy gałąź pętli (NAP-079)
- **Wybór:** gdy odgałęzienie przenosi się przed blok, reguła woli gałąź, która nie prowadzi do wyjścia (gałąź pętli), żeby blok toru głównego został na torze, a kopia trafiła do pętli. Zatwierdzony tekst kroków przykładu 11 (`Approved/11.steps.txt`) zmienia się za zgodą użytkownika.
- **Dlaczego:** decyzja użytkownika (2026-12-28): czytelniejszy rysunek, tor główny bez kopii.
- **Konsekwencje:** blokada NAP-079 zdjęta; nowy wzorzec 11 zatwierdzony tą decyzją.

## D34 (2027-01-02) Dział mechaniczny: model punktów i sił
- **Wybór:** układ mechaniczny opisujemy punktami (przemieszczenia, ściana = 0) i elementami między nimi (sprężyna k, tłumik b) oraz masami w punktach; wymuszenie to ruch punktu (przemieszczenie albo prędkość) albo siła w punkcie; pręt przy małych kątach to punkt y = φ·l. Transmitancja z równań punktów (k + bs, ms²), tok rozwiązania jak w zeszycie użytkownika (docs/STYL.md §6).
- **Dlaczego:** jeden model obejmuje wszystkie zadania z zeszytu (masy, zerowe masy, pręt, kilka mas, wejście prędkościowe) i daje dokładną transmitancję; decyzja użytkownika (2027-01-02): „zrób dział mechaniczny”, pełna zgoda na plan i kroki.
- **Konsekwencje:** kategoria MEC (M17), silnik `BlokLab.Engine.Mechanical`, okno `BlokLab.WinForms/Mechanical`.
