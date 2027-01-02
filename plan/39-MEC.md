# MEC — Dział „Układy mechaniczne”: model, rozwiązania jak w zeszycie, okno Forms

Cel: trzeci dział programu (D23, kolejność Laplace → elektryczne → mechaniczne). Student opisuje układ mechaniczny (masy, sprężyny k, tłumiki b, ściany, wymuszenie: przemieszczenie, prędkość albo siła, wyjście: przemieszczenie, prędkość, kąt pręta albo siła w elemencie), a program rozwiązuje go tokiem z zeszytu użytkownika: uwolnienie od więzów i siły w elementach → równanie ruchu (m·ḧ = ΣF, przy zerowych masach ΣF = 0) → równanie różniczkowe wejścia-wyjścia → transmitancja operatorowa → odpowiedź metodą Laplace’a (residua) → równania stanu i równanie wyjścia w postaci macierzowej. Każdy wynik sprawdzony drugą metodą. Wzorcem są zadania z zeszytu (Automaty.pdf: zad. 18, zestaw zad. 1, 6, 15 cd., 3, kolokwium nr 2 zad. 1 i 2, zad. 3 TMS) i zadania 1, 6, 7 z zestawu (plan/INBOX.md).
Kod: silnik `BlokLab.Engine.Mechanical`, rysunek w `BlokLab.Editing/Mechanical`, okno w `BlokLab.WinForms/Mechanical`. Dokumenty: docs/MATH.md §14, docs/STYL.md §6.

- [x] **MEC-001** Matematyka i styl działu w dokumentach — M17
  Zrób: docs/MATH.md §14 „Układy mechaniczne”: elementy (sprężyna F = k·Δx, tłumik F = b·Δẋ, masa m·ẍ = ΣF), model punktów (ściana = punkt nieruchomy), wymuszenia (przemieszczenie, prędkość, siła), zerowe masy (ΣF = 0), pręt przy małych kątach (y = φ·l, równowaga momentów), transmitancja z równań punktów (k, bs, ms²), równania stanu (położenia i prędkości mas, położenia punktów bez masy), sprawdzenia; docs/STYL.md §6: tok zeszytu i tabela wyników zadań liczonych dwiema metodami; decyzja D34 (model punktów i sił) w docs/DECISIONS.md.
  Gotowe, gdy: rozdziały są w dokumentach, a wyniki z tabeli są w testach MEC-009.

- [x] **MEC-002** Model układu `MechanicalSystem` — M17 — po: MEC-001
  Zrób: rekordy niezmienne: punkty (nazwy, ściana „0”), elementy dziedziczące po `MechanicalPart` (`Spring`, `Damper` między dwoma punktami, `Mass` w punkcie), wejście (`MotionInput` przemieszczenie albo prędkość punktu, `ForceInput` siła w punkcie), wyjście (przemieszczenie, prędkość, kąt pręta φ = y/l, siła w elemencie); walidacja z polskimi komunikatami (brak wejścia, brak wyjścia, punkt bez elementów, dwie takie same nazwy, element z dwoma końcami w tym samym punkcie, punkt wymuszony i zarazem z masą).
  Gotowe, gdy: testy konstrukcji i każdego komunikatu.

- [x] **MEC-003** Zapis tekstowy układu — M17 — po: MEC-002
  Zrób: `MechanicalScript`: `k 0 h2` (sprężyna od ściany do punktu h2), `b h1 0`, `m h2`, nazwy z indeksem (`k1`, `b2`, `m1`), wartości (`k = 3`, brak → symbol), `wejście: x` (przemieszczenie punktu), `wejście: v(u)` (prędkość), `wejście: F(h)` (siła w punkcie), `wyjście: y`, `wyjście: v(h)`, `wyjście: φ(y, l)`, `wyjście: F(k)`, wymuszenie `x(t) = 2*t`, warunki początkowe (domyślnie zerowe), `policz: równanie, transmitancja, odpowiedź, stan`; parser z komunikatami i miejscem błędu, drukarka, obieg tekst → model → tekst.
  Gotowe, gdy: testy zadań z zeszytu zapisanych tekstem, obieg dla 15 układów, 12 błędnych zapisów z komunikatem.

- [x] **MEC-004** Transmitancja z równań punktów — M17 — po: MEC-002
  Zrób: `MechanicalTransfer`: dla każdego ruchomego punktu Σ (k + bs)(X_i − X_j) + ms²·X_i = F_i, wejście ruchowe jako znany punkt, rozwiązanie dokładne (Cramer), G(s) = wyjście/wejście (prędkość: s·X, kąt: X/l, siła: (k + bs)·ΔX); sprawdzenie drugą metodą (eliminacja kolejnych punktów).
  Gotowe, gdy: testy zadań z zeszytu (G(s) jak w docs/STYL.md §6) i zgodność obu metod dla 10 układów.

