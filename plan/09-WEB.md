# WEB — Aplikacja Blazor (szkielet, strony, stan)

Cel: aplikacja w przeglądarce: najpierw strona z podglądem wzorów (M1), potem rozwiązywanie z tekstu (M2), potem pełny edytor (M3).
Dokumenty: docs/UX.md, docs/ARCHITECTURE.md §7.
Projekt: `src/BlokLab.Web`, testy komponentów: `tests/BlokLab.Web.Tests` (bUnit).
Kroki z interfejsem mają linię „Sprawdź:”: opisz ją użytkownikowi w odpowiedzi (`dotnet watch --project src/BlokLab.Web`).

- [x] **WEB-001** Szkielet aplikacji — M0 — po: SET-002
  Zrób: uprzątnij szablon, `MainLayout` z paskiem górnym (logo „BlokLab”, miejsce na menu), `lang="pl"`, tytuł strony, ikona; strona „/” z krótkim opisem projektu.
  Gotowe, gdy: build bez ostrzeżeń. Sprawdź: strona się otwiera, pasek górny widoczny.

- [x] **WEB-002** Testy komponentów (bUnit) — M1 — po: WEB-001, SET-004
  Zrób: `tests/BlokLab.Web.Tests` (xUnit v3 + bunit, wersje w Directory.Packages.props), pierwszy test renderowania `MainLayout`.
  Gotowe, gdy: `dotnet test` uruchamia także ten projekt.

- [x] **WEB-003** Motyw i wygląd — M1 — po: WEB-001
  Zrób: zmienne CSS `--bl-…` (kolory, odstępy, czcionki, kolory wyróżnień z docs/UX.md §3) jako tokeny wspólne z wersją Forms: nazwy i wartości wpisz do tabeli w docs/UX.md §9.1 (D11), motyw jasny i ciemny (`prefers-color-scheme` + przełącznik w pasku), czcionka interfejsu systemowa, czcionka wzorów (`math` z rozsądnym zapasem).
  Gotowe, gdy: kontrast tekstu ≥ 4,5:1 w obu motywach. Sprawdź: przełącznik zmienia motyw.

- [x] **WEB-004** Napisy interfejsu — M1 — po: WEB-001
  Zrób: `Ui.cs`: wszystkie napisy interfejsu po polsku w jednym miejscu (stałe pogrupowane tematycznie), użyte w istniejących komponentach; zasada w AGENTS.md §4.
  Gotowe, gdy: w plikach `.razor` nie ma napisów na sztywno (poza nazwami własnymi).

- [x] **WEB-005** Obsługa błędów — M1 — po: WEB-001
  Zrób: `ErrorBoundary` wokół treści strony; przyjazny komunikat „Coś poszło nie tak. Twoja praca jest bezpieczna.”, przycisk „Spróbuj ponownie”, szczegóły do skopiowania.
  Gotowe, gdy: test bUnit z komponentem rzucającym wyjątek.

- [x] **WEB-006** Strona „Wyrażenie” (podgląd transmitancji) — M1 — po: WEB-002, WEB-003, WEB-004, SOL-001, ALG-019, ALG-022
  Zrób: strona `/wyrazenie`: pole tekstowe → na żywo: wzór tak, jak wpisano (MathML), postać uproszczona, błędy parsera ze wskazaniem miejsca; link z paska górnego. To pierwsza rzecz do pokazania światu.
  Gotowe, gdy: test bUnit (wpisanie „1/(s+1) + 1/(s+2)” pokazuje (2s + 3)/(s² + 3s + 2)). Sprawdź: wpisz `K/(Ts+1)` i błędne `1/(s+`.

- [x] **WEB-007** Strona „Tekst” (BlokScript → rozwiązanie) — M2 — po: WEB-006, SOL-003, MAS-010, ROW-006, DSL-005
  Zrób: strona `/tekst`: pole BlokScript (z przykładem startowym), przycisk „Rozwiąż”: wynik dla wszystkich par, rozwiązanie metodą Masona i metodą równań (`SolutionView`), błędy parsera z numerami linii.
  Gotowe, gdy: test bUnit dla przykładu 01. Sprawdź: wklej przykład 07, kliknij Rozwiąż, porównaj z docs/MATH.md §4.4.

