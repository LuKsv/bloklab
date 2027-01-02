# Zasady matematyczne BlokLab

To jest źródło prawdy dla całej matematyki w programie. Kod ma robić dokładnie to, co tu opisano.
Jeśli implementacja pokaże błąd w tym dokumencie, agent AI **nie poprawia go sam**: opisuje problem użytkownikowi (z dowodem) i czeka na decyzję.

Wszystko dzieje się w dziedzinie operatorowej (transformata Laplace’a, zerowe warunki początkowe). Układy są jednowymiarowe (SISO na każdym połączeniu), więc transmitancje są przemienne: `G1·G2 = G2·G1`.

---

## 1. Elementy schematu

| Element | Symbol na rysunku | Równanie |
|---|---|---|
| Wejście (np. `U`, zakłócenie `Z`) | strzałka z nazwą | źródło sygnału |
| Wyjście (np. `Y`, uchyb `E`) | strzałka z nazwą | odczyt sygnału |
| Blok | prostokąt z transmitancją | `y = G·x` |
| Węzeł sumacyjny (sumator) | kółko, przy każdym wejściu znak `+` lub `−` | `y = σ1·x1 + σ2·x2 + …`, `σi ∈ {+1, −1}` |
| Węzeł zaczepowy (rozgałęzienie) | kropka na linii | ten sam sygnał idzie kilkoma drogami, bez zmiany wartości |

Transmitancja bloku to symbol (`G1`, `H2`, `K`, `K_p`) albo wyrażenie w `s` (`1/(s+2)`, `K/(T*s+1)`).
Sygnał to wyjście elementu. Wejście bloku lub sumatora jest zawsze połączone z dokładnie jednym sygnałem.

## 2. Połączenia podstawowe

**2.1 Szeregowe.** Wyjście bloku `G1` trafia tylko do bloku `G2`:
`G = G1·G2`.

**2.2 Równoległe.** Sygnał rozgałęzia się do `G1` i `G2`, a ich wyjścia trafiają do tego samego sumatora ze znakami `σ1`, `σ2`:
`G = σ1·G1 + σ2·G2`. Gałąź bez bloku (sam przewód) ma transmitancję `1`.

**2.3 Sprzężenie zwrotne.** Sumator → tor główny `G` → rozgałęzienie → tor sprzężenia `H` → z powrotem do tego samego sumatora ze znakiem `σ`:

```
Gz = G / (1 − σ·G·H)
ujemne sprzężenie (σ = −1):   Gz = G / (1 + G·H)
dodatnie sprzężenie (σ = +1): Gz = G / (1 − G·H)
jednostkowe (bez bloku H):    H = 1
```

Jeśli tor główny jest pusty (sumator łączy się prosto z rozgałęzieniem), to `G = 1`.

## 3. Przekształcenia równoważne (przenoszenie węzłów)

Przenosimy **pojedyncze odgałęzienie** węzła zaczepowego albo **pojedyncze wejście** sumatora przez sąsiedni blok `G`.
Gdy węzeł ma tylko dwa połączenia, oznacza to przeniesienie całego węzła (tak, jak na zajęciach).

| # | Reguła | Przed | Po | Kompensacja |
|---|---|---|---|---|
| 3.1 | Węzeł zaczepowy **przed** blok | `x → G → •`, odgałęzienie bierze `G·x` | odgałęzienie bierze `x` | w odgałęzieniu blok `G` |
| 3.2 | Węzeł zaczepowy **za** blok | `x → • → G`, odgałęzienie bierze `x` | odgałęzienie bierze `G·x` | w odgałęzieniu blok `1/G` |
| 3.3 | Węzeł sumacyjny **za** blok | `(x ± z) → G` | `G·x ± (G·z)` | na wejściu `z` blok `G` |
| 3.4 | Węzeł sumacyjny **przed** blok | `G·x ± z` | `G·(x ± z/G)` | na wejściu `z` blok `1/G` |
| 3.5 | Zamiana kolejności sumatorów | `(x + a) + b` | `(x + b) + a` | brak (wyjście pierwszego idzie tylko do drugiego) |
| 3.6 | Połączenie sumatorów | `(x + a) + b` | jeden sumator `x + a + b` | brak (jak wyżej) |
| 3.7 | Zamiana / połączenie węzłów zaczepowych | dwa sąsiednie rozgałęzienia | jedno rozgałęzienie | brak |
| 3.8 | (zaawansowane) Węzeł zaczepowy przez sumator | odgałęzienie przed / za sumatorem | odgałęzienie po drugiej stronie | w odgałęzieniu dodatkowy sumator z pozostałymi wejściami (ze zmienionym znakiem, gdy przenosimy za sumator) |

**Test sygnałów.** Przekształcenie jest poprawne wtedy i tylko wtedy, gdy każdy sygnał, który istnieje przed i po przekształceniu (poza wnętrzem zmienianego fragmentu), ma tę samą wartość jako funkcja wejść. Tego testu używa „Sprawdź mój krok”.

## 4. Graf przepływu sygnałów i wzór Masona

### 4.1 Budowa grafu ze schematu
- Węzeł grafu = sygnał. Wejścia schematu są źródłami.
- Blok `G` daje gałąź `x → y` o wzmocnieniu `G`.
- Sumator daje gałęzie `xi → y` o wzmocnieniach `σi` (`+1` albo `−1`).
- Węzeł zaczepowy **nie** tworzy nowego węzła: jego wyjście to ten sam sygnał co wejście.
- Dla wybranego wyjścia `Y` dokładamy ujście `Y*` i gałąź `Y → Y*` o wzmocnieniu `1`, żeby ujście nie miało gałęzi wychodzących.
- Wzmocnienie gałęzi przechowujemy jako iloczyn „atomów” (nazw bloków) ze znakiem. Wartości bloków podstawiamy dopiero na końcu (§11).

