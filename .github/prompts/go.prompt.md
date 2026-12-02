---
agent: agent
description: BlokLab, następny krok planu (protokół GO z AGENTS.md)
---
Wykonaj protokół GO opisany w [AGENTS.md](../../AGENTS.md) (§2 i §3).

Argument: `${input:arg:puste = następny krok; albo 3, EDI, EDI-014}`

- Puste: następny krok (`dotnet run tools/plan.cs -- next`).
- Liczba N: N kolejnych kroków, każdy z osobnym commitem.
- Kod kategorii (np. `EDI`): następny krok z tej kategorii.
- ID kroku (np. `EDI-014`): dokładnie ten krok.

Na koniec krótki raport według szablonu z AGENTS.md §3 i stop.
