# ELE — Dział „Układy elektryczne”: rysowanie obwodu i rozwiązania

Cel: drugi dział programu (D23, D30). Student rysuje obwód tak jak na kartce (źródło e(t), R, L, C, przewody, napięcie wyjściowe zaznaczone strzałką) albo wpisuje go tekstem, wybiera, co policzyć, a program rozwiązuje zadanie w toku z zajęć: prawa Kirchhoffa i równania elementów → równanie różniczkowe wejścia-wyjścia → transmitancja operatorowa → odpowiedź na zadane wymuszenie metodą Laplace’a (jak w dziale M14) → napięcia na pozostałych elementach → równania stanu i równanie wyjścia w postaci macierzowej. Każdy wynik sprawdzony drugą metodą. Wzorcem są zadania 2–5 z zestawu „Zadania do samodzielnego rozwiązania” (docs/STYL.md §5).
Kod: silnik `BlokLab.Engine.Electrical` (nowy, ogólny model obwodu; dzielnik z `BlokLab.Engine.Circuits` zostaje), okno i płótno w `BlokLab.WinForms/Electrical`. Dokumenty: docs/MATH.md §13, docs/STYL.md §5, docs/UX.md.

- [x] **ELE-001** Matematyka i styl działu w dokumentach — M16
  Zrób: docs/MATH.md §13 „Obwody elektryczne”: elementy i ich równania (u_R = R·i, i_C = C·du_C/dt, u_L = L·di_L/dt), impedancje operatorowe przy zerowych warunkach (R, sL, 1/(sC)), prawa Kirchhoffa (napięciowe, prądowe), równanie wejścia-wyjścia z transmitancji (M(d/dt)y = L(d/dt)e), zmienne stanu (napięcia kondensatorów i prądy cewek) i wyprowadzenie A, B, C, D, konwencje strzałek (napięcie źródła, napięcie na elemencie), sprawdzenia (G(s) z równań stanu = G(s) z impedancji, równanie ↔ transmitancja, wynik z Laplace’a ↔ podstawienie do równania); docs/STYL.md §5: tok rozwiązania zadań 2–5 i tabela wyników zestawu policzonych dwiema metodami.
  Gotowe, gdy: rozdziały są w dokumentach; test, że wyniki z tabeli docs/STYL.md §5 są zapisane w testach ELE-014.

- [x] **ELE-002** Model obwodu `Circuit` — M16 — po: ELE-001
  Zrób: rekordy niezmienne: węzły (z masą), elementy dwukońcówkowe (`Resistor`, `Inductor`, `Capacitor`, `VoltageSource`, `CurrentSource`) dziedziczące po `CircuitPart` (nazwa, węzeł +, węzeł −, wartość liczbowa albo symbol), wyjście (napięcie na elemencie albo między węzłami, prąd elementu) i wejście (źródło); operacje dodaj/usuń/zmień zwracają nowy obiekt; walidacja z polskimi komunikatami (element niepodłączony, węzeł z jednym końcem, pętla samych źródeł napięcia, brak źródła, brak wyjścia, dwie takie same nazwy).
  Gotowe, gdy: testy konstrukcji, operacji i każdego komunikatu walidacji.

- [x] **ELE-003** Zapis tekstowy obwodu — M16 — po: ELE-002
  Zrób: `CircuitScript`: jedna linia na element (`e 1 0`, `R 1 2`, `C 2 0`, nazwy z indeksem `R1`), wartości (`R = 2`, `C = 1/2`, bez wartości → symbol), wyjście (`wyjście: uC` albo `wyjście: u(C)`, `wyjście: i(L)`), wymuszenie (`e(t) = u0*(1 - e^(-t/(R*C)))`, `e(t) = 5`), warunki początkowe (`uC(0) = 0`, domyślnie zerowe), co policzyć (`policz: równanie, transmitancja, odpowiedź, stan`); parser z polskimi komunikatami i miejscem błędu, drukarka, pełny obieg tekst → obwód → tekst.
  Gotowe, gdy: testy zadań 2–5 zapisanych tekstem, obieg dla 20 obwodów, 15 błędnych zapisów z komunikatem.

