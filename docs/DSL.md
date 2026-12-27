# BlokScript: tekstowy zapis schematu (`.blok`)

BlokScript pozwala wpisać schemat w kilka sekund, a testom i agentom AI daje czytelny format.
Edytor pokazuje go obok rysunku (widok „Tekst”) i synchronizuje w obie strony. Ten sam format zwraca AI przy rozpoznawaniu zdjęć (M8).

## 1. Przykład

```
tytuł: Pętla z zakłóceniem
wejścia: U, Z
wyjścia: Y

U -> S1 -> G1 -> +S2 -> G2 -> P1 -> Y
Z -> +S2
P1 -> H1 -> -S1

G1 = 10/(s+1)
H1 = 0,5

oczekiwane Y/U = G1*G2/(1 + G1*G2*H1)
oczekiwane Y/Z = G2/(1 + G1*G2*H1)
```

## 2. Zasady ogólne
- Jedna instrukcja w linii; kilka instrukcji w linii rozdziela `;`.
- `#` zaczyna komentarz do końca linii.
- Słowa kluczowe mają warianty: z polskimi znakami, bez nich i po angielsku (`wejścia` / `wejscia` / `inputs`).
- Wielkość liter w nazwach ma znaczenie (`G1` ≠ `g1`), w słowach kluczowych nie.

## 3. Nazwy elementów
Nazwa = litera (łacińska lub grecka) + opcjonalne cyfry + opcjonalnie `_` i indeks z liter/cyfr: `G1`, `H12`, `K`, `G_c`, `K_p`, `ω_n`.
`Gp` **nie** jest nazwą (to byłoby `G·p`): napisz `G_p`. Nazwa `s` jest zarezerwowana dla zmiennej Laplace’a.

Rodzaj elementu:

| Skąd wiadomo | Rodzaj |
|---|---|
| nazwa z listy `wejścia:` | wejście |
| nazwa z listy `wyjścia:` | wyjście |
| nazwa z listy `sumatory:` albo postaci `S` + cyfry (`S1`, `S12`) | węzeł sumacyjny |
| nazwa z listy `węzły:` albo postaci `P` + cyfry (`P1`) | węzeł zaczepowy |
| nazwa z listy `bloki:` albo każda inna | blok (transmitancja = jego nazwa jako symbol) |
| `[wyrażenie]` w łańcuchu | blok anonimowy z wartością, nazwa nadana automatycznie |

Listy `sumatory:`, `węzły:`, `bloki:` są potrzebne tylko wtedy, gdy nazwa nie pasuje do domyślnej reguły (np. blok o nazwie `P1`).

## 4. Instrukcje

| Instrukcja | Składnia | Znaczenie |
|---|---|---|
| tytuł | `tytuł: dowolny tekst` | tytuł zadania |
| wejścia | `wejścia: U, Z` | deklaracja wejść |
| wyjścia | `wyjścia: Y, E` | deklaracja wyjść |
| sumatory / węzły / bloki | `sumatory: A, B` | jawny rodzaj elementu |
| łańcuch | `A -> B -> -S1` | połączenia: wyjście `A` do wejścia `B` itd. |
| wartość | `G1 = 1/(s+1)` | wartość bloku; dla nazwy, która nie jest elementem: parametr (`K = 5`) |
| oczekiwanie | `oczekiwane Y/U = wyrażenie` | wynik wzorcowy (testy i CLI) |
| pozycja | `@G1 12,4`, `@H1 12,8 odwrócony` albo `@G2 0,0 mały` | położenie w kratkach siatki; orientacja bloku lub sumatora i rozmiar bloku (`mały`, `normalny`, `duży`) są opcjonalne, każde najwyżej raz |

Strzałka: `->` albo `→`. Znak przy sumatorze stoi przed jego nazwą: `-S1`, `+S2` (`+` można pominąć). Znak `−` (Unicode) też działa.

## 5. Znaczenie łańcuchów
- `A -> B` łączy wyjście `A` z wejściem `B`.
- Cel to sumator: dodaje **nowe** wejście sumatora ze znakiem (kolejność wejść = kolejność pojawiania się). Strona wejścia: pierwsze z lewej, następne od dołu, potem od góry (auto-układ może to zmienić).
- Cel to blok, wyjście albo węzeł zaczepowy: jego jedyne wejście musi być wolne.
- Ten sam element jako źródło kilka razy:
  - węzeł zaczepowy `P…`: zwykłe rozgałęzienie,
  - każdy inny element: parser **sam wstawia** węzeł zaczepowy (następna wolna nazwa `P…`) zaraz za elementem. Takie węzły powstają po wczytaniu wszystkich łańcuchów, w kolejności pierwszego użycia źródła.
