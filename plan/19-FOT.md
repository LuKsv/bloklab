# FOT — Zdjęcie → schemat (AI)

Cel: zdjęcie zadania z kartki zamienia się w schemat do poprawienia. AI tylko rozpoznaje rysunek; rozwiązuje dalej deterministyczny silnik.
Dokumenty: docs/DSL.md (format odpowiedzi AI), docs/DECISIONS.md D3.
Zasady: klucze API nigdy w repozytorium; zdjęcia wysyłane tylko po wyraźnej zgodzie użytkownika.

- [x] **FOT-001** Dostawca AI i koszty (decyzja) — M8
  Zrób: porównaj opcje (klucz API użytkownika w przeglądarce / własny serwer pośredniczący z limitem / płatny dodatek), prywatność zdjęć, koszt jednego rozpoznania; rekomendacja; po decyzji wpis w docs/DECISIONS.md.
  Gotowe, gdy: decyzja zapisana.

- [!] **FOT-002** Wgrywanie zdjęcia — M8 — po: WEB-009
  Blokada: krok wersji webowej, zamrożonej (D17, D23); odpowiednik w Forms: WIN-044…047, UX-047.
  Zrób: strefa upuszczania, wybór pliku, aparat na telefonie (`capture="environment"`), podgląd, obrót.
  Gotowe, gdy: Sprawdź: zdjęcie z telefonu trafia do podglądu.

- [!] **FOT-003** Przygotowanie obrazu — M8 — po: FOT-002
  Blokada: krok wersji webowej, zamrożonej (D17, D23); odpowiednik w Forms: WIN-044…047, UX-047.
  Zrób: zmniejszenie do najwyżej 1600 px i kompresja JPEG w przeglądarce (canvas przez JS), kadrowanie.
  Gotowe, gdy: testy rozmiaru wyniku.

- [x] **FOT-004** Polecenie dla modelu — M8 — po: DSL-008, FOT-001
  Zrób: plik z poleceniem (zasób w Engine): zwróć wyłącznie BlokScript wg docs/DSL.md, zasady nazw i znaków, 3 przykłady opis → BlokScript, niepewne miejsca jako komentarz `# niepewne: …`.
  Gotowe, gdy: polecenie w repozytorium, test, że przykłady z polecenia są poprawnym BlokScriptem.

- [!] **FOT-005** Klient API — M8 — po: FOT-004
  Blokada: krok wersji webowej, zamrożonej (D17, D23); odpowiednik w Forms: WIN-044…047, UX-047.
  Zrób: wywołanie API wybranego w FOT-001 z przeglądarki, klucz tylko w `localStorage` za zgodą, obsługa błędów, limitów i anulowania.
  Gotowe, gdy: testy z atrapą HTTP.

- [!] **FOT-006** Wczytanie wyniku i poprawka — M8 — po: FOT-005, LAY-006
  Blokada: krok wersji webowej, zamrożonej (D17, D23); odpowiednik w Forms: WIN-044…047, UX-047.
  Zrób: parsowanie odpowiedzi; przy błędach jedna automatyczna prośba o poprawkę (z komunikatami parsera); auto-układ; otwarcie jako nowa wersja.
  Gotowe, gdy: testy z przygotowanymi odpowiedziami (poprawną i błędną).

- [!] **FOT-007** Ekran sprawdzenia — M8 — po: FOT-006
  Blokada: krok wersji webowej, zamrożonej (D17, D23); odpowiednik w Forms: WIN-044…047, UX-047.
  Zrób: zdjęcie obok (albo półprzezroczyście pod) rozpoznanym schematem, lista niepewnych elementów, baner „Sprawdź i popraw przed rozwiązaniem”.
  Gotowe, gdy: Sprawdź: na 3 zdjęciach od użytkownika.

- [ ] **FOT-008** Zestaw zdjęć testowych (wymaga użytkownika) — M8 — po: FOT-006
  Zrób: 20 zdjęć z poprawnymi plikami `.blok` od użytkownika (w repozytorium tylko za zgodą, inaczej poza nim), skrypt oceny trafności struktury.
  Gotowe, gdy: raport trafności zapisany w docs/.

- [ ] **FOT-009** Prywatność i opis funkcji — M8 — po: FOT-007
  Zrób: opis w aplikacji i w docs: co jest wysyłane, dokąd, czy jest przechowywane; zgoda przed pierwszym użyciem.
  Gotowe, gdy: Sprawdź: zgoda pojawia się przy pierwszym użyciu.