- [x] **ELE-004** Transmitancja operatorowa obwodu krok po kroku — M16 — po: ELE-002
  Zrób: `CircuitTransfer`: obwód operatorowy (każdy element zastąpiony impedancją), dla obwodów szeregowo-równoległych dzielnik napięcia/prądu z nazwanymi impedancjami (jak na zajęciach: G(s) = Z_wy/(Z₁ + Z_wy)), dla pozostałych metoda potencjałów węzłowych z Cramerem; wynik G(s) = U_wy(s)/E(s) w postaci z dodatnim współczynnikiem przy najwyższej potędze (RCs/(LCs² + RCs + 1)); kroki z rysunkiem obwodu operatorowego (`Snapshot`); sprawdzenie drugą metodą (węzły ↔ dzielnik).
  Gotowe, gdy: testy zadań 2–5 (G(s) jak w docs/STYL.md §5) i 8 obwodów drabinkowych z wynikiem z obu metod.

- [x] **ELE-005** Równanie różniczkowe wejścia-wyjścia — M16 — po: ELE-004
  Zrób: `CircuitEquation`: tok z zajęć dla obwodów jednooczkowych (prawo napięciowe Kirchhoffa, prąd wspólny, równania elementów, eliminacja prądu → równanie w napięciu wyjściowym), dla pozostałych z transmitancji (M(s)Y(s) = L(s)E(s) → M(d/dt)y = L(d/dt)e, przy zerowych warunkach); postać z jedynką przy y (RC·u_C′ + u_C = e) i opis stałej czasowej T; wynik jako `LinearOde` gotowy dla `OdeSolver`.
  Gotowe, gdy: testy zadań 2–5 (równanie jak w docs/STYL.md §5), zgodność równania z transmitancją dla 10 obwodów.

- [x] **ELE-006** Odpowiedź obwodu na zadane wymuszenie — M16 — po: ELE-005
  Zrób: `CircuitResponse`: wymuszenie e(t) z zapisu (`TimeExpr`, z parametrami u0, R, C), warunki początkowe (zerowe albo z zadania) → istniejący `OdeSolver` (tok „rozpiszemy każdy element po kolei”, residua, wynik w ramce w postaci zwiniętej); napięcia na pozostałych elementach z praw Kirchhoffa (u_L = e − u_R) z krokiem i sprawdzeniem; uwaga przy parametrach (np. a = 1/(RC)).
  Gotowe, gdy: testy zadań 2, 3, 4 (u_C, u_R, u_R i u_L jak w docs/STYL.md §5), sprawdzenie podstawieniem do równania i symulacją dla wartości liczbowych.

- [x] **ELE-007** Równania stanu i równanie wyjścia obwodu — M16 — po: ELE-004
  Zrób: `CircuitStateSpace`: zmienne stanu x₁…xₙ to napięcia kondensatorów i prądy cewek (kolejność: C, potem L, jak w zadaniu 5), równania z praw Kirchhoffa krok po kroku (C·du_C/dt = i_C, L·di_L/dt = u_L), postać macierzowa ẋ = Ax + Bu, y = Cx + Du; komunikat dla obwodów z pętlą kondensatorów i źródła albo przekrojem cewek (stany zależne); sprawdzenie: C(sI − A)⁻¹B + D = G(s) z ELE-004 (istniejący `StateSpaceExplainer`).
  Gotowe, gdy: test zadania 5 (A = [0 1/C; −1/L −R/L], B = [0; 1/L], C = [0 R], D = 0) i zgodność z transmitancją dla 8 obwodów.

- [x] **ELE-008** Typ zadania „Obwód elektryczny” — M16 — po: ELE-003, ELE-005, ELE-006, ELE-007
  Zrób: `CircuitTaskType` w rejestrze typów zadań: z zapisu tekstowego składa jedno rozwiązanie z częściami wybranymi w „policz:” (równanie, transmitancja, odpowiedź, napięcia na elementach, stan) w kolejności zadania, z blokami „Dane”, „Wynik”, „Sprawdzenie”; wstęp teoretyczny z rozdziałów §13 (jak LTR-029).
  Gotowe, gdy: testy zadań 2–5 jako całe rozwiązania (kolejność części, wyniki, sprawdzenia zgodne).

