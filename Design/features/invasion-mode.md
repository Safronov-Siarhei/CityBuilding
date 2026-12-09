# Invasion mode («Нашествие»)

> **2026-10-25:** people (`Citizens/HousePeople`, was InvasionPeople), heroes (`Combat/HeroRoster`), timed build/upgrade, repair, the card, hire bar, portraits and minimap are SHARED with the sandbox now -- [sandbox-run-systems](sandbox-run-systems.md).

> **Status (2026-10-22):** in progress. Done: the Invasion map `Inv1` (base island halved to ~16 m),
> «В бой» starts a run, the King hero (model, jointed animation, XP/levels/respawn), the run's economy
> (6 houses × 3 people, 9 buildings, wood/stone prices, no food/tax/happiness), the King's portrait
> (top-right) + tap select + guard-the-base with no order, orc WAVES down the three lanes (countdown,
> breather, lanes open one by one, gold for kills and waves), the JUNGLE (wolf/bear/troll camps at the
> "monsters" spots, the giant boss, respawn stronger with the waves, healing shrines, the boss's
> resources + blessing), the ROUND ORC CAMPS (two rings of wall with open gates, towers, totems,
> spawners, storehouses, an unclosable portal, a refilled garrison; waves march out of the portal),
> the SCORE + LOCAL records (waves² + giant + camp buildings; day = best 5 runs, week/month = sums
> of days; written only when the castle falls; end panel + the menu hub show them).
> The user's first playtest (2026-10-22) fixed: tougher wave orcs (×inv_orc_health_mult) with health
> bars, flag order marker, more island trees, a 40 m minimap following the view with blinking «!» at
> the attack, «+N» over yards, one sawmill + one quarry, the King reveals fog and guards whenever he
> is not selected (no guard button). Playtest 2: fog round the King closes behind him, every orc /
> beast figure turned 180° and orcs face where they walk, smooth sliding minimap, King's return
> (camera + light + log), orc body animation (OrcBodyAnimator) and fall-and-sink death (OrcCorpse),
> no Laboratory gate on picking a run building, mouse places the offered fence piece, plain gates
> don't shoot (sheet), run walls sturdier (×4, now written straight into the invasion tab) and only broken when in the way, orcs kill
> citizens, harder waves. Playtest 3: TIMED BUILD + UPGRADE (ConstructionSite; nothing works meanwhile;
> hammer labels), limited cards greyed «1/1», flat harvest distance + gatherable-node rings, «Где» selects,
> heart/shield health bars, coin popups, more island wood / less stone; building selection (BuildingFocus)
> is a shared feature now. Playtest 4: «!» hides under the card, orc chases (soldier/citizen/prisoner)
> keep to the NavMesh (`OrcUnit.Chase`: straight while NavMesh.Raycast is clear, else a route), health
> bar layers in a fixed render queue, Inv1 stone where the user drew it, wave orcs ×0.7 damage
> (`inv_orc_damage_mult`) and health 4.2, castle reach ×`castle_attack_range_mult`.
> Playtest 5: yard workers drop their node claim while the yard rests (they stood idle after an
> upgrade), killed workers are replaced (`RefillShortBuildings`), one quarry again (since 2026-10-23: two of each, `max_count`),
> run boulders ×`inv_stone_reserve_mult` (`ResourceNode.ScaleStock` in BeginRun), `inv_wood_per_harvest` / `inv_stone_per_harvest` (1 each; one shared key until the user split it, 2026-10-24).
> Heroes (2026-10-23): the King, let go of after an order, stands `hero_return_wait_sec` then guards
> (`KingHero.ReturnIn`); his 4 SKILLS (`Combat/HeroSkills.cs`, rows `skill_<hero>_<skill>_*` read by
> `BalanceConfig.HeroSkills`; `SoldierUnit.Shield/Enrage`, `HeroBlessing` checked in BuildingInstance.TryDamage,
> SoldierUnit.TakeDamage, OrcUnit.HuntCitizen) and the bottom-centre `UI/HeroSkillBar.cs` + `UI/HoldTooltip.cs`
> (built by `SetupProjectHud.BuildHeroSkillBar`; icons `UI/Glyphs/Skill_<skill id>.png`, drawn by
> `Tools/ui/make_skill_icons.py`). QUEEN + CAPTAIN: `Combat/Hero.cs` (was KingHero; any hero, `HeroBalance`
> rows `<id>_*`, Queen's flee via `SoldierUnit.Retreat`), `SoldierType.Queen/Captain` (`SoldierStats.IsHero`),
> `ArmyManager.SpawnHero/SpawnSummons/Dismiss` + `SummonedLifetime`, `HeroAuras` (Сила), `CitizenMilitia`
> (Боевой дух), `BuildingInstance.Shield` (Спасение), `HeroSkills.TryCheatDeath` (Бессмертие);
> `InvasionMode.Heroes/HeroOf/CanBuy/BuyHero`; `UI/CastleHeroCards.cs` (built by
> `SetupProjectPanels.BuildCastleHeroCards`), `UI/HeroPortraitController.cs` (was KingPortraitController,
> one per hero, stacked). Models `Tools/blender/heroes2.py` -> Models/Heroes; portraits
> `render_portrait.py ... [size] [head_z]`. Playtest 6 (2026-10-23): the WHOLE MODE'S BALANCE on the
> sheet's `invasion` tab (see «Balance» below), 2 sawmills + 2 quarries (`max_count`), Barracks soldiers
> hired for gold with no Laboratory and guarding the base on their own (`Invasion/InvasionGarrison.cs`,
> `inv_soldier_guard_radius`), soldier health bars, heroes and soldiers fall as figures (`OrcCorpse.LeaveCopy`),
> towers ×1.5 range (run `defence_attack_range_meters` 9), orcs never path through a gate when chasing
> and break the blocker (`OrcUnit.Chase`/`BreakThrough`, `NavRoute.AreaMask`), gates turn into a fence
> line (`BuildingPlacer.GateTurnInAFence`), fence level 2+ is stone, no army panel in a run, the quarry
> man no longer sticks on a house corner. Playtest 7: melee orcs hit a building only at its wall
(`OrcUnit.CanStrike`, economy `orc_melee_reach_meters`) and break the nearest WALL first; orc routes aim
at the nearest NavMesh point (no straight line through a gate); the build-menu cards hand over the
run's copies (`BuildingPlacer.Resolve` -- the 2+2 limit and the tab's prices really apply now); recruits
step out where they can walk to the castle (`ArmyManager.OpenGroundNear`); stone all over Inv1. Playtest 8
(2026-10-24): EACH PORTAL HAS ITS OWN WAY (`Combat/OrcLane.cs`, laid once by `InvasionWaves.LayLanes` half
a second into the run, over the bare map): wave orcs keep to it (`OrcUnit.FollowLane`/`WalkTheLane`), break
what is built ACROSS it (`BuildingOnTheLine`), take a way round only when it is at most
`inv_lane_detour_meters` longer, walk through the gap they made (`_laneBreach`), may chase anyone anywhere
and come back to it; the Дом лекаря heals the run's wounded in its service_radius when manned by its one
worker (`Invasion/InvasionHealing.cs`, `inv_healer_heal_share(_per_level)`). The RAIDING PARTY: with every
`inv_raid_party_every`-th wave, out of a random portal, 5 raiders + 2 throwers of the wave's strength break
the player's buildings beyond `inv_raid_party_base_radius` of the castle, nearest first, then walk home and
vanish (`OrcUnit.RaidOutsideTheBase`/`Raid`, `InvasionWaves.SendRaidParty`/`RaidParty`); not part of the
wave, pays like any orc, not sent when nothing stands out there. Its own purple «!» on the minimap (`MinimapAttackAlerts.partyMark`). The ROAD is in the run's menu with its own invasion-tab row. A run's BUILDINGS are the invasion tab's rows and nothing else (the user, 2026-10-24: the modes must not touch): `BalanceImporter.InvasionTab.LayOver(..., wholeRow: true)` empties every sandbox column the tab lacks; EditMode `InvasionTabTests` demand a row per run building and every column a run reads. Units and keys still fall back to the sandbox. Build/upgrade TIME is per building by hand: `build_sec`, `build_sec_2..5` -> `BuildingLevelStats.buildSeconds` -> `InvasionRules.BuildSeconds(data, level)` (the old price formula and its `inv_build_sec_*` keys are gone). Trap (chased 2026-10-25): `AnOrc_BreaksTheWallBeforeTheTowerBehindIt` and `AFenceLaidBetween_…` flaked -- the garrison's soldiers drew the orc off (both now deactivate every SoldierUnit), and an orc standing off the tower's CORNER had the fence laid beside it, not between (the fence test now fences both cells by that corner). 5/5 green after. Barbican arms (user's option A, 2026-10-25): `Buildings/GateArms.cs` + 4 hidden wrappers in the FortifiedGate prefab (`SetupProjectGateArms.AddGateArms`, model `Tools/blender/fortifiedgate1_arm.py` -> FortifiedGate1-Arm.fbx, a stone_wall_arm stub centre->+X edge); `FenceNetwork.RegisterArms` re-shapes them with the end cells' side neighbours. Test `TheBarbicansEnd_TurnsTowardAFenceBesideIt` (+ photo barbican-arm). UI 2026-10-25 (user sketches): the run is started from the menu hub with a THEME (spring/summer/autumn/winter = Inv1 in that season, New Year = Inv2; `GameSettings.InvasionTheme` -> `InvasionMode.RunMapId`, season via `GameSessionIntent.NewGameSeason`); a period's points (day/week/month) are now the sum of its best `inv_runs_per_day` RUNS (`InvasionRecords.TopRuns/PeriodPoints`; week/month used to sum day points); hiring moved off the cards to `UI/FocusHireBar` beside the bottom «!» (Barracks soldiers, castle heroes); a run has its own building card `UI/RunBuildingCard` -- see hud-and-ui. Playtest 2026-10-25 (3): the jungle ridges' GORGE was a 2-3 m floor between steep walls, impassable (`invasion1.py` RIDGE_GAP 0.12 -> 0.17 = 8 m+ floor; Inv1 and Inv2 re-exported; test `TheGorge_ThroughEachRidge_IsWalkable`); a skill's light on the hero (`RespawnFlash.Play(Transform)`) follows him; the barracks line in a run reads `#army_summary_run` (no upkeep; charging was already off); a melee soldier/the King chasing an ordered orc out of reach strikes an orc AT HAND instead (`SoldierUnit.OrcAtHand`, in the retarget) -- he used to walk past a crowd hitting none (test `TheKing_HemmedIn_StrikesTheOrcsWithinReach`, failed before; `TheKing_InACrowd_KeepsStriking_AfterHisSkills` passed before -- the skills themselves were not the fault). Playtest 2026-10-25 (2): a house holds its level's `housing_capacity` from the run's Hovel row (3..7; `InvasionPeople.PlacesOf`; key inv_people_per_house deleted); run repair = (build + paid upgrades, wood/stone) × repair_cost_fraction × missing health share, ceil (`InvasionRules.RepairCost(data, level, missing)`); `#building_recruit` = «Нанять»; `OrcCampBuilding` shows a `BuildingHealthBar` when hit; `Core/StuckEscape` (SoldierUnit.WalkTowards, OrcUnit.Step, CitizenAgent.OnStuck): a walker that barely moves and stands > 0.25 m off the NavMesh passes through to the nearest NavMesh point, collider off meanwhile; ON the mesh against a wall it is left alone (orcs must break fences). Tests `AnUpgradedHouse_HoldsOneMore`, `AUnitWalledInByBuildings_WalksOut` (seam between two barracks; failed without the fix), `ADamagedBuilding_IsMendedForWoodAndStone` (price follows damage). Playtest 2026-10-25: reach is a round disc (`HarvestRadiusOverlay`: fill + edge; `RadiusOf` = harvest radius, else service radius -> the healer's house shows its heal radius) on placing and on focus; `ProductionBuilding.WantedWorkers` (player's count; `LayOffWorker` keeps it) + `CitizenManager.RefillWantedJobs` (run only, on AddCitizens) put the next idle islander back into ANY workplace that lost a man; a melee orc re-targets `BuildingInTheWay` (a building nearer than its target's wall, the target's way) on every swing. Tests `AFenceLaidBetween_TakesTheOrcsBlowsOffTheTower`, `AWorkplaceThatLostItsMan_GetsTheNextOne` (both failed on broken code), `Photograph_TheReachDiscs`; limit tests read max_count from the sheet. Hovels upgrade for health only (user: keep). Building may cost GOLD (invasion tab `cost_gold` -> ResourceType.Gold -> paid in Coins by `InvasionRules.BuildCost`, as upgrades are); repair never takes gold. The build cards show the RUN's price (`BuildingCategoryPanel.ShowRunPrice`; SetupProject bakes hidden Wood/Stone/Coins chips on every card). Card prices (user's choice A, 2026-10-24): two per row, a third on a second row, one row centred between the name and the card's foot (`UI/CardPriceRows.cs`, built in `SetupProjectTheme.CreateHotbarCard`; the picture is 86 px now, was 106). Next: online leaderboard (service not
chosen), more playtests.
> **The authoritative record is `Design/Invasion.md`** (Russian): the user's answers in four rounds,
> how it works now, the plan and a changelog. Read it before touching the mode and append to its log.
> **Read with:** [army-and-soldiers](army-and-soldiers.md), [maps-and-terrain](maps-and-terrain.md),
> [orc-raids-and-portals](orc-raids-and-portals.md).