- `[1/(s+2)]` tworzy nowy blok przy każdym wystąpieniu; dostaje następną wolną nazwę `G…` (największy użyty numer + 1).
- Wejście nie może być celem, wyjście nie może być źródłem. Znak przy celu, który nie jest sumatorem, to błąd.

## 6. Wyrażenia
Te same co w polu bloku w edytorze (parser z `BlokLab.Algebra`):
- liczby: `2`, `0.5`, `0,5` (przecinek między cyframi = część dziesiętna), ułamki `3/4`,
- symbole jak nazwy elementów, `s` = zmienna Laplace’a,
- działania `+ − * / ^`, nawiasy, mnożenie domyślne (`2s`, `Ts`, `(s+1)(s+2)`, `G1G2`),
- wykładnik całkowity: `s^2`, `s^-1`, także `s²`, `s³`,
- znaki Unicode: `−`, `·`, `×`.

Porównanie w `oczekiwane`:
- prawa strona zawiera nazwy bloków → porównanie symboliczne (bloki jako symbole, przed podstawieniem wartości),
- prawa strona nie zawiera nazw bloków → porównanie po podstawieniu wartości bloków i parametrów.
Porównujemy funkcje wymierne (równoważność), a nie napisy.

## 7. Gramatyka (EBNF)

```
plik         = { linia } ;
linia        = [ instrukcja { ";" instrukcja } ] [ komentarz ] koniec_linii ;
instrukcja   = deklaracja | tytul | lancuch | wartosc | oczekiwanie | pozycja ;
tytul        = ( "tytuł" | "tytul" | "title" ) ":" tekst_do_konca_linii ;
deklaracja   = slowo ":" nazwa { "," nazwa } ;
slowo        = "wejścia" | "wejscia" | "inputs" | "wyjścia" | "wyjscia" | "outputs"
             | "sumatory" | "sums" | "węzły" | "wezly" | "branches" | "bloki" | "blocks" ;
lancuch      = element strzalka cel { strzalka cel } ;
element      = nazwa | "[" wyrazenie "]" ;
cel          = [ "+" | "-" | "−" ] nazwa | "[" wyrazenie "]" ;
strzalka     = "->" | "→" ;
wartosc      = nazwa "=" wyrazenie ;
oczekiwanie  = ( "oczekiwane" | "expect" ) nazwa "/" nazwa "=" wyrazenie ;
pozycja      = "@" nazwa [ "+" | "-" ] liczba_calkowita "," [ "+" | "-" ] liczba_calkowita [ orientacja ] [ rozmiar ] ;
orientacja   = "odwrócony" | "odwrocony" | "flip" | "góra" | "gora" | "up" | "dół" | "dol" | "down"
             | "prawo" | "right" | "lewo" | "left" ;
rozmiar      = "mały" | "maly" | "small" | "normalny" | "normal" | "duży" | "duzy" | "large" ;
nazwa        = litera { cyfra } [ "_" ( litera | cyfra ) { litera | cyfra } ] ;
```

## 8. Błędy
Parser zbiera **wszystkie** błędy i zwraca je z numerem linii i kolumny, po polsku, z podpowiedzią. Przykłady:

| Sytuacja | Komunikat |
|---|---|
| drugie wejście bloku | `Linia 4: blok G1 ma już sygnał wejściowy (z linii 2). Rozgałęź sygnał węzłem P albo użyj sumatora.` |
| znak przy bloku | `Linia 3: znak „−” można podać tylko przy sumatorze, a G2 jest blokiem.` |
| wyjście jako źródło | `Linia 5: Y jest wyjściem, więc nie może wysyłać sygnału dalej.` |
| zła nazwa | `Linia 2: „Gp” nie jest poprawną nazwą. Napisz G_p (indeks po podkreślniku).` |
| zły wykładnik | `Linia 7, kolumna 12: wykładnik musi być liczbą całkowitą.` |
| brak wejść/wyjść | `Brak deklaracji „wejścia:”. Dodaj np. „wejścia: U”.` |

