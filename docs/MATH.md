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
