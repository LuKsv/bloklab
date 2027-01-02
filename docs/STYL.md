# Styl rozwiązań „jak na zajęciach”

Źródło: rozwiązania zadań domowych użytkownika z transformaty Laplace’a (zestaw 1, zadania 1–6, grudzień 2026). Program pisze rozwiązania w tym samym toku, a dopiero potem dodaje swoje rzeczy (tablica z numerami pozycji, sprawdzenie trzema metodami, wykres). Dokument opisuje układ i kolejność, a reguły matematyczne są w docs/MATH.md §12.

## 1. Oryginał F(s) → f(t) (zadania 1–2)

1. **Dane:** zadanie przepisane wzorem i pytanie „f(t) = ?”.
2. **Zapis transformaty odwrotnej i wyciągnięcie stałej:**
   f(t) = ℒ⁻¹[F(s)] = ℒ⁻¹[2 / (s²(3s+1))] = 2·ℒ⁻¹[1 / (s²(3s+1))] = ⅔·ℒ⁻¹[1 / (s²(s+⅓))].
   Współczynnik przy s w czynniku liniowym sprowadzamy do 1 (3s+1 = 3(s+⅓)).
3. **Zapowiedź metody i bieguny:** „Zastosujemy metodę residuów: s₁ = 0, n₁ = 2; s₂ = −⅓, n₂ = 1”.
4. **Wzór residuów z e^(st)** dla każdego bieguna, wszystkie składniki w jednej linii:
   - biegun pojedynczy: lim_(s→sₖ) (s − sₖ)·F(s)·e^(st), skracany czynnik **przekreślony**,
   - biegun n-krotny: 1/(n−1)! · lim_(s→sₖ) dⁿ⁻¹/dsⁿ⁻¹ [(s − sₖ)ⁿ·F(s)·e^(st)].
5. **Pochodna** liczona wzorem na pochodną ilorazu, z d/ds e^(st) = t·e^(st); składniki, które po podstawieniu dają 0, są zaznaczone.
6. **Podstawienie** granic i uproszczenie.
7. **Wynik w ramce**, w postaci zwiniętej: f(t) = 6(⅓t − 1 + e^(−t/3)), y(t) = (2/25)[e^(−2t) + e^(3t)(5t − 1)].
8. **Uwagi:** komentarz do metody, np. „1/(n−1)! upraszcza się, bo 1/1! = 1 i 1/0! = 1”.
9. **Sprawdzenie:** f(0) z wyniku porównane z twierdzeniem o wartości początkowej lim_(s→∞) sF(s) (z uzasadnieniem granicy: stopień licznika < stopień mianownika ⇒ 0).

## 2. Równanie różniczkowe (zadania 3–6)

1. **Dane:** równanie i warunki początkowe przepisane wzorem.
2. **„Rozpiszemy każdy element po kolei”:** osobna linia dla transformaty każdego składnika:
   ℒ[dz/dt] = sZ(s) − z(0⁺) = sZ(s) − 2; ℒ[z(t)] = Z(s); ℒ[e^(−t)] = 1/(s+1); ℒ[4] = 4/s.
   Dla drugiej pochodnej: ℒ[d²v/dt²] = s²V(s) − s·v(0⁺) − v′(0⁺) = s²V(s) − 2s − 4.