- [x] **ELE-009** Okno działu „Układy elektryczne” — M16 — po: ELE-008
  Zrób: `ElectricalForm` (dziedziczy po `SectionShell`, okno w projektancie `*.Designer.cs`) z polem zapisu tekstowego, wyborem „co policzyć” (pola wyboru), przyciskiem „Rozwiąż” (Ctrl+Enter) i panelem kroków; wpis działu w `SectionRegistry` jako dostępny (drugi po Laplace’ie, D23); napisy w `Ui.cs`.
  Gotowe, gdy: testy okna (zadanie 2 z tekstu daje wynik w panelu, błąd zapisu daje polski komunikat, dział widoczny na ekranie startu). Sprawdź: uruchom program, wybierz „Układy elektryczne”, wklej zadanie 4 i rozwiąż.

- [x] **ELE-010** Płótno obwodu: symbole i rysowanie — M16 — po: ELE-009
  Zrób: kontrolka `CircuitCanvas` (rysowana w `OnPaint`): symbole jak w zestawie z zajęć (rezystor prostokąt, cewka łuki, kondensator dwie kreski, źródło napięcia koło ze strzałką, źródło prądu, masa), podpisy (R, L, C, e(t)) i wartości, węzły jako kropki, przewody pod kątem prostym, strzałka napięcia wyjściowego z nazwą (u_C(t)); model rysunku `CircuitLayout` (położenia, obroty, przewody) w projekcie Editing, bez WinForms; jasny i ciemny motyw.
  Gotowe, gdy: testy modelu rysunku i testy rysowania (obraz zadań 2–5 bez nakładających się przewodów, D20). Sprawdź: zadanie 5 wygląda jak na kartce.

- [x] **ELE-016** Model szkicu obwodu i edytor (bez okna) — M16 — po: ELE-010
  Zrób: w Editing szkic obwodu `CircuitSketch` (elementy z położeniem na siatce i obrotem, przewody od końcówki do końcówki, symbole masy), węzły wyznaczane z połączeń (masa = węzeł 0), szkic z obwodu (położenia z `CircuitLayout`) i obwód ze szkicu; edytor `CircuitEditor`: wstawianie (kolejne nazwy R1, R2…), przesuwanie, obrót, łączenie końcówek, usuwanie, zaznaczanie prostokątem, cofanie i ponawianie; zapis tekstowy po każdej zmianie, a zmiana tekstu daje nowy szkic.
  Gotowe, gdy: testy edytora na modelu (wstawianie, łączenie, obrót, cofanie, synchronizacja z tekstem w obie strony, zadanie 2 narysowane operacjami daje ten sam zapis co tekst).

- [x] **ELE-017** Pasek elementów i mysz na płótnie obwodu — M16 — po: ELE-016
  Zrób: pasek elementów z podpisanymi ikonami i skrótami (R, L, C, E, J, G, W), wstawianie kliknięciem, przeciąganie, obrót (Spacja), przewód od końcówki do końcówki prowadzony pod kątem prostym, Delete, zaznaczanie prostokątem; płótno rysuje szkic z edytora, a okno odświeża zapis tekstowy.
  Gotowe, gdy: testy okna (kliknięcia i klawisze wstawiają, łączą, obracają i usuwają; zapis w polu tekstowym się zmienia).

- [x] **ELE-011** Rysowanie obwodu myszą i klawiaturą — M16 — po: ELE-010, ELE-016, ELE-017
  Zrób: pasek elementów z podpisanymi ikonami i skrótami (R, L, C, E – źródło napięcia, J – źródło prądu, G – masa, W – przewód), wstawianie kliknięciem, przeciąganie, obrót (Spacja), łączenie przewodem od końcówki do końcówki (prowadzony sam pod kątem prostym), usuwanie (Delete), cofanie i ponawianie, zaznaczanie prostokątem; po każdej zmianie zapis tekstowy (ELE-003) odświeżony, a zmiana tekstu odświeża rysunek.
  Gotowe, gdy: testy edytora na modelu (wstawianie, łączenie, obrót, cofanie, synchronizacja z tekstem w obie strony). Sprawdź: narysuj zadanie 2 w mniej niż minutę.

