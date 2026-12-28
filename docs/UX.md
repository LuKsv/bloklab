# BlokLab: interfejs i interakcje

Cel: schemat z zadania przepisany **szybciej niż w Simulinku** i rozwiązanie czytelne jak w dobrym zeszycie.
Zasada: każda ikona ma podpis, każda czynność ma skrót klawiszowy, każdy komunikat mówi, co zrobić.

## 1. Ekran główny

```
┌───────────────────────────────────────────────────────────────────────────────────────┐
│ ◆ BlokLab   Zadanie: Pętla z zakłóceniem ▾   ↶ Cofnij ↷ Ponów   ▶ Rozwiąż (Ctrl+Enter) │
│             Nowy · Otwórz · Zapisz · Udostępnij · Przykłady · Pomoc            ☾ motyw │
├──────────┬──────────────────────────────────────────────┬─────────────────────────────┤
│ PALETA   │  PŁÓTNO (siatka)                             │ ROZWIĄZANIE                 │
│ ⇥ Wejście│                                              │ [Wynik][Krok po kroku]      │
│   U      │   U ─►(+)─► [ G1 ] ─►(+)─► [ G2 ] ──●──► Y   │ [Mason][Równania][Liczbowo] │
│ ⇤ Wyjście│        −▲              ▲            │        │                             │
│   Y      │         │              Z            │        │  Y/U =   G₁G₂               │
│ ▭ Blok   │         └──────[ H1 ]◄─────────────┘        │        ───────────          │
│   G      │                                              │        1 + G₁G₂H₁           │
│ ⊕ Sumator│                                              │  ✓ Sprawdzone 3 metodami    │
│   S      │                                              │  Kroki: 1 ▸ 2 ▸ 3           │
│ ● Rozgał.│                                              │                             │
│ (z prze- │                                              │                             │
│  wodu)   │                                              │                             │
├──────────┴──────────────────────────────────────────────┴─────────────────────────────┤
│ Właściwości: Blok G1 · wartość: 10/(s+1)  ·  Stan: ✓ schemat gotowy do rozwiązania  │
└───────────────────────────────────────────────────────────────────────────────────────┘
```

- Paleta po lewej: ikona + nazwa + litera skrótu. Klik wybiera narzędzie, przeciągnięcie upuszcza element.
- Płótno: siatka 10 px, przybliżanie kółkiem (wokół kursora), przesuwanie widoku środkowym przyciskiem albo spacją z przeciąganiem.
- Panel rozwiązania po prawej (zwijany); na wąskim ekranie pod płótnem.
- Pasek dolny: właściwości zaznaczonego elementu i stan walidacji.

## 2. Rysowanie

| Czynność | Jak |
|---|---|
| Dodaj element | klik w paletę, potem klik na płótnie; albo przeciągnij z palety; albo klawisz przy kursorze. Windows Forms: element staje od razu schludnie (środek pod kursorem, na kropkach siatki, w jednym rzędzie z sąsiadem, 6 jednostek za luźnym wyjściem, nigdy na innym elemencie), zostaje zaznaczony, a narzędzie wraca do zaznaczania (`Shift` zostawia narzędzie do stawiania kilku) |
| Połącz | przeciągnij od wyjścia (kółko po prawej) do wejścia; poprawne cele świecą, złe są wyszarzone. Windows Forms: każdy wolny port ma luźną końcówkę (krótki przewód z kółkiem na końcu); łapiesz za nią (za koniec albo za dowolny punkt końcówki) i ciągniesz do innej końcówki albo na element; podgląd to przewód z kątami prostymi (ciągła linia w kolorze akcentu), po najechaniu na port taki, jaki powstanie po puszczeniu |
| Rozgałęź sygnał | przeciągnij od dowolnego miejsca istniejącego przewodu: powstaje kropka (węzeł zaczepowy) i nowy przewód. Windows Forms: albo odwrotnie, przeciągnij luźne wejście na przewód: w tym miejscu powstaje węzeł i zasila to wejście |
| Upuść przewód w pustym miejscu | szybkie menu: Blok · Sumator · Wyjście; nowy element od razu podłączony |
| Szybki łańcuch | zaznacz element, naciśnij `G` / `S` / `Y`: nowy element pojawia się po prawej, połączony |
| Szybkie sprzężenie | zaznacz sygnał (przewód lub kropkę) i sumator, naciśnij `H`: blok sprzężenia pod spodem, odwrócony, wejście sumatora `−` |
| Edytuj blok | dwuklik albo `Enter`: pole „nazwa = wartość” z podglądem wzoru na żywo |
| Zmień znak w sumatorze | klik w znak przy wejściu |
| Wejścia sumatora | w panelu właściwości: + / − liczba wejść (2–4), strona wejścia |
| Odwróć blok | `Ctrl+I` (jak w Simulinku) |
| Przesuń | przeciągnij; strzałki o 1 kratkę, `Shift`+strzałki o 5. Podczas przeciągania środek elementu, który zbliży się na 1 jednostkę do środka innego elementu (w poziomie lub w pionie), zostaje do niego dociągnięty, a przez oba środki biegnie przerywana linia pomocnicza w kolorze akcentu; `Alt` wyłącza przyciąganie |
| Zaznacz wiele | `Shift`+klik albo prostokąt zaznaczenia na pustym płótnie |
| Usuń | `Delete` / `Backspace` |
| Cofnij / ponów | `Ctrl+Z` / `Ctrl+Y` (także `Ctrl+Shift+Z`) |
| Kopiuj / wklej / duplikuj | `Ctrl+C` / `Ctrl+V` / `Ctrl+D` (schowek systemowy dostaje BlokScript) |
| Dopasuj widok | `Ctrl+0`; przybliż/oddal `Ctrl++` / `Ctrl+-` |
| Uporządkuj schemat | przycisk „Uporządkuj” (auto-układ, da się cofnąć) |
| Widok tekstowy | przycisk „Tekst” albo `Ctrl+E` |
| Rozwiąż | `Ctrl+Enter` |
| Pomoc skrótów | `?` |

