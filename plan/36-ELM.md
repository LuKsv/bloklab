# ELM — Układy elektryczne: model i silnik

Cel: drugi dział. Obwody RLC ze źródłami i łącznikami rozwiązywane krok po kroku: prawa Kirchhoffa, metody oczkowa i węzłowa, Thevenin/Norton, stany nieustalone metodą operatorową (z działem Laplace’a jako silnikiem: schemat operatorowy → I(s), U(s) → ℒ⁻¹ w stylu docs/STYL.md), transmitancje. Każdy wynik sprawdzony drugą metodą i symulacją.
Kod: `BlokLab.Engine.Circuits` (rozbudowa RLC-001…005). Dokumenty: docs/CIRCUITS.md (powstaje w ELM-001), docs/STYL.md.

- [ ] **ELM-001** docs/CIRCUITS.md: elementy, oznaczenia, konwencje, metody — M15
  Zrób: elementy (R, L, C, źródła napięcia i prądu: stałe, skok, sinus, ogólne f(t); łącznik z chwilą przełączenia; źródła sterowane; idealny wzmacniacz operacyjny; masa), symbole (PN-EN 60617), strzałkowanie odbiornikowe i źródłowe, oznaczenia (u_C, i_L, U(s), I(s)), metody i kolejność kroków (stan przed przełączeniem → prawa komutacji → schemat operatorowy → rozwiązanie → ℒ⁻¹ → sprawdzenie), typowe błędy.
  Gotowe, gdy: dokument zatwierdzony przez użytkownika.

- [ ] **ELM-002** Zakres działu w pierwszej wersji (decyzja) — M15 — po: ELM-001
  Zrób: warianty: A) obwody prądu stałego + stany nieustalone metodą operatorową + transmitancje (rekomendacja: to łączy się z działem Laplace’a), B) A + stan ustalony prądu sinusoidalnego (fazory, moc), C) B + obwody trójfazowe i sprzężenia magnetyczne; kroki ELM-022…023 zależą od wyboru. Zapisz D26.
  Gotowe, gdy: decyzja zapisana.

- [ ] **ELM-003** Model obwodu jako graf — M15 — po: ELM-001
  Zrób: niezmienny `Circuit`: węzły, gałęzie z elementami (rekordy dziedziczące po `CircuitElement`), łączniki (stan przed i po t₀), punkty pomiaru (napięcie między węzłami, prąd gałęzi), wartości symboliczne lub liczbowe; kompatybilność z `CircuitNetlist` z RLC.
  Gotowe, gdy: testy budowy i równości strukturalnej, konwersja z dotychczasowego zapisu dzielnika.

- [ ] **ELM-004** Walidacja obwodu — M15 — po: ELM-003
  Zrób: pętla z samych źródeł napięcia lub kondensatorów ze źródłem, przekrój z samych źródeł prądu lub cewek, wiszący element, obwód bez masy (masa dodana z notatką), zwarcie źródła; komunikaty po polsku z nazwą elementu.
  Gotowe, gdy: testy każdego błędu.

- [ ] **ELM-005** Zapis tekstowy obwodu `.obw` — M15 — po: ELM-003
  Zrób: język linii w stylu „R1 1 2 10Ω”, „L1 2 0 0,5H i(0)=1A”, „E1 1 0 skok 12V”, „S1 2 3 zamyka t=0”, wartości z przedrostkami (k, m, µ/u, n) i symbole („R1 1 2 R”), komentarze; parser z polskimi komunikatami i pozycją; drukowanie z round-trip.
  Gotowe, gdy: testy (20 obwodów, round-trip, 15 błędów).

- [ ] **ELM-006** Wartości i jednostki dokładnie — M15 — po: ELM-005
  Zrób: liczby z jednostkami i przedrostkami jako `BigRational` (10 kΩ = 10000, 47 µF = 47/1000000), symbole R, L, C w wynikach symbolicznych, wypisywanie wyników z właściwą jednostką i przedrostkiem (0,002 A → 2 mA).
  Gotowe, gdy: testy konwersji i wypisywania.

- [ ] **ELM-007** Prawa Kirchhoffa: równania krok po kroku — M15 — po: ELM-004
  Zrób: drzewo grafu, n − 1 równań prądowych i b − n + 1 oczek niezależnych; każde równanie z rysunkiem (węzeł/oczko wyróżnione — dane do ELE-013) i zapisem; rozwiązanie układu (Cramer albo podstawianie).
  Gotowe, gdy: testy (liczba równań, rozwiązanie zgodne z węzłową dla 10 obwodów).