## 9. Drukowanie (schemat → tekst)
`BlokScriptPrinter` daje tekst kanoniczny: deklaracje, łańcuch toru głównego, potem sprzężenia i pozostałe połączenia, wartości, oczekiwania, na końcu pozycje (`@…`).
Dla każdego schematu: `Parse(Print(d))` daje schemat równoważny strukturalnie (testy round-trip).

## 10. Zapis zadań z transformaty Laplace’a (D24)
Zadanie wpisuje się „jak na kartce”. Poniższa tabela jest źródłem prawdy dla tokenizera i parsera zadań (kategoria LWE). Wielkość liter ma znaczenie tylko dla nazw funkcji (X(s) to transformata, x(t) to oryginał).

| Co wpisać | Znaczenie | Jak wygląda |
|---|---|---|
| `x'`, `x''`, `x'''` | pochodna 1., 2., 3. rzędu | x′, x″, x‴ |
| `x^(4)`, `x(4)` jako rząd w nawiasie po ^ | pochodna 4. i wyższego rzędu | x⁽⁴⁾ |
| `dx/dt`, `d2x/dt2`, `d^2x/dt^2` | pochodna wg zapisu Leibniza | dx/dt, d²x/dt² |
| `d/dt x`, `d/dt(x)`, `d^2/dt^2 x`, `(d)/(dt) x` | operator d/dt przed funkcją: to samo co `dx/dt` | dx/dt, d²x/dt² |
| `x'(0)`, `x'(0+)`, `x'(0-)` | warunek początkowy w 0 (bez znaku jak 0⁺) | x′(0⁺), x′(0⁻) |
| `e^(-t)`, `e^-t`, `exp(-t)` | funkcja wykładnicza | e^(−t) |
| `sin(2t)`, `sin 2t`, `cos(3t)`, `sinh t`, `cosh t` | funkcje z argumentem liniowym | sin 2t, cos 3t |
| `3x`, `2s(s+1)`, `t e^(-t)`, `(s+1)(s+2)` | mnożenie domyślne (też z `*`) | 3x, 2s(s + 1) |
| `1/(3s+1)`, `2/(s^2(3s+1))` | ułamek, potęga `^` | ułamek piętrowy |
| `1(t)`, `u(t)`, `h(t)`, `1(t-2)` | skok jednostkowy (też opóźniony) | 1(t − 2) |
| `delta(t)`, `d(t)`, `δ(t)`, `delta(t-1)` | impuls Diraca | δ(t − 1) |
| `pi`, `sqrt(2)`, `1/2`, `0.5` | liczby: ułamek zwykły, dziesiętny z kropką lub przecinkiem (zamieniany na ułamek zwykły) | π, √2, ½ |
| `x(0)=1, x'(0)=0` albo `x(0)=1; x'(0)=0` | warunki początkowe po przecinku lub średniku | x(0) = 1, x′(0) = 0 |
| `x'+3x=e^(-t)` | równanie (lewa i prawa strona wokół `=`) | x′ + 3x = e^(−t) |
| `L{f(t)}`, `L[f(t)]`, `ℒ{f(t)}` | transformata Laplace’a | ℒ[f(t)] |
| `L^-1{F(s)}`, `L-1{F(s)}` | transformata odwrotna | ℒ⁻¹[F(s)] |
| `f*g`, `(f*g)(t)` | splot (gdy po obu stronach `*` stoją nazwy funkcji z t) | f ∗ g |