### 4.2 Definicje
- **Ścieżka w przód**: droga od wejścia do wyjścia, każdy węzeł co najwyżej raz. `Pk` to iloczyn wzmocnień jej gałęzi.
- **Pętla**: droga zamknięta, każdy węzeł co najwyżej raz. `Li` to iloczyn wzmocnień jej gałęzi (znak `−` sumatora wchodzi do `Li`, np. `L1 = −G1·G2·H1`).
- Pętle (lub pętla i ścieżka) **stykają się**, gdy mają wspólny węzeł.

### 4.3 Wzór Masona

```
T = (1/Δ) · Σk Pk·Δk
Δ  = 1 − Σ Li + Σ Li·Lj − Σ Li·Lj·Lm + …
```
Sumy biegną po wszystkich zbiorach 1, 2, 3, … pętli **parami niestykających się**.
`Δk` liczymy jak `Δ`, ale tylko z pętli, które nie stykają się ze ścieżką `k`.

### 4.4 Przykład (Ogata, trzy zazębione pętle)
Schemat: `U → S1 → S2 → G1 → S3 → G2 → P1 → G3 → P2 → Y`, sprzężenia: `P1 → H1 → (+)S2`, `P2 → H2 → (−)S3`, `P2 → (−)S1`.

- Ścieżki: `P1 = G1G2G3`.
- Pętle: `L1 = G1G2H1`, `L2 = −G2G3H2`, `L3 = −G1G2G3`. Wszystkie stykają się (wspólny sygnał za `G2`).
- `Δ = 1 − (L1 + L2 + L3) = 1 − G1G2H1 + G2G3H2 + G1G2G3`, `Δ1 = 1`.
- Wynik: `Y/U = G1G2G3 / (1 + G1G2G3 − G1G2H1 + G2G3H2)` (wyrazy w kolejności z §7).

## 5. Metoda równań (podstawianie i Cramer)

1. Niewiadome to sygnały za węzłami sumacyjnymi i sygnały wyjść. Dla każdej zapisujemy równanie, wstawiając łańcuchy bloków jako iloczyny, np. `E1 = U − H1·Y`, `E2 = G1·E1 + Z`, `Y = G2·E2`.
2. **Podstawianie**: eliminujemy niewiadome pośrednie, aż zostanie `Y = T·U`. Kolejność: najpierw niewiadome o najprostszych równaniach (najmniej wyrazów), remis rozstrzyga kolejność wzdłuż toru głównego.
3. **Postać macierzowa**: `(I − A)·x = b·U`, gdzie `A[i,j]` to wzmocnienie gałęzi `xj → xi`.
   Reguła Cramera: `xk = det(Mk) / det(M)`, `M = I − A`, `Mk` to `M` z kolumną `k` zastąpioną przez `b`.
4. `det(I − A) = Δ` z §4.3. Dlatego metoda równań i Mason muszą dać ten sam wynik: to podstawowa kontrola poprawności programu.

## 6. Wiele wejść i wyjść
- **Superpozycja**: `Y = G_YU·U + G_YZ·Z`. Każdą transmitancję liczymy przy pozostałych wejściach równych zero.
- W przekształceniach pierwszy krok to „Przyjmujemy Z = 0”: usuwamy wejście `Z` i odpowiadające mu wejście sumatora.
- **Wyjście wewnętrzne** (np. uchyb `E` za pierwszym sumatorem): liczymy `E/U` tak samo, wyjście jest po prostu w środku schematu.
- Brak ścieżki od wejścia do wyjścia daje transmitancję `0` (z wyjaśnieniem).

## 7. Postać wyniku (konwencje wyświetlania)
- Wynik zawsze skrócony: licznik i mianownik bez wspólnego czynnika.
- **Symbolicznie**: mianownik zaczyna się od wyrazu wolnego, np. `1 + G2H2 + G1G2H1`. Kolejność wyrazów: stała, potem rosnący stopień, w obrębie stopnia porządek symboli.
- **Porządek symboli**: `G` przed `H`, potem pozostałe litery alfabetycznie, łacińskie przed greckimi; numery rosnąco liczbowo (`G2 < G10`); symbol z indeksem po symbolu bez indeksu (`K < K_p`); zmienna `s` zawsze na końcu.
- Iloczyny bez kropki: `G1G2H1` (w zapisie tekstowym `G1*G2*H1`).
- Gdy cały licznik jest ujemny, minus stoi przed ułamkiem: `−G1/(1 + G1H1)`.
- **Liczbowo**: wielomiany w `s` malejąco (`s³ + 3s² + 2s + 5`), współczynniki całkowite i względnie pierwsze, dodatni współczynnik przy najwyższej potędze `s` w mianowniku.
- **Znak mianownika (normalizacja)**: współczynniki licznika i mianownika są całkowite i wszystkie razem nie mają wspólnego dzielnika (`1/(2H1)`, a nie `(1/2)/H1`). Gdy mianownik zależy od `s`, dodatni jest wyraz przy najwyższej potędze `s` (jego współczynnik wiodący). Gdy nie zależy od `s`, dodatni jest wyraz wolny, a jeśli go nie ma: pierwszy wyraz w porządku wyświetlania. Dlatego `G1/(1 − G1H1)` zostaje w tej postaci, a nie `−G1/(G1H1 − 1)`.
- **Postać iloczynowa** (opcja): `s(s + 1)(s + 2)`, gdy pierwiastki są wymierne.
- Nazwy bloków zastępczych: `G_z1`, `G_z2`, … (wyświetlane jako G z indeksem z1), numerowane w kolejności powstawania. Gdy nazwa jest zajęta, bierzemy następny numer.

## 8. Strategia przekształceń krok po kroku

Silnik ma rozwiązywać zadanie tak, jak dobry student na kolokwium: najprostsze kroki najpierw, przenoszenie węzłów tylko wtedy, gdy trzeba.

