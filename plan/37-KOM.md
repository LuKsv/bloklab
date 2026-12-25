# KOM — Komentarze w kodzie do obrony projektu

Cel: na obronie trzeba wyjaśnić każdą linię kodu, a prowadzący zgodził się na komentarze w kodzie (D29). Każda linia programu w `src/` (bez zamrożonej wersji webowej) dostaje komentarz `//` po polsku: co robi i po co. Wszystko trafia na GitHuba, więc komentarze widać od razu po otwarciu kodu.
Zasady każdego kroku: **kod się nie zmienia**, dopisujemy tylko komentarze. Komentarz w linii nad kodem; instrukcja na kilka linii ma jeden komentarz nad sobą; nawiasy klamrowe, puste linie i same `}` komentarza nie potrzebują; grupa `using` ma jeden komentarz. Komentarz wyjaśnia sens (np. „sprawdzamy, czy mianownik nie jest zerem, bo wtedy ułamek nie istnieje”), a nie powtarza kodu słowami. Słowa zgodne z docs/GLOSSARY.md. Komentarze XML `///` zostają.
Każdy krok: `dotnet run tools/comments.cs -- check <ścieżki kroku>` bez braków, `dotnet run tools/comments.cs -- same <projekt>` potwierdza bajt w bajt taką samą bibliotekę jak w HEAD, `dotnet build` (0 ostrzeżeń), `dotnet test`, `dotnet format --verify-no-changes`, commit, push.

- [x] **KOM-001** Narzędzie do sprawdzania komentarzy — M15
  Zrób: `tools/comments.cs` (aplikacja jednoplikowa jak `tools/plan.cs`). Polecenie `check <ścieżki…>` wypisuje linie kodu bez komentarza według zasad z nagłówka tego pliku (plik:linia, na końcu liczba braków; kod wyjścia 1, gdy są braki; `*.Designer.cs` sprawdzane łagodniej: komentarz na grupę). Polecenie `same <projekt>` buduje projekt z bieżących plików i z wersji HEAD (git worktree w katalogu tymczasowym) z `DebugType=none` i porównuje skróty bibliotek; różnica = błąd. Opis w docs/DEV.md.
  Gotowe, gdy: `check` na pliku bez komentarzy zgłasza każdą linię kodu, a na przykładzie z komentarzami nic; `same` dla niezmienionego projektu mówi „takie same”, a po zmianie jednej liczby w kodzie „różne”; oba polecenia działają w PowerShell.

- [x] **KOM-002** Komentarze: Algebra: liczby, wielomiany, funkcje wymierne — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Algebra/*.cs (bez podfolderów). Około 1290 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Algebra mówi „takie same”; build i testy zielone.

- [x] **KOM-003** Komentarze: Algebra: wyświetlanie wzorów — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Algebra/Display/. Około 1020 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Algebra mówi „takie same”; build i testy zielone.

- [x] **KOM-004** Komentarze: Algebra: liczby przybliżone i czytanie tekstu — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Algebra/Numeric/, src/BlokLab.Algebra/Parsing/. Około 880 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Algebra mówi „takie same”; build i testy zielone.

- [x] **KOM-005** Komentarze: Editing: edycja schematu i historia zmian — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Editing/*.cs (bez podfolderów). Około 1540 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Editing mówi „takie same”; build i testy zielone.

- [x] **KOM-006** Komentarze: Editing: edytor wzorów — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Editing/Equations/. Około 720 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Editing mówi „takie same”; build i testy zielone.

- [x] **KOM-007** Komentarze: WinForms: start programu, okna główne, Ui.cs — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/*.cs (bez podfolderów i bez *.Designer.cs). Około 1770 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-008** Komentarze: WinForms: płótno schematu — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Canvas/. Około 1130 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-009** Komentarze: WinForms: własne kontrolki — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Controls/ (bez *.Designer.cs). Około 1170 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-010** Komentarze: WinForms: rysowanie wzorów — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Formulas/. Około 1430 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-011** Komentarze: WinForms: panel rozwiązania — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Solving/ (bez *.Designer.cs). Około 1140 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-012** Komentarze: WinForms: okno Laplace’a i strony — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Laplace/, src/BlokLab.WinForms/Pages/ (bez *.Designer.cs). Około 1140 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-013** Komentarze: WinForms: zdjęcie i wykresy — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Photo/, src/BlokLab.WinForms/Plots/ (bez *.Designer.cs). Około 1100 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-014** Komentarze: WinForms: motywy, ekran startowy, powiadomienia — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Theming/, Start/, Toasts/ (bez *.Designer.cs). Około 980 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-015** Komentarze: WinForms: konta, animacje, pomoc, ikony i pliki — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Accounts/, Animation/, Checking/, Diagnostics/, Examples/, Export/, Files/, Help/, Icons/ (bez *.Designer.cs). Około 1320 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-016** Komentarze: WinForms: wydruk, skrypty, ustawienia — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.WinForms/Printing/, Scripting/, Settings/ (bez *.Designer.cs). Około 590 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-017** Komentarze: WinForms: pliki projektanta, część 1 — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: pierwsza połowa plików src/BlokLab.WinForms/**/*.Designer.cs w kolejności ścieżek (jeden komentarz na kontrolkę albo grupę ustawień, D29). Około 2300 linii projektanta linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-018** Komentarze: WinForms: pliki projektanta, część 2 — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: druga połowa plików src/BlokLab.WinForms/**/*.Designer.cs. Około 2300 linii projektanta linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.WinForms mówi „takie same”; build i testy zielone.