- [x] **ELE-012** Wejście, wyjście i wartości na rysunku — M16 — po: ELE-011
  Zrób: menu elementu: „Napięcie wyjściowe” (strzałka u(t) przy elemencie), „Prąd wyjściowy”, „Wartość…” (okno właściwości: liczba z jednostką Ω, H, F albo symbol), „Wymuszenie e(t)…” dla źródła (pole wzoru z podglądem jak w dziale Laplace’a), warunki początkowe kondensatorów i cewek; podgląd równań elementów po najechaniu.
  Gotowe, gdy: testy (wybór wyjścia zmienia zapis „wyjście:”, wartość z jednostką daje liczbę, błędny wzór daje komunikat). Sprawdź: ustaw w zadaniu 3 wymuszenie u0·e^(−t/RC) i wyjście u_R.

- [x] **ELE-018** Rysunek obwodu w krokach rozwiązania — M16 — po: ELE-012
  Zrób: karta kroku pokazuje rysunek z kroku (`CircuitSnapshot`): obwód zwykły albo operatorowy (podpisy impedancji R, sL, 1/(sC) i transformat źródeł E(s), J(s)), elementy, o których mówi krok, w kolorze akcentu; ten sam rysunek jako obraz (do PDF).
  Gotowe, gdy: testy (krok transmitancji ma rysunek operatorowy z podpisami impedancji, krok zmiennych stanu podświetla kondensatory i cewki, rysunek bez nakładających się przewodów).

- [x] **ELE-019** Wykres odpowiedzi obwodu dla wartości liczbowych — M16 — po: ELE-018
  Zrób: pod rozwiązaniem z odpowiedzią pola wartości parametrów (R, L, C, u0…), wykres odpowiedzi y(t) policzony z wyniku dokładnego po podstawieniu (istniejące wykresy), odświeżany po zmianie wartości; błędna wartość daje polski komunikat.
  Gotowe, gdy: testy (wykres zadania 2 dla R = 1, C = 1, u0 = 1 zgadza się z u0(1 − e^(−t)) − … w kilku punktach, zmiana pola odświeża wykres, zła wartość daje komunikat).

- [x] **ELE-020** PDF rozwiązania obwodu z rysunkiem — M16 — po: ELE-018
  Zrób: menu „Plik → Zapisz rozwiązanie jako PDF…” w dziale obwodów: istniejący eksport PDF z rysunkiem obwodu na początku i rysunkami kroków, wzorami i macierzami.
  Gotowe, gdy: testy (PDF zadania 2 powstaje, ma obrazy i tekst kroków).

- [x] **ELE-013** Rozwiązanie z rysunkami i PDF — M16 — po: ELE-012, ELE-018, ELE-019, ELE-020
  Zrób: kroki w panelu z rysunkiem obwodu (oryginalnego i operatorowego: impedancje sL, 1/(sC), transformaty źródeł), podświetlenie elementów, o których mówi krok (oczko, węzeł), wykres odpowiedzi dla wartości liczbowych (parametry z suwakami albo pola wartości), zapis całego rozwiązania do PDF z rysunkiem obwodu (istniejący eksport PDF).
  Gotowe, gdy: testy (krok ma rysunek, podświetlenie wskazuje właściwe elementy, PDF zadania 5 ma rysunek i macierze). Sprawdź: PDF zadań 2–5.

- [x] **ELE-014** Zadania wzorcowe zestawu i przykłady — M16 — po: ELE-008
  Zrób: zadania 2–5 z zestawu użytkownika jako pliki przykładów (zapis tekstowy + rysunek) z oczekiwanymi wynikami z docs/STYL.md §5; testy end-to-end od tekstu do wyniku; 10 dodatkowych obwodów (RC, RL, RLC szeregowy i równoległy, drabinka RC, mostek) z wynikami policzonymi dwiema metodami; przykłady w oknie „Przykłady” działu.
  Gotowe, gdy: wszystkie przykłady rozwiązane, wyniki zgodne z oczekiwanymi.

