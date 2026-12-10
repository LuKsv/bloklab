# NUM — Liczby i wykresy

Cel: wartości liczbowe bloków, wynik po podstawieniu, bieguny i zera, stabilność, odpowiedź skokowa i impulsowa.
Dokumenty: docs/MATH.md §11.
Projekt: `src/BlokLab.Engine` (`BlokLab.Engine.Numeric`), wykresy w `src/BlokLab.Web` (`Components/Charts`). Tu wolno używać `double`.

- [x] **NUM-001** Model panelu wartości — M6 — po: MOD-008
  Zrób: lista symboli wymagających wartości (bloki i parametry), wartości jako tekst z walidacją, informacja, które symbole zostaną w wyniku.
  Gotowe, gdy: testy na przykładach 09 i 12.

- [ ] **NUM-002** Wynik po podstawieniu — M6 — po: NUM-001, MAS-009, ALG-022
  Zrób: wynik symboliczny → podstawienie → skrócona funkcja wymierna w `s`, wyświetlana obok postaci ogólnej.
  Gotowe, gdy: przykład 12: 4/(s² + 2s + 4); parametr bez wartości zostaje symbolem.

- [ ] **NUM-003** Bieguny i zera — M6 — po: NUM-002, ALG-031
  Zrób: bieguny i zera z krotnościami, zapis „−1 ± 2j”, ostrzeżenie o skróconych czynnikach (np. skrócony biegun niestabilny).
  Gotowe, gdy: testy na znanych układach.

- [ ] **NUM-004** Ocena stabilności — M6 — po: NUM-003
  Zrób: stabilny / na granicy / niestabilny z uzasadnieniem (który biegun).
  Gotowe, gdy: testy trzech przypadków.

- [ ] **NUM-005** Wzmocnienie statyczne i wartość ustalona — M6 — po: NUM-002
  Zrób: G(0) (także gdy nieskończone: układ z całkowaniem), wartość ustalona odpowiedzi skokowej z twierdzenia o wartości końcowej, tylko dla układów stabilnych.
  Gotowe, gdy: testy.

- [ ] **NUM-006** Symulacja odpowiedzi skokowej — M6 — po: NUM-003, ALG-030
  Zrób: realizacja w przestrzeni stanów (postać sterowalna), RK4 ze stałym krokiem dobranym z biegunów, horyzont 5–10 razy najwolniejsza stała czasowa (niestabilne: do przekroczenia progu); transmitancja niewłaściwa → komunikat; równe stopnie licznika i mianownika → skok w t = 0.
  Gotowe, gdy: odpowiedź 1/(s+1) zgodna z 1 − e^(−t) (błąd < 1e−6).

- [ ] **NUM-007** Komponent wykresu liniowego — M6 — po: WEB-003
  Zrób: `LineChart` (SVG): osie, „ładne” podziałki (czyste C#, testy), siatka, wiele serii, kursor z odczytem (t, y), legenda, oba motywy.
  Gotowe, gdy: testy podziałek. Sprawdź: wykres sinusa w testowej stronie (usuń po sprawdzeniu).

- [ ] **NUM-008** Odpowiedź skokowa z miarami — M6 — po: NUM-006, NUM-007
  Zrób: wartość ustalona, przeregulowanie %, czas narastania (10–90%), czas ustalania (±2%), adnotacje na wykresie.
  Gotowe, gdy: testy miar dla układu drugiego rzędu.

- [ ] **NUM-009** Odpowiedź impulsowa — M6 — po: NUM-008
  Zrób: przełącznik skok / impuls.
  Gotowe, gdy: odpowiedź impulsowa 1/(s+1) zgodna z e^(−t).

- [ ] **NUM-010** Mapa biegunów i zer — M6 — po: NUM-003, NUM-007
  Zrób: płaszczyzna s (× bieguny, ○ zera), oś urojona wyróżniona, odczyt współrzędnych po najechaniu.
  Gotowe, gdy: test bUnit.

- [ ] **NUM-011** Suwaki parametrów — M6 — po: NUM-008
  Zrób: suwak dla każdego parametru liczbowego (zakres dobierany z wartości), aktualizacja wyników i wykresów z opóźnieniem 100 ms.
  Gotowe, gdy: Sprawdź: przykład 12, przesuwaj K_p i obserwuj przeregulowanie.

- [ ] **NUM-012** Postać iloczynowa wyniku — M6 — po: NUM-002, ALG-032
  Zrób: przełącznik „rozwinięta / iloczynowa” dla wyniku liczbowego.
  Gotowe, gdy: test: 10/(s(s+1)) w obu postaciach.

- [ ] **NUM-013** Ułamki albo liczby dziesiętne — M6 — po: NUM-002, ALG-033
  Zrób: przełącznik formatu liczb w wynikach liczbowych (później w ustawieniach, WEB-017).
  Gotowe, gdy: test.

- [ ] **NUM-014** Testy znanych układów — M6 — po: NUM-008
  Zrób: pierwszy rząd (stała czasowa), drugi rząd dla ζ = 0,2; 0,5; 0,7; 1,0: przeregulowanie i czas ustalania zgodne ze wzorami (tolerancja 1%).
  Gotowe, gdy: testy przechodzą.