1. **Przygotowanie**: wybór pary wejście → wyjście; superpozycja (krok „Przyjmujemy Z = 0”); wyjście wewnętrzne dostaje własne rozgałęzienie.
2. **Porządkowanie** po każdym kroku (w ramach tego samego kroku, bez osobnej pozycji na liście): usuń sumator z jednym wejściem `+`, blok o transmitancji `1`, rozgałęzienie z jednym wyjściem; połącz sąsiednie rozgałęzienia.
   Sumator z jednym wejściem `−` (np. po superpozycji): jeśli jego sygnał przez same bloki (bez rozgałęzień) trafia do wejścia innego sumatora, usuwamy go i odwracamy znak tamtego wejścia (sprzężenie zostaje ujemne, jak na zajęciach). W przeciwnym razie zamieniamy go na blok `−1`.
3. **Redukcje proste**, w tej kolejności priorytetu:
   1. połączenie szeregowe,
   2. połączenie równoległe (także dwa odgałęzienia tego samego węzła trafiające do tego samego sumatora),
   3. połączenie sumatorów (reguła 3.6), gdy upraszcza schemat,
   4. sprzężenie zwrotne: najpierw najbardziej wewnętrzna (najmniejsza) pętla.
   Remis rozstrzyga kolejność wzdłuż toru głównego, od wejścia.
4. **Pętle zazębione** (nic z punktu 3 nie pasuje): szukamy przeniesień z §3 (3.1–3.7). Wybieramy sekwencję co najwyżej 3 przeniesień, po której redukcje proste kończą zadanie. Kryteria, po kolei:
   1. najmniej przeniesień,
   2. najmniej bloków odwrotnych `1/G` (dlatego 3.1 i 3.3 mają pierwszeństwo przed 3.2 i 3.4),
   3. najmniej wszystkich kroków,
   4. stała kolejność: węzły zaczepowe przed sumacyjnymi, elementy bliżej wejścia przed dalszymi.
5. **Reguła 3.8** (węzeł zaczepowy przez sumator) tylko wtedy, gdy punkt 4 nie znalazł rozwiązania.
6. **Awaryjnie**: gdy przeszukiwanie przekroczy limit, pokazujemy wynik metodą Masona z komunikatem „Nie znalazłem klasycznej drogi przekształceń, wynik policzony wzorem Masona”.
7. **Ostatni krok**: blok wypadkowy upraszczamy do postaci z §7, pokazując mnożenie licznika i mianownika przez wspólny mianownik.

Każdy krok zawiera: nazwę reguły, elementy, których dotyczy, wzór ogólny reguły, podstawienie, wynik uproszczony, rysunek schematu po kroku (zmienione elementy wyróżnione) i jest automatycznie sprawdzany (§9).

## 9. Jak program sam się sprawdza
- **Mason = równania (Cramer)** dla każdej pary wejście → wyjście. Niezgodność to błąd programu, a nie użytkownika.
- **Po każdym kroku przekształceń**: transmitancje wejście → wyjście nie mogą się zmienić. W aplikacji: szybki test na losowych liczbach wymiernych (co najmniej 3 niezależne punkty, test Schwartza–Zippela). W testach: porównanie dokładne (`N1·D2 − N2·D1 = 0`).
- **Δ ≡ 0**: układ osobliwy (pętla algebraiczna bez dynamiki), komunikat zamiast wyniku.
- Ten sam schemat zawsze daje te same kroki (determinizm).

## 10. Typowe błędy (podpowiedzi i „Sprawdź mój krok”)
1. Przeniesienie węzła bez bloku kompensującego.
2. Odwrotna kompensacja (`G` zamiast `1/G` lub odwrotnie).
3. Zły znak sprzężenia (`G/(1 + GH)` przy sprzężeniu dodatnim).
4. Traktowanie pętli zazębionych jak zagnieżdżonych (redukcja „na skróty”).
5. Pominięcie iloczynów pętli niestykających się w `Δ`.
6. Przyjęcie `Δk = 1` dla ścieżki, która nie dotyka wszystkich pętli.
7. Zgubienie zakłócenia lub pominięcie superpozycji.

## 11. Wartości liczbowe
- Wartości bloków (`G1 = 1/(s+1)`) i parametrów (`K = 5`) podstawiamy do wyniku symbolicznego i skracamy.
- Parametry bez wartości zostają symbolami (`K/(s² + s + K)`).
- Bieguny to pierwiastki mianownika po skróceniu, zera to pierwiastki licznika.
- Stabilność: wszystkie bieguny mają `Re < 0`; biegun na osi urojonej oznacza granicę stabilności.
- Odpowiedź skokowa: symulacja w przestrzeni stanów (postać sterowalna, RK4 lub dyskretyzacja dokładna), tylko dla transmitancji właściwych (stopień licznika ≤ stopień mianownika).
- Arytmetyka symboliczna jest dokładna (`BigInteger`, ułamki). Liczby zmiennoprzecinkowe (`double`) wolno używać tylko w części liczbowej: pierwiastki, symulacja, wykresy.

## 12. Transformata Laplace’a: oryginały, transformaty, równania różniczkowe

Rozdział dotyczy działu „Transformata Laplace’a” (M14). Układ rozwiązań (kolejność kroków, rysunki, uwagi) jest w docs/STYL.md; tu są reguły matematyczne. W tym dziale warunki początkowe **nie** są zerowe: podaje je zadanie (w odróżnieniu od §1–§11).

### 12.1 Definicja i oznaczenia
- Transformata funkcji f(t): `F(s) = ℒ[f(t)] = ∫₀⁻^∞ f(t)·e^(−st) dt`; dolna granica 0⁻ obejmuje impuls δ(t) w zerze.
- Oryginał jest równy 0 dla t < 0: f(t) znaczy f(t)·1(t). Wynik zapisujemy dla t ≥ 0 (czynnik 1(t) pomijamy, gdy nie powoduje wątpliwości).
- `ℒ⁻¹[F(s)]` oznacza oryginał; ℒ i ℒ⁻¹ są liniowe i jednoznaczne (dwie różne funkcje ciągłe na t ≥ 0 mają różne transformaty).
- Wielkie litery to transformaty małych: F(s) ↔ f(t), X(s) ↔ x(t), V(s) ↔ v(t).
- Zmienna s jest zespolona; transformata istnieje dla Re s > a, gdzie a to wykładnik wzrostu oryginału. W zadaniach z automatyki zakładamy, że s leży w tym obszarze i nie sprawdzamy go osobno.

