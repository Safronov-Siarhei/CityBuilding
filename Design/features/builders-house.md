# Builder's House: builders repair damaged buildings for free, slowly (sandbox)

> **Status (2026-12-09): CONCEPT, decided in part, nothing built.** Next: 3 render concepts of the level-1 model
> for approval (models are approved BEFORE they enter the game).

## Rules the user decided (2026-12-09) -- do not re-ask
- A new building, **5 levels**; **+1 builder per level** (1..5 builders).
- Builders walk the island and **repair damaged buildings FREE but VERY SLOWLY**.
- That is the player's choice: pay for a fast repair (the manual «Починить» button stays as it is) or wait for the builders.

## Proposed (not yet confirmed by the user)
- Sandbox only; one house per island (BuildingIds.OnePerIsland, like the Hunter's Hut); builders repair their own island only.
- Builders are residents (workers) of the island; visible figures with a hammer (the workers' tool animation).
- Order: most damaged first; burning buildings are the fire crews'; no repair while enemies are near the building.
- The Town Hall is repaired too; ruins are NOT restored (the player's decision).
- Builder repairs count for the piggy-bank task «Почини N зданий».
- Speed in the sheet (e.g. `builder_repair_hp_share_per_sec`), much slower than the paid repair.
- Unlock: open question (at once, or via the Lab for crystals like the Tax House).

## Watch out
- The shop booster «Ремонт» (instant, all buildings) keeps its value only because builders are slow.
- Model: new, 5 levels + maybe a builder figure; renders to the user first.

Read with: [building-levels-and-decay](building-levels-and-decay.md) (repair cost), [sandbox-run-systems](sandbox-run-systems.md),
[hunting](hunting.md) (one-per-island hut + worker figures pattern), [hazards-fire-sickness](hazards-fire-sickness.md) (fire crews).
