# GEN — Generator zadań

Cel: nowe zadania do ćwiczeń z kluczem odpowiedzi (dla studentów i prowadzących).
Kroki rozpisane wstępnie; przed startem kamienia M12 agent może je doprecyzować.

- [x] **GEN-001** Generator zadań ze schematami — M12 — po: EX-005, RED-016
  Zrób: poziomy trudności (liczba pętli, konieczność przenoszenia węzłów), schematy czytelne po auto-układzie, wynik i kroki jako klucz.
  Gotowe, gdy: 100 zadań każdego poziomu rozwiązuje się bez ścieżki awaryjnej.

- [x] **GEN-002** Tryb ćwiczeń — M12 — po: GEN-001, CHK-006
  Zrób: „Nowe zadanie”, użytkownik rozwiązuje (Sprawdź mój krok, odpowiedź końcowa), licznik poprawnych.
  Gotowe, gdy: test bUnit.

- [x] **GEN-003** Arkusz zadań do druku — M12 — po: GEN-001, SOL-018
  Zrób: zestaw N zadań do druku i osobny klucz odpowiedzi.
  Gotowe, gdy: Sprawdź: podgląd wydruku.

- [x] **GEN-004** Generator schematów niezależny od czasu — M12 — po: GEN-001
  Zrób: `ProblemGenerator` odrzuca kandydata, gdy redukcja nie zmieści się w 300 ms, więc pod obciążeniem to samo ziarno daje inne zadanie (test `PracticeSessionTests.TheLevel_CanChangeBetweenTasks_AndTheSequenceIsRepeatable` czasem pada); limit przez `MaxStates` zamiast czasu, czas tylko jako bezpiecznik.
  Gotowe, gdy: test powtarzalności zielony 20 razy z rzędu przy równoległych testach; to samo ziarno = to samo zadanie niezależnie od szybkości komputera.