### 12.2 Tablica transformat (T1…T20)
Numery pozycji są stałe: występują w kodzie (`LaplaceTable`), w rozwiązaniach i w testach. Parametry: a, b, ω, τ ≥ 0 rzeczywiste, n = 0, 1, 2, …

| Nr | Oryginał f(t), t ≥ 0 | Transformata F(s) |
|---|---|---|
| T1 | δ(t) | 1 |
| T2 | 1(t) | 1/s |
| T3 | t | 1/s² |
| T4 | tⁿ | n!/sⁿ⁺¹ |
| T5 | e^(at) | 1/(s − a) |
| T6 | tⁿ·e^(at) | n!/(s − a)ⁿ⁺¹ |
| T7 | sin ωt | ω/(s² + ω²) |
| T8 | cos ωt | s/(s² + ω²) |
| T9 | e^(at)·sin ωt | ω/((s − a)² + ω²) |
| T10 | e^(at)·cos ωt | (s − a)/((s − a)² + ω²) |
| T11 | sinh bt | b/(s² − b²) |
| T12 | cosh bt | s/(s² − b²) |
| T13 | t·sin ωt | 2ωs/(s² + ω²)² |
| T14 | t·cos ωt | (s² − ω²)/(s² + ω²)² |
| T15 | 1(t − τ) | e^(−τs)/s |
| T16 | δ(t − τ) | e^(−τs) |
| T17 | sin ωt − ωt·cos ωt | 2ω³/(s² + ω²)² |
| T18 | e^(at)·sinh bt | b/((s − a)² − b²) |
| T19 | e^(at)·cosh bt | (s − a)/((s − a)² − b²) |
| T20 | (e^(at) − e^(bt))/(a − b), a ≠ b | 1/((s − a)(s − b)) |

T2 to T4 z n = 0, T5 to T6 z n = 0 (z konwencją 0! = 1, t⁰ = 1). T17 wynika z T7 i T14, T20 z T5 i liniowości. Wszystkie pozycje są sprawdzane w testach całką numeryczną i drugą metodą (własności z §12.3).

### 12.3 Własności (W1…W12)

| Nr | Własność | Wzór |
|---|---|---|
| W1 | liniowość | ℒ[αf + βg] = αF(s) + βG(s) |
| W2 | przesunięcie w s (tłumienie) | ℒ[e^(at)·f(t)] = F(s − a) |
| W3 | przesunięcie w czasie | ℒ[f(t − τ)·1(t − τ)] = e^(−τs)·F(s), τ ≥ 0 |
| W4 | zmiana skali | ℒ[f(at)] = (1/a)·F(s/a), a > 0 |
| W5 | pochodna oryginału | ℒ[f′] = sF(s) − f(0⁺); ℒ[f⁽ⁿ⁾] = sⁿF(s) − sⁿ⁻¹f(0⁺) − sⁿ⁻²f′(0⁺) − … − f⁽ⁿ⁻¹⁾(0⁺) |
| W6 | całka oryginału | ℒ[∫₀ᵗ f(u)du] = F(s)/s |
| W7 | mnożenie przez t | ℒ[t·f(t)] = −F′(s); ℒ[tⁿ·f(t)] = (−1)ⁿ·F⁽ⁿ⁾(s) |
| W8 | dzielenie przez t | ℒ[f(t)/t] = ∫ₛ^∞ F(u)du, gdy f(t)/t ma w 0⁺ granicę skończoną |
| W9 | splot | ℒ[(f∗g)(t)] = F(s)·G(s), (f∗g)(t) = ∫₀ᵗ f(u)g(t − u)du |
| W10 | wartość początkowa | f(0⁺) = lim_(s→∞) sF(s), gdy granica istnieje |
| W11 | wartość końcowa | lim_(t→∞) f(t) = lim_(s→0) sF(s), gdy wszystkie bieguny sF(s) mają Re < 0 |
| W12 | oryginał okresowy | f(t + T) = f(t) ⇒ F(s) = (1/(1 − e^(−sT)))·∫₀ᵀ f(t)e^(−st) dt |

- **Konwencja 0⁺ w W5.** Zadanie podaje warunki w 0⁺ (x(0⁺)), jak w zapisach z zajęć. Wzór W5 z 0⁺ obowiązuje, gdy pochodną rozumiemy jako funkcję na t > 0 (skok w zerze nie daje δ). Pochodna w sensie uogólnionym (z impulsem od skoku w zerze) ma w W5 wartość z 0⁻. Program traktuje warunki z zadania jako 0⁺ i mówi o tym w uwagach; wejście z δ lub skokiem wymusza 0⁻ (LRR-012).
- **W10 i W11 mają założenia.** W10: f(t) ma granicę w 0⁺; dla F(s) właściwej (stopień licznika < stopień mianownika) granica sF(s) jest skończona. W11: gdy choć jeden biegun sF(s) ma Re ≥ 0, wartość końcowa nie istnieje albo wzór jest błędny (np. sin ωt: sF(s) = ωs/(s² + ω²) → 0, a granica f nie istnieje). Program przed użyciem sprawdza bieguny i pisze, czy twierdzenie można stosować.
- Z W2 i W3 wynikają pozycje T5, T6, T9, T10, T15, T16, T18, T19 z pozycji bazowych; w rozwiązaniach powołujemy się na obie (T9 przez T7 i W2).

### 12.4 Metoda residuów (oryginał z F(s) wymiernej)
Dla F(s) = L(s)/M(s) właściwej (stopień L < stopień M) o biegunach sₖ krotności nₖ:

`f(t) = Σₖ Res_(s=sₖ) [F(s)·e^(st)]`

