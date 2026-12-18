# Hazards: fire and sickness

> **Status (2026-11-13):** sandbox healer v2 (beds) BUILT; PLAGUE (+ 7-min shield after the banner) + CEMETERY + the dead BUILT (setup green), not seen, untested; lying skeleton Remains1 approved and in. **Earlier (2026-10-21):** shipped 2026-08-19, numbers first-pass and NOT balanced (first playtest:
> 3 dead of illness by day 7 — clearly harsh).
> **Read with:** [building-levels-and-decay](building-levels-and-decay.md), [citizens-and-workforce](citizens-and-workforce.md).

## Rules (decided)
- **Fire chance IS decay** (user's call): a maintained town never burns; repair is fire insurance.
  Spread ignores the neighbour's decay (gaps between districts matter).
- An unattended fire burns `fire_burn_seconds`, eats a chunk of the building and stops. Each
  firefighter in reach (Пожарная бригада `service_radius`) subtracts seconds, floored — recomputed
  from the CURRENT crew. Fire damage goes through `BuildingInstance.TryDamage` (Town Hall lost to fire = defeat).
- **Fires are diced; illness is worked out**: illness chance = base + hungry + no well in reach.
  Sick people leave their jobs. The untreated streak counts days the BEDS WERE NOT CLEARED
  (one healer must not immunise a town of forty). Дом лекаря heals `heal_per_healer_per_day`.
- Well, Healer, Brigade share one per-level `service_radius` column (METRES; Well 16/20/24/28/32 = 8/10/12/14/16 cells since 2026-11-17).
- No sickness while the town settles in (easy start, 2026-10-20). Fires and illness are off in Invasion.
- Saved: sick count, untreated streak, every fire with ELAPSED time (remaining depends on the crew after load).

## Sandbox healer v2 -- BUILT 2026-11-13 (concepts Design/ui/Healer_Concepts.png APPROVED), not seen by the user
The user's rules, SANDBOX ONLY (other modes keep the radius healer above):
- Illness chance unchanged (daily roll). A sick resident leaves his job (another is hired), pays no tax,
  and WALKS to the nearest healer on his island with a free bed, a sickness mark over his head.
- No radius: beds. Beds by level 2/3/4/5/6; healers (workers) 1/2/2/3/3. Several healers on an island: beds add up, nearest free one.
- A free bed is TAKEN THE MOMENT he falls ill (he walks there meanwhile): his death timer stops and
  treatment counts from then (he is on the healer's list). In a bed = never dies. Without a bed a sick resident lives 30 s (the walk counts); a bed freed in time
  goes to whoever fell ill FIRST. No healer on the island = he dies.
- Treatment 60 s per patient, in queue order; as many at once as healers assigned.
- **Easier for a young town (the user, 2026-11-19):** on an island with fewer than `infirmary_small_island` 30 residents a
  sick resident without a bed lives `infirmary_wait_small_sec` 150 s (not `infirmary_wait_sec` 30); and while a healer is
  being BUILT on his island (not upgraded) his clock stands (`Infirmary.WaitFor`, `HealerRising`; the card shows the island's wait).
- A healer with no worker takes nobody (no-worker mark + notice «Назначьте рабочего лечебницы»);
  beds short: notice «На острове не хватает мест в лечебнице».
- Bottom bar on tap: 6 bed slots (empty = a plus / portrait / portrait in a 60 s ring; locked «Ур. N»), no captions under them; sickness mark = a GREEN SKULL + «!» 7th. No bar over the building.
- Numbers on the sheet as per-level columns (beds, workers, 60 s, 30 s).
- Workers: general auto-assignment, BUT the player's manual count has priority for EVERY building
  (lowered 3->1: auto never gives more than 1; set to 0: no-worker mark stays, auto never staffs it).

**How it is built (2026-11-13):**
- `Citizens/Infirmary.cs` (on the managers, `Infirmary.Active` = not Invasion / tutorial / campaign town):
  patients follow `CitizenManager.SickPopulation` (Reconcile), each one a villager figure taken by
  `CitizenVisualsManager.TakeForPatient` (idle first, else off a job -- the place stays wanted); beds
  each frame oldest first to the nearest healer on his island that `Takes` (built, a healer in it,
  beds > 0); in bed the figure walks to `DoorOf` and is hidden; cured -> `ReturnFromPatient`; dead ->
  `KillAgent` (+ HealSick, RecordDeaths, #log_plague_deaths). A healer that loses its last worker
  lets its patients out (back to waiting, fresh 30 s).
- SicknessManager.PassDay: in the sandbox only FallIll; no daily Heal / untreated streak.
- HousePeople.IdleOn and LayOffIslandExcess subtract the island's sick; TaxManager taxes HealthyPopulation.
- Mark: `UI/Icons/SickMark.png` (Tools/ui/sick_mark_icon.py) on `Materials/SickMark.mat`
  (IconBillboard, new `_Ring` property: the red ring left, -1 none).
- Bottom bar: `FocusHireBar.Kind.Healer`, 6 buttons (faces = Hud_Plus / patient portrait / Hud_Lock with
  «Ур. N» band), `rings` = UI/Icons/HealRing.png filled radially.
- Card line `#healer_card` (Infirmary.CardLine via FoodLine); notices `#log_infirmary_full`, `#log_infirmary_no_worker` (once per 20 s per island).
- Data: buildings `beds..beds_5` (HealerHouse 2..6); sandbox tab «Город» `max_workers..max_workers_5` for
  all its 12 rows (HealerHouse 1/2/2/3/3) -- a blank level-1 cell there would wipe the base value;
  economy `infirmary_treat_sec` 60, `infirmary_wait_sec` 30.
- Workers: in the sandbox EVERY workplace is AutoStaffed (lab, healer, brigade too); the player's own
  count caps it (WorkersCapped); emptied by hand = no-worker mark stays, nobody sent.
- SAVED (2026-11-13): `GameSaveData.patients` (PatientEntry: home cell, bed cell, waited, treated,
  order, inside) -> `Infirmary.RestoreFromSave` after the buildings; each gets a figure of his own house
  back (`TakeForPatient(home)`), inside ones hidden at the door. An old save (no list) rebuilds them
  from the sick count with fresh clocks.
- NO RADIUS in the sandbox: «Песочница: Здания (Город)» has `service_radius..service_radius_5` for its
  12 rows -- HealerHouse 0, Well/FireBrigade copy the base (keep them in step with «Здания»).
- Trap: a patient's figure on another island than its healer never walks (no healer there = he dies, by the rules).

## Plague + Cemetery -- DECIDED 2026-11-13 (the user), BUILT 2026-11-13 (not seen, untested)
Plague (sandbox, per island, never spreads to other islands) -- `Citizens/Plague.cs`:
- **Small islands spared (the user, 2026-11-19):** no outbreak unless the island had at least `plague_min_residents` 30
  people (living + this window's dead) AND at least `plague_min_deaths` 7 illness deaths in the window -- before this one
  death on a 10-person island started a plague and stopped its houses.
- Starts when illness killed `plague_death_share` 10% of an island's people within `plague_window_sec`
  300 (Infirmary.Die -> Plague.RecordIllnessDeath).
- While it lasts the island's houses make NO new residents (HousePeople.Update); the rest of the harm
  is the deaths themselves. Notice #log_plague_start «стройте лечебницы»; short of resources -> the
  existing shop offer when placing.
- `plague_banner_share` 40% of the island dead since the outbreak -> the game PAUSES and
  `UI/PlagueBanner` offers to end it: rewarded ad (stand-in: ShopAdStubSeconds) or `plague_end_crystals` 30.
- Ends by itself after `plague_calm_sec` 180 with no illness death on the island (my proposal, not
  objected), or by the banner. Saved (OutbreakEntry).
- SHIELD (the user, 2026-11-13): ended BY THE BANNER (ad or crystals) -> no plague breaks out on ANY
  island for `plague_shield_sec` 420 (7 min, game time; illness deaths meanwhile are not counted);
  notice #log_plague_shield; saved (SaveData.plagueShield). Plague.EndByBanner / ShieldLeft.
- Look: SwampHaze patches (PlagueHaze.mat) over the island's buildings + a CrowFlock (OrcRaidManager.CrowModel).
- BANNER art v2 APPROVED 2026-11-13 (v1, a plain card, was «дёшево»): the Rate window's build --
  wood window over a field of green skulls (3 depths, varied size/turn), the dungeon skeleton
  (MonsterSkeleton, helmet raised so the skull no longer pokes through) at each side, red ribbon
  «Чума!», parchment, green ad button with a play mark, crystals button = ONLY the price + the
  crystal icon (the user: no words). Art: `Tools/ui/plague_banner_art.py <figures folder>` ->
  `Assets/_Project/UI/Plague/*.png + layout.json` + mock-up `Design/ui/Plague_Banner.png`; figures
  `render_icons_3d.py -- figure_skeleton_l|figure_skeleton_r`; prefab part `SetupProjectPanels.BuildPlagueBanner`
  (scale 0.6). `#plague_banner_crystals` is no longer shown (the label is the number).
Cemetery + the dead -- `Citizens/Remains.cs`:
- Every death (any cause) leaves a body where the figure fell (CitizenManager.KillCitizens(n, bodiesLaid)
  -> BodiesOwed -> CitizenVisualsManager drops it; KillAgent drops its own) with a skull mark; each body
  on an island adds `remains_sickness_per_body` +2% to its illness (SicknessManager.FallIllByIsland,
  the sick then taken from that island: Infirmary.Expect).
- A Кладбище (building `Cemetery`, 2x2) on the island takes them by itself, no worker; capacity
  `graves` 20/30/40/50/60 by level (Lab); its 20 grave places fill to its share (Grave1-stone/light/cross).
- Demolishing costs `cemetery_demolish_crystals` 50 (BuildingInfoPanelController).
- Bodies over `remains_notice_share` 10% of the island's residents -> notice #log_remains_build_cemetery.
- Models: Tools/blender/cemetery1.py (levels 1-5 APPROVED), installed by cemetery_install.py.
  Remains1 (lying skeleton, 386 tris) APPROVED 2026-11-13 and exported (Models/Buildings/Remains1.fbx).
- Bodies and graves saved (SaveData bodies / GraveEntry).

## Sandbox fires v2 -- DECIDED and BUILT 2026-11-14 (the user), not seen, no tests
Why: decay is OFF since 2026-10-25, and fire chance WAS decay -> no fire has started anywhere since.
SANDBOX ONLY (other modes: no fires at all).
- Chance: random, every burnable building, `fire_chance_per_day` (~0.5%/game day), x2 when no water
  water near: inside a WELL's own circle (its service_radius, see «Well: one reach»), or within
  8 CELLS (`fire_water_cells`) of the sea / a river / a lake.
- No fires and no illness the first 10 minutes of a run (was 7 for illness).
- **Easier for a young town (the user, 2026-11-19):** an island with fewer than `fire_small_island` 15 burnable buildings
  burns `fire_small_island_mult` x0.3 as often (FireManager.PassDay); NO THUNDERSTORMS before the Town Hall's level
  `storm_from_hall_level` 2 (Thunderstorm, like the torchbearers; `OrcRaidManager.HallLevel` now internal); the FIRE
  BANNER needs `fire_banner_min_buildings` 20 buildings (standing + burnt in the window) AND `fire_banner_min_burnt` 3
  burnt, besides the 15% share -- before, one burnt house in a town of six paused the game.
- Spread ONLY to a burnable building TOUCHING it (no gap); a 1-cell gap stops it. Every 10 s of
  burning, 15% per touching neighbour (was 30%; halved 2026-11-19 with the slower burn so a fire spreads as often as before).
- Never burn: Road, Square, TownSquare, Moat, Bridge, Well, Castle (town hall), FortifiedTower
  (Бастион), FortifiedGate (Барбакан), Lighthouse, Cemetery, Quarry, the mines. Fence, Gate and Tower
  burn only at levels 1-2 (stone from 3). EVERYTHING ELSE burns, Flag and decor (tree, bush, garden) too.
- Burning: 0.7% of max hp per second (~150 s to nothing untended; the user 2026-11-19: was 1.5% ~73 s, too short for a brigade with several fires); a fire STRENGTH 0..100 grows
  +2/s, damage scales with it; each bucket takes 25 off; 0 = out. Destroyed -> ruins (existing rule).
- Orc raids: 1-2 TORCHBEARERS per raid, only from the player's Town Hall level 2: run to the nearest
  burnable building, 3 s to light it (killable meanwhile), then the next (variant A). Model to approve.
- THUNDERSTORM (all maps): every 8-12 min a dark cloud with rain crosses part of the map; every
  15-30 s a 25% strike on the tallest burnable building under it = fire; fires under rain burn half
  as fast. Later maybe a «Громоотвод» research.
- Firefighters: take a bucket, run to the nearest water (well / river / sea), fill 1 s, run to the
  fire, pour; repeat until out; then home.
- Residents: a wandering resident sometimes goes into a burnable building for 5-15 s (hidden); a fire
  starting while he is in kills him; the body lies on the nearest free cell that no building covers --
  a road, Square or TownSquare cell is fine (into Remains / cemetery).
- BANNER like the plague's: fire destroyed ~15% of the player's buildings within 5 min -> pause,
  ad or crystals put out every fire (+ a no-fire shield like the plague's 7 min). CONCEPT FIRST.
- Fire Brigade = variant A (like the Infirmary): no radius, the whole island; the nearest brigade with a
  free firefighter answers; none on the island = nobody puts it out. Levels: firefighters 1/2/2/3/3;
  lvl2 big bucket (40 instead of 25); lvl3 a water barrel at the station (first trip skips the water
  run); lvl4 runners +25% speed; lvl5 prevention -50% fire chance on the island. No worker = mark +
  «Назначьте пожарного». Fire mark over a burning building, notice «Пожар! Постройте пожарную бригаду».

### Built (2026-11-14): code map
- `FireRules` -- Active (sandbox = Infirmary.Active), Burns(b) from buildings `fireproof_level`
  (blank = burns, 1 = never, 3 = from level 3), Touching, WaterNear (60 s cache), NearestWater, OpenGroundNear.
- `FireManager` -- daily roll, `Ignite(b, logKey, force)` (the one way a fire starts; returns null in the
  grace / shield), spread, banner tracking (`RecordBurnt`, `EndByBanner`, shield), crews state machine
  (ToWater/Filling/ToFire via CitizenAgent.MoveTo + ManualMoving, SpeedBonus at lvl4), bucket = scaled cylinder.
- `BuildingFire` -- strength, damage, rain multiplier, FireMark billboard; `FireLook` -- particle flames/smoke
  (Campaign Flame/Smoke mats).
- `Thunderstorm` -- particles cloud + rain, LineRenderer bolt + point-light flash; `RainOver(at)`.
- `ResidentVisits` -- idle figure hidden in a building; `Burned(b)` kills him, body on open ground.
- `Combat/TorchErrand` -- OrcKind.Torchbearer (43, `orc_torchbearer` units row), steered like GiftThief;
  spawned by `OrcRaidManager.SpawnTorchbearers` from hall level `torch_from_hall_level`. Model
  `Models/Orcs/OrcTorchbearer.fbx` from `Tools/blender/orctorch.py`.
- 2026-11-17 (the user, APPROVED): the plague and fire banners' ribbon + parchment moved to the WINDOW's centre (960; they stood at 905,
  55 px left); art re-run, pieces + layout.json regenerated -- lands in the game with the next setup (not built yet).
- `UI/PauseBanner` (base) -> `PlagueBanner`, `FireBanner`; editor `BuildDisasterBanner<T>`; art
  `Tools/ui/fire_banner_art.py` -> `UI/Fire/`. Quiet start: `MigrationManager.HazardGraceRemaining` (saved).
- Traps: the old BurnSeconds tests were deleted (the old fire is gone); the old keys (`fire_burn_seconds`,
  `fire_chance_per_day_at_full_decay` and 5 more) were DELETED 2026-11-14 from code, CSV and sheet.
- Notices (the user, 2026-11-14, «как с чумой»): «Пожар! Постройте пожарную бригаду» -- a tap opens the
  build menu on the brigade's card (`BuildHints.LeadToBuild(id)`; locked = the way to its research in the
  Laboratory); «Назначьте пожарного» -- the camera goes to the brigade and selects it.
- Unlock (the user, 2026-11-14): FireBrigade AND HealerHouse level 1 are open from the start
  (`starts_unlocked 1`) so a fire or plague never waits on research; their levels 2+ still go through the Lab.
- Bucket: `ToolFireBucket` in `Tools/blender/tools.py` (red leather, iron hoops, gold crest, child
  "Water" shown only while full) -- APPROVED 2026-11-14 (render `Design/buildings/FireBucket_review.png`),
  exported to `Models/Citizens/ToolFireBucket.fbx`, FireManager.bucketModel; laid under `CitizenWaddle.Figure`
  like the work tools. The line bolt is still to revisit.

## Code
`Buildings/FireManager.cs`, `Buildings/BuildingFire.cs`, `Buildings/FireRules.cs`, `Buildings/FireLook.cs`,
`Buildings/Thunderstorm.cs`, `Citizens/ResidentVisits.cs`, `Combat/TorchErrand.cs`, `UI/FireBanner.cs`, `UI/PauseBanner.cs`, `Citizens/SicknessManager.cs`, `Citizens/Plague.cs`,
`Citizens/Remains.cs`, `UI/PlagueBanner.cs`,
`Buildings/BuildingInstance.cs` (`TryDamage`).

## Data
economy: `fire_*`, `visit_*`, `torch_*`, `storm_*`, `strike_*`, `hazard_grace_sec`, `sickness_*`, `heal_per_healer_per_day`; buildings `service_radius(_N)`, `fireproof_level`; sandbox FireBrigade max_workers 1/2/2/3/3, radius 0; units `orc_torchbearer`.

## Tests
EditMode `SicknessAndFireTests`; PlayMode `HazardTests`.

## Well: one reach -- DECIDED and BUILT 2026-11-17 (the user), compiled, not seen, no tests
- ONE radius for everything the well does: the per-level `service_radius` (metres in the column):
  16/20/24/28/32 m = 8/10/12/14/16 CELLS (sheet «Здания» + «Песочница: Здания (Город)», both CSVs).
- Sickness: a house is watered when its footprint centre is inside a well's circle (was transform position).
- Fire: a building is "near water" when inside an operational well's circle (was a fixed 8-cell
  footprint gap); sea/river still `fire_water_cells` 8. Firefighters' bucket spot unchanged (nearest well/shore).
- NO effect on food (the old «ждёт ... влияние на еду» comment replaced).
- Visual: placing a well (ghost) and holding a placed one show a thin pale-gold ring like a tower's
  reach + a YELLOW frame on the ground round every building inside it that the well affects
  (houses; in the sandbox also every building that can burn). Wells themselves are never framed.
- Code: `Buildings/WellReach.cs` (WellReach rule helpers + WellReachOverlay, pooled LineRenderers,
  outlines re-found only when the circle moves or every 0.5 s, max 80). Hooked through
  `HarvestRadiusOverlay.ShowFor(.., yard)` (a well routes to WellReachOverlay; every Hide hides both),
  so BuildingPlacer / BuildingFocus / BuildingInfoPanelController needed no new calls
  (the info panel now passes RadiusOf(data, level) instead of HarvestRadius).
- Trap: earlier notes called 14/18/24 "cells" -- they were METRES (7-17 cells).

**2026-11-19:** the fire bucket's WATER floated off the bucket: the FBX gives the grandchild `ToolFireBucket-Water` (and `ToolRod-Catch`) a stray turn+offset (checked by importing the FBX in Blender); `FireManager.Bucket` / `CitizenWaddle.Tool` reset its local transform to identity (its mesh is pivoted like the Swing's). Not seen.

**Fire banner compensation (the user, 2026-11-19), in the code, NOT through setup yet, not seen:**
- The «Пожар!» banner, once paid for (ad or crystals), also gives back `fire_comp_share` 0.5 of the restore price (`BuildingRuin.RestoreCostOf`) of every building THIS fire took down.
  - Episode = burn-downs each within `fire_banner_window_sec` of the one before (`FireManager._episode`, `Compensation()`).
  - Paid in `EndByBanner` via AddOverCapacity, log `#log_fire_comp`.
- In the game: the PLAQUE (mock-up APPROVED «Утверждаю», 2026-11-19).
  - `SetupProjectPanels.BuildDisasterBanner` builds an empty «Compensation» plaque for the FireBanner only: card sprite tinted, outline, top at y 456 of the reference.
  - `FireBanner.OnShown` fills it: the label = `#fire_banner_comp` formatted empty; then the numbers + `ResourceIconLibrary` icons, 4 to a row, wrapping.
  - The plaque grows down from its top, and the banner's words move up to 384..446 while it shows.
  - No compensation: no plaque, and the words stay where they were.
- Mock-up of the wanted look (the user picked variant 1, 2026-11-19): `Design/ui/Fire_Banner_Comp.png` — under the text a plaque, «+ на отстройку:» on its own line, then the numbers and resource icons 4 to a row, wrapping (up to 7 kinds: wood, stone, coins, the three bars...). WAITING for the user's approval; then the plaque gets built in the banner prefab.

**2026-11-20 (the user: a fire out in 2 s, three times):** `FireManager.Arrived` counted a firefighter who merely STOPPED as arrived wherever he stood, so a walk that never started filled and poured at once. Now: arrived within 0.7 m, or stopped within 4 m (a door in the footprint, the water's edge); stopped farther he is sent again once a second and let go after 8 s (`Crew.Stuck`). Not seen.

## 2026-11-22: Infirmary bed buttons
- The patient's face is clipped by a circle_mask `FaceMask` (0.74 of the button) and the treatment ring is centred on
  the round button's disc (+3, not +8: round.png is 192x202 with a 10 px shadow) at 0.86 of the button, inside the
  rim -- the faces stuck out and the ring was thicker on one side (SetupProjectHud, FocusHireBar Healer).


## Playtest 2026-12-09 (built, setup x2 green, not seen)
- A fire goes out (with the «потушен» notice) once the building is upgraded to its `fireproofLevel` (BuildingFire.Update).
- A ruin restored (BuildingRuin.TryRestore) gets `BuildingInstance.NoFireUntil` = build time + `fire_restore_grace_sec` (300); `FireRules.Burns` refuses it till then. Not saved.

- 2026-12-13 (the user's playtest): `fire_spread_every_sec` 10 -> 30 (a touching neighbour catches ~28% in a minute instead of ~62%; `fire_spread_chance` stays 0,15).

## 2026-12-18: cemetery demolish 25
cemetery_demolish_crystals 25; the demolish dialog shows «Цена 25 [crystal]» (CostRowBuilder.BuildCrystals), no
sentence; the card's small «Снести кладбище — N кристаллов» line is gone. Its early role: not changed.