Klawisze elementów: `U` wejście, `Y` wyjście, `G` blok, `S` sumator, `H` sprzężenie. Skróty nie działają, gdy kursor jest w polu tekstowym.

Nazwy nadawane automatycznie: bloki `G1, G2…`, bloki odwrócone (sprzężenia) `H1, H2…`, sumatory `S1…`, rozgałęzienia `P1…`, pierwsze wejście `U`, pierwsze wyjście `Y`, kolejne wejścia `Z, Z2…`.

W rozwiązaniu krok po kroku sumatory i węzły zaczepowe mają jedną wspólną numerację 1, 2, 3… (od lewej do prawej); numer jest przy węźle na rysunku każdego kroku i w opisie („węzeł 3”). Nowy węzeł dostaje następny wolny numer. Opisy kroków są jednozdaniowe, jak na zajęciach.

## 3. Wygląd elementów
- Blok: prostokąt, w środku wzór (MathML). Gdy blok ma nazwę i wartość, w środku wartość, nazwa nad blokiem małą czcionką.
- Sumator: kółko. Dwa style (ustawienie): **znaki ±** przy wejściach (domyślnie) albo **zaczernione pole** dla wejścia ujemnego (notacja z polskich podręczników).
- Węzeł zaczepowy: wyraźna kropka.
- Przewody: linie prostopadłe, grot przy wejściu, opcjonalna etykieta sygnału (`E`, `X1`).
- Kolory wyróżnień (zawsze z drugim sygnałem poza kolorem, np. grubość, przerywana linia):
  - nowy element: zielony, pogrubiony obrys,
  - element zastępowany: czerwony, przerywany, półprzezroczysty,
  - element dotknięty zmianą: bursztynowy,
  - podświetlenie ścieżki lub pętli (Mason): niebieski.
- Motyw jasny i ciemny (tokeny z §9.1, przełącznik w pasku górnym: systemowy → jasny → ciemny), czytelny wydruk.

## 4. Panel rozwiązania

Zakładki:
1. **Wynik**: wybór pary (`Y/U`, `Y/Z`, `E/U`), duży wzór, przyciski kopiowania (tekst, LaTeX, MathML), znaczek zgodności metod.
2. **Krok po kroku**: karty kroków:
   ```
   Krok 3 · Sprzężenie zwrotne ujemne
   Bloki G_z1 i H1 tworzą pętlę ujemnego sprzężenia zwrotnego.
   G_z2 = G/(1 + G·H) = G_z1/(1 + G_z1·H₁) = G₁G₂/(1 + G₁G₂H₁)
   [miniatura schematu po kroku, zmiany wyróżnione]      [Pokaż duży ▸]
   ```
   Odwołania w tekście (np. `G_z1`) podświetlają element na schemacie po najechaniu.
3. **Mason**: lista ścieżek i pętli (najechanie = podświetlenie), pętle niestykające się, Δ, Δk, wynik.
4. **Równania**: równania sygnałów, podstawianie krok po kroku; opcjonalnie macierz i Cramer.
5. **Liczbowo** (M6): wartości, wynik po podstawieniu, bieguny i zera, wykresy.