- Biegun pojedynczy (n = 1): `Res = lim_(s→sₖ) (s − sₖ)·F(s)·e^(st)`. Czynnik (s − sₖ) **skracamy** z mianownikiem (w zapisie przekreślamy).
- Biegun n-krotny: `Res = 1/(n−1)! · lim_(s→sₖ) dⁿ⁻¹/dsⁿ⁻¹ [ (s − sₖ)ⁿ·F(s)·e^(st) ]`. Pochodną liczymy wzorem na pochodną ilorazu i iloczynu; `d/ds e^(st) = t·e^(st)` (zmienną jest s, a t jest parametrem).
- **Stała przed mianownikiem.** Czynniki liniowe sprowadzamy do postaci (s − sₖ): 3s + 1 = 3(s + 1/3); stałą 1/3 wyciągamy przed ℒ⁻¹ i mnożymy przez nią na końcu.
- **Bieguny zespolone** występują w parach sprzężonych σ ± jω; składniki pary dają razem `2·Re[ Res_(s=σ+jω) F(s)e^(st) ]`, czyli e^(σt)(A cos ωt + B sin ωt). Gdy pierwiastki są dokładne (LAL-003), A i B są wyrażone dokładnie.
- F(s) niewłaściwa (stopień L ≥ stopień M): najpierw dzielenie z resztą; część wielomianowa daje δ(t) i jej pochodne (T1, W5), reszta jest właściwa.
- **Opóźnienie**: czynnik e^(−τs) wyłączamy (W3), resztę odwracamy, wynik mnożymy przez 1(t − τ).

**Przykład (zadanie 1 zestawu):** F(s) = 2/(s²(3s + 1)) = (2/3)·1/(s²(s + 1/3)); bieguny s₁ = 0 (n₁ = 2), s₂ = −1/3 (n₂ = 1).
- s₁ = 0: `d/ds [ (2/3)·e^(st)/(s + 1/3) ] = (2/3)·[ t·e^(st)/(s + 1/3) − e^(st)/(s + 1/3)² ]`; w s = 0: (2/3)(3t − 9) = 2t − 6.
- s₂ = −1/3: `(2/3)·e^(−t/3)/(−1/3)² = 6e^(−t/3)`.
- f(t) = 2t − 6 + 6e^(−t/3) = 6(t/3 − 1 + e^(−t/3)).
- Sprawdzenie (W10): f(0⁺) = −6 + 6 = 0 i lim sF(s) = lim 2/(s(3s + 1)) = 0 (stopień licznika < stopień mianownika).

### 12.5 Ułamki proste, dopełnienie do kwadratu, tablica
Druga ścieżka (dla równań różniczkowych i sprawdzenia metodą niezależną od residuów):
- Rozkład F(s) na ułamki proste (zasłanianie, porównanie współczynników), każdy składnik z tablicy.
- Trójmian bez pierwiastków rzeczywistych (Δ < 0): dopełnienie do kwadratu s² + ps + q = (s + p/2)² + ω², ω² = q − p²/4. Licznik As + B zapisujemy jako A(s + p/2) + (B − Ap/2), potem T10 i T9 (z W2): `(s + 4)/(s² + 4s + 13) = (s + 2)/((s + 2)² + 3²) + (2/3)·3/((s + 2)² + 3²)`.
- Licznik przepisany pod mianownik: `(2s + 12)/(s + 2)² = (2(s + 2) + 8)/(s + 2)² = 2/(s + 2) + 8/(s + 2)²` i T5, T6.
- Wynik z dwóch dróg musi się zgadzać (sprawdzenie, §12.9).

### 12.6 Równanie różniczkowe liniowe o stałych współczynnikach
1. Zapisujemy równanie i warunki początkowe (w 0⁺).
2. **Rozpisujemy każdy składnik po kolei** i podajemy jego transformatę: ℒ[x′] = sX(s) − x(0⁺); ℒ[x″] = s²X(s) − s·x(0⁺) − x′(0⁺); ℒ[x] = X(s); ℒ[stała c] = c/s; ℒ[e^(−t)] = 1/(s + 1) itd. (wymuszenie z tablicy i W1…W3).
3. Podstawiamy, przenosimy wyrazy z warunkami początkowymi na prawą stronę i wyłączamy X(s) przed nawias: X(s)·M(s) = P(s); X(s) = P(s)/M(s). Wymuszenie z mianownikiem (np. 1/s) zostaje w P(s).
4. X(s) odwracamy metodą z §12.4 albo §12.5.
5. **Sprawdzenie** (§12.9).

**Wzorcowe wyniki zestawu 1** (sprawdzone dwiema niezależnymi metodami) są w docs/STYL.md §4.

### 12.7 Konwencje zapisu wyniku
- **Ułamki zwykłe**, nie dziesiętne: 1/3, 7/2; wykładnik jako −t/3, a nie −0,333t. Minus przed kreską ułamka, nie w liczniku (−t/3).
- Współczynniki 1 i −1 pomijamy: e^(−t), a nie 1·e^(−1·t); sin t, a nie sin 1t.
- **Kolejność składników** wyniku z residuów: bieguny w kolejności czynników mianownika, tak jak są zapisane w zadaniu (zadanie 1: s², potem 3s + 1; zadanie 2: s + 2, potem (s − 3)²); dla mianownika podanego jako wielomian rozwinięty: bieguny rzeczywiste malejąco, potem zespolone. W obrębie jednego bieguna: potęgi t malejąco (te·e^(3t) przed e^(3t)).
- **Postać zwinięta** (po rozwiniętej): wspólny czynnik e^(at) wyłączony, stałe wymierne wyciągnięte przed nawias: `2e^(−t)(t + 1)`, `(2/25)[e^(−2t) + e^(3t)(5t − 1)]`.
- Wynik końcowy w ramce, przy t ≥ 0 (czynnik 1(t) opcjonalny).
- Bieguny zespolone: `e^(σt)(A cos ωt + B sin ωt)`, np. e^(−2t)(cos 3t + ⅔ sin 3t), bez postaci z amplitudą i fazą (D28); ω i σ dokładne (LAL-003).
- Bieguny rzeczywiste niewymierne a ± b√d: suma wykładniczych z √, np. A e^((−1+√2)t) + B e^((−1−√2)t), a nie cosh i sinh (D28, D26).
- Liczby niewymierne w postaci szkolnej (√2/2, nie 1/√2; LAL-009).

