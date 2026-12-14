# Czas startu programu (UX-009)

Cel: okno główne gotowe **w mniej niż 2 s** po pokazaniu ekranu powitalnego na typowym komputerze.

## Jak mierzyć
- `BlokLab.exe --czas-startu` (albo `dotnet run --project src/BlokLab.WinForms -- --czas-startu`): uruchamia etapy startu za ekranem powitalnym, buduje okno główne bez pokazywania go i wyświetla raport.
- Przy każdym zwykłym starcie ten sam raport zapisuje się w `%AppData%\BlokLab\czas-startu.txt` (nadpisywany, tylko na tym komputerze, nic nie jest wysyłane).
- Etapy to `StartupLoader` (algebra, przykład z przekształceniami i Cramerem, wzory, czcionki, ustawienia) i budowa okna głównego.

## Pomiar z 14.12.2026 (kompilacja Debug, proces testowy, komputer programisty)
| Etap | 1. start (zimny) | 2. start | 3. start |
|---|---|---|---|
| Wczytuję silnik algebry | 217 ms | 0 ms | 0 ms |
| Rozwiązuję przykład | 1061 ms | 134 ms | 164 ms |
| Przygotowuję wzory | 30 ms | 0 ms | 0 ms |
| Wczytuję czcionki | 15 ms | 1 ms | 1 ms |
| Wczytuję ustawienia | 96 ms | 1 ms | 1 ms |
| Okno główne | 409 ms | 186 ms | 157 ms |
| **Razem** | **1827 ms** | 322 ms | 323 ms |

Zimny start (pierwsze uruchomienie procesu) mieści się w celu, ale z małym zapasem: najdroższy jest etap „Rozwiązuję przykład” (kompilacja JIT silnika). Gdy zimny start przekroczy 2 s na wolniejszym komputerze, pierwszym krokiem jest ReadyToRun dla `BlokLab.Engine` i `BlokLab.Algebra` w wydaniu (WIN-019), a nie usuwanie etapów.