Zasady:
- Zmienna czasu to `t`, zmienna transformaty to `s` (inna zmienna: komunikat po polsku z poprawką).
- Niewiadoma funkcja jest oznaczona: pochodną (`x'`), zapisem `x(t)` albo w `dx/dt`; ta sama litera bez znaków też jest niewiadomą. Każda inna litera (`A`, `R`, `L`, `ω`, `x_0`) to stały parametr: zostaje w wyniku, a program wypisuje w kroku „Dane”, czego nie może być (np. „Zakładamy: a ≠ b, L ≠ 0”). Dwie różne oznaczone litery to błąd („jedna niewiadoma”).
- Spacje są dowolne; `^` i `**` znaczą potęgę; `−` i `-` są tym samym minusem. Klamry po `^` (jak w LaTeX: `e^{-2t}`, `t^{2}`) są nawiasami wykładnika; inne klamry i nawiasy kwadratowe w równaniu dają komunikat „Użyj zwykłych nawiasów ( ).”.
- Potęga potęgi łączy się od prawej, jak na kartce: `e^t^2` = e^(t²) (a nie (e^t)² = e^(2t)), `2^3^2` = 2⁹. Warunki początkowe podaje się tylko w t = 0 (`x(0)`, `x(0+)`, `x(0⁺)`, `x(0-)`); inny punkt, np. `x(1) = 2`, daje komunikat zamiast cichego przyjęcia t = 0.
- Pochodna w `'` i w zapisie Leibniza to ta sama pochodna; mieszanie obu w jednym równaniu jest dozwolone.
- Bieguny niewymierne (np. `x'' + 2x = 0`, `x'' + x' + x = 0`) dają wynik dokładny z pierwiastkiem: cos(√2·t), e^(−t/2)·sin(√3t/2) (D26). Komunikat zostaje tylko dla czynnika stopnia ≥ 3 bez pierwiastków wymiernych.
- Gdy częstość drgań jest pierwiastkiem z parametrów (`m x'' + k x = 0`, `x'' + 2ζω x' + ω^2 x = 0`), program sam wprowadza nowy symbol: „Oznaczmy ω = √(k/m)” albo „ω_d = ω√(1 − ζ²)”, z założeniem, że wyrażenie pod pierwiastkiem jest dodatnie (drgania), i zapisuje wynik przez ten symbol.
- Iloczyny w wymuszeniu: `t sin(t)`, `t e^(-t) cos(2t)` (T13, T14 z przesunięciem W2) oraz `sin(t) cos(t)`, `sin(t)^2`, `cos(t)^2` zamieniane na sumę wzorami na iloczyn; użyty wzór jest pokazany w kroku „Rozpiszemy każdy element”.
- Skok opóźniony `1(t-τ)` i impuls `δ(t-τ)` (τ liczba ≥ 0, także ułamek, np. `δ(t - 1/2)`) można mnożyć tylko przez stałą. Program rozdziela wymuszenie (liniowość): rozwiązanie bez nich plus odpowiedzi na skok lub impuls przesunięte o τ (W3, T15, T16); wynik ma postać g(t − τ)·1(t − τ) i jest sprawdzany przedziałami. Impuls w t = 0 zmienia warunek najwyższej pochodnej: x⁽ⁿ⁻¹⁾(0⁺) = x⁽ⁿ⁻¹⁾(0⁻) + c/aₙ, a wpisane warunki są wtedy wartościami w 0⁻.
- Równanie różniczkowe ma rząd najwyżej 8 (`OdeParser.MaxOrder`); pochodna wyższego rzędu daje komunikat „Program rozwiązuje równania do rzędu 8 … Sprawdź liczbę primów.”.
- `*` między liczbą lub zmienną a nawiasem to mnożenie; `*` między dwiema nazwami funkcji czasu to splot.
- Zapis niejednoznaczny (np. `2t^2e^-t` bez nawiasów w wykładniku) program czyta zgodnie z zasadą „najwęższy argument” i pokazuje, jak go zrozumiał (np. „e^(−t)”), zamiast zgadywać.

### 10.1. Przykłady z zestawu

Każda linia bloku `zadanie` to jedno zadanie, które program rozpoznaje i odczytuje (test `DslTaskExamplesTests` czyta te bloki z tego pliku). Pierwsze sześć to zestaw 1 (docs/STYL.md §4), dalej inne zapisy tych samych rodzajów zadań.

```zadanie
F(s) = 2/(s^2(3s+1))
Y(s) = 2/((s+2)(s-3)^2)
1/2(dz/dt + z) = e^(-t), z(0+) = 2
3x' + e^(-t) + x = 4, x(0+) = 1
v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
f(t) = 3te^(-2t)
e^(-2s)/(s(s+1))
d^2x/dt^2 + x = 1(t - 2), x(0-) = 1, dx/dt(0-) = 0
v″ + 4v′ + 4v = 0; v(0⁺) = 2; v′(0⁺) = 4
x' = -x + y; y' = -y; x(0) = 1; y(0) = 0
e^(-t) ∗ sin(t)
```

### 10.2. Rodzaj zadania

Program sam rozpoznaje, czego dotyczy zadanie (`TaskClassifier`):

| Zapis | Rodzaj |
|---|---|
| `F(s) = …`, `Y(s) = …` albo wyrażenie z `s` | oryginał f(t) (transformata odwrotna) |
| `f(t) = …` albo wyrażenie z `t` | transformata F(s) |
| równanie z pochodną | równanie różniczkowe |
| kilka równań w osobnych liniach lub po średniku | układ równań |
| `f ∗ g`, słowo „splot” | splot |