Każda zakładka pokazuje cały swój napis; gdy panel jest wąski (albo część zabiera mu pasek przewijania), napisy zakładek maleją o pół punktu, najwyżej do 7 pt, a dopiero potem zakładki przechodzą do drugiego rzędu. Wzór szerszy od kolumny rozwiązania jest rysowany mniejszy, tak żeby się w niej zmieścił, ale nie mniejszy niż 60% swojej wielkości; dłuższy zostaje w całości, a panel przewija się wtedy w bok.

**Odtwarzanie**: „Pokaż duży” przełącza płótno w tryb kroków: ◀ ▶ (strzałki), przełącznik „przed/po”, animowane przejście (M7). `Esc` wraca do edycji.

## 5. Sprawdź mój krok (M5)
- Nad płótnem zakładki wersji: `Zadanie | Krok 1 | Krok 2 | +`.
- „Mój krok” kopiuje bieżącą wersję; użytkownik ją przekształca i klika „Sprawdź”.
- Wynik: ✓ „Równoważne, transmitancja się nie zmieniła” albo ✗ „Nie równoważne” + podświetlony pierwszy zmieniony sygnał + podpowiedź, np. „Przeniosłeś węzeł zaczepowy za blok G2. Brakuje bloku 1/G2 w odgałęzieniu.”
- Tryb nauki: przycisk „Podpowiedź” (3 poziomy: reguła → elementy → cały krok).

## 6. Pierwsze uruchomienie i puste stany
- Puste płótno: „Zacznij od wejścia: naciśnij U albo przeciągnij Wejście z palety. Możesz też otworzyć przykład.”
- Przycisk „Przykłady” zawsze widoczny; przykład otwiera się w nowej wersji, bez utraty bieżącej pracy.
- Po pierwszym rozwiązaniu: krótka wskazówka „Najedź na krok, żeby zobaczyć, co się zmieniło”.

## 7. Komunikaty (mikrocopy)
- Po polsku, krótko, w trybie „co zrobić”: „Blok G2 nie ma wejścia: połącz go z sygnałem.” zamiast „Błąd walidacji: port niepodłączony”.
- Bez żargonu programistycznego (żadnych „null”, „exception”, „parse error”).
- Błędy wyrażeń wskazują miejsce: „Za dużo nawiasów zamykających (znak 7).”
- Nazwy reguł dokładnie jak w `docs/MATH.md` (np. „Przeniesienie węzła zaczepowego przed blok”).
- Przyciski to czasowniki: „Rozwiąż”, „Sprawdź”, „Udostępnij”.

## 8. Dostępność i urządzenia
- Wszystko da się zrobić z klawiatury (rysowanie także przez widok tekstowy).
- Widoczny fokus, etykiety ARIA na przyciskach, kontrast WCAG AA, wyróżnienia nie tylko kolorem.
- Tablet: dotyk (przesuwanie, szczypanie, stuknięcie = umieść). Telefon: podgląd schematu i rozwiązania (edycja podstawowa).

## 9. Wersja Windows Forms: bliźniak strony (decyzja D11)

Program Windows Forms (`src/BlokLab.WinForms`, kategoria WIN) ma wyglądać i działać **jak strona**. Kto zna jedną wersję, od razu odnajduje się w drugiej.
Ma wyglądać jak nowoczesna aplikacja (płaska, spokojna, z dużą ilością powietrza), a nie jak szary formularz z Windows 95.

### 9.1 Wspólne tokeny wyglądu
Jedno źródło prawdy dla obu wersji: tabela poniżej. Strona ma je jako zmienne CSS (`--bl-…` w `wwwroot/css/app.css`), Forms jako stałe w `Theme.cs`.
Test w `tests/BlokLab.WinForms.Tests` czyta `app.css` i sprawdza, że `Theme.cs` ma te same wartości. Rozjazd kolorów jest błędem testu, a nie kwestią gustu.

| Token | Do czego | Jasny | Ciemny |
|---|---|---|---|
| `--bl-bg` | tło okna i strony | `#f6f7f9` | `#15181d` |
| `--bl-surface` | powierzchnia: paski, panele, płótno | `#ffffff` | `#1d2127` |
| `--bl-text` | tekst | `#1c1f24` | `#e6e8eb` |
| `--bl-text-muted` | tekst drugorzędny | `#555d68` | `#a4acb7` |
| `--bl-border` | obramowania i rozdzielacze | `#d5d9df` | `#343a43` |
| `--bl-accent` | akcent: przycisk główny, logo | `#1f5fae` | `#2f6fc4` |
| `--bl-accent-text` | tekst na akcencie | `#ffffff` | `#ffffff` |
| `--bl-link` | odnośniki | `#1a56a0` | `#8ab8f5` |
| `--bl-focus` | obwódka fokusu | `#1a56a0` | `#8ab8f5` |
| `--bl-error-bg` | tło komunikatu o błędzie | `#fff4ce` | `#4a3b00` |
| `--bl-error-text` | tekst komunikatu o błędzie | `#3b2f00` | `#fff4ce` |
| `--bl-hl-new` | wyróżnienie: nowy element | `#1a7f37` | `#3fb950` |
| `--bl-hl-replaced` | wyróżnienie: element zastępowany | `#c62828` | `#f85149` |
| `--bl-hl-affected` | wyróżnienie: element dotknięty zmianą | `#a35200` | `#d29922` |
| `--bl-hl-path` | wyróżnienie: ścieżka lub pętla (Mason) | `#1f6feb` | `#58a6ff` |

