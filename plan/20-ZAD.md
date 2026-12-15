# ZAD — Wiele typów zadań

Cel: BlokLab staje się zbiorem narzędzi do zadań z automatyki. Każdy typ zadania korzysta ze wspólnego modelu rozwiązania, wzorów, eksportu i udostępniania.
Dokumenty: docs/ARCHITECTURE.md §9.

- [x] **ZAD-001** Abstrakcja typu zadania — M9 — po: SOL-011
  Zrób: `ITaskType` (Id, nazwa, ikona, trasa, komponent wejścia, solver zwracający `Solution`) i rejestr typów; schematy blokowe jako pierwszy typ.
  Gotowe, gdy: testy rejestru; edytor schematów działa jak wcześniej.

- [x] **ZAD-002** Strona główna z typami zadań — M9 — po: ZAD-001
  Zrób: kafelki typów zadań (nazwa, opis, przykład), ostatnio używany typ na górze.
  Gotowe, gdy: test bUnit.

- [!] **ZAD-003** Zapis i udostępnianie dla każdego typu — M9 — po: ZAD-001, IO-004
  Blokada: linki #d= są funkcją wersji webowej, zamrożonej (D17, D23); zapis dla każdego typu w Forms robią LDZ-017, ELE-015, MEE-009.
  Zrób: wspólny format dokumentu z polem typu, linki `#d=` dla każdego typu.
  Gotowe, gdy: testy round-trip.

- [x] **ZAD-004** Instrukcja: nowy typ zadania — M9 — po: ZAD-002
  Zrób: `docs/NEW_TASK_TYPE.md`: krok po kroku, jak dodać typ (projekt, solver, testy wzorcowe, komponent, kategoria w planie).
  Gotowe, gdy: dokument opisuje prawdziwy kod (przykłady z typu „schemat blokowy”).

- [x] **ZAD-005** Typy zadań: stabilność, uchyb ustalony, odpowiedź czasowa, ułamki proste — M10 — po: ZAD-001, STB-007, UCH-003, LAP-003
  Zrób: cztery `ITaskType` w `BlokLab.Engine.Tasks` (wejście: wielomian lub funkcja zmiennej s, wynik: rozwiązania krok po kroku z weryfikacją), wpisane do `TaskTypeRegistry.Default`; wspólny kod rozwiązania „Uchyb ustalony” (`SteadyStateExplainer`).
  Gotowe, gdy: testy każdego typu (przykład, błędne wejście po polsku, parametry).