- [x] **ELE-015** Zdjęcie zadania → obwód — M16 — po: ELE-011, FOT-004
  Zrób: rozpoznanie obwodu ze zdjęcia tą samą drogą co schemat blokowy (D18, klucz tylko u użytkownika): model zwraca zapis tekstowy obwodu (ELE-003) i miejsca niepewne; użytkownik poprawia na płótnie przed rozwiązaniem; przykłady promptu z zadań 2–5.
  Gotowe, gdy: testy z udawanym rozpoznawaniem (zapis wczytany na płótno, miejsca niepewne zaznaczone, błąd sieci po polsku).

- [x] **ELE-021** Rysunek i dane jak na zajęciach — M16 — po: ELE-013
  Zrób: źródło napięcia e(t) rysowane jak w materiałach z zajęć (koło ze strzałką w środku), źródło prądu innym symbolem (koło z kreską w poprzek i strzałką obok); zapis tekstowy obwodu ukryty przed użytkownikiem (pole tylko w menu Widok → „Zapis tekstowy”); w kroku „Dane” bez opisu „Obwód: R1 (rezystor, węzły…)”, tylko wejście, wyjście, wymuszenie i warunki; po wstawieniu R, L albo C okno wartości: pole nieobowiązkowe (puste = symbol) i lista jednostek (Ω, kΩ, MΩ; H, mH, µH; F, mF, µF, nF, pF).
  Gotowe, gdy: testy (symbol źródła napięcia ze strzałką, pole zapisu ukryte, „Dane” bez „Obwód:”, okno po wstawieniu: puste daje symbol, 4,7 i kΩ daje 4700).

- [ ] **ELE-022** Równanie i transmitancja tokiem z zajęć — M16 — po: ELE-021
  Zrób: obwód jednooczkowy ze źródłem napięcia dokładnie jak w PDF użytkownika (zadania 2–5): prawo napięciowe e(t) = U_C + U_R + U_L z „wejście e(t), wyjście U_R(t)”, równania elementów w zapisie z pochodnymi d/dt (i = U_R/R, di/dt = (1/R)·dU_R/dt, U_L = (L/R)·dU_R/dt, dU_C/dt = U_R/(C·R)), pochodna całego równania, gdy jest kondensator, równanie różniczkowe wejścia-wyjścia, transformata przy zerowych warunkach (s·E(s) = …), U(s)(…) = E(s) i transmitancja operatorowa w postaci z PDF (s/((L/R)s² + s + 1/(CR))); sprawdzenie dzielnikiem impedancji zostaje jako krok sprawdzenia.
  Gotowe, gdy: testy zadań 2–5 (kolejne wzory jak w PDF) i zgodność transmitancji z obu dróg dla 10 obwodów.

- [ ] **ELE-023** Odpowiedź tokiem z zajęć — M16 — po: ELE-022
  Zrób: jak w PDF: dla e(t) = 5 V: E(s) = 5/s, U(s) = G(s)·E(s), residua z lim (s → sₖ); dla wymuszenia w równaniu z pochodną e: ℒ{de/dt} = sE(s) − e(0) i ℒ{dU/dt} = sU(s) − U(0), skrócenie wartości początkowych z e(0) = U_R(0) + U_C(0), U(s), rozkład i wynik; napięcie drugiego elementu z prawa Kirchhoffa (U_L = e − U_R).
  Gotowe, gdy: testy zadań 2, 3, 4 (wzory i wyniki jak w PDF), wynik zgodny z dotychczasową metodą.

- [ ] **ELE-024** Równania stanu tokiem z zajęć — M16 — po: ELE-022
  Zrób: jak w zadaniu 5 z PDF: x₁ = U_C, ẋ₁ = dU_C/dt = i/C = (1/C)·x₂, x₂ = i_L, prawo napięciowe e(t) = U_C + L·di/dt + i·R ⇒ ẋ₂ = −(1/L)x₁ − (R/L)x₂ + e(t)/L, macierze z podpisami „równanie stanu” i „równanie wyjścia” (y = [0 R]x + [0]u); obwody wielooczkowe zostają przy obecnym toku.
  Gotowe, gdy: test zadania 5 (kolejne wzory jak w PDF) i zgodność z transmitancją dla 8 obwodów.
