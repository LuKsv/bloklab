# DEP — Wdrożenie i wydanie

Cel: aplikacja pod jednym linkiem (GitHub Pages) od pierwszego kamienia milowego, potem wydanie 1.0.
Kroki z „(decyzja)” wymagają wyboru użytkownika: przedstaw opcje z rekomendacją i poczekaj na odpowiedź (AGENTS.md §6).

- [x] **DEP-001** Wdrożenie na GitHub Pages — M0 — po: WEB-001, SET-005
  Zrób: workflow `.github/workflows/pages.yml` (push na main): publikacja Web (Release), `<base href="/bloklab/">` w opublikowanym `index.html`, plik `.nojekyll`, kopia `index.html` jako `404.html` (odświeżanie podstron), aktualne wersje akcji `actions/upload-pages-artifact` i `actions/deploy-pages`. Poproś użytkownika o włączenie: Settings → Pages → Source: „GitHub Actions”.
  Gotowe, gdy: strona działa pod https://luksv.github.io/bloklab/ (potwierdza użytkownik); link w README.md.

- [ ] **DEP-002** Wersja w stopce — M0 — po: DEP-001
  Zrób: numer wersji (`Version` z Directory.Build.props) i skrót commita (z CI) w stopce aplikacji; `CHANGELOG.md`.
  Gotowe, gdy: na opublikowanej stronie widać wersję i commit.

- [ ] **DEP-003** Pierwsza wersja publiczna 0.1 (decyzja) — M3 — po: DEP-002, EDI-023, SOL-008
  Zrób: z użytkownikiem: lista działających funkcji i znanych braków, tag `v0.1.0`, wpis w CHANGELOG; zapytaj, czy pokazać znajomym z roku (i zbierać uwagi w plan/INBOX.md).
  Gotowe, gdy: tag wypchnięty, CHANGELOG uzupełniony.

- [ ] **DEP-004** Tryb offline (PWA) — M7 — po: DEP-001
  Zrób: manifest, service worker (jak w szablonie `blazorwasm --pwa`, z wersjonowaniem zasobów), komunikat „Dostępna nowa wersja: odśwież”.
  Gotowe, gdy: Sprawdź: po pierwszym wczytaniu strona działa bez internetu.

- [ ] **DEP-005** Rozmiar i szybkość wczytywania — M7 — po: QA-005
  Zrób: przycinanie bez ostrzeżeń, wyłączenie nieużywanych funkcji, kompresja Brotli działająca na GitHub Pages (sposób z dokumentacji Blazora), pomiar AOT (włącz tylko, jeśli się opłaca); wyniki w docs/PERF.md.
  Gotowe, gdy: cele z docs/SPEC.md §6 spełnione albo opisane odstępstwa.

- [ ] **DEP-006** Strona „O projekcie” — M7 — po: DEP-001, WEB-012
  Zrób: co to jest, dla kogo, jak działa (bez AI w rdzeniu), autor, link do repozytorium, zgłaszanie błędów.
  Gotowe, gdy: Sprawdź: strona czytelna na telefonie.

- [ ] **DEP-007** Licencja (decyzja) — M7
  Zrób: przedstaw opcje (bez licencji / MIT / AGPL-3.0 / zamknięty kod i publiczna strona) i ich skutki dla startupu, współpracowników i uczelni; po decyzji plik `LICENSE` i wpis w docs/DECISIONS.md.
  Gotowe, gdy: decyzja zapisana.

- [ ] **DEP-008** Wydanie 1.0 — M7 — po: DEP-004, DEP-005, DEP-006, DEP-007, QA-004, QA-009, IO-009, CHK-005, SOL-015
  Zrób: lista kontrolna (testy, E2E, przeglądarki, dostępność, przykłady, dokumentacja), tag `v1.0.0`, CHANGELOG, zrzuty ekranu i krótki film w README.md.
  Gotowe, gdy: użytkownik zatwierdził listę kontrolną; tag wypchnięty.

- [ ] **DEP-009** Własna domena (decyzja) — M7 — po: DEP-001
  Zrób: jeśli użytkownik chce domenę: instrukcja zakupu i konfiguracji (plik CNAME, DNS), zmiana `base href`.
  Gotowe, gdy: decyzja zapisana (także „nie teraz”).

- [ ] **DEP-010** Statystyki odwiedzin bez ciasteczek (decyzja) — M7 — po: DEP-001
  Zrób: opcje (brak / narzędzie bez ciasteczek), wpływ na prywatność; wdrożenie tylko po zgodzie użytkownika.
  Gotowe, gdy: decyzja zapisana.

- [ ] **DEP-011** Tryb zespołowy i ochrona gałęzi (decyzja) — M7 — po: SET-005
  Zrób: gdy dołączają inne osoby: instrukcja dla użytkownika (Settings → Branches: wymagany PR i zielone CI), zmiana „Tryb pracy” w plan/README.md, właściciele kategorii.
  Gotowe, gdy: decyzja zapisana.
