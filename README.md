# BlokLab

[![CI](https://github.com/LuKsv/bloklab/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/LuKsv/bloklab/actions/workflows/ci.yml)

**Rysujesz schemat blokowy jak w Simulinku, a BlokLab przekształca go krok po kroku tak, jak na zajęciach z automatyki, i liczy transmitancję dokładnie, symbolicznie.**

> Status: start budowy (grudzień 2026). Postęp: `dotnet run tools/plan.cs -- status`
>
> **Aplikacja:** [luksv.github.io/bloklab](https://luksv.github.io/bloklab/) (wersja z gałęzi `main`, aktualizuje się po każdym kroku)

## Co będzie umiał
- **Szybki edytor schematów** w przeglądarce: bloki, węzły sumacyjne i zaczepowe, sprzężenia; ikony z podpisami i skróty klawiszowe (`U`, `S`, `G`, `G`, `Y` buduje tor w pięciu klawiszach), przewody prowadzone automatycznie.
- **Rozwiązanie krok po kroku**: łączenie szeregowe, równoległe, sprzężenia zwrotne, przenoszenie węzłów; każdy krok z nazwą reguły, wzorem i rysunkiem schematu po zmianie.
- **Trzy niezależne metody**: przekształcenia, wzór Masona, równania (podstawianie, Cramer). Sprawdzają się nawzajem.
- **„Sprawdź mój krok”**: przekształcasz sam, program mówi, czy dobrze, a jeśli nie: który sygnał się zmienił i czego zabrakło.
- **Liczby**: transmitancja po podstawieniu wartości, bieguny i zera, stabilność, odpowiedź skokowa.
- **Dwie wersje**: program **Windows Forms** (projekt na zajęcia z programowania obiektowego C#, okna w projektancie Visual Studio; kategoria WIN w planie) jest jedyną rozwijaną wersją. Strona w przeglądarce jest zamrożona (D17): działa, ale nie dostaje nowych funkcji. Obie liczą tym samym silnikiem.
- Strona działa w przeglądarce, także offline, **bez serwera i bez AI**. AI tylko opcjonalnie: zdjęcie zadania → schemat do poprawienia.
- Potem kolejne typy zadań: stabilność (Routh, Hurwitz), uchyb ustalony, odpowiedzi czasowe, charakterystyki Bodego, równania stanu, obwody RLC.

### Wersja Windows Forms

Program działa tylko na Windows 64-bit. Gotowy plik `BlokLab.WinForms.exe` (jeden plik, bez instalowania .NET) jest artefaktem zadania CI; własny zbudujesz poleceniem `dotnet publish src/BlokLab.WinForms -c Release -r win-x64 -o publish`.

Przykład Ogaty (07) rozwiązany w oknie Windows Forms, w motywie jasnym i ciemnym (skala ekranu 125%):

| Jasny | Ciemny |
|---|---|
| ![Przykład 07 (Ogata) w wersji Windows Forms, motyw jasny](docs/img/winforms/07-ogata-jasny.png) | ![Przykład 07 (Ogata) w wersji Windows Forms, motyw ciemny](docs/img/winforms/07-ogata-ciemny.png) |
| ![Przykład 01 w wersji Windows Forms, motyw jasny](docs/img/winforms/01-jasny.png) | ![Przykład 01 w wersji Windows Forms, motyw ciemny](docs/img/winforms/01-ciemny.png) |

### Dział „Transformata Laplace’a”

Drugi dział programu: wpisujesz równanie różniczkowe (albo transformatę, oryginał, układ równań) w edytorze wzorów z ułamkami jak na kartce, a program rozwiązuje je metodą operatorową krok po kroku, jak na zajęciach: transformaty elementów, ułamki proste, tablica, sprawdzenie drugą metodą i wykres. Można wkleić cały zestaw zadań, zapisać go do pliku, wydrukować albo zapisać PDF z pełnymi rozwiązaniami, wczytać zadania ze zdjęcia kartki i przełączać szczegółowość kroków. Opis okna: [docs/UX.md §12](docs/UX.md), klasy: [docs/OOP.md §11](docs/OOP.md).

Zadanie 6 z zestawu (drgania tłumione) rozwiązane w oknie działu:

| Jasny | Ciemny |
|---|---|
| ![Dział Laplace’a, zadanie 6, motyw jasny](docs/img/winforms/laplace-zadanie6-jasny.png) | ![Dział Laplace’a, zadanie 6, motyw ciemny](docs/img/winforms/laplace-zadanie6-ciemny.png) |

## Jak budujemy: wpisujesz GO
Projekt powstaje krok po kroku z agentem AI w VS Code (GitHub Copilot w trybie Agent, Codex albo Claude Code).

1. Zainstaluj .NET 10 SDK i Git (szczegóły: [docs/DEV.md](docs/DEV.md)).
2. Sklonuj repozytorium i otwórz folder w VS Code.
3. Otwórz czat agenta i wpisz **GO**.
4. Agent bierze następny krok z planu, pisze kod i testy, sprawdza build, zaznacza krok jako zrobiony, robi commit i pisze, co dalej.

| Polecenie | Co robi |
|---|---|
| `GO` | następny krok planu |
| `GO 3` | trzy kroki po kolei |
| `GO EDI` | następny krok z jednej kategorii (tu: edytor) |
| `STATUS` | postęp planu |
| `PLAN` | pięć najbliższych kroków |
| `SPRAWDŹ` | build i testy bez zmian w kodzie |
| `NAPRAW` | naprawa czerwonego buildu albo testów |
| `POMYSŁ: …` | zapisuje pomysł na później w `plan/INBOX.md` |

Instrukcja dla agentów: [AGENTS.md](AGENTS.md). Plan: [plan/](plan/README.md): 332 kroki w 29 kategoriach i 13 kamieniach milowych.

## Kamienie milowe

| M | Co działa na końcu |
|---|---|
| M0 | projekt, testy, CI, pusta strona pod publicznym linkiem |
| M1 | dokładna algebra; strona „Wyrażenie”: wpisujesz transmitancję, widzisz wzór |
| M2 | schemat zapisany tekstem → wynik metodą Masona i równań (strona „Tekst”, narzędzie `bloklab`) |
| M3 | edytor jak w Simulinku, ale szybszy; wersja 0.1 |
| M4 | przekształcenia krok po kroku z rysunkami |
| M5 | sprawdzanie własnych kroków, podpowiedzi |
| M6 | wartości liczbowe, bieguny, odpowiedź skokowa |
| M7 | wersja 1.0: zapis, linki, eksport, galeria przykładów, offline |
| M8 | zdjęcie zadania → schemat (AI) |
| M9–M12 | stabilność, uchyb, Laplace, Bode, równania stanu, RLC, generator zadań |

## Struktura repozytorium

```
AGENTS.md                instrukcja dla agentów AI (protokół GO, zasady)
CLAUDE.md                wejście dla Claude Code (wczytuje AGENTS.md)
.github/                 instrukcje Copilota, polecenie /go, CI, szablony
docs/                    specyfikacja, interfejs, matematyka, architektura, BlokScript, testy
plan/                    kroki do zrobienia (00-SET.md … 27-GEN.md) i skrzynka pomysłów
examples/                zadania wzorcowe w BlokScript z wynikami policzonymi niezależnie
tools/plan.cs            narzędzie planu (dotnet run tools/plan.cs -- next)
src/                     kod (powstaje od kroku SET-002): Algebra, Engine, Web, Cli
tests/                   testy (od kroku SET-004)
```

## Uruchamianie (gdy kod już powstanie)

```
dotnet build
dotnet test
dotnet watch --project src/BlokLab.Web                         # aplikacja w przeglądarce
dotnet run --project src/BlokLab.Cli -- solve examples/07-ogata-zazebione.blok
```

## Komentarze w kodzie

Każda linia kodu w `src/` (Algebra, Editing, Engine, WinForms, Cli; bez zamrożonej wersji webowej) ma komentarz po polsku, który mówi, co ta linia robi (decyzja D29). Komentarze są w kodzie na GitHubie, więc widać je od razu po otwarciu pliku.

```
dotnet run tools/comments.cs -- check src/BlokLab.Algebra src/BlokLab.Editing src/BlokLab.Engine src/BlokLab.WinForms src/BlokLab.Cli   # linie bez komentarza
dotnet run tools/comments.cs -- same src/BlokLab.Engine   # czy komentarze nie zmieniły kodu (biblioteka taka sama jak w HEAD)
```

## Dokumentacja
- [docs/SPEC.md](docs/SPEC.md): co budujemy i dlaczego
- [docs/UX.md](docs/UX.md): ekran, interakcje, skróty
- [docs/MATH.md](docs/MATH.md): reguły przekształceń, wzór Masona, postać wyniku
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): projekty i kluczowe typy
- [docs/DSL.md](docs/DSL.md): BlokScript, tekstowy zapis schematu
- [docs/TESTING.md](docs/TESTING.md), [docs/GLOSSARY.md](docs/GLOSSARY.md), [docs/DECISIONS.md](docs/DECISIONS.md), [docs/DEV.md](docs/DEV.md)

## Praca w kilka osób
Plan jest podzielony na kategorie (edytor, algebra, przekształcenia, wykresy…). Każda osoba bierze swoje kategorie i pisze `GO <KATEGORIA>`; agent pracuje na osobnej gałęzi i otwiera pull request. Jak to włączyć: [plan/README.md](plan/README.md) („Tryb zespołowy”).

## Licencja
Do ustalenia przed wersją 1.0 (krok DEP-007). Do tego czasu wszystkie prawa zastrzeżone.

Programowanie obiektowe w tym projekcie: [docs/OOP.md](docs/OOP.md).