### 12.8 Strategia wyboru metody (LTR-022)
Program wybiera metodę tak, jak student, i zawsze pokazuje, dlaczego:
1. **Tablica wprost** (po wyciągnięciu stałej; opóźnienie e^(−τs) wyłączone wcześniej, W3), gdy F(s) jest jedną pozycją tablicy: c/(s − a)ⁿ i c/sⁿ (T2…T6), c/(s² + ω²) i c·s/(s² + ω²) (T7, T8): np. 1/(s + 3) → T5. Wielomian daje same impulsy (T1).
2. **Dopełnienie do kwadratu**, gdy mianownik to trójmian z Δ < 0 (równania drugiego rzędu), także z licznikiem liniowym; potem T9, T10 z W2.
3. **Residua z e^(st)**, gdy mianownik jest iloczynem czynników liniowych (pojedynczych i wielokrotnych, także z pierwiastkami a ± b√d): metoda z zadań 1–2.
4. **Rozkład na ułamki proste**, gdy składniki wymagają osobnych odwróceń (zadanie 4) albo gdy wybrano „druga metoda” do sprawdzenia. W równaniu różniczkowym tak rozkładamy X(s) i każdą jego część z przekształceń, gdy bieguny są rzeczywiste wymierne: licznik przepisany pod mianownik (zadanie 5) albo postać ogólna z literami (zadanie 4), każdy ułamek z tablicy. Tak samo funkcję z parametrami w mianowniku.
5. Mianownik wyższego stopnia z parami zespolonymi: residua w biegunach zespolonych, gdy pary są pojedyncze, albo rozkład na trójmiany (LAL-004), gdy para jest wielokrotna (T13, T14) lub gdy to X(s) w równaniu różniczkowym; zawsze z dokładnymi liczbami.
6. Gdy dokładny rozkład nie istnieje (np. s³ + s + 1): wynik oznaczony **„przybliżony”**, z pierwiastkami numerycznymi i komunikatem.

W kodzie: `DecompositionStrategy` zwraca metodę, numer reguły, uzasadnienie do pokazania w rozwiązaniu i metody, które użytkownik może wybrać zamiast niej (pierwsza z nich służy jako druga metoda sprawdzenia).

### 12.9 Jak program sprawdza wynik Laplace’a
Każdy wynik f(t) lub x(t) jest sprawdzany trzema metodami; niezgodność to błąd programu:
1. **Podstawienie**: wynik wstawiony do równania (całego, nie tylko w t = 0); dla oryginału z F(s): ℒ[f(t)] (z tablicy i W1…W3) daje z powrotem F(s), sprawdzone na wielu wartościach s (test na losowych punktach wymiernych).
2. **Druga metoda rozkładu**: residua i ułamki proste dają ten sam wynik (porównanie dokładne).
3. **Symulacja numeryczna** (część liczbowa): rozwiązanie równania różniczkowego (RK4) porównane z wynikiem na siatce czasu; różnica < 1e−6.
Dodatkowo: warunki początkowe (x(0⁺), x′(0⁺), …) i twierdzenie o wartości początkowej (W10) sprawdzają wynik w t = 0⁺; W11 w t → ∞ tam, gdzie wolno je stosować.

### 12.10 Typowe błędy (podpowiedzi i „Sprawdź mój krok”)
1. Pominięcie albo zły znak warunku początkowego w W5 (sX(s) − x(0), nie sX(s) + x(0)).
2. Pominięcie wyrazów s·x(0⁺) i x′(0⁺) przy drugiej pochodnej.
3. Pominięty czynnik 1/(n − 1)! albo brak pochodnej przy biegunie wielokrotnym.
4. Pochodna e^(st) bez t (d/ds e^(st) = t·e^(st)).
5. Zły znak bieguna: s − (−1/3) = s + 1/3, a nie s − 1/3.
6. Czynnik liniowy bez wyciągnięcia stałej: 3s + 1 ≠ s + 1/3 (różnią się o czynnik 3).
7. Pomylone przesunięcie: F(s − a) ↔ e^(at)f(t), a nie e^(−at).
8. Dopełnienie do kwadratu ze zgubionym licznikiem: s + 4 = (s + 2) + 2, nie samo s + 2.
9. Twierdzenie o wartości końcowej przy biegunie z Re ≥ 0.
10. Zapomniany składnik z wymuszenia (4/s, 1/(s + 1)) po prawej stronie albo zły znak po przeniesieniu.
11. Pomieszanie 0⁻ i 0⁺ przy wymuszeniu skokowym i impulsowym.

Rozpoznawanie błędów w wyniku (LRR-021, `MistakeDiagnosis`): program rozwiązuje zadanie jeszcze raz, „psując” je w znany sposób, i porównuje f(t) studenta dokładnie (różnica równa zero) z każdym zepsutym wynikiem. Rozpoznaje:
- zgubiony warunek początkowy (każdy x⁽ʲ⁾(0⁺) ≠ 0 po kolei zastąpiony zerem w X(s));
- zły znak przy x(0⁺) (x(0⁺) → −x(0⁺));
- zamienione s·x(0⁺) i x′(0⁺) przy pochodnej rzędu ≥ 2;
- stałą z wymuszenia bez 1/s (ℒ{c} zapisane jako c);
- zły znak bieguna (e^(at) → e^(−at) we wszystkich składnikach wyniku);
- pominięte 1/(n − 1)! w residuum bieguna n-krotnego (n ≥ 3; dla n = 2 czynnik równa się 1);
- zgubioną stałą wyciągniętą przed ℒ⁻¹ (sama suma residuów);
- błąd w dopełnieniu do kwadratu (sinus bez czynnika 1/ω albo zgubiona część licznika przy sinusie).