- [ ] **ELM-008** Metoda prądów oczkowych — M15 — po: ELM-007
  Zrób: wybór oczek (dla obwodów płaskich oczka elementarne), macierz impedancji oczkowych zapisana regułą „na przekątnej suma, poza przekątną minus wspólne”, wektor źródeł, rozwiązanie i prądy gałęzi; źródła prądu (oczko przez źródło).
  Gotowe, gdy: testy (zgodność z ELM-009 dla 15 obwodów).

- [ ] **ELM-009** Metoda potencjałów węzłowych ogólnie — M15 — po: ELM-007
  Zrób: uogólnienie `NodalExplainer` (RLC-003) na dowolne obwody: macierz admitancji, źródła napięcia (supewęzeł lub węzeł o znanym potencjale), źródła sterowane; krok po kroku.
  Gotowe, gdy: testy (zgodność z ELM-008).

- [ ] **ELM-010** Przekształcenia upraszczające — M15 — po: ELM-007
  Zrób: szeregowo, równolegle, gwiazda ↔ trójkąt, zamiana źródeł (napięciowe ↔ prądowe), dzielnik napięcia i prądu; każde z rysunkiem przed i po (dane do ELE-012).
  Gotowe, gdy: testy (wartości zastępcze, zgodność z metodą węzłową).

- [ ] **ELM-011** Twierdzenia Thevenina i Nortona — M15 — po: ELM-010
  Zrób: napięcie stanu jałowego, prąd zwarcia, impedancja zastępcza (wyłączenie źródeł niezależnych; ze sterowanymi — źródło próbne), schemat zastępczy, prąd w gałęzi badanej.
  Gotowe, gdy: testy 8 obwodów.

- [ ] **ELM-012** Zasada superpozycji — M15 — po: ELM-010
  Zrób: obwód z kilkoma źródłami: kolejno jedno źródło włączone, reszta wyłączona (napięciowe zwarte, prądowe rozwarte), suma wyników; rysunek każdego podobwodu.
  Gotowe, gdy: testy 6 obwodów (zgodność z węzłową).

- [ ] **ELM-013** Stan ustalony przed przełączeniem — M15 — po: ELM-009
  Zrób: obwód dla t < 0 (stan łącznika przed t₀), prąd stały: cewka = zwarcie, kondensator = rozwarcie; i_L(0⁻), u_C(0⁻) krok po kroku; przy źródłach sinusoidalnych (gdy D26 ≥ B) — wartości chwilowe ze stanu ustalonego.
  Gotowe, gdy: testy 10 obwodów z łącznikami.

- [ ] **ELM-014** Prawa komutacji i obwód po przełączeniu — M15 — po: ELM-013
  Zrób: i_L(0⁺) = i_L(0⁻), u_C(0⁺) = u_C(0⁻) jako krok z komentarzem; obwód dla t > 0; wartości początkowe pozostałych wielkości (np. i_C(0⁺)) z obwodu w chwili 0⁺.
  Gotowe, gdy: testy (zgodność z symulacją przy t → 0⁺).

- [ ] **ELM-015** Schemat operatorowy — M15 — po: ELM-014, LTR-006
  Zrób: R → R, L → sL ze źródłem L·i_L(0⁺) (zwrot zgodny z prądem), C → 1/(sC) ze źródłem u_C(0⁺)/s, źródła → transformaty (z tablicy, z numerem pozycji); każdy element „rozpisany po kolei” jak w docs/STYL.md §2; dane rysunku schematu operatorowego.
  Gotowe, gdy: testy (wartości i zwroty źródeł wewnętrznych dla 10 obwodów).

- [ ] **ELM-016** Rozwiązanie schematu operatorowego — M15 — po: ELM-015, ELM-008
  Zrób: metoda oczkowa lub węzłowa w s (wybór: mniej równań), Cramer z `RationalMatrix`, I(s) i U(s) szukanych wielkości uproszczone do postaci do ℒ⁻¹.
  Gotowe, gdy: testy 10 obwodów RC, RL, RLC (I(s) zgodne z ręcznym rachunkiem).

- [ ] **ELM-017** Przebiegi czasowe i interpretacja — M15 — po: ELM-016, LRR-006
  Zrób: ℒ⁻¹ w stylu docs/STYL.md (residua / tablica), wynik i(t), u(t) w ramce, stała czasowa τ = RC, L/R, wartość ustalona, charakter dla RLC (ζ), w „Uwagach”.
  Gotowe, gdy: testy (wyniki 10 obwodów).

