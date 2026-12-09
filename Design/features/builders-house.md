# Builder's House: builders repair damaged buildings for free, slowly (sandbox)

> **Status (2026-12-09): BUILT (setup green, a PlayMode probe: a builder mended a cottage 60->120 hp, no wood spent),
> the user has not seen it in Unity.** Model concept C «Каменщик» picked, levels 1-5 APPROVED («Утверждаю»).

## How it is built
- Model: `Tools/blender/builderhouse1.py` (levels; from `builderhouse_concepts.py` C), `builderhouse_install.py` puts
  `BuilderHouse1-lvl1..5` into the models .blend (collection «Строители»), `export_fbx.py` -> Models/Buildings.
  Icons `UI/Icons/BuilderHouse.png` + `_L2.._L5` (render_icons.py, renamed). Renders: `Design/concepts/builders-house/`.
- Data: `buildings.csv` + sheet «Здания» row BuilderHouse (City, 1x1, starts_unlocked 1, workers 1-5, hp 120..600);
  sandbox «Песочница: Здания (Город)» row after Cemetery (price wood/stone, gold at 4-5, build 20..60 s); keys on
  «Песочница: настройки»: `builder_repair_hp_sec_1..5` (5/7/9/11/13), `builder_reach_cells` 1.5, `builder_walk_speed`
  1.4 cells/s, `builder_enemy_cells` 8. Texts `#building_builderhouse`, `#card_what_builderhouse`.
- `BuildingIds.BuilderHouse`, in `OnePerIsland`; shell building in SetupProjectCityScene; card line in BuildingInfoCard.Special.
- `Scripts/Buildings/Builders.cs` (managers object, `builderModel` = VillagerCraftsman1): runs when `Infirmary.Active`
  (sandbox rules). One figure per AssignedWorkers of each operational own house (synced every 1 s), a CitizenWaddle
  villager. Every 1 s a free builder picks the MOST damaged building of the player's on the house's island (another
  builder's target only if nothing else), skipping roads, burning ones (BuildingFire), sites under construction and any
  with an orc/beast/bot unit within builder_enemy_cells; walks a NavMesh path (one reused NavMeshPath) to a spot by its
  edge; works it with a HAMMER (`ToolHammer`, tools.py, approved 2026-12-09; `WorkKind.Hammer` = the pick's stroke, 0.9 s) and `BuildingInstance.MendBy(hp)` (new: free,
  shows the bar, counts PiggyTasks.Repair when whole). Nothing to mend -> back to the house's door.
- Not saved (made again from the workers); not on the minimap.

## Rules the user decided (2026-12-09) -- do not re-ask
- A new building, **5 levels**; **+1 builder per level** (1..5 builders).
- Builders walk the island and **repair damaged buildings FREE but VERY SLOWLY**.
- **Sandbox only** (confirmed). **In the build menu at once** (no Lab unlock).
- Repair is by **hp per second per builder**, by the house's level: **5 / 7 / 9 / 11 / 13 hp/s** (levels 1-5; sheet keys
  `builder_repair_hp_sec_1..5`). Building hp for scale (sandbox, median): lvl1 120, lvl3 300, lvl5 600; Town Hall 400..2000.
- That is the player's choice: pay for a fast repair (the manual «Починить» button stays as it is) or wait for the builders.

## Also built (proposed, the user did not object)
- One house per island (BuildingIds.OnePerIsland, like the Hunter's Hut); builders repair their own island only.
- Builders are residents (workers) of the island; visible villager figures with a hammer.
- Order: most damaged first; burning buildings are the fire crews'; no repair while enemies are near the building.
- The Town Hall is repaired too; ruins are NOT restored (the player's decision).
- Builder repairs count for the piggy-bank task «Почини N зданий».

## Watch out
- The shop booster «Ремонт» (instant, all buildings) keeps its value only because builders are slow.
- Hammer render: `Design/concepts/builders-house/Builder_hammer.png`.

Read with: [building-levels-and-decay](building-levels-and-decay.md) (repair cost), [sandbox-run-systems](sandbox-run-systems.md),
[hunting](hunting.md) (one-per-island hut + worker figures pattern), [hazards-fire-sickness](hazards-fire-sickness.md) (fire crews).
