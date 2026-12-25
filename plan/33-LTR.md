# LTR — Laplace: transformata prosta i odwrotna krok po kroku

Cel: silnik, który liczy transformaty dokładnie i pokazuje tok jak na tablicy: postać funkcji, rozkład mianownika, ułamki proste (residua, wzór z pochodną, porównanie współczynników, dopełnienie do kwadratu), dopasowanie do tablicy z numerem pozycji, wynik z 1(t). Każdy wynik sprawdzony drugą metodą.
Kod: `BlokLab.Engine.Laplace` (rozbudowa LAP-001…006). Dokumenty: docs/MATH.md §12 (źródło prawdy dla tej kategorii).

- [x] **LTR-001** docs/MATH.md §12: tablica, własności, konwencje — M14
  Zrób: nowy rozdział „Transformata Laplace’a”: definicja (całka od 0⁻), tablica T1…T20 (δ, 1(t), t, tⁿ, e^(at), tⁿe^(at), sin, cos, e^(at)sin, e^(at)cos, sinh, cosh, t·sin, t·cos, opóźnione 1(t−τ)…), własności W1…W12 (liniowość, przesunięcie w s, w czasie, zmiana skali, pochodna oryginału z warunkami, całka, mnożenie przez t, dzielenie przez t, splot, wartość początkowa, wartość końcowa, okresowość), konwencje zapisu (0⁺, 1(t), kolejność składników wyniku, ułamki), strategia wyboru metody rozkładu (LTR-022) i typowe błędy (LRR-021).
  Gotowe, gdy: rozdział zatwierdzony przez użytkownika; test, że numery pozycji w kodzie (LTR-006) odpowiadają tabeli w dokumencie.

- [x] **LTR-002** Postać wyniku dla biegunów zespolonych (decyzja) — M14 — po: LTR-001
  Zrób: przedstaw warianty na zadaniu 6: A) e^(−2t)(cos 3t + ⅔ sin 3t) (jak w większości zbiorów, rekomendacja), B) (√13/3) e^(−2t) sin(3t + φ), φ = arctg(3/2), C) obie, B jako dopisek; oraz dla pierwiastków niewymiernych rzeczywistych: e^(at)(A cosh bt + B sinh bt) czy suma wykładniczych z √. Zapisz D25.
  Gotowe, gdy: decyzja zapisana w docs/DECISIONS.md i docs/MATH.md §12.

- [x] **LTR-003** Model funkcji czasu `TimeExpr` — M14 — po: LTR-001, LAL-001
  Zrób: rozszerz `TimeTerm`/`TimeFunction`: współczynniki `QuadraticSurd`, kształty: zwykły, sin, cos, sinh, cosh; opóźnienie τ (mnożnik 1(t − τ)); składniki δ(t − τ) i δ′; częstotliwość i wykładnik mogą być z √; postać kanoniczna (łączenie wyrazów podobnych, sortowanie po stabilnym kluczu); `ToMathNode` według D25.
  Gotowe, gdy: testy postaci kanonicznej (łączenie, kolejność, zero) i wyświetlania.

- [x] **LTR-004** Pochodna i całka funkcji czasu — M14 — po: LTR-003
  Zrób: symboliczna pochodna i całka od 0 do t dla każdego kształtu (t^n e^(at) sin ωt itd.) w postaci kanonicznej, z uwzględnieniem skoku w t = τ (pochodna 1(t − τ) daje δ); potrzebne do sprawdzania równań (LRR-008).
  Gotowe, gdy: testy (pochodna całki = funkcja, pochodne z tablicy, porównanie numeryczne w 20 punktach).

- [x] **LTR-005** Wartości funkcji czasu — M14 — po: LTR-003
  Zrób: wartość dokładna w t = 0⁺ i granica t → ∞ (gdy istnieje), wartość numeryczna w dowolnym t (double, tylko w `Numeric`) i próbkowanie do wykresu.
  Gotowe, gdy: testy (f(0⁺) zadania 1 = 0, granica dla zanikających, brak granicy dla oscylacji nietłumionych).

- [x] **LTR-006** Transformata prosta z tablicy — M14 — po: LTR-003
  Zrób: każdy składnik dopasowany do pozycji T1…T20 (z numerem i parametrami: „T9: a = −2, ω = 3”), suma przez liniowość (W1); krok: wzór ogólny pozycji → podstawienie → wynik.
  Gotowe, gdy: testy każdej pozycji tablicy (transformata zgodna ze wzorem w dokumencie) i odwołań.

