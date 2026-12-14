# AGENTS.md: instrukcja dla agentów AI

Ten plik czytają agenci AI (Codex, GitHub Copilot, Claude Code i inni). Ludzie: zacznijcie od README.md.
Rozmawiaj z użytkownikiem **po polsku**, krótko i konkretnie.

## 1. Co budujemy

**BlokLab**: aplikacja webowa w C# (.NET 10, Blazor WebAssembly, bez serwera). Student szybko rysuje schemat blokowy (jak w Simulinku), a program rozwiązuje go krok po kroku, dokładnie (symbolicznie): przekształcenia schematu z rysunkami, wzór Masona, równania. Rdzeń działa bez AI. Później: zdjęcie zadania → schemat (AI) i kolejne typy zadań z automatyki.

**Jedyna rozwijana wersja (D17, zastępuje D16):** to projekt na zajęcia z programowania obiektowego w C#, więc **wszystko ma być w programie Windows Forms** (`src/BlokLab.WinForms`), otwieranym i edytowanym w **Visual Studio** z projektantem formularzy. Wersja webowa (Blazor) jest **zamrożona**: zostaje w repozytorium, jej testy mają przechodzić, ale nie dodajemy do niej funkcji, a kategorie WEB, EDI, SOL i DEP nie trafiają do kolejki GO (wchodzą tylko na wyraźne polecenie, np. `GO EDI`). Każda nowa funkcja z interfejsem powstaje w Forms; jeśli krok planu opisuje stronę, zrób jego odpowiednik w Forms (dopisz krok WIN, §6), a stronę zostaw. Okna Forms powstają w projektancie (`*.Designer.cs`), a kod ma pokazywać programowanie obiektowe (klasy, dziedziczenie, interfejsy, polimorfizm, enkapsulacja).

Priorytety (gdy coś jest niejasne, wybieraj zgodnie z nimi):
1. **Poprawność matematyczna**: każdy wynik sprawdzony drugą metodą, każdy krok przekształceń sprawdzany automatycznie.
2. **Szybkie i przejrzyste rysowanie**: podpisane ikony, skróty klawiszowe, przewody prowadzone same.
   **Zasada nadrzędna rysunku (D20): żaden przewód nie leży na innym przewodzie i nie biegnie przez element, na każdym rysunku, a zwłaszcza w krokach przekształceń.** Przewody mają się też nie krzyżować (D22); jeśli się nie da, przecinają się najwyżej pod kątem prostym. Wskazuje to test `StepWireOverlapTests`; nowa reguła albo układ, który łamie zasadę, jest błędem programu.
3. **Kroki jak na zajęciach**: nazwa reguły, wzór ogólny → podstawienie → wynik, rysunek po każdym kroku.

| Dokument | Co zawiera |
|---|---|
| `docs/SPEC.md` | wizja, wymagania funkcjonalne F1–F28, wymagania niefunkcjonalne |
| `docs/UX.md` | ekran, interakcje, skróty, wygląd, komunikaty (źródło prawdy dla interfejsu) |
| `docs/MATH.md` | reguły przekształceń, Mason, równania, postać wyniku, strategia kroków (źródło prawdy dla matematyki) |
| `docs/ARCHITECTURE.md` | projekty, przestrzenie nazw, kluczowe typy, przepływ danych |
| `docs/DSL.md` | BlokScript, czyli tekstowy zapis schematu (`.blok`) |
| `docs/TESTING.md` | rodzaje testów, zasady, przykłady wzorcowe |
| `docs/GLOSSARY.md` | słownik PL ↔ EN ↔ nazwy w kodzie |
| `docs/DECISIONS.md` | podjęte decyzje projektowe |
| `docs/OOP.md` | gdzie w kodzie jest programowanie obiektowe (dziedziczenie, interfejsy, zdarzenia, projektant) |
| `docs/DEV.md` | środowisko programisty |
| `plan/README.md` | kamienie milowe, kategorie, format kroku |
| `plan/NN-KAT.md` | kroki do zrobienia |

## 2. Polecenia użytkownika