Błędy w X(s) dotyczą zwykłego równania (bez całki, sygnałów przesuniętych i pochodnych wymuszenia); zepsute X(s) odwracamy metodą residuów. Wynik, który nie pasuje do żadnego wzoru, jest tylko „różny od poprawnego”: program nie zgaduje przyczyny.

### 12.11 Zgodność dokumentu z kodem
Numery T1…T20 i W1…W12 z §12.2 i §12.3 są jedynym źródłem numeracji. Test (LTR-006) czyta tabele z tego dokumentu i sprawdza, że `LaplaceTable` ma te same numery, oryginały i transformaty. Zmiana tabeli wymaga zmiany obu naraz.

## 13. Obwody elektryczne: równanie wejścia-wyjścia, transmitancja, odpowiedź, równania stanu

Rozdział dotyczy działu „Układy elektryczne” (M16, D30). Układ rozwiązań jest w docs/STYL.md §5. Obwody są liniowe, o stałych parametrach R, L, C (liczby albo symbole); wejściem jest źródło napięcia e(t) albo prądu j(t), wyjściem napięcie na elemencie (albo między dwoma węzłami) lub prąd elementu.

### 13.1 Elementy i ich równania
| Element | Równanie w czasie | Impedancja operatorowa (warunki zerowe) |
|---|---|---|
| rezystor R | u_R = R·i_R | Z = R |
| cewka L | u_L = L·di_L/dt | Z = sL |
| kondensator C | i_C = C·du_C/dt | Z = 1/(sC) |
| źródło napięcia e(t) | napięcie zadane, prąd dowolny | E(s) = ℒ[e(t)] |
| źródło prądu j(t) | prąd zadany, napięcie dowolne | J(s) = ℒ[j(t)] |

- **Strzałki.** Napięcie na elemencie biernym ma strzałkę przeciwną do umownego kierunku prądu (odbiornik): u = R·i przy zgodnych zwrotach według konwencji z rysunku zadania. Napięcie źródła ma strzałkę w stronę wyższego potencjału. Napięcie wyjściowe to strzałka narysowana przy elemencie w zadaniu.
- **Prawa Kirchhoffa.** Prądowe: suma prądów wpływających do węzła jest równa sumie wypływających. Napięciowe: suma napięć w oczku (ze znakami zgodnymi z obiegiem) jest równa zeru.

### 13.2 Transmitancja operatorowa
- G(s) = U_wy(s)/E(s) przy **zerowych warunkach początkowych** (napięcia kondensatorów i prądy cewek równe 0 w t = 0⁻).
- Obwód operatorowy: każdy element zastępujemy impedancją z §13.1, źródło transformatą. Dla obwodu szeregowo-równoległego: dzielnik napięcia G(s) = Z_wy/(Z₁ + Z_wy) (impedancje połączeń szeregowych dodajemy, równoległych łączymy wzorem Z₁Z₂/(Z₁ + Z₂)). Dla pozostałych: metoda potencjałów węzłowych (jak w RLC-003: równania węzłowe z admitancjami) i Cramer.
- **Postać wyniku:** licznik i mianownik bez ułamków piętrowych, mianownik z dodatnim współczynnikiem przy najwyższej potędze s i bez wspólnych czynników z licznikiem: RCs/(LCs² + RCs + 1), R/(Ls + R).
- **Sprawdzenie:** G(s) policzona drugą metodą (dzielnik ↔ potencjały węzłowe ↔ równania stanu C(sI − A)⁻¹B + D).

### 13.3 Równanie różniczkowe wejścia-wyjścia
- Z praw Kirchhoffa i równań elementów eliminujemy wielkości pośrednie (najczęściej prąd oczka) i zostaje równanie z samym y i e.
- Równoważnie z transmitancji G(s) = L(s)/M(s): M(s)·Y(s) = L(s)·E(s), czyli M(d/dt)y = L(d/dt)e (s zastępujemy pochodną). Dla obwodu RC z wyjściem na C: RC·u_C′ + u_C = e; T = RC to stała czasowa.
- Postać zapisu: współczynnik przy y równy 1, gdy to możliwe (T·y′ + y = k·e); pochodne wymuszenia po prawej stronie zostają (RC·u_R′ + u_R = RC·e′).
- **Sprawdzenie:** transmitancja odczytana z równania jest równa G(s) z §13.2.

### 13.4 Odpowiedź na zadane wymuszenie
- Rozwiązujemy równanie z §13.3 metodą operatorową z §12.6 (docs/STYL.md §2): transformata wymuszenia z tablicy, Y(s) = G(s)·E(s) przy warunkach zerowych, transformata odwrotna (residua, ułamki proste), wynik w ramce w postaci zwiniętej.
- **Warunek zerowy dotyczy zmiennych stanu** (u_C(0⁻) = 0, i_L(0⁻) = 0), a nie samego wyjścia: w zadaniu 3 u_R(0⁺) = e(0⁺) = u₀, bo kondensator nienaładowany nie ma napięcia. Gdy równanie zawiera pochodną wymuszenia, warunek dla y w 0⁺ wynika z obwodu, nie z zadania.
- Napięcia na pozostałych elementach: z prawa napięciowego Kirchhoffa (u_L = e − u_R w obwodzie jednooczkowym) albo z ich równań; każde sprawdzone podstawieniem.
- Parametry symboliczne zostają w wyniku (u₀, R, C); skrót a = 1/(RC) wolno wprowadzić z uwagą w rozwiązaniu.
- **Sprawdzenie:** podstawienie wyniku do równania (dla każdego t), warunki początkowe zmiennych stanu, dla wartości liczbowych symulacja.