- [x] **LTR-007** Własności transformaty jako reguły kroków — M14 — po: LTR-006
  Zrób: reguły `ILaplaceRule` (interfejs, polimorfizm): przesunięcie w s (e^(at)·f), mnożenie przez t (−F′(s)), przesunięcie w czasie (opóźnienie), zmiana skali, całka oryginału; każda zwraca krok z wzorem ogólnym, podstawieniem i wynikiem; wybór reguły, gdy składnik nie pasuje wprost do tablicy (np. t²e^(−t)sin t).
  Gotowe, gdy: testy każdej reguły (wynik równy obliczeniu z definicji dla 10 funkcji, porównanie numeryczne całki).

- [x] **LTR-008** Funkcje przedziałami i opóźnione — M14 — po: LTR-007
  Zrób: funkcja zapisana przez 1(t − τ) albo przedziałami („f(t) = 2 dla 0 ≤ t < 3, 0 dla t ≥ 3”) sprowadzona do sumy składników opóźnionych; przepisanie argumentu do postaci wymaganej przez twierdzenie o przesunięciu (t·1(t−2) = (t−2)·1(t−2) + 2·1(t−2)) pokazane jako krok.
  Gotowe, gdy: testy 10 funkcji (impuls prostokątny, trapez, piła jednego okresu).

- [!] **LTR-009** Explainer transformaty prostej — M14 — po: LTR-008
  Zrób: `ForwardLaplaceExplainer` → `Solution`: zapis funkcji, rozbicie na składniki, reguły i pozycje tablicy, suma, wynik F(s) uproszczony do jednego ułamka (opcjonalnie); sprawdzenie: transformata odwrotna wyniku równa funkcji (LTR-021) oraz numeryczna całka ∫f(t)e^(−st)dt w trzech punktach s.
  Gotowe, gdy: testy 10 zadań (wyniki z LWZ-005), oba sprawdzenia zgodne.
  Blokada: kryteria wymagają LTR-021 (transformata odwrotna z weryfikacją) i wyników zadań z LWZ-005, których jeszcze nie ma. Potrzebna zgoda użytkownika na dopisanie LTR-021 i LWZ-005 do „po:” (wtedy krok wróci do kolejki po nich).

- [x] **LTR-010** Odwrotna: przygotowanie funkcji — M14 — po: LTR-003, LAL-004
  Zrób: kroki: sprawdzenie, czy ułamek jest właściwy (gdy nie — dzielenie wielomianów, część całkowita → δ, δ′ z komentarzem); skrócenie wspólnych czynników; wyciągnięcie stałej i współczynników wiodących (2/(s²(3s+1)) = (2/3)·1/(s²(s+1/3))); rozkład mianownika na czynniki z pokazaniem Δ (LAL-003); wybór metody (LTR-022).
  Gotowe, gdy: testy (zadania 1–2, ułamek niewłaściwy, wspólny czynnik, mianownik z trójmianem).

- [x] **LTR-011** Metoda residuów ze wzorem z e^(st): bieguny pojedyncze (styl zajęć) — M14 — po: LTR-010, LAL-005, LTR-025
  Zrób: główna metoda programu, jak w rozwiązaniach użytkownika (docs/STYL.md): stała przed ℒ⁻¹ wyciągnięta („= 2·ℒ⁻¹[…] = ⅔·ℒ⁻¹[1/(s²(s+⅓))]”), lista biegunów z krotnościami („s₁ = 0, n₁ = 2; s₂ = −⅓, n₂ = 1”), wzór f(t) = Σₖ Res[F(s)e^(st)]ₛ₌ₛₖ, dla bieguna pojedynczego lim_(s→sₖ) (s − sₖ)F(s)e^(st) z przekreślonym skracanym czynnikiem (`MathNode.Cancel`), podstawienie i wynik; biegun z √ liczony w Q(√d).
  Gotowe, gdy: testy (wszystkie bieguny pojedyncze z zestawu i 10 innych, w tym niewymierne; kroki zadania 1 mają listę biegunów i przekreślenie).

- [x] **LTR-012** Bieguny wielokrotne: wzór z pochodną i e^(st) — M14 — po: LTR-011, LTR-026
  Zrób: Res = 1/(n−1)! · lim_(s→sₖ) dⁿ⁻¹/dsⁿ⁻¹[(s − sₖ)ⁿF(s)e^(st)]: pochodna wyrażenia z e^(st) liczona symbolicznie i pokazana wzorem na pochodną iloczynu/ilorazu (np. [e^(st)·t·(s+⅓) − e^(st)]/(s+⅓)²), oznaczenie składników, które w granicy dają 0, podstawienie, wynik; „Uwagi” z komentarzem, kiedy 1/(n−1)! = 1 (1/1! = 1, 1/0! = 1); wariant „ułamki proste + tablica” jako druga droga.
  Gotowe, gdy: testy (zadanie 1: s² i 3s+1; zadanie 2: (s−3)² — wynik ⅖·…; biegun potrójny; dwa bieguny podwójne) i zgodność z rozwiązaniami użytkownika z LWZ-002.