## First visit + the run's chain (the user, 2026-11-29; BUILT, setup x2 green 2026-11-29, not played)
- **First visit straight into a run** (like the sandbox's SandboxHistory): `Core/InvasionHistory` (`invasion.played`, Prefs ->
  cloud; or any run record on the phone). `MainMenuController.ChooseMode(Invasion)`: not signed in -> the «Доска славы»
  banner first («Позже» = back to the modes, the user's choice); then `EnterInvasion`: never played -> `StartInvasion` on
  the current theme, no hall; played -> the hall. `StartInvasion` marks the flag.
- **Every run opens with a chain**: the Sawmill, then the Quarry into the hand (`BuildingPlacer.RunChainIds`, the sandbox's
  start-chain code), FREE and standing at once (the user's choice), hint lines `#chain_hint_Sawmill/_Quarry` (sheet «Тексты:
  здания и ресурсы» rows 179-180). Begun by `InvasionMode.BeginRun` (`BuildingPlacer.BeginRunChain`), not by the placer's
  one-second check. The FIRST WAVE CLOCK IS NOT HELD (the user's choice): `inv_first_wave_sec` runs from the start.
  A chain building counts toward `max_count` (Sawmill/Quarry 3 in a run).
- Risk: PlayMode Invasion tests now start with the Sawmill in hand (`IsPlacingMandatoryBuilding`) -- a test that selects or
  places buildings may need `ClearSelection` / to place the links first.

**Analytics (2026-12-07):** `Invasion/InvasionAnalytics.cs` + hall/sign-in/prize events; list in analytics.md.

## In one paragraph
Endless defence of a base island against ever-stronger orc waves, played as the King-hero. Dota-like
map: the island behind a river ring, three earth causeways (not plank bridges) and lanes out to three
round orc camps, jungles with monster camps between them, a boss lair. Simplified economy: gold
(kills, waves), wood, stone, people. Score grows faster than the wave number (10→100, 20→400, 30→900);
daily/weekly/monthly ladders; an interrupted run ends and costs points. Lose = the castle falls.
No pause, no speed-up, no autosave, no ore veins, no sandbox raids/illness/fires in a run.

## Balance (the sheet's `invasion` tab, 2026-10-23)
Three stacked tables, each opened by a header row: `building` (buildings-tab columns + `max_count`),
`unit` (units-tab columns), `key` (key/value/comment). A building/unit row REPLACES, for a run, the
cells of the columns its table has (empty = empty: a level repeats the one below, a price is 0); a price
prefix the table has (`cost_`, `upN_`, `recruit_`) makes the table the whole price. Keys replace
economy's for the run or add run-only ones; ALL run-only keys (`inv_*`, `king_*`, `queen_*`, `captain_*`,
`hero_*`, `mon_*`, `skill_*`) live here, not in economy -- the sandbox config gets them too (so EditMode
tests read them), the overrides of sandbox keys stay the run's.
`Editor/BalanceImporter.InvasionTab` → `Resources/BalanceConfigInvasion.asset`; `BalanceConfig.Instance`
is it while `GameSessionIntent.NewGameIsInvasion || InvasionMode.IsActive` (`BalanceConfig.Run`/`.Sandbox`
for both). `InvasionMode.Awake` swaps the placer's catalogue for COPIES (`ForRun`: Instantiate +
`BuildingData.ApplyBalance(run row)`), so building numbers need no SetupProject run. Sheet gid 1941808734;
`BalanceSheetSettings.invasionCsvUrl` (published as CSV 2026-10-23, same publication id as the other tabs; Pull checked: 11 buildings, 9 units, 228 keys).