3. **Równanie w dziedzinie s** po podstawieniu (z komentarzem przekształceń, np. „mnożę obie strony przez 2”).
4. **Wyłączenie X(s)** przed nawias: V(s)(s² + 4s + 4) = 2s + 12.
5. **X(s) jako suma prostych części:**
   - licznik przepisany pod mianownik: (2s + 12)/(s + 2)² = (2(s + 2) + 8)/(s + 2)² = 2/(s+2) + 8/(s+2)²,
   - kilka biegunów: najpierw postać ogólna z literami, X(s) = G/(s²(s + 4/3)) = A/s + B/s² + C/(s + 4/3) (biegun k-krotny daje k ułamków), potem każda stała metodą residuów z podstawieniem: B = s²X(s)|ₛ₌₀ = G/(s + 4/3)|ₛ₌₀ = 3G/4, A = d/ds[s²X(s)]|ₛ₌₀ = −G/(s + 4/3)²|ₛ₌₀ = −9G/16 (n-ta pochodna dzielona przez n!), C = (s + 4/3)X(s)|ₛ₌₋₄/₃ = 9G/16; na końcu rozkład z wartościami jako zwykłe ułamki: −9G/(16s) + 3G/(4s²) + 9G/(16(s + 4/3)). Litery pomijają nazwy parametrów zadania; licznik trójmianu to Ds + E (z porównania liczników),
   - bieguny zespolone: dopełnienie do kwadratu, (s + 4)/(s² + 4s + 13) = (s + 2)/((s + 2)² + 3²) + ⅔ · 3/((s + 2)² + 3²),
   - składniki, które wynikły z przekształceń (zadanie 4), zostają osobno: każdy odwracany niezależnie.
6. **Transformata odwrotna każdej części:** z tablicy, gdy pasuje wprost (ℒ⁻¹[1/(s+2)] = e^(−2t), ℒ⁻¹[1/(s+2)²] = t·e^(−2t), przesunięcie w s: ℒ⁻¹[F(s − a)] = e^(at)f(t)), inaczej metodą residuów z §1.
7. **Wynik w ramce**, rozwinięty i zwinięty: v(t) = 2e^(−2t) + 8te^(−2t) = 2e^(−2t)(1 + 4t).
8. **Sprawdzenie:** warunek x(0⁺) podstawiony do wyniku; dla rzędu 2 pochodna wyniku policzona jawnie i dx(0⁺)/dt porównane z warunkiem; dopisek „zgodne z warunkiem początkowym” przy każdym.

## 3. Co program dodaje od siebie

- numer pozycji tablicy (T…) i własności (W…) przy każdym użyciu,
- sprawdzenie trzema metodami: podstawienie wyniku do równania (cały przebieg, nie tylko t = 0), druga metoda rozkładu, symulacja numeryczna,
- wykres rozwiązania,
- poziomy szczegółowości („Krótko”, „Jak na zajęciach” — dokładnie ten dokument, „Bardzo szczegółowo”).

## 4. Wyniki zestawu 1 (sprawdzone dwiema metodami)

| Zadanie | Wynik |
|---|---|
| 1. F(s) = 2/(s²(3s+1)) | f(t) = 2t − 6 + 6e^(−t/3) = 6(⅓t − 1 + e^(−t/3)) |
| 2. Y(s) = 2/((s+2)(s−3)²) | y(t) = (2/25)e^(−2t) + ⅖te^(3t) − (2/25)e^(3t) = (2/25)[e^(−2t) + e^(3t)(5t − 1)] |
| 3. ½(z′ + z) = e^(−t), z(0⁺) = 2 | z(t) = 2te^(−t) + 2e^(−t) = 2e^(−t)(t + 1) |
| 4. 3x′ + e^(−t) + x = 4, x(0⁺) = 1 | x(t) = 4 − (7/2)e^(−t/3) + ½e^(−t) |
| 5. v″ + 4v′ + 4v = 0, v(0⁺) = 2, v′(0⁺) = 4 | v(t) = 2e^(−2t)(1 + 4t) |
| 6. y″ + 4y′ + 13y = 0, y(0⁺) = 1, y′(0⁺) = 0 | y(t) = e^(−2t)(cos 3t + ⅔ sin 3t) |

## 5. Układy elektryczne (zestaw „Zadania do samodzielnego rozwiązania”, zadania 2–5)