Rozpoznawaj je bez względu na wielkość liter i polskie znaki.

| Polecenie | Co robisz |
|---|---|
| `GO` (także „go”, „dalej”, „next”) | następny krok planu, protokół z §3 |
| `GO 3` | trzy kolejne kroki, każdy z osobnym commitem; przerwij przy pierwszym problemie |
| `GO EDI` | następny krok z kategorii EDI |
| `GO EDI-014` | dokładnie ten krok (jeśli zależności są zrobione) |
| `STATUS` | `dotnet run tools/plan.cs -- status` i krótkie podsumowanie |
| `PLAN` | `dotnet run tools/plan.cs -- next --n 5`: pięć najbliższych kroków |
| `SPRAWDŹ` | `dotnet build`, `dotnet test`, `plan.cs check`; raport bez zmian w kodzie |
| `NAPRAW` | napraw czerwony build albo testy; nie zaczynaj nowych kroków |
| `POMYSŁ: …` | dopisz pomysł z datą do `plan/INBOX.md` (nie implementuj go), commit |
| `PUSH` | `git push` bieżącej gałęzi |

Każdą inną prośbę wykonuj normalnie, zgodnie z zasadami z §4–§8.

## 3. Protokół GO

0. **Stan wyjściowy.** `git status`: jeśli są niezacommitowane zmiany, których nie zrobiłeś w tej rozmowie, zapytaj użytkownika, co z nimi zrobić (nie nadpisuj ich). Jeśli build lub testy są czerwone (od kroku SET-004), najpierw `NAPRAW`.
1. **Wybierz krok**: `dotnet run tools/plan.cs -- next` (albo `-- next EDI`, `-- next EDI-014`). Narzędzie wypisze ID, plik, linię i pełną treść kroku. Jeśli narzędzie nie działa, wybierz ręcznie według plan/README.md („Jak wybierany jest następny krok”).
2. **Przeczytaj** krok, dokumenty, które wskazuje kategoria i krok, oraz istniejący kod, którego dotyczy.
3. **Napisz jedno zdanie**: „Robię ALG-012: NWD wielomianów jednej zmiennej.”
4. **Zrób krok: cały i nic więcej.** Kod + testy (logika zawsze z testami). Nie rób „przy okazji” innych kroków; jeśli coś zauważysz, zapisz to (§6).
5. **Sprawdź**: `dotnet build` (0 ostrzeżeń, bo ostrzeżenia są błędami) i `dotnet test`. Wszystko zielone. Dla kroków z interfejsem uruchom aplikację, jeśli możesz, i opisz użytkownikowi, co ma sprawdzić (linia „Sprawdź:”).
6. **Kryteria**: spełnij każdy punkt „Gotowe, gdy”. Jeśli się nie da, zastosuj §6 (blokada).
7. **Oznacz krok**: zmień `- [ ]` na `- [x]` w pliku planu. Nic innego w planie nie zmieniaj (wyjątki w §6).
8. **Commit**: `git add -A`, potem `git commit -m "ALG-012: NWD wielomianów jednej zmiennej"` (jeden krok = jeden commit; komunikat: ID i tytuł kroku). Potem `git push`, jeśli gałąź ma ustawione zdalne repozytorium; gdy push się nie uda, powiedz o tym i nie próbuj obejść.
9. **Odpowiedz krótko** według szablonu i **zatrzymaj się**. Następny krok dopiero po kolejnym GO.

Szablon odpowiedzi:
```
✅ ALG-012 NWD wielomianów jednej zmiennej: zrobione
• Co: (1–3 punkty)
• Testy: 12 nowych, wszystkie zielone (razem 148)
• Sprawdź sam: (tylko gdy krok ma linię „Sprawdź:”)
• Następny: ALG-013 NWD wielomianów wielu zmiennych (napisz GO)
```

## 4. Zasady techniczne

