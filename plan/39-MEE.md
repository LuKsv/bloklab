# MEE — Układy mechaniczne: edytor i dział w Forms

Cel: układ mechaniczny rysuje się jak na kartce (bloki mas, sprężyny, tłumiki, ostoje, strzałki sił), a rozwiązanie ma rysunki ciał uwolnionych z siłami przy każdym kroku. Te same zasady co w edytorach schematów: podpisane ikony, skróty, połączenia prowadzone same, nic nie nachodzi na siebie.
Kod: `BlokLab.Editing` i `BlokLab.WinForms`. Dokumenty: docs/MECHANICS.md, docs/UX.md, docs/STYL.md.

- [ ] **MEE-001** Symbole mechaniczne — M16 — po: MEM-003
  Zrób: masa (prostokąt z nazwą), sprężyna (zygzak rozciągany do długości), tłumik (tłok w cylindrze), ostoja (kreskowanie), strzałka siły i przemieszczenia, wał i bezwładnik, przekładnia (dwa koła), w poziomie i pionie, we wszystkich motywach i w PDF.
  Gotowe, gdy: testy wymiarów i migawki zatwierdzone przez użytkownika.

- [ ] **MEE-002** Okno działu `MechanicalForm` — M16 — po: MEE-001, LDZ-002
  Zrób: okno na `SectionShell` (projektant): paleta, płótno, panel rozwiązania; karta „Układy mechaniczne” otwiera okno.
  Gotowe, gdy: testy (otwieranie, nazwy dostępności). Sprawdź: pusty dział.

- [ ] **MEE-003** Stan edytora i płótno — M16 — po: MEE-002
  Zrób: `MechanicalEditorState` (Editing) i `MechanicalCanvas` (Forms): wstawianie, przesuwanie, łączenie sprężyny/tłumika między zaczepami ciał lub ostoją, obrót, usuwanie, cofnij/ponów, powiększanie; elementy sprężyste rozciągają się między zaczepami.
  Gotowe, gdy: testy operacji i trafiania w zaczepy. Sprawdź: dwie masy z trzema sprężynami.

- [ ] **MEE-004** Etykiety, wartości, przemieszczenia — M16 — po: MEE-003, MEM-005
  Zrób: nazwy i wartości z jednostkami (k₁ = 50 N/m), strzałki przemieszczeń x₁, x₂ z dodatnim zwrotem (zmiana kliknięciem), warunki początkowe w panelu właściwości, siła zewnętrzna w zapisie z LWE.
  Gotowe, gdy: testy (zmiana zwrotu zmienia znaki równań).

- [ ] **MEE-005** Widok tekstowy i układ automatyczny — M16 — po: MEE-004
  Zrób: zapis `.mech` zsynchronizowany z rysunkiem (Ctrl+E), `MechanicalLayout`: ostoja z lewej lub u góry, ciała w rzędzie, elementy równoległe nad sobą bez nachodzenia.
  Gotowe, gdy: testy synchronizacji i braku nachodzenia dla wzorców MEM-018.

- [ ] **MEE-006** Szybkie rysowanie — M16 — po: MEE-003
  Zrób: skróty M (masa), K (sprężyna), B (tłumik), F (siła), O (ostoja), J (bezwładnik), P (przekładnia); paleta z podpisanymi ikonami; „wstaw sprężynę między zaznaczone”.
  Gotowe, gdy: testy skrótów.

- [ ] **MEE-007** Rysunki ciał uwolnionych w krokach — M16 — po: MEE-005, MEM-016
  Zrób: przy kroku „Uwolnienie ciał” rysunek każdego ciała osobno ze strzałkami sił i ich wzorami (k₂(x₁ − x₂), b·ẋ₁), strzałki nie nachodzą na siebie ani na podpisy; rozwiązanie w panelu jak w innych działach.
  Gotowe, gdy: testy (liczba i zwroty strzałek dla wzorców). Sprawdź: układ dwóch mas.

- [ ] **MEE-008** Wykres i animacja ruchu — M16 — po: MEE-007
  Zrób: wykres x(t) wszystkich ciał; opcjonalna animacja ruchu na płótnie (zgodna z `AnimationPolicy`, wyłączana, z suwakiem czasu).
  Gotowe, gdy: testy (wykres, animacja nie startuje przy wyłączonych efektach).

- [ ] **MEE-009** Przykłady, zapis, PDF — M16 — po: MEE-007, MEM-018, LDZ-018
  Zrób: Plik → Przykłady, Nowy/Otwórz/Zapisz `.mech` z położeniem, PDF z rysunkami i krokami, kopiowanie i druk.
  Gotowe, gdy: testy round-trip i PDF.

- [ ] **MEE-010** Ćwiczenia i sprawdzanie — M16 — po: MEE-007, MEM-017
  Zrób: generator układów, sprawdzanie równań ruchu wpisanych przez studenta (równoważność układu równań), diagnoza z MEM-017, podpowiedzi.
  Gotowe, gdy: testy (równoważne równania uznane, błędy rozpoznane).

- [ ] **MEE-011** Zdjęcie układu → model (AI) — M16 — po: MEE-005, WIN-046
  Zrób: polecenie z przykładami `.mech`, wynik przez `MechanicalLayout`, niepewne elementy wyróżnione; atrapa AI w testach.
  Gotowe, gdy: test na atrapie. Sprawdź: zdjęcie zadania z układem mechanicznym.

- [ ] **MEE-012** Wygląd, dostępność, migawki, dokumentacja — M16 — po: MEE-009
  Zrób: motywy, wysoki kontrast, DPI, klawiatura, czytnik ekranu (opis układu słowami); migawki; docs/UX.md §14, docs/OOP.md, docs/GLOSSARY.md.
  Gotowe, gdy: testy i wzorce migawek zatwierdzone przez użytkownika.

- [ ] **MEE-013** Przegląd działu z użytkownikiem (wymaga użytkownika) — M16 — po: MEE-009, MEE-010
  Zrób: użytkownik rozwiązuje swoje zadania z mechaniki (z rozwiązaniami odręcznymi do uzupełnienia docs/STYL.md); uwagi do plan/INBOX.md i nowe kroki.
  Gotowe, gdy: uwagi zapisane w plan/INBOX.md.