Tok rozwiązania obwodu (reguły w docs/MATH.md §13):
1. **Dane:** rysunek obwodu, wejście (źródło e(t)), wyjście (strzałka napięcia), wymuszenie i warunki początkowe; pytania zadania („równanie wejścia-wyjścia”, „transmitancja”, „napięcie u_C(t)”, „równania stanu”).
2. **Równania elementów i prawa Kirchhoffa:** dla obwodu jednooczkowego „prąd i płynie przez wszystkie elementy”, prawo napięciowe e = u_R + u_C, równania elementów (u_R = R·i, i = C·du_C/dt).
3. **Eliminacja** wielkości pośrednich i **równanie wejścia-wyjścia** z jedynką przy wyjściu: RC·du_C/dt + u_C = e; stała czasowa T = RC.
4. **Transmitancja:** z równania (s zamiast d/dt przy warunkach zerowych) albo z obwodu operatorowego (dzielnik impedancji): G(s) = U_C(s)/E(s) = 1/(RCs + 1); obie drogi dają to samo.
5. **Odpowiedź na wymuszenie:** E(s) z tablicy, U(s) = G(s)·E(s), transformata odwrotna jak w §1–§2 (residua z e^(st)), wynik w ramce.
6. **Napięcia na pozostałych elementach** z prawa Kirchhoffa (u_L = e − u_R).
7. **Równania stanu:** zmienne stanu (u_C, i_L), równania z praw Kirchhoffa, postać macierzowa A, B, C, D.
8. **Sprawdzenie:** podstawienie wyniku do równania, warunki początkowe zmiennych stanu, transmitancja z równań stanu równa transmitancji z obwodu.

| Zadanie | Równanie wejścia-wyjścia | Transmitancja | Wynik |
|---|---|---|---|
| 2. R szeregowo, wyjście u_C; e(t) = u₀(1 − e^(−t/(RC))), u_C(0) = 0 | RC·u_C′ + u_C = e | 1/(RCs + 1) | u_C(t) = u₀[1 − (1 + t/(RC))·e^(−t/(RC))] |
| 3. C szeregowo, wyjście u_R; e(t) = u₀e^(−t/(RC)), u_C(0) = 0 | RC·u_R′ + u_R = RC·e′ | RCs/(RCs + 1) | u_R(t) = u₀(1 − t/(RC))·e^(−t/(RC)) |
| 4. L szeregowo, wyjście u_R; e(t) = 5 V, i_L(0) = 0 | (L/R)·u_R′ + u_R = e | R/(Ls + R) | u_R(t) = 5(1 − e^(−Rt/L)), u_L(t) = 5e^(−Rt/L) |
| 5. szeregowy RLC, wyjście u_R | LC·u_R″ + RC·u_R′ + u_R = RC·e′ | RCs/(LCs² + RCs + 1) | x₁ = u_C, x₂ = i: A = [0 1/C; −1/L −R/L], B = [0; 1/L], C = [0 R], D = 0 |

Wyniki policzone dwiema metodami: równanie różniczkowe metodą operatorową i podstawienie wyniku do równania (zadania 2–4), transmitancja z dzielnika impedancji i z równań stanu C(sI − A)⁻¹B + D (zadanie 5).

## 6. Układy mechaniczne (zeszyt użytkownika: zad. 18, zestaw zad. 1, 6, 7, 15 cd., 3, kolokwium nr 2, zad. 3 TMS)

Tok rozwiązania (reguły w docs/MATH.md §14), jak w zeszycie:
1. **Dane:** rysunek układu, wejście (przemieszczenie, prędkość albo siła), wyjście, wymuszenie; pytania zadania.
2. **Uwolnienie od więzów:** siła każdego elementu ze zwrotem (F₁ = k(h₁ − h₂), F₂ = k·h₂, F_b = b·ẏ).
3. **Równanie ruchu:** m·ḧ₂ = F₁ − F₂; przy zerowych masach ΣF = 0; pręt: równowaga momentów i y = φ·l.
4. **Równanie wejścia-wyjścia** po podzieleniu przez m: ḧ₂ + 2(k/m)h₂ = (k/m)h₁.
5. **Transmitancja** przy zerowych warunkach: H₂(s)(s² + 2k/m) = (k/m)H₁(s), G(s) = H₂(s)/H₁(s).
6. **Odpowiedź:** X(s) z tablicy, Y(s) = G(s)·X(s), residua, wynik w ramce.
7. **Równania stanu:** x₁ = h, x₂ = ḣ, ẋ₁ = x₂, ẋ₂ z równania ruchu; „równanie stanu” i „równanie wyjścia” w postaci macierzowej.
8. **Sprawdzenie:** transmitancja z równań stanu, podstawienie wyniku do równania, wartość początkowa.

