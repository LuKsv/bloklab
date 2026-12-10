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
