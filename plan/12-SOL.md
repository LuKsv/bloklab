# SOL — Panel rozwiązania

Cel: rozwiązanie czytelne jak w dobrym zeszycie: wynik, kroki z rysunkami, Mason, równania, podświetlanie na schemacie, odtwarzanie krok po kroku.
Dokumenty: docs/UX.md §4–5, docs/MATH.md §7–8.
Projekt: `src/BlokLab.Web` (`Components/Solution`), `SolutionState` w czystym C#.

- [x] **SOL-001** Komponent wzoru (MathView) — M1 — po: WEB-001, ALG-027
  Zrób: `MathView` wyświetla `MathNode` (MathML przez `MarkupString`), w linii lub blokowo; przycisk kopiowania (tekst, LaTeX); style czcionki matematycznej.
  Gotowe, gdy: test bUnit (znacznik `<math>`). Sprawdź: ułamek piętrowy wygląda poprawnie w Chrome i Firefoksie.

- [x] **SOL-002** Tekst z odwołaniami (RichTextView) — M2 — po: SOL-001, STP-001
  Zrób: `RichTextView` wyświetla `RichText`: tekst, wzory w linii i blokowe, odwołania do elementów jako wyróżnione znaczniki ze zdarzeniem najechania (`OnRefHover`).
  Gotowe, gdy: test bUnit.

- [x] **SOL-003** Widok rozwiązania (SolutionView) — M2 — po: SOL-002, STP-002
  Zrób: `SolutionView` dla dowolnego `Solution`: tytuł, numerowane kroki (tytuł, treść, wzory), wynik, ostrzeżenia, „zgodne metody”.
  Gotowe, gdy: test bUnit dla rozwiązania z MAS-010.

- [x] **SOL-004** Panel rozwiązania i przycisk Rozwiąż — M3 — po: WEB-014, MOD-006, SOL-003
  Zrób: panel z zakładkami (Wynik, Krok po kroku, Mason, Równania), przycisk „Rozwiąż” (Ctrl+Enter); `SolutionState` (czyste C#): uruchamia solvery, trzyma wyniki, unieważnia je po zmianie schematu („Schemat się zmienił: rozwiąż ponownie”).
  Gotowe, gdy: testy `SolutionState`. Sprawdź: zmiana schematu po rozwiązaniu pokazuje komunikat.

- [x] **SOL-005** Zakładka Wynik — M3 — po: SOL-004, MAS-009
  Zrób: wybór pary (Y/U, Y/Z, E/U…), duży wzór, wersja po podstawieniu wartości, kopiowanie (tekst, LaTeX, MathML).
  Gotowe, gdy: test bUnit. Sprawdź: przykład 06 ma dwie pary.

- [x] **SOL-006** Podświetlanie na schemacie — M3 — po: SOL-002, EDI-003
  Zrób: `EditorState.Highlights` (zbiory Id + styl z docs/UX.md §3); najechanie na odwołanie w rozwiązaniu podświetla elementy i przewody.
  Gotowe, gdy: testy stanu. Sprawdź: najechanie na „G1” w rozwiązaniu podświetla blok.

- [x] **SOL-007** Zakładka Mason — M3 — po: SOL-005, SOL-006, MAS-010
  Zrób: ścieżki i pętle (najechanie = podświetlenie całej ścieżki lub pętli na schemacie), pętle niestykające się, Δ, Δk, wynik.
  Gotowe, gdy: test bUnit. Sprawdź: przykład 07, najedź na każdą pętlę.

- [x] **SOL-008** Zakładka Równania — M3 — po: SOL-005, ROW-006, ROW-007
  Zrób: równania sygnałów, podstawianie krok po kroku, rozwijana sekcja „Wzory Cramera” z macierzą.
  Gotowe, gdy: test bUnit. Sprawdź: przykład 06.

- [ ] **SOL-009** Komunikaty i przypadki brzegowe — M3 — po: SOL-005
  Zrób: Δ = 0, brak ścieżki (wynik 0), schemat z błędami (lista, klik → element), bardzo długie wzory (przewijanie poziome, bez rozjeżdżania panelu).
  Gotowe, gdy: testy bUnit dla każdego przypadku.

- [ ] **SOL-010** Miniatura schematu — M4 — po: EDI-003, LAY-007
  Zrób: `MiniDiagram` wyświetla dowolny `Diagram` tylko do odczytu, dopasowany do ramki, z wyróżnieniami (dodane, usunięte, zmienione); używa tych samych komponentów co płótno.
  Gotowe, gdy: test bUnit.

- [ ] **SOL-011** Zakładka Krok po kroku — M4 — po: SOL-010, RED-026
  Zrób: karty kroków wg docs/UX.md §4: numer, nazwa reguły, opis, wzory (ogólny → podstawienie → wynik), miniatura po kroku; krok 0 „Przyjmujemy Z = 0”, gdy dotyczy; karta „Wynik”.
  Gotowe, gdy: test bUnit. Sprawdź: przykład 07 krok po kroku.

- [ ] **SOL-012** Tryb odtwarzania — M4 — po: SOL-011
  Zrób: „Pokaż duży”: płótno pokazuje schemat z kroku N (tylko do odczytu), przyciski ◀ ▶ i strzałki, przełącznik przed/po, Esc wraca do edycji.
  Gotowe, gdy: testy stanu odtwarzania. Sprawdź: przejdź przez kroki przykładu 07 strzałkami.

- [ ] **SOL-013** Znaczek zgodności metod — M4 — po: SOL-011, ROW-008
  Zrób: „✓ Sprawdzone 3 metodami” (przekształcenia, Mason, równania); przy niezgodności czerwony komunikat „To błąd programu” z przyciskiem kopiowania schematu do zgłoszenia.
  Gotowe, gdy: test bUnit obu stanów.

- [ ] **SOL-014** Tryb nauki — M5 — po: SOL-011
  Zrób: przełącznik „Tryb nauki”: kroki ukryte, odsłaniane pojedynczo przyciskiem „Pokaż następny krok”.
  Gotowe, gdy: test bUnit.

- [ ] **SOL-015** Zakładka Liczbowo — M6 — po: NUM-008, NUM-010, SOL-005
  Zrób: panel wartości (NUM-001), wynik po podstawieniu, bieguny i zera, stabilność, wykres odpowiedzi skokowej i mapa biegunów.
  Gotowe, gdy: test bUnit. Sprawdź: przykład 12, zmień K_p.

- [ ] **SOL-016** Animacje przejść — M7 — po: SOL-012
  Zrób: w trybie odtwarzania elementy płynnie przesuwają się między krokami, zastępowane zanikają, nowe się pojawiają (CSS, Id elementów zachowane); ustawienie „ogranicz ruch” respektowane.
  Gotowe, gdy: Sprawdź: animacja w przykładzie 07.

- [ ] **SOL-017** Karty reguł — M7 — po: SOL-011
  Zrób: ikona ℹ przy nazwie reguły otwiera kartę z rysunkiem przed/po i wzorem (docs/MATH.md §2–3).
  Gotowe, gdy: karta dla każdej reguły z RED (test).

- [ ] **SOL-018** Druk i PDF — M7 — po: SOL-011
  Zrób: przycisk „Drukuj / PDF”: style druku (schemat zadania, wynik, wszystkie kroki z miniaturami, bez interfejsu).
  Gotowe, gdy: Sprawdź: podgląd wydruku przykładu 07 mieści się czytelnie na stronach A4.