- [x] **MEC-005** Równanie ruchu i transmitancja tokiem z zeszytu — M17 — po: MEC-004
  Zrób: `MechanicalExplainer`: „uwalniamy od więzów”: siła każdego elementu (F_k = k(x − y), F_b = b·(ẋ − ẏ)), równanie ruchu punktu (m·ḧ = ΣF albo ΣF = 0 przy zerowej masie, pręt: równowaga momentów i y = φ·l), podzielenie przez m, równanie wejścia-wyjścia, transformata przy zerowych warunkach, Y(s)(…) = …·X(s) i transmitancja; układ z kilkoma punktami: równania wszystkich punktów, wynik z MEC-004 i sprawdzenie.
  Gotowe, gdy: testy (kolejne wzory zad. 18, zestaw zad. 1 i 6, kolokwium zad. 1 i 2 jak w zeszycie, z poprawnym znakiem w zad. 1).

- [x] **MEC-006** Odpowiedź na wymuszenie i siły w elementach — M17 — po: MEC-005
  Zrób: `MechanicalResponse`: transformata wymuszenia z tablicy, Y(s) = G(s)·X(s) przy zerowych warunkach, rozkład i wynik metodą operatorową (jak ELE-023), siła w wybranym elemencie (kolokwium zad. 1: siła sprężyny dla x = 2t), sprawdzenie podstawieniem do równania i wartością początkową.
  Gotowe, gdy: testy zad. 18 (h₂ = ½h₀(1 − cos 2t) przy k/m = 2), zestaw zad. 1 (y = x₀(k/b)·t·e^(−kt/b)), kolokwium zad. 1 i 2, zadanie 7 z zestawu (pojazd).

- [x] **MEC-007** Równania stanu i równanie wyjścia — M17 — po: MEC-004
  Zrób: `MechanicalStateSpace`: zmienne stanu x₁ = h, x₂ = ḣ dla każdej masy (kolejno), położenie punktu bez masy z tłumikiem (rząd 1); ẋ z równań ruchu, macierze A, B, C, D z podpisami „równanie stanu”, „równanie wyjścia”, kilka wyjść (zad. 3: h₁, h₂); sprawdzenie C(sI − A)⁻¹B + D = G(s).
  Gotowe, gdy: testy zad. 18, zad. 15 cd., zad. 3 (dwie masy), zad. 3 TMS (macierze jak w zeszycie) i zgodność z transmitancją dla 8 układów.

- [x] **MEC-008** Całe rozwiązanie i typ zadania — M17 — po: MEC-005, MEC-006, MEC-007
  Zrób: `MechanicalSolutionBuilder`: wstęp teoretyczny (elementy, zasada d’Alemberta, transmitancja, równania stanu), „Dane”, części w kolejności zajęć, „Wynik”; `MechanicalTaskType` (zapis → rozwiązanie albo polskie błędy).
  Gotowe, gdy: testy (kroki każdej części, błędy po polsku).

- [x] **MEC-009** Przykłady z zeszytu i zestawu — M17 — po: MEC-008
  Zrób: `examples/mechanika/*.mech`: zadania z zeszytu (zad. 18, zestaw zad. 1, 6, 15 cd., 3, kolokwium nr 2 zad. 1 i 2, zad. 3 TMS, zestaw zad. 7) z liniami `# oczekiwane`, wyniki policzone dwiema metodami; testy end-to-end od tekstu do wyniku.
  Gotowe, gdy: wszystkie przykłady rozwiązane, wyniki zgodne z oczekiwanymi.

- [x] **MEC-010** Rysunek układu mechanicznego — M17 — po: MEC-003
  Zrób: `MechanicalLayout` (Editing): punkty w rzędzie od lewej ściany, masy jako prostokąty z kołami, sprężyny zygzakiem, tłumiki, ściany z kreskowaniem, strzałki przemieszczeń i siły wejścia z podpisami; elementy równoległe jeden nad drugim; żaden element nie leży na innym.
  Gotowe, gdy: testy układu (pozycje, brak nakładania) dla wszystkich przykładów.

- [x] **MEC-011** Okno działu „Układy mechaniczne” — M17 — po: MEC-008, MEC-010
  Zrób: `MechanicalForm` (SectionShell, `*.Designer.cs`): rysunek układu, zapis tekstowy, „Rozwiąż” (Ctrl+Enter), kroki z wynikiem, wykres odpowiedzi, menu „Przykłady”, „Zmień dział”; dział odblokowany na ekranie startowym; napisy w `Ui.cs`.
  Gotowe, gdy: testy okna (przykład → rozwiązanie, błąd po polsku, dział dostępny na starcie). Sprawdź: otwórz dział i rozwiąż zad. 18.

- [x] **MEC-012** PDF rozwiązania z rysunkiem — M17 — po: MEC-011
  Zrób: „Plik → Zapisz rozwiązanie jako PDF…” w dziale mechanicznym: rysunek układu na początku, kroki, wzory i macierze (istniejący eksport PDF).
  Gotowe, gdy: test (PDF przykładu powstaje i ma obraz oraz tekst kroków).

- [ ] **MEC-013** Wstawianie elementów z okna — M17 — po: MEC-011
  Zrób: pasek elementów (masa, sprężyna, tłumik, wejście, wyjście) z oknem wyboru punktów i wartości z jednostką (N/m, N·s/m, kg), usuwanie i zmiana wartości elementu z menu na rysunku; zapis tekstowy i rysunek zmieniają się razem.
  Gotowe, gdy: testy (dodanie sprężyny między punktami, zmiana wartości, usunięcie, zapis zgodny z rysunkiem).