- **.NET 10, C# (najnowsza wersja języka)**, `Nullable` włączone, ostrzeżenia = błędy. Polecenia muszą działać na Windows (PowerShell) i Linux/macOS: używaj `dotnet` i `git`, bez składni tylko dla bash.
- **Projekty i kierunek zależności**: `Algebra` ← `Engine` ← `Editing` ← `Web` / `WinForms`, oraz `Engine` ← `Cli` (docs/ARCHITECTURE.md §1; `Editing` i `WinForms` powstają w krokach WIN). `Algebra` nie zależy od niczego, `Engine` tylko od `Algebra`. Zero kodu interfejsu w `Engine` i `Editing`; kod Windows Forms tylko w `BlokLab.WinForms`.
- **Matematyka dokładna**: w części symbolicznej (Algebra, Engine poza `Numeric`) nie ma `double` ani `float`. Ułamki na `BigInteger`.
- **Niezmienność**: model (Diagram, elementy, wyniki) to rekordy i kolekcje niezmienne; każda zmiana zwraca nowy obiekt.
- **Determinizm**: nigdy nie wypisuj wyników w kolejności `Dictionary`/`HashSet`; sortuj po stabilnym kluczu. Losowość tylko z jawnym ziarnem.
- **Pakiety NuGet**: dozwolone tylko `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `bunit`, `Microsoft.Playwright` (od QA-003) i pakiety Microsoftu dla ASP.NET Core/Blazor. Każdy inny pakiet: zapytaj użytkownika. Zakazane (licencje): AutoMapper, MediatR, FluentAssertions ≥ 8, Moq, MassTransit ≥ 9.
- **Blazor WebAssembly**: kod zgodny z przycinaniem (trimming); JSON przez generator źródeł `System.Text.Json`; JavaScript tylko w `wwwroot/js/interop.js`, wywoływany wyłącznie przez `BrowserApi`; bez bibliotek JS (wzory to MathML z C#, rysunki i wykresy to SVG).
- **Windows Forms**: każde okno to klasa częściowa z plikiem `*.Designer.cs` (`InitializeComponent` jak z projektanta Visual Studio, kontrolki jako pola, napisy z `Ui.cs`); logika w osobnym pliku `.cs`. Własne kontrolki (np. płótno) rysowane w `OnPaint`. Właściwości publiczne, których projektant nie ma zapisywać, mają `[DesignerSerializationVisibility(Hidden)]`.
- **Język**: napisy interfejsu po polsku, tylko w `src/BlokLab.Web/Ui.cs` (Blazor) i `src/BlokLab.WinForms/Ui.cs` (Windows Forms); identyfikatory, komentarze i nazwy testów po angielsku; nazwy zgodne z docs/GLOSSARY.md; dokumenty po polsku.
- **Komunikaty dla użytkownika**: po polsku, co jest nie tak i jak to poprawić (docs/UX.md §7). Nigdy „null”, „exception”, „parse error”.
- **Pliki**: jeden publiczny typ na plik, nazwa pliku = nazwa typu, foldery = przestrzenie nazw. Przestrzenie nazw w zakresie pliku.
- **Publiczne API** w Algebra i Engine ma krótkie komentarze XML.
- **Wydajność**: typowe zadanie (do 30 elementów) < 1 s w przeglądarce; algorytmy wykładnicze z limitami.

## 5. Testy

- xUnit v3. Każdy krok z logiką ma testy w tym samym commicie.
- **Linii `oczekiwane` w `examples/*.blok` i plików `Approved/` nie wolno zmieniać, żeby test przeszedł.** Jeśli uważasz, że wzorzec jest błędny: zatrzymaj się, pokaż użytkownikowi dowód (dwie niezależne metody) i czekaj na decyzję.
- Nie wyłączaj i nie pomijaj testów (`Skip`) bez zgody użytkownika.
- Testy losowe ze stałym ziarnem; przy błędzie wypisują ziarno i najmniejszy przypadek.
- Funkcje wymierne porównuj przez równoważność, nie przez napisy (wyjątek: testy formatowania).
- Szczegóły: docs/TESTING.md.

## 6. Zmiany w planie

- **Blokada**: gdy kroku nie da się zrobić (brak informacji, potrzebne coś od użytkownika, błąd w dokumentacji), zmień `[ ]` na `[!]`, dopisz wciętą linię `Blokada: powód i czego potrzeba`, commit `plan: blokada ID`, powiedz użytkownikowi i zatrzymaj się. Następne GO pominie ten krok.
- **(decyzja)** w tytule: przedstaw 2–4 opcje z rekomendacją i czekaj na wybór. Decyzję zapisz w docs/DECISIONS.md.
- **(wymaga użytkownika)**: poproś o materiały; bez nich oznacz `[!]`.
- **Za duży krok**: podziel go na kroki z nowymi ID (następne wolne numery w kategorii), wstaw je przed nim i dopisz do jego „po:”. Commit `plan: podział ID`, potem zrób pierwszy z nowych kroków.
- **Brakująca praca**: dopisz nowy krok na końcu kategorii (następny wolny numer, właściwy kamień milowy i zależności) i powiedz o tym użytkownikowi. Nie rób go w tym samym GO.
- **Kroki rozpisane wstępnie** (kategorie od M9): przed pierwszym krokiem takiej kategorii możesz doprecyzować jej kroki (więcej szczegółów, podział) za zgodą użytkownika.
- ID nigdy nie zmieniaj, nie usuwaj kroków, nie numeruj od nowa. Po każdej zmianie planu: `dotnet run tools/plan.cs -- check`.
- **Błąd w dokumentacji** (np. docs/MATH.md): nie poprawiaj go sam. Opisz problem z dowodem i czekaj na decyzję użytkownika.

## 7. Tryb pracy i gałęzie

Tryb jest zapisany na górze `plan/README.md` („Tryb pracy: solo” albo „zespół”).

- **solo** (domyślnie): pracujesz na bieżącej gałęzi (zwykle `main`), commit po każdym kroku, `git push` jak w §3.
- **zespół**: każda osoba ma swoje kategorie (tabela w plan/README.md) i pisze `GO <KAT>`. Dla każdego kroku: `git switch main`, `git pull`, `git switch -c <kat>/<ID>-<krotki-opis>` (małe litery, np. `edi/edi-014-sumator`), krok jak w §3, `git push -u origin <gałąź>`, pull request z tytułem „ID: tytuł” (`gh pr create`, jeśli jest `gh`, inaczej podaj link). Krok oznaczasz `[x]` w tym samym PR. Jeśli zwykłe `GO` wybierze krok z cudzej kategorii, zapytaj, zanim zaczniesz.

## 8. Bezpieczeństwo i porządek

- Nigdy nie commituj sekretów (kluczy API, haseł, tokenów). Klucze do AI (kamień M8) są tylko w przeglądarce użytkownika.
- Bez zgody użytkownika nie używaj destrukcyjnych poleceń git (`reset --hard`, `push --force`, `clean -fdx`, przepisywanie historii) i nie usuwaj plików spoza zakresu kroku.
- Nie zmieniaj `AGENTS.md`, `CLAUDE.md`, `.github/copilot-instructions.md` ani reguł w `docs/MATH.md`, chyba że krok lub użytkownik tego wymaga.
- Nie dodawaj telemetrii ani wysyłania danych użytkownika bez decyzji użytkownika.
- Gdy `dotnet restore` nie ma dostępu do sieci (piaskownica agenta), poproś użytkownika o zgodę na dostęp do sieci albo o uruchomienie polecenia.

## 9. Definicja ukończenia kroku

Krok jest zrobiony, gdy: spełnione są wszystkie punkty „Gotowe, gdy”, `dotnet build` ma 0 ostrzeżeń, `dotnet test` jest zielony, krok jest oznaczony `[x]`, jest commit „ID: tytuł”, a użytkownik dostał krótki raport z następnym krokiem.

## 10. Gdy nie wiesz

Szukaj odpowiedzi kolejno w: treści kroku → dokumentach z §1 → istniejącym kodzie → najprostszym rozwiązaniu zgodnym z zasadami. Pytaj użytkownika krótko i tylko wtedy, gdy wybór jest istotny (wpływa na matematykę, interfejs albo plan).