### 13.5 Równania stanu i równanie wyjścia
- Zmienne stanu: napięcia kondensatorów i prądy cewek, w kolejności: najpierw kondensatory, potem cewki (x₁ = u_C, x₂ = i_L, jak w zadaniu 5).
- Z równań elementów: C·dx/dt = i_C, L·di_L/dt = u_L, a i_C i u_L wyrażamy przez zmienne stanu i wejście z praw Kirchhoffa. Postać macierzowa: ẋ = A·x + B·u, y = C·x + D·u.
- Obwody z pętlą samych kondensatorów (i źródeł napięcia) albo z przekrojem samych cewek (i źródeł prądu) mają zmienne stanu zależne: program mówi o tym po polsku i proponuje usunięcie zależnej zmiennej.
- **Sprawdzenie:** C(sI − A)⁻¹B + D = G(s) z §13.2 (wzór z rozdziału o równaniach stanu).

### 13.6 Typowe błędy
1. Warunek zerowy postawiony na wyjściu zamiast na napięciu kondensatora (zadanie 3).
2. Zły znak napięcia w prawie Kirchhoffa (strzałki przeciwne do obiegu oczka).
3. Pominięcie pochodnej wymuszenia po prawej stronie (RC·u_R′ + u_R = RC·e′, nie = e).
4. Impedancja kondensatora sC zamiast 1/(sC).
5. Zmienne stanu inne niż napięcia kondensatorów i prądy cewek (np. napięcie rezystora) bez uzasadnienia.

## 14. Układy mechaniczne: równanie ruchu, transmitancja, odpowiedź, równania stanu

Rozdział dotyczy działu „Układy mechaniczne” (M17, D34). Tok rozwiązań jest w docs/STYL.md §6. Układy są liniowe, ruch wzdłuż jednej osi x (w prawo dodatnio), parametry m, k, b, l to liczby albo symbole.

### 14.1 Model: punkty i elementy
- **Punkt** to miejsce, którego przemieszczenie opisujemy (h, y, h₁). Ściana (podłoże) to punkt „0” o przemieszczeniu 0.
- **Sprężyna** k między punktami a i b: siła F_k = k·(x_b − x_a) (dodatnia, gdy sprężyna jest rozciągana; a to lewy koniec z zapisu).
- **Tłumik** b między punktami a i b: F_b = b·(ẋ_b − ẋ_a).
- **Masa** m w punkcie h: m·ḧ = ΣF (suma sił działających na masę, d’Alembert). **Zerowa masa** (punkt bez masy): ΣF = 0.
- **Wymuszenia:** przemieszczenie punktu x(t) (punkt o znanym ruchu), prędkość punktu u(t) (to samo, X = U/s), siła F(t) przyłożona w punkcie.
- **Pręt** obracany wokół osi, przy małych kątach: punkt zaczepienia na ramieniu l przesuwa się o y = φ·l; bez masy pręta równowaga momentów względem osi (ΣM = 0) daje to samo równanie co ΣF = 0 w punkcie y, a wyjście φ = y/l.

### 14.2 Transmitancja operatorowa
- Przy zerowych warunkach początkowych dla każdego ruchomego punktu i: Σ_j (k_ij + b_ij·s)(X_i − X_j) + m_i·s²·X_i = F_i(s). Punkt z wymuszonym ruchem ma znane X, ściana X = 0.
- Układ rozwiązujemy dokładnie (Cramer); G(s) = wyjście/wejście: przemieszczenie X_wy, prędkość s·X_wy (przy wejściu prędkościowym U = s·X_we), kąt X_wy/l, siła w elemencie (k + b·s)·(X_b − X_a).
- **Postać wyniku:** jak w §13.2 (bez ułamków piętrowych, dodatni współczynnik przy najwyższej potędze s).
- **Sprawdzenie:** drugą metodą — eliminacja kolejnych punktów (podstawianie) albo równania stanu C(sI − A)⁻¹B + D.

### 14.3 Równanie różniczkowe wejścia-wyjścia
- Z równań ruchu punktów i sił elementów eliminujemy wielkości pośrednie; dla jednego ruchomego punktu równanie ruchu jest już równaniem wejścia-wyjścia (m·ḧ + b·ḣ + k·h = k·x). Równoważnie M(d/dt)y = L(d/dt)x z G(s) = L(s)/M(s).
- Postać zapisu: jak w zeszycie najpierw równanie sił (m·ḧ = ΣF), potem wyrazy z wyjściem po lewej stronie, po podzieleniu przez m współczynnik 1 przy najwyższej pochodnej.

### 14.4 Odpowiedź i siły w elementach
- Jak w §13.4: X(s) z tablicy, Y(s) = G(s)·X(s) przy zerowych warunkach, rozkład (residua, ułamki proste), wynik w ramce.
- Siła w elemencie z jego równania (F_k = k·y dla sprężyny przy ścianie), albo z transmitancji siły.
- **Sprawdzenie:** podstawienie wyniku do równania, wartość w 0⁺ (twierdzenie o wartości początkowej).

### 14.5 Równania stanu i równanie wyjścia
- Zmienne stanu: dla każdej masy (w kolejności zapisu) położenie i prędkość (x₁ = h, x₂ = ḣ); dla punktu bez masy, do którego dochodzi tłumik, samo położenie (równanie rzędu 1).
- ẋ₁ = x₂, ẋ₂ = (ΣF)/m z położeniami i prędkościami zastąpionymi zmiennymi stanu; punkt bez masy: ẋ z ΣF = 0 podzielonego przez sumę współczynników tłumików.
- Postać macierzowa ẋ = A·x + B·u, y = C·x + D·u; kilka wyjść to kilka wierszy C (zad. 3: y₁ = h₁, y₂ = h₂).
- **Sprawdzenie:** C(sI − A)⁻¹B + D = G(s) z §14.2 dla każdego wyjścia.

### 14.6 Typowe błędy
1. Zły znak siły sprężyny: dla punktu y połączonego sprężyną z x siła na y to k(x − y), a nie k(y − x) (zestaw zad. 1: poprawnie b·ẏ + k·y = k·x, G = k/(bs + k)).
2. Pominięcie drugiej sprężyny przy masie między dwiema ścianami (2k).
3. Tłumik połączony z ruchomym punktem liczony od ściany (b·ẏ zamiast b·(ẏ − ẋ)).
4. Przy wejściu prędkościowym wynik w przemieszczeniu zamiast w prędkości.