Wymagany kontrast (test `ThemeContrastTests`): tekst na tle ≥ 4,5:1, linie, obwódki i wyróżnienia na powierzchni ≥ 3:1, w obu motywach.
W CSS każdy kolor ma postać `--bl-nazwa: light-dark(jasny, ciemny);`, a motyw przełącza `color-scheme`.

Odstępy (`--bl-space-1` … `--bl-space-5`): 4, 8, 12, 16, 24 px. Promień zaokrąglenia (`--bl-radius`): 6 px. Grubość przewodu (`--bl-wire`): 1,5 px, wyróżnienia (`--bl-wire-highlight`) 3 px.
Czcionki: interfejs `Segoe UI` (strona: `system-ui`, na Windows to ta sama czcionka), wzory `Cambria Math` (strona: `math`, na Windows też Cambria Math). Dzięki temu wzory wyglądają tak samo jak w Wordzie.

### Zasada nadrzędna: czytelne przewody (D20)
Na żadnym rysunku, a zwłaszcza w krokach przekształceń, przewód nie leży na innym przewodzie (o innym sygnale) i nie biegnie przez element. Dozwolone jest tylko przecięcie pod kątem prostym. Gdy prosta trasa łamie zasadę, router (`WireRouter`, poprawka `WireSearch`) szuka trasy po siatce: mniej zakrętów, bez przecinania elementów, z najmniejszą liczbą przecięć. Nowy element po kroku nie leży na węźle zaczepowym. Sprawdza to `StepWireOverlapTests` na wszystkich przykładach.

**Bez skrzyżowań (D22).** Przewody mają się też nie krzyżować: router najpierw szuka trasy bez przecinania cudzych przewodów, a krok jest rysowany w układzie (obecnym albo automatycznym) z mniejszą liczbą skrzyżowań (`CrossingFreeLayout`). Sprawdza to `StepCrossingTests`.

### 9.4 Tokeny tylko Forms (D21)
Nowy wygląd (UX-003) ma kilka tokenów, których nie ma strona; są w `ThemeLook` i nie podlegają testowi zgodności z `app.css`.

| Token | Do czego | Jasny | Ciemny |
|---|---|---|---|
| `Backdrop` | jednolite tło ekranów startowych (splash, logowanie, działy), takie jak tło programu (D25) | `#f6f7f9` | `#15181d` |
| `CardHover` | tło karty pod myszą | `#eef3fa` | `#242b34` |
| `Shadow` | kolor cienia (kanał alfa 48 i 140) | `#101828` | `#000000` |

Promień zaokrąglenia kart i dużych przycisków: 12 px (`RadiusLarge`; pola i chipy dalej 6 px). Poziomy cienia (przesunięcie w dół, rozmycie): 1 = 1 i 3 px (karta), 2 = 2 i 8 px (karta pod myszą), 3 = 4 i 16 px (okno nad ekranem). Skala pisma w punktach: 8,5 · 9,5 · 11 · 14 · 20 · 32. Tekst, tekst wyciszony i linki na tle `Backdrop` mają kontrast co najmniej 4,5:1. Znak programu na ekranach startowych jest kolorowy (niebieski kwadrat z białymi blokami); pasek powitania ma tło `CardHover`.

### 9.2 Co ma być identyczne
- Układ z §1: paleta po lewej, płótno pośrodku, rozwiązanie po prawej, pasek dolny. Te same proporcje i kolejność zakładek.
- Napisy: te same słowa (stałe w `src/BlokLab.WinForms/Ui.cs` mają te same nazwy co w `src/BlokLab.Web/Ui.cs`; test porównuje wspólne stałe).
- Ikony: te same rysunki, zapisane raz jako pliki `src/BlokLab.Web/wwwroot/icons/*.svg` (proste ścieżki, jeden kolor `currentColor`). Strona wstawia je jako SVG; Forms dołącza te same pliki jako zasoby (link w `.csproj`, bez kopii) i rysuje ich ścieżki jako `GraphicsPath`.
- Skróty klawiszowe z §2, kolory wyróżnień z §3, komunikaty z §7, wzory w postaci z docs/MATH.md §7.
- Rysunek schematu: te same pozycje i trasy przewodów (z `Engine.Diagrams.Layout`), ta sama grubość linii i groty strzałek.

