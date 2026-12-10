# BlokLab: specyfikacja produktu

## 1. Wizja
Student przepisuje schemat blokowy z zadania do BlokLab szybciej niż w Simulinku, klika **Rozwiąż** i dostaje rozwiązanie, które mógłby oddać na kolokwium: przekształcenia schematu krok po kroku z rysunkami, wzór Masona i równania. Wszystko liczone dokładnie (symbolicznie) w C#, w przeglądarce, bez serwera i bez AI.

Później: zdjęcie zadania → schemat (AI, do poprawienia ręcznie) i kolejne typy zadań z automatyki (stabilność, uchyb, odpowiedzi czasowe, charakterystyki częstotliwościowe, równania stanu).

## 2. Dla kogo
- Studenci automatyki, robotyki, mechatroniki i elektrotechniki (Podstawy automatyki, Teoria sterowania, Sterowanie procesami).
- Prowadzący: szybkie przygotowanie zadań i sprawdzanie odpowiedzi.
- Później: uczniowie techników.

## 3. Dlaczego to ma sens (luka)
| Dziś | Problem |
|---|---|
| Simulink / Xcos | liczą numerycznie, nie pokazują przekształceń, nie sprawdzają moich kroków, ciężkie i licencjonowane |
| Kalkulatory online | gotowe wzory dla kilku stałych układów, bez rysowania własnego schematu |
| Czat AI | myli znaki i pętle, nie rysuje kolejnych schematów, nie daje pewności wyniku |
| **BlokLab** | dowolny schemat, rozwiązanie jak na zajęciach, każdy wynik sprawdzony kilkoma metodami, sprawdzanie własnych kroków, po polsku |

## 4. Wymagania funkcjonalne, wersja 1.0 (M0–M7)

### Edytor (kategorie EDI, LAY, WEB)
- **F1** Elementy: wejście, wyjście, blok, węzeł sumacyjny (2–4 wejścia, znaki ±), węzeł zaczepowy.
- **F2** Paleta z ikonami **i podpisami**, skróty klawiszowe do wszystkiego, podpowiedzi po najechaniu.
- **F3** Łączenie przeciąganiem od wyjścia do wejścia; rozgałęzienie przez przeciągnięcie z istniejącego przewodu; upuszczenie przewodu w pustym miejscu otwiera szybkie menu „dodaj tu blok / sumator / wyjście”.
- **F4** Szybki łańcuch: zaznaczony element + klawisz `G`/`S`/`Y` dokłada następny element połączony z poprzednim. Szybkie sprzężenie: klawisz `H`.
- **F5** Przewody prostopadłe, prowadzone automatycznie; sprzężenia pod torem głównym.
- **F6** Edycja bloku: nazwa (`G1`) i wartość (`1/(s+1)`) z podglądem wzoru na żywo i komunikatem błędu.
- **F7** Cofnij/ponów, kopiuj/wklej/duplikuj, usuń, odwróć blok, przesuwanie, zaznaczanie wielu elementów, przybliżanie i przesuwanie widoku, „dopasuj do ekranu”.
- **F8** Walidacja na żywo: niepodłączone porty, brak wejścia/wyjścia, złe wyrażenia; kliknięcie problemu zaznacza element.
- **F9** Widok tekstowy BlokScript zsynchronizowany z rysunkiem.
- **F10** Automatyczne uporządkowanie schematu (auto-układ) z możliwością cofnięcia.

### Rozwiązanie (kategorie MAS, ROW, RED, SOL, STP)
- **F11** Wynik: transmitancja dla każdej pary wejście → wyjście, w postaci z MATH.md §7; kopiowanie jako tekst, LaTeX, MathML.
- **F12** Krok po kroku (przekształcenia): każdy krok ma nazwę reguły, wzór ogólny, podstawienie, wynik i rysunek schematu po kroku z wyróżnionymi zmianami.
- **F13** Wzór Masona: ścieżki, pętle, pętle niestykające się, Δ, Δk; najechanie na ścieżkę lub pętlę podświetla ją na schemacie.
- **F14** Metoda równań: równania sygnałów, podstawianie krok po kroku, opcjonalnie Cramer z macierzami.
- **F15** Odtwarzanie: duży widok kroku na płótnie, przyciski ◀ ▶ (strzałki na klawiaturze), animacja przejść.
- **F16** Znaczek „Sprawdzone 3 metodami”, gdy przekształcenia, Mason i równania dają ten sam wynik.
- **F17** Wiele wejść (zakłócenia) i wyjścia wewnętrzne (np. uchyb `E`) z superpozycją.

