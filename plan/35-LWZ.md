# LWZ — Laplace: zadania wzorcowe, generator, jakość

Cel: dział Laplace’a sprawdzony na dużym zbiorze zadań z wynikami policzonymi niezależnie (dwiema metodami), z generatorem zadań do ćwiczeń i z testami losowymi. Wzorce chronione tak jak `examples/*.blok` (AGENTS.md §5: linii `oczekiwane` nie zmieniamy, żeby test przeszedł).
Dokumenty: docs/TESTING.md, docs/STYL.md §4.

- [x] **LWZ-001** Pliki wzorcowe `examples/laplace/*.zad` i test zbiorczy — M14 — po: LWE-013, LTR-021
  Zrób: katalog `examples/laplace/`, w każdym pliku zadania z liniami `oczekiwane: f(t) = …`; test zbiorczy rozwiązuje każde zadanie i porównuje wynik przez równoważność (transformata różnicy = 0), nie przez napis; README katalogu z opisem formatu.
  Gotowe, gdy: test zbiorczy działa na pierwszym pliku.

- [x] **LWZ-002** Zestaw 1 użytkownika jako wzorzec — M14 — po: LWZ-001
  Zrób: `examples/laplace/zestaw-1.zad` (6 zadań z PDF) z wynikami z docs/STYL.md §4; dodatkowo test kroków: lista biegunów, wiersze „rozpiszemy każdy element”, X(s) i części jak w rozwiązaniach użytkownika.
  Gotowe, gdy: test zielony dla zadań 1–2 (po LTR-021) i 3–6 (po LRR-019; do tego czasu te zadania czekają w teście z wyjaśnieniem, nie `Skip`).

- [x] **LWZ-003** 40 zadań „znajdź oryginał” — M14 — po: LWZ-001
  Zrób: wszystkie rodzaje biegunów: pojedyncze wymierne, wielokrotne (do 4), zespolone (ω wymierne i z √), niewymierne rzeczywiste, mieszane, ułamki niewłaściwe (δ), opóźnienia; wynik każdego policzony ręcznie i sprawdzony drugą metodą (ułamki proste + tablica) — w pliku komentarz z obiema drogami w skrócie.
  Gotowe, gdy: 40 zadań zielonych.

- [x] **LWZ-004** 40 równań i 6 układów — M14 — po: LWZ-001
  Zrób: rzędy 1–4, warunki zerowe i niezerowe, wymuszenia z LRR-012…014, rezonans, opóźnienia, równania całkowo-różniczkowe, układy 2×2 i 3×3; wyniki sprawdzone metodą klasyczną ręcznie.
  Gotowe, gdy: 46 zadań zielonych.

- [x] **LWZ-005** 15 zadań transformaty prostej i 8 splotów — M14 — po: LWZ-001
  Zrób: funkcje z tablicy, iloczyny wymagające własności, funkcje przedziałami, impulsy, okresowe (jeden okres); sploty obiema drogami.
  Gotowe, gdy: 23 zadania zielone.

- [x] **LWZ-006** Trzy metody na każdym wzorcu — M14 — po: LWZ-003, LWZ-004, LRR-010
  Zrób: test, który dla każdego zadania wzorcowego sprawdza zgodność wszystkich metod (residua, ułamki proste, klasyczna, symulacja) i warunków początkowych; raport różnic przy błędzie.
  Gotowe, gdy: wszystkie wzorce zgodne.

- [x] **LWZ-007** Generator zadań do ćwiczeń — M14 — po: LWZ-006
  Zrób: `LaplaceTaskGenerator` (ziarno, poziom, rodzaj): zadanie budowane od wyniku (wybór biegunów i współczynników „ładnych”: małe liczby całkowite, ułamki o mianowniku ≤ 6), potem F(s) lub równanie; poziomy: łatwy (bieguny pojedyncze), średni (wielokrotne, rząd 2), trudny (zespolone, wymuszenie, opóźnienie).
  Gotowe, gdy: testy (to samo ziarno = to samo zadanie; 500 zadań każdego poziomu rozwiązanych zgodnie trzema metodami).

- [x] **LWZ-008** Ładność zadań z generatora — M14 — po: LWZ-007
  Zrób: kryteria: współczynniki w zadaniu i wyniku o liczniku i mianowniku ≤ 50, wynik ma ≤ 5 składników, warunki początkowe całkowite; zadania niespełniające są losowane ponownie (limit prób).
  Gotowe, gdy: testy (100% z 1000 zadań spełnia kryteria).

- [x] **LWZ-009** Testy losowe własności — M14 — po: LWZ-006
  Zrób: losowe F(s): ℒ{ℒ⁻¹{F}} = F; losowe równania: wynik spełnia równanie i warunki; losowe funkcje czasu: ℒ⁻¹{ℒ{f}} = f; ziarno stałe, przy błędzie ziarno i najmniejszy przypadek.
  Gotowe, gdy: 3 × 1000 przypadków zielonych.

- [x] **LWZ-010** Testy wydajności zbioru — M14 — po: LWZ-006
  Zrób: wszystkie wzorce (ok. 110 zadań) rozwiązane z trzema metodami < 30 s w CI; pojedyncze zadanie < 1 s.
  Gotowe, gdy: testy czasu zielone w CI.

- [!] **LWZ-011** Kolejne zestawy z zajęć (wymaga użytkownika) — M14 — po: LWZ-002
  Zrób: użytkownik przesyła kolejne zestawy zadań i swoje rozwiązania (PDF lub zdjęcia); agent przepisuje je do `examples/laplace/zestaw-N.zad` z wynikami sprawdzonymi dwiema metodami, a różnice w toku rozwiązania dopisuje do docs/STYL.md (za zgodą użytkownika).
  Gotowe, gdy: co najmniej 2 nowe zestawy w repozytorium i zielone.
  Blokada: potrzebne kolejne zestawy zadań z zajęć z rozwiązaniami użytkownika (PDF lub zdjęcia), co najmniej 2.

- [ ] **LWZ-012** Wzory z teorii sprawdzone przez silnik — M14 — po: LTR-028, LWZ-009
  Zrób: każda pozycja tablicy i każda własność z kompendium sprawdzona automatycznie: transformata z definicji (całka numeryczna) dla kilku parametrów, własności (pochodna, przesunięcia, splot, twierdzenia graniczne) na losowych funkcjach z modelu; błąd we wzorze kompendium psuje test.
  Gotowe, gdy: testy wszystkich wzorów kompendium zielone (ziarno stałe).

- [ ] **LWZ-013** Rozkład mianownika na trzy czynniki kwadratowe — M14 — po: LWZ-009
  Zrób: mianownik będący iloczynem trzech (i więcej) różnych nierozkładalnych czynników (s − σ)² + ω² o całkowitych σ, ω rozkładany dokładnie (dziś „bieguny tylko przybliżone”); test losowy LWZ-009 bez ograniczenia do dwóch składników z sin/cos.
  Gotowe, gdy: test ℒ⁻¹{ℒ{f}} = f zielony dla 1000 przypadków z trzema składnikami z sin/cos.
