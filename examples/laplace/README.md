# Zadania wzorcowe działu Laplace’a

Pliki `*.zad` w tym katalogu to zadania z wynikami policzonymi niezależnie od programu (ręcznie, dwiema drogami). Test zbiorczy `LaplaceExampleFilesTests` (projekt `BlokLab.Engine.Tests`) czyta każdy plik, rozwiązuje każde zadanie i porównuje wynik programu z liniami `oczekiwane`.

## Format

Plik `.zad` jest opisany w docs/DSL.md §10.3:

```
# BlokLab zadania 1
tytuł: Wzorce podstawowe
Znaleźć oryginał:
1. F(s) = 1/(s(s+1))
oczekiwane: f(t) = 1 - e^(-t)
Rozwiązać równania różniczkowe:
2. x' + 2x = 4, x(0+) = 1
oczekiwane: x(t) = 2 - e^(-2t)
```

- Pierwsza linia `# BlokLab zadania 1` to wersja formatu; inne linie od `#` to komentarze (tu: skrót obu dróg rachunku).
- Pod zadaniem stoi linia `oczekiwane: nazwa(t) = …` z wynikiem w czasie, zapisanym jak w polu wyniku (`e^(-2t)`, `sin(3t)`, `t·e^(-t)`, ułamki `2/3·…`).

## Jak test porównuje wynik

Nie przez napis, tylko przez równoważność: test liczy różnicę wyniku programu i wyniku oczekiwanego i sprawdza, że jej transformata Laplace’a jest zerem. Dzięki temu `2e^(-2t)(1 + 4t)` i `2e^(-2t) + 8t·e^(-2t)` są tym samym wynikiem.

## Zasada

Linii `oczekiwane` nie wolno zmieniać, żeby test przeszedł (AGENTS.md §5). Jeśli wzorzec wydaje się błędny: pokaż dowód dwiema niezależnymi metodami i poczekaj na decyzję.