### 9.3 Co jest „po windowsowemu”
- Pasek menu Plik/Edycja/Widok/Pomoc i standardowe okna dialogowe (Otwórz, Zapisz, Drukuj).
- Menu Pomoc (w tej kolejności): Powitanie · Skróty klawiszowe · Zgłoś problem… · O projekcie.
- „O projekcie” (`Ui.AboutWindowTitle`) to okno z projektanta (`Help/AboutForm`): znak programu, nazwa i wersja, jedno zdanie o programie, autor, uczelnia, wydział, kierunek, przedmiot, prowadzący, rok akademicki i link do repozytorium (`Ui.AboutRepositoryUrl`). Gdy przeglądarka się nie otworzy, okno pokazuje adres (`Ui.AboutLinkFailed`). Escape i Enter zamykają okno.
- `Ctrl+S` zapisuje do pliku `.blok`/`.json` zamiast „Udostępnij”.
- Okno pamięta rozmiar, położenie i szerokość paneli.

### 9.4 Jak to osiągnąć w Windows Forms
- `Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)`; wymiary w kodzie liczone ze skali DPI, nigdy na sztywno w pikselach ekranu.
- Rysowanie własne (`OnPaint`) z podwójnym buforowaniem, `SmoothingMode.AntiAlias`, `TextRenderingHint.ClearTypeGridFit`, `PixelOffsetMode.HighQuality`.
- Płaskie kontrolki: `FlatStyle.Flat`, bez obramowań 3D (`BorderStyle.None` albo cienka linia w kolorze obramowania), przycisk główny („Rozwiąż”) w kolorze akcentu.
- `ToolStrip` i `MenuStrip` z własnym rendererem (`ToolStripProfessionalRenderer` z kolorami z `Theme`), zakładki rysowane własnoręcznie (płaskie, podkreślenie aktywnej).
- Motyw jasny i ciemny jak na stronie: domyślnie według ustawienia Windows, przełącznik w menu Widok; `Theme.Apply(Control)` koloruje całe drzewo kontrolek.
- Dostępność: `AccessibleName` na każdej kontrolce, sensowna kolejność `TabIndex`, widoczny fokus (obwódka w kolorze fokusu).

### 9.5 Lista kontrolna wyglądu (każdy krok WIN z interfejsem)
1. Zrzut okna Forms obok tej samej rzeczy na stronie: te same kolory, napisy, ikony i wzory.
2. Skalowanie 100%, 150% i 200%: nic się nie rozjeżdża, tekst i wzory są ostre.
3. Motyw jasny i ciemny: wszystko czytelne (kontrast ≥ 4,5:1), żadnych białych wysp w ciemnym motywie.
4. Zmiana rozmiaru okna i paneli: bez migotania i bez ucinania treści.
5. Wszystko da się zrobić z klawiatury, fokus jest zawsze widoczny.

## 10. Ekran wyboru działu (Forms, D21)
Okno po zalogowaniu (`StartForm`). Tło jest jednolite jak w logowaniu (`Backdrop`, D25), na nim karty. Układ przy szerokości 900 px (100% DPI):

```
┌────────────────────────────────────────────────────────────┐
│  [znak]  BlokLab                              Jan_K  ▾     │  pasek: login, menu konta
│                                                            │
│  Cześć, Jan_K                                              │  powitanie (heading)
│  Wybierz dział, w którym chcesz rozwiązać zadanie          │  lead
│                                                            │
│  ┌───────────┐  ┌───────────┐  ┌───────────┐               │
│  │  [ikona]  │  │  [ikona]  │  │  [ikona]  │               │  siatka kart, 3 w rzędzie
│  │ Transform.│  │ Układy    │  │ Układy    │               │  kolejność z D23
│  │ Laplace’a │  │ elektr.   │  │ mechan.   │               │
│  │ opis 2 l. │  │ [wkrótce] │  │ [wkrótce] │               │
│  │   [1]     │  │   [2]     │  │   [3]     │               │  numer = skrót klawiszowy
│  └───────────┘  └───────────┘  └───────────┘               │
│  ┌───────────┐  ┌───────────┐  ┌───────────┐               │
│  │ Schematy  │  │ Charakt.  │  │ Charakt.  │               │
│  │ blokowe   │  │ czasowe   │  │ częstotl. │               │
│  │   [4]     │  │ [wkrótce] │  │ [wkrótce] │               │
│  └───────────┘  └───────────┘  └───────────┘               │
│                                                            │
│  Ostatnio otwarte                      [Kontynuuj ostatni] │  3 pliki z listy ostatnich
│  ▸ rejestr-25.blok            ▸ zad-3.blok   ▸ petla.blok  │
│                                                            │
│  ☐ Zawsze otwieraj ten dział                               │
└────────────────────────────────────────────────────────────┘
```

