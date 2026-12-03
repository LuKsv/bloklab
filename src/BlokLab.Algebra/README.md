# BlokLab.Algebra

Dokładna (symboliczna) algebra BlokLab: liczby wymierne, wielomiany i funkcje wymierne wielu zmiennych, parser wzorów wpisywanych przez użytkownika oraz wyświetlanie wzorów (tekst, Unicode, LaTeX, MathML).
Projekt nie zależy od niczego, nie używa `double` (poza `BigRational.ToDouble`) i działa w Blazor WebAssembly.

Konwencje matematyczne (postać wyniku, porządek symboli, znak mianownika): [docs/MATH.md](../../docs/MATH.md) §7.
Każdy publiczny typ i składowa ma komentarz XML. Brak komentarza jest błędem kompilacji (`GenerateDocumentationFile`).

## Typy

| Przestrzeń nazw | Typ | Do czego |
|---|---|---|
| `BlokLab.Algebra` | `BigRational` | dokładny ułamek na `BigInteger` |
| | `Symbol`, `SymbolOrder` | nazwa zmiennej (`G1`, `K_p`, `ω_n`, `s`) i porządek wyświetlania |
| | `Monomial`, `Polynomial` | jednomian i wielomian wielu zmiennych; działania, dzielenie, NWD, podstawianie |
| | `RationalFunction` | funkcja wymierna zawsze w postaci skróconej i kanonicznej |
| | `ValueList<T>` | niezmienna lista z równością strukturalną (do rekordów) |
| `BlokLab.Algebra.Parsing` | `ExprParser`, `Expr`, `ParseResult`, `ParseError` | wzór wpisany przez użytkownika → drzewo `Expr` (z błędami po polsku) |
| `BlokLab.Algebra.Display` | `MathNode`, `DisplayBuilder` | drzewo wyświetlania niezależne od formatu |
| | `TextFormatter`, `UnicodeFormatter`, `LatexFormatter`, `MathMLFormatter` | `MathNode` → napis |

## Przykłady

Wszystkie przykłady są sprawdzane testem `ReadmeExamplesTests` (`tests/BlokLab.Algebra.Tests`).

### Liczby

```csharp
BigRational half = BigRational.Parse("0,5");        // przecinek albo kropka
BigRational sum = half + new BigRational(1, 3);     // 5/6
```

### Funkcje wymierne

```csharp
var g1 = RationalFunction.Of(new Symbol("G1"));
var g2 = RationalFunction.Of(new Symbol("G2"));
var h1 = RationalFunction.Of(new Symbol("H1"));

RationalFunction gz = g1 * g2 / (1 + g1 * g2 * h1);   // sprzężenie zwrotne ujemne
// Wynik jest zawsze skrócony; tę samą funkcję zapisaną inaczej rozpoznaje IsEquivalent:
bool same = RationalFunction.IsEquivalent(gz, 1 / (1 / (g1 * g2) + h1));   // true
```

`ToString()` służy do diagnostyki. Do wyświetlania używaj `DisplayBuilder` i formaterów (niżej).

### Podstawianie wartości bloków

```csharp
var s = RationalFunction.Of(Symbol.S);
RationalFunction t = gz.SubstituteAll(new Dictionary<Symbol, RationalFunction>
{
    [new Symbol("G1")] = 1 / (s + 1),
    [new Symbol("G2")] = 2 / s,
    [new Symbol("H1")] = 1,
});                                                    // 2/(s² + s + 2)

BigRational value = t.Evaluate(new Dictionary<Symbol, BigRational> { [Symbol.S] = 1 });   // 1/2
```

### Wzór wpisany przez użytkownika

```csharp
ParseResult result = ExprParser.Parse("K/(T*s+1)");
if (result.IsSuccess)
{
    Expr block = result.Value!;
    MathNode asTyped = DisplayBuilder.FromExpr(block);       // wyświetlanie tak, jak wpisano: K/(Ts + 1)
    RationalFunction value = block.ToRationalFunction();     // wartość do obliczeń
}

ParseResult bad = ExprParser.Parse("1/(s+2");
// bad.IsSuccess == false; bad.Errors[0].Position == 6;
// bad.Errors[0].Message == "Brakuje nawiasu zamykającego „)” do nawiasu „(” na pozycji 3."
```

### Wyświetlanie

```csharp
MathNode node = DisplayBuilder.FromRational(gz);     // postać z docs/MATH.md §7

TextFormatter.Format(node);      // G1*G2/(1 + G1*G2*H1)   (parser wczyta to z powrotem)
UnicodeFormatter.Format(node);   // G₁G₂/(1 + G₁G₂H₁)
LatexFormatter.Format(node);     // \frac{G_{1} G_{2}}{1 + G_{1} G_{2} H_{1}}
MathMLFormatter.Format(node, block: true);   // <math display="block" …><mfrac>…</mfrac></math>
```

### Wielomiany i NWD

```csharp
var p = Polynomial.Of(Symbol.S);
Polynomial gcd = Polynomial.Gcd((p + 1) * (p + 2), (p + 1) * (p + 3));   // s + 1 (w postaci pierwotnej)
```

## Wydajność

Testy z cechą `Category=Perf` (`AlgebraPerformanceTests`) pilnują limitów w Release: normalizacja wyniku Masona dla 10 pętli < 100 ms, 1000 działań na funkcjach wymiernych 3 zmiennych < 500 ms.