- [x] **LTR-013** Porównanie współczynników — M14 — po: LTR-011
  Zrób: druga metoda wyznaczania współczynników: sprowadzenie do wspólnego mianownika, porównanie współczynników przy potęgach s, układ równań liniowych rozwiązany krok po kroku (podstawianie lub Cramer z `RationalMatrix`); używana jako metoda sprawdzająca każde residuum i jako wybór użytkownika („Rozłóż metodą współczynników”).
  Gotowe, gdy: testy (te same współczynniki co residua dla 30 funkcji z LWZ-003).

- [x] **LTR-014** Bieguny zespolone: dopełnienie do kwadratu — M14 — po: LTR-011, LTR-002
  Zrób: dla czynnika s² + ps + q z Δ < 0: (s + p/2)² + ω² z pokazaniem rachunku, rozdzielenie licznika As + B na A(s + σ) + (B − Aσ), dopasowanie do T9/T10 (e^(at)cos, e^(at)sin) z mnożnikiem ω/ω; wynik w postaci z D25; czynnik zespolony wielokrotny (s²+ω²)² przez T13/T14 (t·sin, t·cos).
  Gotowe, gdy: testy (zadanie 6: (s+4)/(s²+4s+13), czynnik z ω = √2, czynnik podwójny).

- [x] **LTR-015** Bieguny zespolone metodą residuów zespolonych — M14 — po: LTR-014, LAL-002
  Zrób: alternatywny tok: residuum w biegunie σ + jω (`ExactComplex`), para sprzężona, złożenie 2·Re(Ke^(s₁t)) do postaci rzeczywistej; służy jako sprawdzenie LTR-014 i jako wybór użytkownika.
  Gotowe, gdy: testy (wynik identyczny z LTR-014 dla 15 funkcji).

- [x] **LTR-016** Pierwiastki rzeczywiste niewymierne — M14 — po: LTR-011, LTR-002
  Zrób: bieguny −1 ± √2 itp.: współczynniki w Q(√d), wynik jako suma wykładniczych z √ albo e^(at)(A cosh bt + B sinh bt) według D25; obie postaci równoważne (sprawdzenie transformatą).
  Gotowe, gdy: testy 8 funkcji z biegunami niewymiernymi.

- [x] **LTR-017** Czynnik e^(−sτ): transformata odwrotna z opóźnieniem — M14 — po: LTR-012, LTR-008
  Zrób: F(s) = F₁(s) + F₂(s)e^(−sτ) + …: każda część osobno, oryginał części opóźnionej z przesunięciem t → t − τ i 1(t − τ), pokazane jako krok W3; wynik przedziałami do wykresu.
  Gotowe, gdy: testy 6 funkcji (impuls prostokątny, kilka opóźnień).

- [x] **LTR-018** Mianowniki bez rozkładu dokładnego — M14 — po: LTR-012, LAL-004
  Zrób: gdy czynnik stopnia ≥ 3 nie rozkłada się dokładnie: bieguny numerycznie (`RootFinder`), współczynniki numerycznie, wynik z wyraźnym oznaczeniem „wartości przybliżone (4 cyfry znaczące)” w każdym kroku; sprawdzenie numeryczne zamiast dokładnego.
  Gotowe, gdy: testy (s³ + s + 1, s³ + 2s² + 3s + 1) z różnicą od symulacji < 1e−8.

- [x] **LTR-019** Splot — M14 — po: LTR-006, LTR-004
  Zrób: zadanie „oblicz f * g”: całka splotowa krok po kroku (podstawienie, całkowanie po τ symbolicznie dla kształtów z modelu) oraz drugą drogą przez transformatę: ℒ{f*g} = F·G i odwrotna; oba wyniki zgodne; także odwrotna transformata iloczynu „przez splot” jako metoda do wyboru.
  Gotowe, gdy: testy 8 par funkcji (obie drogi dają ten sam wynik).