**Karty (`SectionCard`).** Ikona (UX-015), tytuł, opis do dwóch wierszy, plakietka „wkrótce” dla działu niedostępnego, numer skrótu w rogu. Stany: spoczynek (wysokość cienia 1), najechanie (2, tło `CardHover`), fokus (pierścień `Focus`), niedostępna (przygaszona, ale tekst nadal czytelny: kontrast co najmniej 4,5:1). Kliknięcie albo Enter na dostępnej karcie wybiera dział; niedostępna nic nie otwiera (kliknięcie pokazuje krótką podpowiedź „Ten dział pojawi się później”).

**Lista działów** pochodzi z rejestru działów (UX-014): dodanie działu nie zmienia ekranu, tylko liczbę kart.

**Ostatnio otwarte.** Do trzech ostatnich plików z listy „Ostatnio otwierane”; pusta lista chowa pasek. „Kontynuuj ostatni schemat” wczytuje najświeższy plik (a gdy go nie ma, ostatnią kopię automatyczną); bez żadnego pliku przycisk jest ukryty.

**Klawiatura.** Strzałki przesuwają fokus po siatce, Tab po kolei, Enter wybiera, cyfry 1–6 wybierają kartę o tym numerze, Esc zamyka okno (koniec programu). Czytnik ekranu dostaje nazwę i opis każdej karty oraz stan („wkrótce”).

**Małe okno i DPI.** Minimalna szerokość 640 px: siatka przechodzi na 2 karty w rzędzie, a poniżej 480 px na jedną; okno przewija się w pionie. Skaluje się do 100–200% DPI bez ucinania napisów. Tryb wysokiego kontrastu Windows rysuje karty systemowymi kolorami z wyraźnym obrysem.

**Teksty** są w `Ui.cs` (po polsku); powitanie to „Cześć, {login}”.

## 11. Start, ekran działów, motyw (podsumowanie)

Kolejność przy uruchomieniu: **ekran powitalny** (`SplashForm`: znak `BrandMark`, nazwa, wersja, pasek postępu etapów `StartupRunner`) → **logowanie** (`LoginForm`: małe okno, sama karta z zakładkami „Zaloguj” i „Załóż konto”, bez znaku i napisów wokół) → **ekran działów** (`StartForm`, §10) → okno wybranego działu.

```
┌──────────────────────────┐   ┌──────────────────────────────────┐
│        [BrandMark]       │   │ Cześć, Jan_K                     │
│        BlokLab           │ → │ [Schematy] [Elektr.] [Mechan.]   │
│ ▓▓▓▓▓▓▓░░░░  Wczytuję…   │   │ [Czasowe]  [Częstotl.]           │
│        wersja 1.0.0      │   │ ☐ Zawsze otwieraj ten dział      │
└──────────────────────────┘   └──────────────────────────────────┘
```

Zasady:
- Ruch (najechanie na kartę, płynne przejścia kroków, odtwarzanie, powiadomienia) idzie przez `Animator`; wyłączają go ustawienie programu i systemowe „efekty animacji”. Nic nie jest tylko animacją: stan końcowy jest zawsze czytelny.
- Dział to obiekt `ISection` z rejestru `SectionRegistry`; dodanie działu zmienia tylko liczbę kart.
- Kolory pochodzą wyłącznie z `ThemePalette` (jasny, ciemny, wysoki kontrast); nowe kontrolki z własnym rysowaniem implementują `IThemed`.
- Każda kontrolka ma nazwę dla czytnika ekranu i działa z klawiatury; napisy tylko w `Ui.cs`.
- Wygląd chronią migawki okien (`WindowSnapshotTests`, wzorce w `Approved/`) i pomiar czasu rysowania.

## 12. Okno działu Laplace’a

Źródło prawdy dla kroków LDZ. Napisy w cudzysłowach to dokładne teksty z pliku Ui.cs (nazwa stałej w nawiasie); test `LaplaceUxSectionTests` sprawdza, że każda wymieniona stała istnieje i ma tu podany tekst.

