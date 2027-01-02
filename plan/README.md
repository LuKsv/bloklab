# Plan budowy BlokLab

Tryb pracy: solo

Plan to lista małych kroków. Na polecenie **GO** agent AI bierze następny niezrobiony krok, robi go razem z testami, zaznacza jako zrobiony i robi commit (szczegóły: AGENTS.md §3).

```
dotnet run tools/plan.cs -- next          # następny krok
dotnet run tools/plan.cs -- next --n 10   # kolejka 10 kroków
dotnet run tools/plan.cs -- status        # postęp
dotnet run tools/plan.cs -- check         # spójność planu
dotnet run tools/plan.cs -- list EDI      # kroki kategorii
dotnet run tools/plan.cs -- show RED-016  # jeden krok
```

## Kamienie milowe

| M | Nazwa | Na koniec działa |
|---|---|---|
| M0 | Fundament | rozwiązanie .NET, projekty, testy, CI zielone, pusta strona pod publicznym linkiem (GitHub Pages) |
| M1 | Silnik algebry i pierwsza strona | dokładne funkcje wymierne; strona „Wyrażenie”: wpisujesz transmitancję, widzisz wzór i postać uproszczoną; to samo jako pierwsze okno Windows Forms (demo, kategoria WIN) |
| M2 | Rozwiązywanie z tekstu | BlokScript → wynik metodą Masona i równań; `bloklab solve`; strona „Tekst”; wszystkie przykłady wzorcowe zgodne |
| M3 | Edytor | rysowanie schematów jak w Simulinku, ale szybciej; Rozwiąż pokazuje wynik, Masona i równania; wersja 0.1 (także jako program Windows Forms, kategoria WIN) |
| M4 | Krok po kroku | przekształcenia jak na zajęciach z rysunkiem po każdym kroku, odtwarzanie kroków, „sprawdzone 3 metodami” |
| M5 | Sprawdź mój krok | własne przekształcenia sprawdzane z diagnozą błędu, podpowiedzi, sprawdzenie odpowiedzi |
| M6 | Liczby i wykresy | wartości bloków, bieguny, stabilność, odpowiedź skokowa |
| M7 | Wydanie 1.0 | zapis, linki, eksport, galeria, offline, testy E2E, testy z ludźmi, licencja; wydanie wersji Windows Forms |
| M8 | Zdjęcie → schemat | AI rozpoznaje schemat ze zdjęcia, użytkownik poprawia |
| M9 | Wiele typów zadań, stabilność | platforma typów zadań, kryterium Routha i Hurwitza |
| M10 | Uchyb i odpowiedzi czasowe | uchyb ustalony, transformata Laplace’a krok po kroku |
| M11 | Charakterystyki częstotliwościowe | Bode, zapasy stabilności, Nyquist |
| M12 | Równania stanu, obwody, generator | równania stanu, RLC, generator zadań |
| M13 | Wygląd i start programu | ekran powitalny z ładowaniem, ekran wyboru działu, nowy wygląd, PDF z rozwiązaniami, szkielet pod dział elektryczny |
| M14 | Dział „Transformata Laplace’a” | pierwszy dział na ekranie startowym: oryginał F(s) → f(t), transformata, równania różniczkowe i ich układy, splot; zapis zadań „jak na kartce”, kroki w stylu zajęć (docs/STYL.md), sprawdzenie trzema metodami, wykres, PDF, ćwiczenia, zdjęcie → zadanie |
| M15 | Obrona projektu | każda linia programu (src, bez zamrożonej wersji webowej) ma komentarz po polsku, kod skompilowany bajt w bajt taki sam jak przed komentarzami (D29) |
| M16 | Dział „Układy elektryczne” | obwód rysowany na płótnie albo wpisany tekstem; równanie różniczkowe wejścia-wyjścia, transmitancja operatorowa, odpowiedź na wymuszenie metodą Laplace’a, napięcia na elementach, równania stanu; zadania z zestawu użytkownika rozwiązane i sprawdzone; PDF i zdjęcie (D30) |
| M17 | Dział „Układy mechaniczne” | układ mas, sprężyn i tłumików (także pręt przy małych kątach) zapisany tekstem i narysowany; równanie ruchu tokiem z zeszytu, transmitancja, odpowiedź metodą Laplace’a, siły w elementach, równania stanu; zadania z zeszytu rozwiązane i sprawdzone; PDF |

## Kategorie