Nagłówek zestawu wybiera spośród rodzajów, na które pozwala tekst: „Znaleźć oryginał”, „Wyznaczyć transformatę”, „Rozwiązać równania”, „Rozwiązać układ równań”, „Obliczyć splot”, „Wartość początkowa i końcowa”. Gdy nadal pasuje kilka rodzajów (sama stała `5`: oryginał czy transformata; iloczyn `e^(-t)*sin(t)`: transformata iloczynu czy splot), okno pyta, o który chodzi.

### 10.3. Zestaw zadań i plik `.zad`

Zadanie zaczyna się od numeru (`1.`, `2)`, `Zad. 3`, `Zadanie 4.`) i trwa do pustej linii, następnego numeru albo nagłówka; kolejne linie bez numeru (np. równania układu) należą do zadania. Nagłówek (linia z dwukropkiem na końcu albo ze słowami rodzaju zadania) dotyczy zadań po nim aż do następnego nagłówka. Uwagi w nawiasach („(metodą residuów)”) i wielokropki z numerem równania („… (1)”) są pomijane.

Plik `.zad` (UTF-8) zaczyna się linią `# BlokLab zadania 1` (numer wersji formatu), dalej opcjonalnie `tytuł: …` i ustawienia (`postać: sin-cos`), potem zadania; pod zadaniem mogą stać linie `oczekiwane: …` (jak w `.blok`, także bez dwukropka). Linie od `#` to komentarze. Tekst bez pierwszej linii jest czytany jako wersja 0 (zestaw wklejony z kartki) i zapisywany już w bieżącej wersji; plik z nowszej wersji programu daje komunikat z prośbą o aktualizację. Wzór: `examples/laplace/zestaw-1.zad`.

```zad
# BlokLab zadania 1
tytuł: Zestaw 1
postać: sin-cos
Znaleźć oryginał:
1. F(s) = 2/(s^2(3s+1))
oczekiwane: f(t) = 2t - 6 + 6e^(-t/3)
Rozwiązać równania różniczkowe:
2. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
oczekiwane: v(t) = 2e^(-2t)(1 + 4t)
```

### 10.4. Komunikaty błędów

Każdy błąd mówi, co jest nie tak, zaznacza miejsce w tekście i proponuje poprawkę (`TaskDiagnostics`, `TaskProblem`). Każda linia bloku `zadanie-błąd` daje komunikat (test jak w §10.1).

| Zapis | Komunikat i propozycja |
|---|---|
| `x' + x = sinh(2t` | Nawias otwarty tutaj nie jest zamknięty. Dopisz „)” na końcu wyrażenia. Czy chodziło o x' + x = sinh(2t)? |
| `x' + x = e-t` | Po „e” brakuje znaku potęgi „^”. Czy chodziło o e^(−t)? |
| `x' + x = tg(t)` | Nie znam funkcji „tg”. Można użyć: e^(at), sin, cos, sinh, cosh, sqrt, tⁿ, 1(t) i δ(t) … |
| `x'' + y' = 0` | W jednym równaniu może być jedna niewiadoma, a są dwie: x i y. Jeśli to układ, wpisz każde równanie w osobnej linii … |
| `x*x' + x = 0`, `x^2 + x' = 0`, `x' + sin(x) = 0`, `x' + 1/x = 0` | Metoda Laplace’a działa dla równań liniowych o stałych współczynnikach: tu niewiadoma jest mnożona przez niewiadomą (w potędze, argumentem funkcji, w dzielniku). |
| `t*x' + x = 0` | Metoda Laplace’a działa dla równań liniowych o stałych współczynnikach: tu współczynnik przy niewiadomej zależy od czasu t. Współczynniki muszą być stałe … |
| `x''+4x'+4=0` (ostrzeżenie) | W równaniu nie ma samego x, a przy liczbie 4 nie ma niewiadomej. Czy chodziło o 4x? Jeśli 4 to wymuszenie, zapisz je po prawej stronie znaku „=”. |

```zadanie-błąd
x' + x = sinh(2t
x' + x = e-t
x' + x = tg(t)
x'' + y' = 0
x*x' + x = 0
x^2 + x' = 0
x' + sin(x) = 0
x' + 1/x = 0
t*x' + x = 0
x''+4x'+4=0
```
