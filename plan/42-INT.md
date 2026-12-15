# INT — Połączenie działów i wydanie

Cel: działy współpracują: transmitancja z obwodu albo z układu mechanicznego trafia do schematu blokowego, a G(s) ze schematu blokowego do działu Laplace’a i charakterystyk. Wspólne PDF-y, wyszukiwanie przykładów i jedno wydanie programu ze wszystkimi działami.
Dokumenty: docs/ARCHITECTURE.md, docs/UX.md.

- [ ] **INT-001** Wspólny wynik do przekazania między działami — M17 — po: LRR-018, ELM-019
  Zrób: `SectionResult` (transmitancja z nazwami wejścia i wyjścia, funkcja czasu, opis źródła), menu „Wyślij do…” w każdym dziale z listą działów, które przyjmują dany rodzaj wyniku (interfejs `IAcceptsResult`, polimorfizm).
  Gotowe, gdy: testy (każdy dział deklaruje, co przyjmuje; przekazanie otwiera właściwe okno z danymi).

- [ ] **INT-002** Obwód lub układ mechaniczny → blok w schemacie blokowym — M17 — po: INT-001, MEM-009
  Zrób: transmitancja trafia do schematu blokowego jako nowy blok z nazwą (np. „Obwód RC”) i wartością G(s); schemat da się dalej rozbudować (sprzężenie, regulator).
  Gotowe, gdy: testy (blok z właściwą G(s), rozwiązanie schematu poprawne).

- [ ] **INT-003** Schemat blokowy → Laplace i charakterystyki — M17 — po: INT-001, CZA-002, CZE-002
  Zrób: wynik schematu blokowego (G_z(s)) wysyłany do działu Laplace’a (zadanie „odpowiedź na wymuszenie”), charakterystyk czasowych i częstotliwościowych.
  Gotowe, gdy: testy przekazania dla przykładów schematów.

- [ ] **INT-004** Stabilność dostępna w każdym dziale — M17 — po: INT-001
  Zrób: polecenie „Zbadaj stabilność” (Routh, Hurwitz, bieguny — istniejący silnik STB) dla każdej transmitancji w każdym dziale, z krokami w stylu działu.
  Gotowe, gdy: testy (wynik zgodny dla tej samej G(s) z różnych działów).

- [ ] **INT-005** Zestaw z różnych działów w jednym PDF — M17 — po: INT-001, ELE-016, MEE-009
  Zrób: „Zestaw zadań” obejmujący zadania z kilku działów (np. obwód → transmitancja → odpowiedź), jeden PDF ze spisem treści i numeracją jak w zestawie z zajęć.
  Gotowe, gdy: test PDF z zadaniami z 3 działów.

- [ ] **INT-006** Wyszukiwarka przykładów i zadań — M17 — po: INT-001
  Zrób: Ctrl+K: wyszukiwanie po wszystkich przykładach i ostatnich plikach ze wszystkich działów (nazwa, rodzaj, słowa kluczowe: „rezonans”, „przekładnia”), otwarcie w odpowiednim dziale.
  Gotowe, gdy: testy (wyniki z kilku działów, kolejność stabilna).

- [ ] **INT-007** Ekran startowy z wszystkimi działami aktywnymi — M17 — po: ELE-002, MEE-002, CZA-001, CZE-001
  Zrób: wszystkie karty aktywne w kolejności z D23; „Kontynuuj ostatni schemat” otwiera ostatni plik w jego dziale (dowolnego rodzaju); „Zawsze otwieraj ten dział” działa dla każdego działu; nowe migawki zatwierdzone przez użytkownika.
  Gotowe, gdy: testy (karty, skróty 1–6, ostatni plik dowolnego działu).

- [ ] **INT-008** Testy całego programu — M17 — po: INT-005, INT-007
  Zrób: scenariusze od startu do PDF dla każdego działu (start → dział → przykład → rozwiąż → PDF) uruchamiane na prawdziwych oknach w testach Forms; czas każdego scenariusza < 10 s.
  Gotowe, gdy: scenariusze zielone.

- [ ] **INT-009** Wydanie wersji 2.0 — M17 — po: INT-008, WIN-019
  Zrób: numer wersji, lista zmian (działy Laplace’a, elektryczny, mechaniczny, charakterystyki), instalator lub paczka jak w WIN-019, README z opisem działów i zrzutami.
  Gotowe, gdy: paczka zbudowana w CI, README zaktualizowany.

- [ ] **INT-010** Przegląd całości z użytkownikiem (wymaga użytkownika) — M17 — po: INT-009
  Zrób: użytkownik przechodzi przez wszystkie działy na swoich zadaniach; uwagi do plan/INBOX.md i plan kolejnych działów (np. regulatory PID, układy dyskretne, transformata Z).
  Gotowe, gdy: uwagi zapisane w plan/INBOX.md.