- [x] **KOM-019** Komentarze: Engine: model schematu — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Diagrams/*.cs (bez podfolderów). Około 1070 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-020** Komentarze: Engine: układ i prowadzenie przewodów — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Diagrams/Layout/. Około 1340 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-021** Komentarze: Engine: reguły przekształceń — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Diagrams/Reduction/. Około 1370 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-022** Komentarze: Engine: BlokScript, generator i sprawdzanie kroków — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Diagrams/Script/, Generator/, Checking/. Około 1160 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-023** Komentarze: Engine: graf sygnałów (Mason) i metoda równań — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Diagrams/SignalFlow/, src/BlokLab.Engine/Diagrams/Equations/. Około 1190 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-024** Komentarze: Engine: równania różniczkowe Laplace’a, część 1 — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: pierwsza połowa plików src/BlokLab.Engine/Laplace/Equations/ w kolejności nazw. Około 1150 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-025** Komentarze: Engine: równania różniczkowe Laplace’a, część 2 — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: druga połowa plików src/BlokLab.Engine/Laplace/Equations/. Około 1150 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-026** Komentarze: Engine: zapis zadań Laplace’a — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Laplace/Notation/. Około 1070 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-027** Komentarze: Engine: funkcje czasu — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Laplace/Time/. Około 1040 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-028** Komentarze: Engine: transformata odwrotna i residua — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Laplace/*.cs (bez podfolderów), Laplace/Inverse/, Laplace/Residues/. Około 1080 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-029** Komentarze: Engine: obliczenia numeryczne — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Numeric/. Około 1060 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-030** Komentarze: Engine: PDF bez bibliotek — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Pdf/. Około 1180 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-031** Komentarze: Engine: rozwiązania, typy zadań, zdjęcie, uchyb — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Solutions/, Tasks/, Photo/, SteadyState/. Około 910 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [x] **KOM-032** Komentarze: Engine: obwody, kryteria stabilności, częstotliwość — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/Circuits/, Criteria/, Frequency/. Około 1200 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine mówi „takie same”; build i testy zielone.

- [ ] **KOM-033** Komentarze: Engine: równania stanu i narzędzie konsolowe — M15 — po: KOM-001
  Zrób: komentarze po polsku (D29) w: src/BlokLab.Engine/StateSpace/, src/BlokLab.Cli/. Około 750 linii kodu.
  Gotowe, gdy: `comments.cs check` dla tych ścieżek nie ma braków; `comments.cs same` dla BlokLab.Engine i BlokLab.Cli mówi „takie same”; build i testy zielone.

- [ ] **KOM-034** Całość: sprawdzenie i opis w dokumentach — M15 — po: KOM-002, KOM-003, KOM-004, KOM-005, KOM-006, KOM-007, KOM-008, KOM-009, KOM-010, KOM-011, KOM-012, KOM-013, KOM-014, KOM-015, KOM-016, KOM-017, KOM-018, KOM-019, KOM-020, KOM-021, KOM-022, KOM-023, KOM-024, KOM-025, KOM-026, KOM-027, KOM-028, KOM-029, KOM-030, KOM-031, KOM-032, KOM-033
  Zrób: `comments.cs check src/BlokLab.Algebra src/BlokLab.Editing src/BlokLab.Engine src/BlokLab.WinForms src/BlokLab.Cli` dla całego programu; uzupełnij braki (także w plikach dodanych w międzyczasie). Dopisz w README.md i docs/OOP.md krótką informację, że kod ma komentarze po polsku przy każdej linii (D29), i jak je sprawdzić.
  Gotowe, gdy: `check` dla całego `src/` (bez Web) nie ma braków; README i docs/OOP.md wspominają komentarze; build i testy zielone; wszystko wypchnięte na GitHuba.