## Code
`Scripts/Invasion/InvasionMode.cs` (turns sandbox systems off, places castle, towers at the
causeways, the King), `InvasionRules.cs` (the 9-building menu, wood/stone prices, upgrades also take
gold, repairs, nothing waits on the Laboratory or decays), `InvasionPeople.cs` (houses respawn a person
every 15 s while people < places; a burnt house loses its places for good);
`InvasionWaves.cs` (the wave clock: first wave, breather, overtime; lanes out of the map's `CampSpots`; the ramp as pure statics `LanesAt`/`OrcsPerLane`/`OrcLevel`/`KindAt`/`IsBossWave`; gold for
every `OrcUnit.Died` in a run and per wave; spawns through `OrcRaidManager.SpawnOrcOfKind`, which works
with the raid manager disabled), run orcs target the castle (`OrcUnit.AcquireTarget`: a building only
within `inv_orc_building_radius`; `OrcUnit.Target` exposed for tests), the wave line under the resource
bar (`UI/SettlementStatusController` shows it instead of the day in a run);
`InvasionCampLayout.cs` (the round camp's plan, pure: rings, gates at angle 0, buildings by angle
and radius, `ToWorld`), `InvasionOrcCamp.cs` (builds a camp at a `CampSpots` point facing the castle
through `OrcRaidManager.SpawnLooseCampBuilding`/`SpawnRingGate`/`SpawnPortalLook`/`SpawnRingGuard`
(in `OrcRaidManagerCamps.cs`); garrison refill by surviving spawners; `WaveExit`; `Tick(dt)` public),
`InvasionWaves.Begin(exits)` takes the camps' exits;
`InvasionJungle.cs` (camps at `SpotsOf("monsters")` by spot level, the lair at `boss`, shrines at
`shrine`; monsters are `OrcUnit` kinds `Wolf/Bear/Troll/Giant` (`OrcUnit.IsMonster`) put on guard with
`SetGuardPost(null, post, radius)`, stats from `BalanceConfig.MonsterUnit` (economy `mon_<id>_*`);
respawn + level from `InvasionWaves.WavesSurvived`; boss reward + `KingHero.Empower`; `Tick(dt)` public
for tests), monster models wired into `OrcRaidManager` (`wolfModel`… by `SetupProjectOrcs`), the shrine
model into `InvasionMode.shrineModel`;
`InvasionScore.cs` (the run's points, listens to `OrcUnit.Died` for the Giant and
`OrcCampBuilding.OnDestroyed` except Palisade/Gate; `Finish()` idempotent, called on
`GameOverManager.OnGameEnded` and by the end panel), `InvasionRecords.cs` (device file
`invasion_records.json` in persistentDataPath, each day's best runs, pruned after 62 days; pure statics
`DayPoints`/`WeekPoints`/`MonthPoints`; tests set `FilePathOverride`), `UI/GameOverController.ShowRunEnd`
(«Замок пал» + waves/points/today), `UI/InvasionHubController.cs` (menu hub numbers + day/week/month tabs,
built in `SetupProjectMainMenu.BuildInvasionPanel`);
`UI/MinimapAttackAlerts.cs` (the blinking «!», from `InvasionWaves.TryLaneFront`), `UI/RunClockLabel.cs` (the run's time on a plaque over the minimap ring's foot, «m:ss»/«h:mm:ss», from `InvasionScore.RunSeconds` -- game time, stops at the end; the user 2026-10-28), the inventory's sack is hidden in a run (`UI/SandboxOnly`), and the "Волна N" / "День N" line stands on a HUD plaque (`SettlementStatus` is the plaque now, its Text the child "Label"; ink OnPlaque) -- the user 2026-10-28,
`UI/ResourceGainPopups.cs` («+N», on `CitizenVisualsManager.Delivered`; every mode),
`UI/MoveOrderMarker.ShowFlagFor` (army orders plant the citizens' flag), `OrcUnit.Toughen`/health bar
(`BuildingHealthBar.CreateFor(unit, height, width)`), `InvasionRules.AtLimit`/`LimitOf` (`BuildingData.maxCount` from the invasion tab: two sawmills, two quarries; the card greys with «2/2»),
`Buildings/ConstructionSite.cs` + `UI/ConstructionLabels.cs` (timed build/upgrade, `InvasionRules.BuildSeconds`);
`Combat/KingHero.cs` (XP = health of any enemy falling within `king_xp_radius`, levels, respawn at the
castle, `Guarding`: attacks orcs within `king_guard_radius` of the castle until a player's order —
`ArmyGroup.PlayerOrdered`), `UI/KingPortraitController.cs` (portrait, tap-select; built
in `SetupProjectHud.BuildKingPortrait`, face `UI/Icons/PortraitKing.png` from `render_portrait.py`), `Combat/FigureAnimator.cs` (stand/run/strike without an Animator), `SoldierType.King` (own
group, outside the army cap); entry `MainMenuController.StartInvasion` →
`GameSessionIntent.NewGameIsInvasion`. Map spots by kind: `MeshMapDefinition.SpotsOf(kind)`
(`monsters`, `boss`, `shrine`, `bridge`); the orc camps are NOT among them — they are `CampSpots`.

## Data
economy `inv_score_wave_sq`, `inv_score_boss`, `inv_score_camp_building`, `inv_runs_per_day`;
localization `#invasion_you`, `#over_inv_*`; economy `king_*`, `inv_*` (waves: `inv_first_wave_sec` … `inv_orc_building_radius`); localization
`#unit_king`, `#hud_inv_wave`, `#hud_inv_wave_in`, `#log_inv_wave`, `#log_inv_wave_survived`,
`#log_inv_boss_slain`, `#log_inv_boss_back`; economy `mon_*` and the jungle's `inv_*` (camps, respawn,
guard radii, monster gold, shrine, boss reward and blessing), `inv_camp_*` of the round orc camps.
Blender `wild.py` → `Models/Wild`; `orcringcamp1.py` → `Models/Orcs` (OrcRingWall, -Ruin, OrcRingGate). Blender: `Tools/blender/invasion1.py`,
`render_invasion1.py`, `heroking.py` (jointed; export routes `Hero*` to `Models/Heroes`).