### Nauka (kategoria CHK)
- **F18** „Mój krok”: kopiuję schemat, sam robię przekształcenie, program mówi, czy jest równoważne; jeśli nie, pokazuje, który sygnał się zmienił i co prawdopodobnie zapomniałem (np. bloku `1/G2`).
- **F19** Tryb nauki: podpowiedzi stopniowane (najpierw jaka reguła, potem gdzie, na końcu cały krok).
- **F20** Sprawdzenie mojej odpowiedzi końcowej wpisanej jako wyrażenie (każda równoważna postać jest dobra).

### Liczby (kategoria NUM)
- **F21** Panel wartości: przypisanie wartości blokom i parametrom; transmitancja po podstawieniu, skrócona.
- **F22** Bieguny i zera, ocena stabilności, wzmocnienie statyczne.
- **F23** Odpowiedź skokowa i impulsowa (wykres z odczytem kursora, przeregulowanie, czas ustalania), mapa biegunów i zer, suwaki parametrów.

### Zapis i udostępnianie (kategoria IO)
- **F24** Autozapis w przeglądarce, zapis i odczyt pliku `.blok.json`, import i eksport BlokScript.
- **F25** Link do udostępnienia (schemat zakodowany w adresie, bez serwera).
- **F26** Eksport rysunku (SVG, PNG) i rozwiązania (Markdown + LaTeX, druk do PDF).
- **F27** Galeria przykładów (klasyczne zadania z podręczników).
- **F28** Wersja Windows Forms (główny produkt, projekt na zajęcia z programowania obiektowego C#; okna w projektancie Visual Studio) z tym samym silnikiem: rysowanie, rozwiązanie krok po kroku, sprawdzanie kroków, zapis plików; strona Blazor zostaje jako dodatek (D16).

## 5. Poza wersją 1.0
Konta i chmura, praca zespołowa na jednym schemacie, układy wielowymiarowe (MIMO), opóźnienia `e^(−sτ)`, układy nieliniowe i dyskretne, aplikacja mobilna (strona ma jednak działać na telefonie w trybie podglądu).

## 6. Wymagania niefunkcjonalne
- **Poprawność**: każdy wynik sprawdzony co najmniej dwiema niezależnymi metodami; każdy krok przekształceń sprawdzany automatycznie (MATH.md §9).
- **Determinizm**: ten sam schemat daje zawsze te same kroki.
- **Szybkość**: typowe zadanie (do 30 elementów) rozwiązane w < 1 s; przeciąganie płynne.
- **Rozmiar**: pierwsze wczytanie możliwie małe (cel: < 4 MB po kompresji), potem działanie offline (PWA).
- **Prywatność**: schematy zostają w przeglądarce. Bez kont i śledzenia w 1.0.
- **Dostępność**: obsługa z klawiatury, kontrast WCAG AA, podpisy przy ikonach.
- **Język**: interfejs po polsku (napisy w jednym miejscu, gotowe do tłumaczenia), kod po angielsku.
- **Przeglądarki**: aktualne Chrome, Edge, Firefox, Safari.

## 7. Miary sukcesu wersji 1.0
1. Zadania z kolokwiów i 15 klasycznych przykładów rozwiązane poprawnie (testy wzorcowe).
2. Osoba z roku, która widzi program pierwszy raz, przepisuje typowy schemat (5 bloków, 2 pętle) w mniej niż 2 minuty bez instrukcji.
3. Rozwiązanie krok po kroku zgodne z tym, czego wymaga prowadzący (konsultacja z co najmniej jednym prowadzącym).
4. Strona działa pod jednym linkiem na GitHub Pages i offline.

## 8. Kamienie milowe
Opis w `plan/README.md`. Skrót: M0 fundament → M1 algebra → M2 rozwiązywanie z tekstu → M3 edytor i pierwsze wdrożenie → M4 krok po kroku → M5 sprawdzanie moich kroków → M6 liczby i wykresy → M7 wydanie 1.0 → M8 zdjęcie → schemat → M9+ nowe typy zadań.

## 9. Model biznesowy (później, do decyzji)
Rdzeń darmowy (rysowanie, rozwiązywanie, kroki). Płatne lub sponsorowane dodatki: rozpoznawanie zdjęć (koszt AI), generator zadań z kluczem odpowiedzi dla prowadzących, eksport pełnych rozwiązań, licencje dla uczelni i szkół.