- [x] **LTR-020** Wartość początkowa i końcowa w zadaniach — M14 — po: LTR-005
  Zrób: rodzaj zadania i krok sprawdzający w każdym rozwiązaniu: f(0⁺) = lim sF(s) dla s → ∞, f(∞) = lim sF(s) dla s → 0 z warunkiem stosowalności (bieguny sF(s) w lewej półpłaszczyźnie; inaczej komunikat, że twierdzenie nie działa, i dlaczego); porównanie z wartościami z wyniku (LTR-005); reużycie `ValueTheorems`.
  Gotowe, gdy: testy (zgodność dla wszystkich zadań wzorcowych, poprawny komunikat dla biegunów na osi j i w prawej półpłaszczyźnie).

- [!] **LTR-021** Explainer transformaty odwrotnej z weryfikacją — M14 — po: LTR-013, LTR-015, LTR-016, LTR-017, LTR-020
  Zrób: `InverseLaplaceExplainer` → `Solution`: przygotowanie, rozkład mianownika, postać rozkładu, współczynniki (metoda według strategii), dopasowanie do tablicy, wynik f(t)·1(t); sprawdzenia: (1) ℒ{f} = F dokładnie, (2) współczynniki drugą metodą (LTR-013/015), (3) wartość początkowa i końcowa; niezgodność = błąd programu, wynik nie jest pokazywany.
  Gotowe, gdy: testy (wszystkie zadania z LWZ-003 zgodne trzema metodami, zadania 1–2 z PDF dają wyniki z LWZ-002).
  Blokada: zależność cykliczna: kryteria wymagają zadań z LWZ-003 i wzorców z LWZ-002, a oba kroki są po LWZ-001, który jest po LTR-021. Propozycja: kryteria na zadaniach 1–2 z docs/STYL.md §4 i na funkcjach z obecnych testów transformaty odwrotnej; zgodność 40 zadań z LWZ-003 i tak sprawdza LWZ-006. Potrzebna zgoda użytkownika na tę zmianę kryteriów.

- [x] **LTR-022** Strategia wyboru metody jak na zajęciach — M14 — po: LTR-014
  Zrób: `DecompositionStrategy` według docs/STYL.md: domyślnie metoda residuów z e^(st) (LTR-011/012) dla biegunów rzeczywistych; gdy składnik od razu pasuje do tablicy (1/(s+a), 1/(s+a)², (s+a)/((s+a)²+ω²)) — tablica bez rachunku; bieguny zespolone — dopełnienie do kwadratu i tablica (jak zadanie 6); w równaniach różniczkowych każdy składnik X(s) osobno (jak zadanie 4); ułamki proste z zasłanianiem i porównanie współczynników jako druga metoda i wybór użytkownika; opis w docs/MATH.md §12 zgodny z kodem.
  Gotowe, gdy: testy wyboru metody dla 15 typowych mianowników i dla zadań 1–6 (wybór taki jak w rozwiązaniach użytkownika).

- [ ] **LTR-023** Czytelność kroków transformaty — M14 — po: LTR-021, LAL-007
  Zrób: nazwy reguł po polsku („Rozkład na ułamki proste”, „Współczynnik przy biegunie s = −2 (zasłanianie)”, „Pozycja T5 tablicy”), łańcuchy równości (LAL-007), wyróżnienia podstawianych wartości (`Highlight`), kroki pomocnicze (rachunek pochodnej, układ równań) oznaczone jako zwijane; poziom szczegółowości (LDZ-020) jako parametr explainera.
  Gotowe, gdy: testy (każdy krok ma nazwę, wzór ogólny i wynik; trzy poziomy dają różną liczbę kroków przy tym samym wyniku).

- [ ] **LTR-024** Limity i wydajność — M14 — po: LTR-021
  Zrób: stopień mianownika do 12, krotność do 6, liczba składników do 30: < 200 ms; powyżej — polski komunikat z powodem; brak operacji wykładniczych bez limitu.
  Gotowe, gdy: testy czasu i komunikatów.

- [x] **LTR-025** Model kroku w stylu zajęć: sekcje, uwagi, sprawdzenie — M14 — po: LTR-001
  Zrób: rozszerz `Solution`/`SolutionStep` o rodzaje bloków używane przez użytkownika: „Dane” (zadanie, f(t) = ?), kroki toku, „Wynik” (w ramce, postać rozwinięta i zwinięta), „Uwagi” (komentarze metody), „Sprawdzenie” (każde sprawdzenie z napisem „zgodne z warunkiem początkowym” albo „zgodne z twierdzeniem o wartości początkowej”); zapis w tekście, LaTeX i PDF.
  Gotowe, gdy: testy zapisu każdego rodzaju bloku we wszystkich formatach.