## Tests
PlayMode `InvasionTests` (waves: countdown + one lane + HUD line, every lane reaches the castle,
run orcs go for the castle, a wave beaten off pays and starts the breather); EditMode
`InvasionWavesTests` (the ramp), `InvasionJungleTests` (camp kinds, growth, the bite); PlayMode jungle:
a camp per spot with its beasts, monsters hold their ground, a wiped camp returns stronger, the
shrine heals, the boss pays and blesses; round camps: buildings + garrison + no portal, walls block
and the waves get out, a fallen spawner sends no more of its kind; EditMode `InvasionCampLayoutTests`.
Playtest fixes: `TheKing_LetGo_GoesBackToGuardTheBase`, `WaveOrcs_AreTougher_AndShowTheirHealth`,
`ARun_HasTwoSawmillsAndTwoQuarries`, `QuarryMen_GetToTheirRocks_PastTheHouses`, `TheRun_PlaysOnTheInvasionTab`, `BarracksSoldiers_AreForGold_AndGuardTheBaseOnTheirOwn`, `AFallenHero_GoesDown_AsAFigure`, `AnUpgradedFence_IsStone`, `AnOrc_DoesNotWalkInAtAGate_ItBreaksIn`; EditMode `GateTurnTests`. Score: PlayMode `TheCastleFalling_EndsTheRun_AndWritesItsPoints`; EditMode `InvasionRecordsTests`
(waves², best 5 a day, week from Monday, month).

