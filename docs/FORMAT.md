# Format pliku schematu BlokLab

Schemat zapisujemy jako UTF-8 JSON. Pierwsze pola identyfikują format i jego wersję:

| Pole | Znaczenie |
|---|---|
| `format` | Stała wartość `bloklab-diagram`. |
| `version` | Wersja całkowita formatu; obecnie `1`. |
| `title` | Tytuł zadania; pusty tekst oznacza brak tytułu. |
| `elements` | Elementy w kolejności dodania. Każdy ma `kind`, `id`, `name` i pozycję siatki `x`, `y`. |
| `wires` | Połączenia w kolejności utworzenia: Id przewodu, port źródłowy i docelowy, punkty pośrednie oraz opcjonalna etykieta. Port zawiera Id elementu, kierunek (`Input`/`Output`) i indeks od zera. |
| `values` | Wartości parametrów, jako tekstowe wyrażenia pod kluczami nazw symboli. |
| `expectations` | Oczekiwane transmitancje: `outputName`, `inputName`, `expression` oraz `mode` (`Symbolic` albo `Numeric`). |
| `versions`, `activeVersion` | Opcjonalne (wersje dokumentu: Zadanie, Krok 1, …). Zwykłe pola opisują pierwszą wersję (zadanie), `versions` to lista kolejnych: `name` i `diagram` (taki sam obiekt jak główny). `activeVersion` to numer aktywnej wersji (0 = zadanie). Stare pliki bez tych pól wczytują się jako dokument z jedną wersją. |

Rodzaje elementów (`kind`): `input`, `output`, `block`, `sum` i `branch`. Blok może mieć `value` i `orientation`. Sumator ma `orientation` oraz uporządkowaną listę `inputs` z polami `sign` (`Plus`/`Minus`) i `side` (`Left`, `Top`, `Bottom`, `Right`). Kierunek to `Right`, `Left`, `Up` albo `Down`. Współrzędne są całkowitymi jednostkami siatki, nie pikselami.

## Przykład

```json
{
  "format": "bloklab-diagram",
  "version": 1,
  "title": "",
  "elements": [
    { "kind": "input", "id": "e1", "name": "U", "x": 1, "y": 2 },
    { "kind": "output", "id": "e2", "name": "Y", "x": 3, "y": 2 }
  ],
  "wires": [
    {
      "id": "w1",
      "fromElementId": "e1",
      "fromDirection": "Output",
      "fromIndex": 0,
      "toElementId": "e2",
      "toDirection": "Input",
      "toIndex": 0,
      "waypoints": []
    }
  ],
  "values": {},
  "expectations": []
}
```

## Wersjonowanie i migracje

Zmiana zgodna wstecznie, która nie zmienia znaczenia istniejących pól, może pozostać w tej samej wersji. Pole `expectations[].mode` jest opcjonalne przy odczycie starych plików; jego brak oznacza `Symbolic`. Zmiana wymagająca innej interpretacji lub struktury danych dostaje nowy numer wersji. Czytnik sprawdza `format` i `version`; nieznanych formatów ani wersji nie konwertuje po cichu. Obsługę nowej wersji należy dodać jawnie wraz z migracją danych do modelu Diagram. Eksport zapisuje bieżącą wersję.