- [ ] **ELM-018** Sprawdzenie trzema metodami — M15 — po: ELM-017
  Zrób: (1) metoda klasyczna: składowa ustalona + przejściowa ze stałymi z warunków, (2) symulacja numeryczna obwodu (równania stanu u_C, i_L, RK45), (3) warunki: wartość w 0⁺ i ∞ z obwodu (zwarcie/rozwarcie) zgodne z wynikiem, bilans prądów w węźle w kilku chwilach.
  Gotowe, gdy: testy (zgodność dla wszystkich wzorców ELM-026).

- [ ] **ELM-019** Transmitancja obwodu ogólnie — M15 — po: ELM-016
  Zrób: U_wy(s)/U_we(s), I(s)/U(s), U(s)/I(s) dla dowolnego obwodu (nie tylko drabinkowego), przy zerowych warunkach; postać do schematów blokowych i charakterystyk (INT).
  Gotowe, gdy: testy (zgodność z dzielnikiem z RLC dla obwodów drabinkowych i z ręcznym rachunkiem dla mostka).

- [ ] **ELM-020** Równania stanu obwodu — M15 — po: ELM-016
  Zrób: zmienne stanu u_C, i_L, macierze A, B, C, D krok po kroku (prądy kondensatorów i napięcia cewek z praw Kirchhoffa); zgodność transmitancji z ELM-019; przekazanie do istniejącego `StateSpaceModel`.
  Gotowe, gdy: testy 6 obwodów.

- [ ] **ELM-021** Idealny wzmacniacz operacyjny — M15 — po: ELM-019
  Zrób: wirtualne zwarcie i brak prądów wejść jako krok; układy: odwracający, nieodwracający, sumator, całkujący, różniczkujący, PI, PID, filtry Sallen-Key; transmitancje krok po kroku.
  Gotowe, gdy: testy 10 układów (wyniki ze wzorów podręcznikowych).

- [ ] **ELM-022** Stan ustalony prądu sinusoidalnego (gdy D26 ≥ B) — M15 — po: ELM-002, ELM-009
  Zrób: fazory, impedancje zespolone (jω), metody oczkowa i węzłowa na liczbach zespolonych (dokładnie, gdy wymierne), wartości skuteczne, wykres wskazowy (dane do rysunku), przebieg chwilowy.
  Gotowe, gdy: testy 10 obwodów (zgodność z symulacją po zaniku przejściowego).

- [ ] **ELM-023** Moc i energia — M15 — po: ELM-022
  Zrób: moc chwilowa, czynna, bierna, pozorna (dla sinusa), energia w L i C, bilans mocy jako sprawdzenie (suma mocy źródeł = suma mocy odbiorników).
  Gotowe, gdy: testy bilansu dla 10 obwodów.

- [ ] **ELM-024** Explainer „stan nieustalony po przełączeniu” — M15 — po: ELM-018
  Zrób: `TransientExplainer` → `Solution`: Dane, Obwód przed przełączeniem (t < 0), Warunki początkowe (prawa komutacji), Schemat operatorowy (rozpiszemy każdy element po kolei), Równania w s, Rozwiązanie I(s)/U(s), Transformata odwrotna, Wynik, Uwagi (τ, charakter), Sprawdzenie; rysunek przy każdym kroku, który zmienia obwód.
  Gotowe, gdy: testy (kolejność bloków i wyniki dla wzorców).

- [ ] **ELM-025** Typowe błędy w obwodach — M15 — po: ELM-024
  Zrób: diagnoza: zły zwrot źródła L·i(0), u(0)/s zamiast u(0), pominięty warunek, cewka jako rozwarcie w stanie ustalonym, zły znak w oczku, pominięty prąd sterowany; opis w docs/CIRCUITS.md; do ćwiczeń (ELE-017).
  Gotowe, gdy: testy (każdy błąd wstrzyknięty rozpoznany).

- [ ] **ELM-026** 40 obwodów wzorcowych — M15 — po: ELM-024, ELM-019
  Zrób: `examples/obwody/*.obw` z `oczekiwane:`: DC (Kirchhoff, oczkowa, węzłowa, Thevenin), przełączenia RC, RL, RLC (aperiodyczny, krytyczny, oscylacyjny), dwa łączniki, transmitancje, wzmacniacze; wyniki policzone dwiema metodami.
  Gotowe, gdy: 40 obwodów zielonych.

- [ ] **ELM-027** Wydajność — M15 — po: ELM-026
  Zrób: obwód do 30 elementów: rozwiązanie z trzema sprawdzeniami < 1 s; limity i komunikaty.
  Gotowe, gdy: testy czasu.
