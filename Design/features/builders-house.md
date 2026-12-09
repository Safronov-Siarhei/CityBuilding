# Builder's House: builders repair damaged buildings for free, slowly (sandbox)

> **Status (2026-12-09): CONCEPT, nothing built.** Level-1 model concepts A «Плотницкая» / B «Леса» / C «Каменщик»
> sent; the user picked **C**. Levels 1-5 (`Tools/blender/builderhouse1.py`) sent for approval:
> `Design/concepts/builders-house/BuilderHouse_levels.png` (concepts: `BuilderHouse_concepts.png`, `builderhouse_concepts.py`,
> rendered by render_levels.py). Plot 1x1, City (orange roofs). Waiting for approval of the levels.

## Rules the user decided (2026-12-09) -- do not re-ask
- A new building, **5 levels**; **+1 builder per level** (1..5 builders).
- Builders walk the island and **repair damaged buildings FREE but VERY SLOWLY**.
- **Sandbox only** (confirmed). **In the build menu at once** (no Lab unlock).
- Repair is by **hp per second per builder**, by the house's level: **5 / 7 / 9 / 11 / 13 hp/s** (levels 1-5; sheet keys
  `builder_repair_hp_sec_1..5`). Building hp for scale (sandbox, median): lvl1 120, lvl3 300, lvl5 600; Town Hall 400..2000.
- That is the player's choice: pay for a fast repair (the manual «Починить» button stays as it is) or wait for the builders.

## Proposed (not yet confirmed by the user)
- One house per island (BuildingIds.OnePerIsland, like the Hunter's Hut); builders repair their own island only.
- Builders are residents (workers) of the island; visible figures with a hammer (the workers' tool animation).
- Order: most damaged first; burning buildings are the fire crews'; no repair while enemies are near the building.
- The Town Hall is repaired too; ruins are NOT restored (the player's decision).
- Builder repairs count for the piggy-bank task «Почини N зданий».

## Watch out
- The shop booster «Ремонт» (instant, all buildings) keeps its value only because builders are slow.
- Model: new, 5 levels + maybe a builder figure; renders to the user first.

Read with: [building-levels-and-decay](building-levels-and-decay.md) (repair cost), [sandbox-run-systems](sandbox-run-systems.md),
[hunting](hunting.md) (one-per-island hut + worker figures pattern), [hazards-fire-sickness](hazards-fire-sickness.md) (fire crews).