- Tytuł okna: „Transformata Laplace’a · BlokLab” (`Ui.LaplaceWindowTitle`).
- Menu: Plik · Edycja · „Zadanie” (`Ui.LaplaceMenuTask`: „Rozwiąż” (`Ui.LaplaceSolve`), „Wyczyść zadanie” (`Ui.LaplaceMenuClear`)) · „Przykłady” (`Ui.LaplaceMenuExamples`) · Pomoc („Skróty klawiszowe” (`Ui.LaplaceMenuShortcuts`), Zgłoś problem…, „O dziale” (`Ui.LaplaceMenuAbout`), „O projekcie” (`Ui.MenuAbout`, to samo okno co w oknie schematów)). W menu Plik jest „Kopiuj wynik” (`Ui.LaplaceMenuCopyResult`), który kopiuje wynik jako tekst.
- Menu Przykłady ma sześć równań z zajęć i, za kreską, trzy zadania z fizyki: `Ui.LaplaceExample3`, `Ui.LaplaceExample4`, `Ui.LaplaceExample5`, `Ui.LaplaceExample6`, `Ui.LaplaceExampleForced`, `Ui.LaplaceExampleThird` | `Ui.LaplaceExampleRl`, `Ui.LaplaceExampleOscillator`, `Ui.LaplaceExampleInertia`. Wybranie przykładu wpisuje równanie i warunki, nie rozwiązuje.

### Układ (od góry)

1. „Równanie różniczkowe” (`Ui.LaplaceEquationLabel`).
2. „Przybornik” (`Ui.LaplaceToolboxLabel`): przyciski wstawiające do edytora w miejscu kursora: „a/b” (`Ui.LaplaceToolFraction`), „xⁿ” (`Ui.LaplaceToolPower`), „eˣ” (`Ui.LaplaceToolExp`), „sin” (`Ui.LaplaceToolSin`), „cos” (`Ui.LaplaceToolCos`), „sinh” (`Ui.LaplaceToolSinh`), „cosh” (`Ui.LaplaceToolCosh`), „( )” (`Ui.LaplaceToolParentheses`), „1(t)” (`Ui.LaplaceToolStep`), „x′” (`Ui.LaplaceToolFirst`), „x″” (`Ui.LaplaceToolSecond`), „x‴” (`Ui.LaplaceToolThird`), „x(t)” (`Ui.LaplaceToolFunction`), „ω” (`Ui.LaplaceToolOmega`), „α” (`Ui.LaplaceToolAlpha`), „τ” (`Ui.LaplaceToolTau`), „α β …” (`Ui.LaplaceToolGreekMore`, menu pozostałych liter greckich). Każdy przycisk ma podpowiedź (`…Hint`).
3. Edytor wzorów (`EquationEditor`): ułamki z kreską, wykładniki u góry, nawiasy zamykane same. Pusty edytor pokazuje „np. x'' + 4x' + 13x = 0   albo   L i' + R i = E” (`Ui.LaplaceEquationPlaceholder`); pod nim jedna linia składni (`Ui.LaplaceSyntaxHint`).
4. „Podgląd (tak program rozumie równanie)” (`Ui.LaplacePreviewLabel`): równanie w zapisie matematycznym, pod nim linia „Niewiadoma: … Parametry (stałe): …” i opis błędu, jeśli równanie jest niepoprawne.
5. „Warunki początkowe” (`Ui.LaplaceConditionsLabel`): tyle pól, ile wynosi rząd równania, każde z podpisem „{0}(0⁺) =” (`Ui.LaplaceConditionFormat`). Przed wpisaniem równania zamiast pól jest `Ui.LaplaceConditionsEmpty`. Puste pole oznacza 0.
6. Przycisk „Rozwiąż (Enter)” (`Ui.LaplaceSolveButton`); gdy nie da się rozwiązać, jest wyłączony, a podpowiedź mówi dlaczego (`Ui.LaplaceSolveWhyEmpty`, `Ui.LaplaceSolveWhyPlace`, `Ui.LaplaceSolveWhyError`).
7. Po prawej „Rozwiązanie” (`Ui.LaplaceSolutionLabel`): kroki jak na zajęciach (transformaty elementów, X(s), ułamki proste, tablica, sprawdzenie), na dole pasek „Wynik” (`Ui.LaplaceResultBar`) z x(t).
8. Pasek stanu: „Wpisz równanie i warunki początkowe, potem Enter.” (`Ui.LaplaceStatusReady`) albo podsumowanie rozwiązania (`Ui.LaplaceStatusSolved`).

### Skróty (okno „Skróty klawiszowe”, F1)

