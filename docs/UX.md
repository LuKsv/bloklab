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
| Dodaj element | klik w paletę, potem klik na płótnie (podgląd przyciąga do siatki); albo przeciągnij z palety; albo klawisz przy kursorze |
| Połącz | przeciągnij od wyjścia (kółko po prawej) do wejścia; poprawne cele świecą, złe są wyszarzone |
| Rozgałęź sygnał | przeciągnij od dowolnego miejsca istniejącego przewodu: powstaje kropka (węzeł zaczepowy) i nowy przewód |
| Upuść przewód w pustym miejscu | szybkie menu: Blok · Sumator · Wyjście; nowy element od razu podłączony |
| Szybki łańcuch | zaznacz element, naciśnij `G` / `S` / `Y`: nowy element pojawia się po prawej, połączony |
| Szybkie sprzężenie | zaznacz sygnał (przewód lub kropkę) i sumator, naciśnij `H`: blok sprzężenia pod spodem, odwrócony, wejście sumatora `−` |
| Edytuj blok | dwuklik albo `Enter`: pole „nazwa = wartość” z podglądem wzoru na żywo |
| Zmień znak w sumatorze | klik w znak przy wejściu |
| Wejścia sumatora | w panelu właściwości: + / − liczba wejść (2–4), strona wejścia |
| Odwróć blok | `Ctrl+I` (jak w Simulinku) |
| Przesuń | przeciągnij; strzałki o 1 kratkę, `Shift`+strzałki o 5 |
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
- Motyw jasny i ciemny (zmienne CSS), czytelny wydruk.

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