- [x] **LTR-026** Pochodna wyrażeń z e^(st) po s — M14 — po: LAL-005, LAL-006
  Zrób: symboliczne wyrażenie „funkcja wymierna · e^(st)” (`ResidueExpression`) i jego pochodne po s (iloczyn, iloraz, łańcuch: d/ds e^(st) = t·e^(st)) w postaci do pokazania krok po kroku oraz w postaci uproszczonej; granica przy s → sₖ przez podstawienie (dokładnie).
  Gotowe, gdy: testy pochodnych 1. i 2. rzędu (zadania 1, 2, 3) z porównaniem numerycznym.

- [x] **LTR-027** Postać zwinięta wyniku — M14 — po: LTR-003
  Zrób: obok postaci rozwiniętej postać „jak w ramce u użytkownika”: wspólny czynnik wykładniczy i stała przed nawias (2e^(−t)·t + 2e^(−t) = 2e^(−t)(t + 1); 2t − 6 + 6e^(−t/3) = 6(⅓t − 1 + e^(−t/3)); ⅖te^(3t) − (2/25)e^(3t) + (2/25)e^(−2t) = (2/25)[e^(−2t) + e^(3t)(5t − 1)]); wybór najkrótszej postaci, obie równoważne.
  Gotowe, gdy: testy (wyniki zadań 1, 2, 3, 5, 6 w postaci zwiniętej jak w rozwiązaniach użytkownika; równoważność sprawdzana transformatą).

- [x] **LTR-028** Kompendium teorii transformaty Laplace’a — M14 — po: LTR-001, LAL-007
  Zrób: `LaplaceTheory` w silniku: rozdziały jako dane (`TheorySection`: tytuł, krótkie wyjaśnienie, wzory jako `MathNode`, opcjonalne wyprowadzenie krok po kroku, przykład): definicja i warunki istnienia (rząd wykładniczy), oryginał i transformata, 1(t) i δ(t), tablica T1…T20, własności W1…W12 z wyprowadzeniami (np. ℒ[f′] = sF(s) − f(0⁺) przez całkowanie przez części, ℒ[f″] z dwukrotnego użycia), twierdzenia o wartości początkowej i końcowej z warunkami, splot (Borel), wzór na transformatę odwrotną przez residua (Res[F(s)e^(st)], wzór dla bieguna n-krotnego), ułamki proste i ich związek z residuami, dopełnienie do kwadratu, metoda operatorowa rozwiązywania równań (schemat kroków z docs/STYL.md); treść zgodna z docs/MATH.md §12.
  Gotowe, gdy: testy (każdy rozdział ma wzory; numery T i W zgodne z tablicą silnika; wyprowadzenia kończą się wzorem z tablicy).

- [x] **LTR-029** Wstęp teoretyczny dopasowany do zadania — M14 — po: LTR-028, LTR-025
  Zrób: `TheoryIntroBuilder`: z gotowego rozwiązania zbiera tylko to, czego użyto (definicja, użyte pozycje tablicy, użyte własności, wzór residuów dla biegunów pojedynczych i/lub wielokrotnych, transformata pochodnych do rzędu równania, dopełnienie do kwadratu, twierdzenie o wartości początkowej ze sprawdzenia) i składa blok „Wstęp teoretyczny” na początku `Solution`; trzy poziomy: „Same wzory”, „Wzory z wyjaśnieniem” (domyślnie), „Z wyprowadzeniami”; opcja „Pełny wstęp” bierze całe kompendium.
  Gotowe, gdy: testy (zadanie 1: wstęp ma wzór dla bieguna podwójnego i pojedynczego, nie ma dopełnienia do kwadratu; zadanie 6: ma ℒ[f″], dopełnienie i T9/T10; poziomy różnią się długością).

- [ ] **LTR-030** Sprawdzenie transformatą dla impulsów δ′, δ″ — M14 — po: LTR-007, LTR-011
  Zrób: `PropertyTransform` daje transformatę pochodnych impulsu (ℒ[δ⁽ⁿ⁾] = sⁿ, T1 z W5), żeby sprawdzenie „transformata wyniku” w `ResidueInverse` i `CompletingSquare` nie odrzucało poprawnego wyniku ułamka, w którym stopień licznika jest co najmniej o 1 większy od stopnia mianownika. Dziś (s³ + 2)/(s(s + 1)) daje poprawne δ′(t) − δ(t) + 2 − e^(−t), a explainer kończy się komunikatem „to błąd programu” (znalezione przy LTR-022).
  Gotowe, gdy: testy ((s³ + 2)/(s(s + 1)), (s³ + 2)/(s + 1), s⁴/(s² + 1)) w obu explainerach, sprawdzenia zgodne; przykład dopisany do testu wyboru metody z LTR-022.