- [x] **WEB-008** Stan edytora — M3 — po: WEB-002, MOD-003
  Zrób: `EditorState` (czyste C#): bieżący `Diagram`, zaznaczenie, narzędzie, stosy cofnij/ponów (limit 200), `Apply(zmiana, opis)`, scalanie wielu zmian w jeden wpis (np. przeciąganie), zdarzenie `Changed`; rejestracja w DI.
  Gotowe, gdy: testy: cofnij/ponów, limit, scalanie, zdarzenia.

- [x] **WEB-009** Interop z przeglądarką — M3 — po: WEB-001
  Zrób: `wwwroot/js/interop.js` (moduł ES): wymiary elementu, przechwytywanie wskaźnika, kopiowanie do schowka, pobieranie pliku (tekst i bajty), `localStorage` (get/set/remove); C# `BrowserApi` jako jedyne miejsce z `IJSRuntime`, moduł ładowany leniwie.
  Gotowe, gdy: test bUnit z atrapą JS. Sprawdź: przycisk testowy kopiuje tekst do schowka (usuń po sprawdzeniu).

- [x] **WEB-010** Skróty klawiszowe — M3 — po: WEB-009, WEB-008
  Zrób: globalny nasłuch `keydown` (JS → C# przez `DotNetObjectReference`), `Shortcuts` z rejestracją akcji i opisami (do pomocy), pomijanie, gdy fokus jest w polu tekstowym; Ctrl/Cmd, Shift.
  Gotowe, gdy: testy dopasowania skrótów (czyste C#). Sprawdź: Ctrl+Z w polu tekstowym nie cofa zmian schematu.

- [x] **WEB-011** Powiadomienia — M3 — po: WEB-001
  Zrób: komponent powiadomień (sukces, informacja, błąd), automatyczne znikanie, czytelne dla czytników ekranu (`aria-live`).
  Gotowe, gdy: test bUnit.

- [ ] **WEB-012** Strony i nawigacja — M3 — po: WEB-001
  Zrób: trasy `/` (edytor), `/tekst`, `/wyrazenie`, `/przyklady`, `/pomoc`, `/o-projekcie`; menu w pasku górnym; strona „Nie znaleziono”.
  Gotowe, gdy: test bUnit nawigacji. Sprawdź: wszystkie linki działają.

- [ ] **WEB-013** Wczytywanie przykładów — M3 — po: WEB-012, WEB-008, DSL-007, LAY-006
  Zrób: pliki `examples/*.blok` wbudowane w aplikację jako zasoby; menu „Przykłady” w pasku górnym otwiera schemat (auto-układ) z pytaniem, gdy bieżący schemat ma niezapisane zmiany.
  Gotowe, gdy: test: wszystkie przykłady wczytują się w aplikacji. Sprawdź: otwórz przykład 07.

- [ ] **WEB-014** Układ ekranu edytora — M3 — po: WEB-008, WEB-012
  Zrób: strona `/` wg docs/UX.md §1: paleta | płótno | panel rozwiązania (zwijany, z zapamiętaną szerokością), pasek dolny na właściwości i stan.
  Gotowe, gdy: test bUnit obecności sekcji. Sprawdź: zwijanie panelu, zmiana szerokości.

- [ ] **WEB-015** Wąskie ekrany — M7 — po: SOL-004, EDI-021
  Zrób: układ dla telefonu i tabletu: panel rozwiązania pod płótnem lub jako wysuwana szuflada, większe cele dotyku, paleta jako pasek.
  Gotowe, gdy: Sprawdź: w narzędziach przeglądarki (390 px szerokości) da się otworzyć przykład i przeczytać rozwiązanie.

- [ ] **WEB-016** Ekran ładowania — M7 — po: WEB-003
  Zrób: własny ekran ładowania w `index.html` (logo i pasek postępu z `--blazor-load-percentage`), bez migania przy starcie, zgodny z motywem.
  Gotowe, gdy: Sprawdź: przy wolnym łączu (dławienie w narzędziach przeglądarki) widać postęp.

- [ ] **WEB-017** Ustawienia — M7 — po: WEB-009, WEB-003
  Zrób: panel ustawień: motyw, styl sumatora (znaki ± / zaczernione pole), przecinek lub kropka dziesiętna, ułamki lub liczby dziesiętne, siatka; zapis w `localStorage`.
  Gotowe, gdy: testy zapisu i odczytu ustawień. Sprawdź: ustawienia przetrwają odświeżenie strony.