| Zadanie | Równanie | Transmitancja | Wynik |
|---|---|---|---|
| zad. 18: masa m, sprężyna k do ściany, sprężyna k do h₁; wejście h₁, wyjście h₂ | m·ḧ₂ + 2k·h₂ = k·h₁ | k/(ms² + 2k) | h₁ = h₀·1(t): h₂ = (h₀/2)(1 − cos(√(2k/m)·t)); A = [0 1; −2k/m 0], B = [0; k/m], C = [1 0], D = 0 |
| zestaw zad. 1: sprężyna k od x do y, tłumik b od y do ściany, masy pominięte | b·ẏ + k·y = k·x | k/(bs + k) | x = x₀e^(−kt/b): y = x₀(k/b)·t·e^(−kt/b) |
| zad. 6: pręt l, tłumik b do ściany, sprężyna k do z; wyjście φ | b·l·φ̇ + k·l·φ = k·z | k/(bls + kl) | — |
| zad. 15 cd.: masa m, tłumik b i dwie sprężyny k do ścian, siła F | m·ḧ + b·ḣ + 2k·h = F | 1/(ms² + bs + 2k) | A = [0 1; −2k/m −b/m], B = [0; 1/m], C = [1 0], D = 0 |
| zad. 3: masy m₁, m₂, tłumik b przy m₁, sprężyna k między masami, siła F na m₂; wyjścia h₁, h₂ | m₁ḧ₁ = k(h₂ − h₁) − b·ḣ₁, m₂ḧ₂ = −k(h₂ − h₁) + F | H₁/F = k/Δ, H₂/F = (m₁s² + bs + k)/Δ, Δ = (m₁s² + bs + k)(m₂s² + k) − k² | A = [0 1 0 0; −k/m₁ −b/m₁ k/m₁ 0; 0 0 0 1; k/m₂ 0 −k/m₂ 0], B = [0; 0; 0; 1/m₂], C = [1 0 0 0; 0 0 1 0] |
| kolokwium zad. 1: pręt l, sprężyna k do ściany, tłumik b do x; k = 3, b = 12, l = 2, x = 2t | b·l·φ̇ + k·l·φ = b·ẋ | bs/(bls + kl) | φ = 4(1 − e^(−t/4)), siła sprężyny F = k·l·φ = 24(1 − e^(−t/4)) |
| kolokwium zad. 2: wózek m, tłumik b do ściany, tłumik b do u (prędkość); wyjście v | m·v̇ + 2b·v = b·u | b/(ms + 2b) | u = 2e^(−t/2): v = 2b/(m(s + 2b/m)(s + 1/2)) odwrócone residuami |
| zad. 3 TMS: masa m, tłumiki 2b i b, sprężyna k do ścian, siła F | m·ḧ + 3b·ḣ + k·h = F | 1/(ms² + 3bs + k) | A = [0 1; −k/m −3b/m], B = [0; 1/m], C = [1 0], D = 0 |
| zestaw zad. 7: pojazd m, opór b·v, siła F₀(1 − e^(−bt/m)) | m·v̇ + b·v = F | 1/(ms + b) | v = (F₀/b)(1 − e^(−bt/m)) − (F₀/m)·t·e^(−bt/m), v(m/b) = (F₀/b)(1 − 2/e) |

Dwie uwagi do zeszytu: w zestawie zad. 1 znak siły sprężyny jest odwrócony (w zeszycie G = k/(k − bs)); w kolokwium zad. 1 siła sprężyny wychodzi 24(1 − e^(−t/4)), a nie 12(…), jeśli sprężyna jest zaczepiona w tym samym punkcie pręta co tłumik (y = φ·l).