| Plik | Kod | Kategoria | Kamienie | Właściciel |
|---|---|---|---|---|
| 00-SET.md | SET | Fundament | M0 | @LuKsv |
| 01-ALG.md | ALG | Silnik algebry | M1, M6, M10 | @LuKsv |
| 02-MOD.md | MOD | Model schematu | M2, M4 | @LuKsv |
| 03-STP.md | STP | Model rozwiązania krok po kroku | M2, M7 | @LuKsv |
| 04-DSL.md | DSL | BlokScript | M2, M3 | @LuKsv |
| 05-MAS.md | MAS | Graf sygnałów i wzór Masona | M2 | @LuKsv |
| 06-ROW.md | ROW | Metoda równań | M2 | @LuKsv |
| 07-CLI.md | CLI | Narzędzie konsolowe | M2, M4 | @LuKsv |
| 08-EX.md | EX | Przykłady i testy wzorcowe | M2, M4, M7 | @LuKsv |
| 09-WEB.md | WEB | Aplikacja Blazor | M0–M3, M7 | @LuKsv |
| 10-LAY.md | LAY | Układ i trasowanie | M3, M4, M7 | @LuKsv |
| 11-EDI.md | EDI | Edytor schematów | M3, M7 | @LuKsv |
| 12-SOL.md | SOL | Panel rozwiązania | M1–M7 | @LuKsv |
| 13-DEP.md | DEP | Wdrożenie i wydanie | M0, M3, M7 | @LuKsv |
| 14-RED.md | RED | Przekształcenia krok po kroku | M4, M7 | @LuKsv |
| 15-CHK.md | CHK | Sprawdź mój krok | M5 | @LuKsv |
| 16-NUM.md | NUM | Liczby i wykresy | M6 | @LuKsv |
| 17-IO.md | IO | Zapis, udostępnianie, eksport | M7 | @LuKsv |
| 18-QA.md | QA | Jakość | M7 | @LuKsv |
| 19-FOT.md | FOT | Zdjęcie → schemat (AI) | M8 | @LuKsv |
| 20-ZAD.md | ZAD | Wiele typów zadań | M9 | @LuKsv |
| 21-STB.md | STB | Stabilność | M9 | @LuKsv |
| 22-UCH.md | UCH | Uchyb ustalony | M10 | @LuKsv |
| 23-LAP.md | LAP | Laplace i odpowiedzi czasowe | M10 | @LuKsv |
| 24-BOD.md | BOD | Charakterystyki częstotliwościowe | M11 | @LuKsv |
| 25-SS.md | SS | Równania stanu | M12 | @LuKsv |
| 26-RLC.md | RLC | Obwody elektryczne | M12 | @LuKsv |
| 27-GEN.md | GEN | Generator zadań | M12 | @LuKsv |
| 28-WIN.md | WIN | Wersja Windows Forms (na zajęcia) | M1, M3–M7 | @LuKsv |
| 29-UX.md | UX | Wygląd i start programu (Forms) | M8, M13 | @LuKsv |
| 30-LDZ.md | LDZ | Dział Laplace’a: okno Forms | M14 | @LuKsv |
| 31-LWE.md | LWE | Laplace: zapis zadań (język i parser) | M14 | @LuKsv |
| 32-LAL.md | LAL | Laplace: liczby i wzory dokładne | M14 | @LuKsv |
| 33-LTR.md | LTR | Laplace: transformata prosta i odwrotna | M14 | @LuKsv |
| 34-LRR.md | LRR | Laplace: równania różniczkowe | M14 | @LuKsv |
| 35-LWZ.md | LWZ | Laplace: zadania wzorcowe, generator, jakość | M14 | @LuKsv |
| 36-NAP.md | NAP | Naprawy po audycie (błędy i niedoróbki) | M14 | @LuKsv |
| 37-KOM.md | KOM | Komentarze w kodzie do obrony projektu | M15 | @LuKsv |
| 38-ELE.md | ELE | Dział „Układy elektryczne” (Forms) | M16 | @LuKsv |
| 39-MEC.md | MEC | Dział „Układy mechaniczne” (Forms) | M17 | @LuKsv |

## Format kroku

```
- [ ] **ALG-012** NWD wielomianów jednej zmiennej — M1 — po: ALG-011
  Zrób: co dokładnie zrobić.
  Gotowe, gdy: sprawdzalne kryteria (testy, zachowanie).
  Sprawdź: (tylko interfejs) co użytkownik ma zobaczyć w przeglądarce.
```

- Pierwsza linia: status, **ID** (kod kategorii + 3 cyfry), tytuł, ` — M<numer>` (kamień milowy), opcjonalnie ` — po: ID, ID` (zależności). Separatorem jest półpauza „—” ze spacjami.
- Następne linie (wcięte dwiema spacjami) to treść kroku. Bez pustych linii w środku kroku.
- Statusy: `[ ]` do zrobienia, `[x]` zrobione, `[~]` w trakcie (tryb zespołowy, z `(@login)` na końcu tytułu), `[!]` zablokowane (z wciętą linią `Blokada: …`).
- „(decyzja)” w tytule: krok wymaga wyboru użytkownika. „(wymaga użytkownika)”: potrzebne materiały od użytkownika.

## Jak wybierany jest następny krok
1. Bierzemy kroki `[ ]`, których wszystkie zależności „po:” są `[x]`.
2. Spośród nich: najpierw kategoria KOM (komentarze do obrony, D29), potem najmniejszy kamień milowy, potem kategoria WIN (wersja Windows Forms jest jedyną rozwijaną, D16/D17), potem kolejność kategorii (numer pliku), potem kolejność w pliku.
3. Kategorie WEB, EDI, SOL, DEP i IO (wersja webowa, zamrożona w D17 i D23) nie wchodzą do kolejki; zależność od ich kroków uznajemy za spełnioną. `GO EDI` zawęża wybór do kategorii EDI (i ją odmraża). `GO EDI-014` wybiera dokładnie ten krok (jeśli zależności są zrobione).

## Zmiany planu (skrót, pełne zasady: AGENTS.md §6)
- ID nigdy nie zmieniamy i nie używamy ponownie. Nowy krok dostaje następny wolny numer w kategorii.
- Za duży krok dzielimy: nowe kroki przed nim, dopisane do jego „po:”.
- Pomysły spoza planu trafiają do `plan/INBOX.md`; do planu dopisuje je użytkownik albo agent na jego prośbę.

## Tryb zespołowy
Gdy dołączają kolejne osoby: zmień linię „Tryb pracy” na `zespół`, wpisz właścicieli kategorii w tabeli, włącz ochronę gałęzi main (krok DEP-011). Każda osoba pisze `GO <KAT>` dla swojej kategorii; agent pracuje na gałęzi `kat/ID-opis` i otwiera pull request (AGENTS.md §7).