## Traps
- A run's BuildingData are runtime COPIES (`InvasionMode.ForRun`), not the assets: compare by
  `buildingName`, never by reference to an asset. Anything wired to an ASSET (the build menu's
  `HotbarButtonHandler`) must go through `BuildingPlacer.Resolve` -- the cards did not, and the run's
  limit and prices were skipped in play while every test (which takes `PlaytestWorld.Building`) passed. A component attached at generation (DefensiveBuilding
  only where a sandbox level has `defense > 0`, ProductionBuilding only with workers) is not added by a
  run row -- giving defence in the invasion tab to a building that has none in the sandbox does nothing.
- `BalanceConfig.Instance` is the run's config from the menu's «В бой» on: a PlayMode test that sets
  `NewGameIsInvasion` and never loads the scene leaves every later Instance read on the run's numbers.
- Photos with UI (`PlaytestCapture.ShootWithUi*`) turn the HUD canvas camera-space: the parchment fog draws
  OVER the HUD in them (top-right King portrait hidden). Not so in the game (overlay canvas).
- A run building placed through `BuildingPlacer.PlaceAt` gets a `ConstructionSite`; one put down by
  `InvasionMode.PlaceFinished` or `PlaytestWorld.Place` does not. `IsOperational` gates DefensiveBuilding,
  ProductionBuilding.Update, the yard's node claims (CitizenVisualsManager) and the Barracks' recruiting.
  An upgrade in a run pays at once and raises the level only at `ConstructionSite.Finish`.
- Every unit model (King, orcs, beasts) is modelled facing Blender -y and must be turned 180° about Y
  when put under its root, or it walks backwards.
- In a run `OrcUnit.AcquireTarget` skips `InvasionRules.IsBarrier`; walls are only hit through
  `AttackWhateverIsBlockingTheWay` / `BreakThrough`. A test expecting an orc to target a fence will fail by design.
- An orc fights a soldier or a hero before any building: a test of orcs vs buildings or walls must
  put the King away (`King.gameObject.SetActive(false)`), or he comes out and the orc fights him
  (checked 2026-10-23: with him away, orcs hit every run building within inv_orc_building_radius).
- A killed citizen goes through `CitizenVisualsManager.KillAgent` (that agent + one population), not
  `KillCitizens`, which would remove some other agent.
- The King obeys orders ONLY while selected (user, 2026-10-22): `KingHero.OnSelectionChanged` calls
  `Guard()` on deselect, which walks him home. A test that orders him must select him first.
- Wave orcs are `Toughen`ed AFTER `SpawnOrcOfKind`; anything comparing an orc's health to the
  units sheet must multiply by `inv_orc_health_mult`.
- The minimap in a run follows the camera rig (`MinimapCameraUpdater`, `inv_minimap_radius`);
  `MinimapCameraIndicator.ToMap` places things relative to the minimap camera, in both modes.