| Klawisz | Działanie |
|---|---|
| `/` | ułamek z kreską; to, co stoi przed kursorem, idzie do licznika |
| `^` | wykładnik u góry |
| `(` | nawias, zamyka się sam |
| `\nazwa` + spacja | litera grecka, np. `\zeta` → ζ |
| strzałki, Home, End | kursor; w górę i w dół między licznikiem a mianownikiem |
| Shift+strzałki, Ctrl+A, dwuklik | zaznaczanie |
| Ctrl+← →, Ctrl+Backspace, Ctrl+Delete | skok o słowo, usuwanie słowa |
| Backspace na początku licznika | zaznacza ułamek, drugi raz zapisuje go w jednej linii |
| Ctrl+X, Ctrl+C, Ctrl+V | wytnij, kopiuj, wklej |
| Ctrl+Z, Ctrl+Y (Ctrl+Shift+Z) | cofnij, ponów |
| Tab / Esc | do pól warunków / z powrotem do równania |
| Shift+kółko myszy | przewijanie długiego równania w bok |
| Enter, F5 | rozwiąż |
| F2 | tablica transformat (`Ui.LaplaceMenuTable`) |
| Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+Shift+S | nowe, otwórz, zapisz, zapisz jako (plik zadań `.zad`) |
| Ctrl+Shift+C, Ctrl+Shift+L, Ctrl+Shift+G | kopiuj rozwiązanie, jako LaTeX, wykres |
| Ctrl+P | drukuj |
| Ctrl+Shift+O | zadania z obrazu (AI) |

### Zestaw zadań, pliki, wydruk i pomoc (LDZ-015…LDZ-029)

- „Wklej zestaw zadań” (`Ui.LaplacePasteSet`) wczytuje cały zestaw ze schowka; po lewej pojawia się lista „Zestaw zadań” (`Ui.LaplaceSetLabel`) z numerem, rodzajem i stanem każdego zadania. Strzałki w liście przechodzą między zadaniami.
- „Rozwiąż wszystkie” (`Ui.LaplaceSolveAll`) liczy zadania w tle: okno dalej odpowiada, pasek stanu liczy zadania, a przycisk zmienia napis na „Anuluj” (`Ui.LaplaceSolveAllCancel`). Anulowanie zostawia rozwiązane zadania z ich stanem.
- Plik: „Nowe zadania” (`Ui.LaplaceMenuNew`), „Otwórz zadania…” (`Ui.LaplaceMenuOpen`), „Zapisz zadania” (`Ui.LaplaceMenuSave`), „Zapisz zadania jako…” (`Ui.LaplaceMenuSaveAs`), ostatnie pliki i kopia zapasowa co 30 s; gwiazdka w tytule oznacza niezapisane zmiany. PDF całego zestawu z krokami albo „Zapisz PDF: tylko wyniki…” (`Ui.LaplaceMenuSavePdfResults`), wydruk i podgląd wydruku (te same strony co PDF).
- Edycja: „Kopiuj rozwiązanie” (`Ui.LaplaceMenuCopySolution`, tekst i MathML do Worda), „Kopiuj rozwiązanie jako LaTeX” (`Ui.LaplaceMenuCopyLatex`), „Kopiuj wykres” (`Ui.LaplaceMenuCopyPlot`).
- Pasek stanu ma przełącznik szczegółowości kroków: „Krótko” (`Ui.LaplaceDetailBrief`), „Jak na zajęciach” (`Ui.LaplaceDetailNormal`), „Bardzo szczegółowo” (`Ui.LaplaceDetailDetailed`). Wynik się nie zmienia, zmienia się liczba kroków.
- „Widok” (`Ui.MenuView`) → postać wyniku: ułamki albo liczby dziesiętne, wynik bez dopisku, z „·1(t)” albo z „t ≥ 0”.
- „Zadania z obrazu…” (`Ui.LaplacePhotoMenu`): zdjęcie kartki z zadaniami czytane przez AI (klucz i zgoda jak przy schematach); zadania, których model nie był pewien, mają w liście dopisek „ (sprawdź z kartką)” (`Ui.LaplaceSetUncertain`).
- Pomoc → „Jak zapisywać zadania” (`Ui.LaplaceMenuNotation`): tabela zapisu (wpisujesz, znaczy, program pokaże). Przy pierwszym otwarciu działu pokazuje się raz krótkie powitanie z trzema slajdami.
- Dostępność: motyw jasny, ciemny i wysoki kontrast; skala 100–200% bez ucinania napisów; Tab przechodzi od równania przez warunki do „Rozwiąż”; czytnik ekranu czyta każdy wzór kroków słowami, np. „x od t równa się dwa e do potęgi minus dwa t” (`SpokenFormatter`).