- A run that is left or crashes is never written down (the user's rule): there is no warning on
  leaving yet -- an open item.
- PlayMode tests of a run must keep `InvasionRecords.FilePathOverride` set (InvasionTests does), or a
  test castle falling writes into the editor's real records.
- The round camps' walls carve the NavMesh a frame or more after the run starts: a path test that
  runs at once sees no walls and passes for nothing (wait first, as `TheWalls_Block…` does).
- A ring wall section is 401 triangles and there are 108 of them on the map -- mind the budget
  before making it richer.
- Jungle monsters are `OrcUnit`s, so they are in `OrcUnit.All` and fire `OrcUnit.Died`: a test or
  system meaning "the wave's orcs" must use `InvasionWaves.WaveOrcs`, not `OrcUnit.All`.
- `FigureAnimator` skips a monster figure that no camera sees (`Renderer.isVisible`), but never the
  King and never without a graphics device (batchmode tests would see nothing move).
- The wave clock runs in every PlayMode test of a run: a test that lets more than
  `inv_first_wave_sec` of game time pass gets a wave's orcs in its scene.
- A PNG for the HUD must sit in `UI/Icons` (UiTextureImport makes it a single sprite); elsewhere it
  imports as a multi-sprite sheet and `LoadAssetAtPath<Sprite>` returns null.
- `PlaytestCapture.ShootWithUi(At)` does not show the HUD's corner widgets correctly (the menu button
  and the King's portrait come out cut or missing) -- check corners on a device.

**Menu hub redesign (the user, 2026-11-16: «мне не нравится окно режима Нашествие, хочу ... другую концепцию»):** three concepts drawn by `Tools/ui/invasion_hub_concepts.py` -> `Design/ui/InvasionHub_A/B/C.png`: A «Военный совет» (war table: the theme as a gilt painting + season seals, a scroll «Доска славы» with day/week/month bookmarks, red «В бой!»), B «Зал знамён» (the modes screen carried on: theme strip, three period banners on a beam -- all periods at once, the picked one hangs low and lit), C «Ночь осады» (plague/fire banner look: night field with the horde's torches, parchment with seals, a period switch, a 1-2-3 podium «скоро», the best runs as wave shields, «Защищать замок»). Sent, NOT picked yet; the game still has the old hub (`SetupProjectMainMenuScreens.BuildInvasionScreen`).
The user picked B «Зал знамён» (2026-11-16) and answered: background = a CASTLE HALL (arches, pillars, torches, plank floor, carpet); themes = the painting + seals (bigger, the season on a brass plate); banners = EVERYTHING on the picked one (points, 5 runs with waves, «Ты / место -- скоро»), the others only their points; the GOLD «В бой!» button. Mock-up v2 `Design/ui/InvasionHub_B2.png` (`concept_b2`) APPROVED («Утверждаю», 2026-11-16) and BUILT the same day, not seen in the game: `Tools/ui/invasion_hall_art.py` cuts the mock-up into `Assets/_Project/UI/MenuArt/InvHall_*.png` + `InvHall_layout.json` (1920x1080 rects, y down); `SetupProjectMainMenuScreens.BuildInvasionScreen` places them (hall envelopes the screen; picture under the gilt frame; season plate `#theme_<id>`; 5 wax seals = ThemePicker buttons with the game's Theme glyphs; 3 banners each Big+Glow+Details / Small+Hint, a tap area -> `SelectPeriod`); `UI/InvasionHubController` toggles them. The rows show rank + POINTS only: the records keep no wave numbers (the mock-up's «волна N» is not in the game). New keys `#theme_*`, `#invasion_place_soon`, `#invasion_banner_open` (sheet tab «Тексты: интерфейс и меню»). Moving a piece = edit the script's constants, re-run it, then setup. **Round 2 (the user, 2026-11-17), BUILT, not seen in the game:** background = mission 2's 3D THRONE ROOM (`M2ThroneSet.fbx`, far at 3000,0,3000) by `UI/InvasionHallBackdrop` (own camera, two warm point lamps, slow there-and-back flight 32 s + sway; renders 360 rows -> halved blit -> stretched RawImage = the blur; tint 0.24 + `InvHall_Vignette` = the dark; the menu camera's cullingMask is 0 while the screen is fully up); the flat `InvHall_Back` deleted. Ribbon redrawn (notched tails folded behind and lower, fold triangles, gold hems). Crystals = plaque + number + bare crystal (Gem), no disc. Banners: folds, lattice, gold border + studs, stitched hem, fringe, tip medallion + tassel, turned pole with gold knobs and tassel cords; they HANG on iron chains (HANG 110 from the middle, same for big/small) from eyes on a wood+iron beam that runs past both screen edges (2600 wide). Big banner's tip slightly under «В бой» when the week is open. **Round 3 (2026-11-17), BUILT, not seen:** ribbon rebuilt the plague/fire banners' way (square bottom corners, fold triangle from the corner inward+down to the tail, tails behind and lower); crystals = cream number + crystal, no plate, anchored top-right left of the settings; «!» = a Corner button under the settings, the same size (140); «В бой» has crossed `Glyphs/Swords.png` at both ends, a gold glow `InvHall_ButtonGlow` behind and `UI/ButtonPulse` (heartbeat swell 5.5 % + glow alpha, unscaled time).

**Online rating DECIDED (the user, 2026-11-17):** Google Play Games leaderboards (not a server of our own): DAY and WEEK only -- the MONTH is removed (GPGS has no month); scores = the period's sum of best runs, sent by the phone; GPGS resets on US Pacific time, so the game must count its periods by the same bounds; rewards are given by the game itself from the player's place read before the reset (cheatable, missed if not online in time -- accepted). Known limits told to the user: Android only, weak anti-cheat. UI: a RATING button between the Day and Week banners opens a «Доска славы» window with places and rewards. Mock-ups `Tools/ui/invasion_rating_mockup.py` -> `Design/ui/InvasionRating_Hall.png` (two banners at 960 -/+ 340, a gold-rimmed purple medallion with laurel + trophy on chains, «Рейтинг» ribbon; the banner's «Ты» line shows the place) and `InvasionRating_Window.png` (Day/Week tabs, timer to the period's end, podium 1-2-3 with crown, list 4.., the player's row pinned at the foot, «Награды недели» tiers 1 / 2-3 / 4-10 / 11-100 / 101-1000 / the rest -- numbers MADE UP, to go to the sheet). Round 2 of the mock-ups (the user: the ribbon and the crown sat on the tabs, the banners on «В бой»; the rating button needs an effect): window ribbon up on the frame's edge, tabs under it, podium lower, 5 list rows; banners at 960 -/+ 400 and «В бой» 400 wide (was 480) so they clear it; the medallion has turning gold RAYS behind, a glow, sparkles, a glint on its rim, and in the game it will sway on its chains and its glint run round. Round 3: the old third banner's chains/eyes wiped (the mock-up redraws the beam with eyes for two); the ribbon (game + window) lost its tail stripes and its foot's gold line, the title centred on the band (Title box 20..104 -- in the game art already, rides with the next setup); the picked tab is the table's parchment, joined to it; the podium prize centred on its block, blocks taller. APPROVED («Утверждаю», 2026-11-17) and BUILT the same day (not seen in the game):
- art: `invasion_hall_art.py` -- two banners at 960 -/+ 400, «В бой» 400 wide, medallion pieces (MedalChains/Rays/Glow/Medal/Glint/Sparkles/Ribbon; rays and glint saved square round the centre), eyes for its chains on the beam (`EXTRA_EYES`; no iron band over any eye), the window's pieces (RateFrame, RateTab{i}On/Off, RatePodium, RateRowA/B, RateYou, RateRewards) + their boxes; the month banner's files deleted;
- `SetupProjectMainMenuScreens`: `BuildMedallion` (a swing layer pivoted at the chains' eyes + `UI/MedallionMotion`: sway 1.6 deg / 3.6 s, rays 9 deg/s, a glint run every 3.2 s, glow breathing, sparkles twinkling; tap -> `InvasionHubController.OpenRating`), `BuildRatingWindow` (dim, frame, ribbon + «Доска славы», tabs -> `SelectTab`, timer, podium, a ScrollRect list cloned from a RowTemplate, the empty/offline notice, the pinned «Ты» row, 6 reward tiers, note, close), `HallGemAmount` (number + crystal by a HorizontalLayoutGroup, centred or right-aligned);
- runtime: `Invasion/InvasionRating.cs` (IRatingSource + RatingPage, `Source` = `LocalRatingSource` until GPGS: own points, no place, offline; `PeriodEndUtc` on US Pacific time -- day at midnight, week at Saturday->Sunday midnight; `PrizeFor(period, rank)`), `UI/InvasionRatingWindow.cs`, hub: 2 banners, `bannerPlace` from the source («место — скоро» while unknown);
- numbers: invasion tab keys `inv_rating_{day|week}_upto_1..6` / `_prize_1..6` (day 100/60/30/15/8/4, week 500/300/150/60/30/20 for 1 / 2-3 / 4-10 / 11-100 / 101-1000 / the rest) -> `BalanceConfig.InvasionRatingUpTo/Prize`; texts `#invasion_rating`, `#rating_*`, `#invasion_place`, `#time_dh/hm` (sheet synced).
NOT done: the GPGS plugin (a download -- the user's OK), the Play Console boards and their ids (the user's), sending scores, reading the place before the reset and GIVING the rewards; the local records still count days by the device's clock (GPGS counts Pacific -- align when the plugin lands).

**Covering (the user, 2026-11-17):** the screen's front is one `Content` group (all but `Hall`, `Vignette`, `RatingWindow`); the mode's «!» and the saves (`MainMenuController.Animate` -> `InvasionHubController.SetMenuCovered`) and «Доска славы» (`InvasionRatingWindow` OnEnable/OnDisable -> `SetRatingShown`) hide only it -- the 3D hall stays (the «!» used to fade the whole screen and bare the old menu scene). `#mode_info_invasion` no longer names the month (sheet synced).

**The hall + rating UI APPROVED by the user («утверждаю», 2026-11-17)** after the covering fix. Open for later: the GPGS plugin and boards (the user said «Позже»).

**Play Games boards IN THE CODE 2026-11-28 (the user: «делаем ... 3»; not on a phone):** `PlayGames/PlayGamesRating.cs`
(IRatingSource, installed by `PlayGamesCloud.Install` when `Resources/play_games_leaderboards.txt` holds the ids: line 1
«Нашествие: день», line 2 «Нашествие: неделя» -- EMPTY until the user makes the two boards in Play Console → Play Games
Services → Таблицы лидеров: numeric, larger is better, then «Опубликовать»). Read: TopScores up to 25, Public, the day
board in its Daily span and the week board in its Weekly span, names by LoadUsers, the player's place from PlayerScore;
not signed in → the device's own page. Write: `InvasionRating.SubmitCurrent()` (the day's and the week's sums of the best
runs) after every run (`InvasionScore.Finish`) and when the hub shows places. Trap: the game sums days by the PHONE's
date, the boards reset on US Pacific time -- a run near midnight may count in a different day (accepted). Rewards by
place: still not given (the game must read the place before the reset).
**Boards MADE 2026-11-28 by the user** (Play Console, «Invasion: Day» `CgkIpPPu_KcREAIQAg`, «Invasion: Week» `CgkIpPPu_KcREAIQAw`,
numeric, highest first, tamper protection on, icons `Tools/store/leaderboard_icons.py`); ids in the Resources file. Still
DRAFTS: seen only by accounts in Play Games → «Тестировщики»; publishing waits for the game's properties (description,
category, 512 icon, 1024x500 feature graphic) -- with the store listing.
**Sign-in window before the Invasion (the user, 2026-11-28: «принуждать игрока заходить в гугл плей аккаунт»; BUILT, not
on a phone):** tapping the Invasion mode while Play Games exists (`CloudSave.Available`) and the player is not signed in
(`CloudSave.Authenticated` -- the Google sign-in itself, whatever the cloud switch says) puts up a SimpleDialog
(`MainMenuController.InvasionSignInDialog`): «Рейтинговая игра» + text, «Войти через Google Play» (gold: Google's sign-in,
success opens the hall) and «Без рейтинга» (opens the hall anyway), cross = stay. Not a hard lock on purpose: Google's
Play Games quality rules forbid locking gameplay behind sign-in. Texts `#invasion_signin_*` («Тексты: настройки»).
Photo: `run.ps1 -Steps settingsshot` → RunLogs/ui/invasion_signin.png.

## Playtest 2026-11-17 (BUILT, not seen)
- The Town Hall's room counts toward the cap in the SANDBOX only (`HousePeople.HallRoomCounts`): in a run it had raised the people.
- Every workplace of a run fills itself (`ProductionBuilding.AutoStaffed`, not the Lab).
- Music: King's Feast until the first wave, then the battle track (mus_mission1) for the rest of the run (combat-sound.md, Music).
- The event feed hangs under the lowest SHOWN left-column button (`EventFeedController.FollowColumn`): a run has no sack/shop and the notices hung low.
- A player's move order breaks off the fight (`ArmyGroup.OrderMoveTo(dest, breakOff)` -> `SoldierUnit.Disengage`): the King kept fighting.
- Defeat window APPROVED («Утверждаю», 2026-11-17) and BUILT (not seen): `Tools/ui/invasion_defeat_art.py` cuts `UI/InvasionDefeat/{Window,Band,NewRunButton,MenuButton,SealOn,SealOff}.png` + layout.json; `SetupProjectGameplayUI.BuildRunEndWindow` places them (BannerScale), texts `#over_inv_points_caption/_row_waves/_row_giant/_row_camps/_today_short/_new_run`; `GameOverController.ShowRunEnd` fills points, the rows (waves, giant points, camp points), today's points and the seals (lit = runs counted today, `inv_runs_per_day` of them shown); «Новый забег» = `GameOverController.NewRun` (the menu's StartInvasion: same theme). The old card is never shown in a run. Test `TheCastleFalling_EndsTheRun_AndWritesItsPoints` checks the window's points + photo invasion-defeat-window.

**Playtest 2026-11-19 (Pixel), BUILT, not seen:** the hall made 5 people past the houses' room in a run («23/18»): `HousePeople` grows the hall only where `HallRoomCounts` (the sandbox); the orcs' ROAR as each wave comes out (`InvasionWaves` -> `BuildSound.WaveRoar`, clip `Audio/Resources/Invasion/roar.ogg` = mission 2's sfx_roar, volume `inv_roar_volume` on «Орки и набеги»); no «Построить сразу» for crystals in a run (`InstantBuildBar`); defenders and heroes KEEP their target till it falls (`SoldierUnit.KeptTarget`: alive, strikable, no other order, within 1.5 x engage radius of his place; every mode); the defeat window hides the HUD (`HudHider.Instance`) and the event feed drops its queue after the game is over (`EventFeedController`).

**Performance (2026-11-21, Redmi Pad):** developed town + waves 25/30 at once (135 orcs) -- never under 44 fps.
`InvasionWaves.SendWave(n)` sends wave n now (PerfProbe `wave n`, tests only). Data: `Design/PERFORMANCE_TESTS.md`.

**Sign-in BANNER concepts 2026-11-28** (the user: the plain window is not enough -- «полноценный игровой баннер как в
песочнице, чтобы игроку хотелось войти»; buttons «Войти» / «Позже», «Позже» = back to the choice of mode, NO «Без
рейтинга»): `Tools/ui/invasion_signin_concepts.py` → `Design/ui/InvasionSignIn_A/B/C.png` (A «Доска славы» medallion +
King + perks; B «Пьедестал» podium with crystals and «?» + prize table, numbers made up; C «Зов короля» King + Queen +
the King's words). PICKED: A, with «Войти» centred and an underlined «Позже» under it (2026-11-28). IN THE CODE, NOT
COMPILED (the user stopped the setup: more edits first): pieces + layout.json in `Assets/_Project/UI/InvasionSignIn/`
(the script writes them), `UiTextureImport.InvasionSignInFolder`, `SetupProject.BuildInvasionSignInBanner` (MainMenu
canvas, SetupProjectInvasionSignIn.cs), `UI/InvasionSignInBanner.cs` (Show(signedIn) / SignIn → CloudSave.SignInNow → the
hall / Later = close, back to the modes; Back closes it), `MainMenuController.invasionSignIn`; the SimpleDialog version
and «Без рейтинга» are gone. Texts `#invasion_signin_title/body/perk0-2/go/later` («Тексты: настройки» rows 77-83).
Photo: `UiPhotos.InvasionSignIn` (run.ps1 -Steps settingsshot → RunLogs/ui/invasion_signin.png). Next: setup ×2 (Editor
code changed), then the photo (a run right after setup photographs with the OLD editor code -- run settingsshot again).

**Rating prizes by SHARE of the board (the user, 2026-11-28: «таблица одна для всех» -- the top places are out of reach
for most; BUILT, setup x2 green 2026-11-29):** places 1-3 have their own prizes, then from the 4th place «the best N%» of the
board (Google's approximate player count, `RatingPage.total` from `LeaderboardScoreData.ApproximateCount`):
place <= ceil(total * N / 100). Day / week: 1st 100/500, 2nd 80/400, 3rd 60/300 (the day's 2nd was a typo «50», fixed to 80), best 1% 40/150, 5% 30/100, 10% 20/60, 25% 10/40, 50% 5/20, the rest 0/0. Keys «Нашествие: настройки»
`inv_rating_{day|week}_place_1..3`, `_pct_1..5`, `_pct_prize_1..5`, `_others` (the old _upto/_prize rows replaced);
`InvasionRating.PrizeFor(period, rank, total)`; the window's rewards column has 8 rows (3 places + 5 shares; text
`#rating_top_pct` «Лучшие {0}%»); «остальные» shows only if its prize > 0 and there is no 9th row for it yet
(`invasion_hall_art.py` RATE_TIERS). Still NOT done: GIVING the prizes (how and when -- to decide).

**Prize delivery = a separate «Итоги» window (the user, 2026-11-28: «отдельное окно итогов ... интересным как окно входа»).**
Concepts `Tools/ui/invasion_results_concepts.py` (imports the sign-in kit) → `Design/ui/InvasionResults_A/B/C.png`:
A «Медаль места» (place on a gold medal, «Лучшие 5%» ribbon, reward, «до следующей ступени не хватило N очков»);
B «Пьедестал» (the player's crest with the place over the podium, crystals, a stats board: place of total, points, best
run); C «Сундук» (open chest of crystals with light, wax seal «лучшие 5%», King + Queen). One green «Забрать». Waiting
for the pick. The plan: the game remembers the last known place + total per period; after the period ends, the next
menu visit shows the window (day and week one after the other on a Sunday).
«Итоги» C v2 (the user: «улучши вариант С», 2026-11-28): `invasion_results_concepts.py c2` →
`Design/ui/InvasionResults_C2_Day.png` / `_C2_Week.png`: a bigger chest in 3/4 view (planks, gold bands, iron corners,
lock, lid thrown back with a gold rim, crystals AND coins glowing inside, spilled on the floor, rays), the King left, the
results on a parchment at the right (wax seal «лучшие N%» / gold seal «место N» for 1-3, place big, «из N защитников»,
points, «+N» gold plaque, «Забрать»), crystals flying from the chest to the plaque; the ribbon carries the leaderboard
icon (sun = day, calendar «7» = week); the top 3 get a crown over the chest. Waiting for approval.
C v2 REJECTED by the user («эти два не нравится, первый лучше, оставь его», 2026-11-28): the «Итоги» window is the FIRST
C (`Design/ui/InvasionResults_C.png`: centred chest with light, wax seal «лучшие N%», King + Queen, «Ты N-й из M
защитников» plaque, «+N», «Забрать»). The C2 pictures stay only as a record of what was turned down.

**«Награда дня!» window + prize delivery IN THE CODE 2026-11-28 (the user: «Да, строй»; BUILT, setup x2 green 2026-11-29, photos made, not played):**
- Art: `python Tools/ui/invasion_results_concepts.py game` → `Assets/_Project/UI/InvasionResults/` (Window, Band, Seal,
  Plaque, RewardPlaque, ClaimButton + layout.json; `UiTextureImport.InvasionResultsFolder`). The .meta files appear at
  the next setup -- commit them then.
- `Invasion/InvasionPrizes.cs`: the last known place per period kind in Prefs `invasion.prize.{day|week}`
  («endTicks|rank|total|score», travels with the cloud save); `Remember(page)` from every online board read with a
  place (`PlayGamesRating.Load`; after each sent score a 1-row read refreshes it); an over, unclaimed record is never
  overwritten; `Pending` = the first over period with a prize (day before week; a 0 prize is dropped); `Claim` → crystals.
- `UI/InvasionResultsWindow.cs` (built by `SetupProject.BuildInvasionResultsWindow` on the MainMenu canvas): opens
  itself after 1 s of calm (no loading, ModalGate, SimpleDialog, rate-us, daily bonus) and blocks ModalGate while open,
  so the daily bonus waits for it. Seal: «лучшие N%» (`InvasionRating.TierPercent`) or «место N» for places 1-3.
  Texts `#results_*` («Тексты: интерфейс и меню» rows 350-360).
- Photo: `UiPhotos.InvasionResults` (run.ps1 -Steps settingsshot → RunLogs/ui/invasion_results_day/_week.png).
- Traps: the place is the LAST one read before the reset (a player who never opens the game near the end gets the
  place from their last read); Google's count is approximate.


## Playtest 2026-12-09 (built, setup x2 green, not seen)
- Town Hall repair is no longer free: the Hall is given free, so `BuildingInstance.RepairCostOf` adds `inv_castle_worth_wood/_stone` (40/40, «Нашествие: настройки») as its price before the repair share is taken.
