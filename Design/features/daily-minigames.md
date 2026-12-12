# Daily mini-games in the main menu (+ a link to a battle pass later)

> **Status (2026-12-11): game 2 «Три в ряд» BUILT (setup x2 green, one PlayMode probe: 25 moves, 3315 points, 3 crystals, end card) + the banner's «Игра дня» rotation (the two games alternate by day); NOT seen by the user. TD playtest round BUILT, not seen.** Games 3-7 not made for now.

## The user's rules (do not re-ask)
- Purpose: a way to EARN FREE CRYSTALS and spend time; they should raise play time -> simple but engaging mechanics.
- **7 mini-games, a new one each day of the week.** Later tied to a battle pass with a higher reward (not designed).
- **No stars / no score thresholds** (the user, 2026-12-10): the reward is crystals dropped in the game itself.
- Format proposed by Claude: 3D scene with a fixed camera, one-finger 2D-style input, reusing the game's models
  (install < 99 MB), parchment UI. Not yet confirmed by the user.

## Game 1: tower defence «Набег на деревню» (the user, 2026-12-10)
- One road for the orc waves from the orc camp to the end of the level; the player builds towers for coins and must
  not let the orcs through.
- **Endless waves**, the run ends when the village's lives run out. A run lasts **up to 5 minutes**.
- Towers **only on build pads** along the road.
- **4 tower kinds** as proposed: archer (cheap, fast, single), cannon (slow, splash), mage (slows), ballista (big single
  hit vs brutes/chiefs); 3 levels each; tap pad -> wheel of towers; tap tower -> upgrade / sell for half.
- Coins: a small start, coins per kill, a bonus for calling the next wave early.
- Orcs: raider, runner, brute, shield-bearer, chief (a boss every 5th wave). **Chiefs drop crystals** -- the reward.
- **No hero.**
- **Every chief = 1 crystal** (a sheet value). **No daily cap** -- long runs are encouraged (the user, 2026-12-10).
- **After the defeat** the player may **double the run's crystals by watching an ad**.
- **The whole mode lives on its own sheet tab** (all its numbers: towers, orcs, waves, coins, crystals).
- **Energy** (the user, 2026-12-10): a run costs 1 energy; 1 energy comes back every hour. Proposed (not confirmed):
  max 5, full at the start, sheet values.
- Concept screens (2026-12-10, waiting for the user): `Design/concepts/minigame-td/TD_A_Play.png` (board, HUD: wave +
  next chief, lives/coins/run crystals, pause/x2, «Волну сейчас +15», tower wheel on a pad, crystal drop) and
  `TD_B_Defeat.png` (result, double by ad, take, energy). Board: `Tools/blender/minigame_td_concept.py`, overlay
  `Tools/ui/minigame_td_concept.py`. Concept APPROVED by the user («Утверждаю», 2026-12-10).
- More concept screens (2026-12-10, waiting for the user): TD_C_MenuEntry (menu button «Игра дня» + energy, red dot
  when full), TD_D_Start (week strip, rules, record, «Играть» for 1 energy), TD_E_TowerTap (range, upgrade, sell half),
  TD_F_ChiefWave (red flash, banner, chief hp bar + crystal), TD_G_NoEnergy (timer; «+1 за рекламу» is a QUESTION),
  TD_H_Pause (continue / give up = defeat).
- New towers for it (cannon, mage, ballista; 3 levels each; archer = Tower1 L1-3): `Tools/blender/td_towers.py`
  (TD_KIND), renders `Design/concepts/minigame-td/TD_Towers_levels.png` -- round 1 REJECTED («не нравится»); round 2 in the
  mobile-strategy look the user named (Clash of Clans as a LOOK reference, none of its buildings copied): chunky
  stone-block bases, oversized weapons, all 4 kinds incl. a new archer -- APPROVED by the user 2026-12-10. Open: the cannon barrel renders grey, make it
  near-black when the models enter the game.

## The other six (proposed, not decided)
Tower stacking, woodcutter (dodge branches), sea runner, ore match-3, jousting timing, + spares (shell game, harvest
catch, sea battle).

### TD core revision (the user, 2026-12-10)
- The road runs from the orc PORTAL to the TOWN HALL; every orc that reaches the hall damages it (the lives become
  the hall's health).
- Build places along the road are RUINS the player restores into towers (instead of stone pads).
- Real FOREST and MOUNTAINS along the edges instead of scattered decorative trees.
- DECIDED: hall damage per orc raider 1 / thrower 1 / brute 3 / chief 10 (sheet values); hp bar of the hall replaces
  the hearts; any ruin takes any of the 4 towers; restoring = buying the tower, ONE price; a sold tower turns back
  into a ruin. The road is SMOOTH (curves, no sharp corners).
- Board v2 rendered (2026-12-10, waiting for the user): smooth spline road portal -> Town Hall (Castle1), 10 ruins
  (`td_towers.build_ruin`, 3 looks), the approved towers on 6 of them, fir/leafy forest
  and crag mountains (kit-built) round the field; HUD hall hp bar replaces hearts; tower wheel icons from the new
  tower renders (`src/icons/`). All 8 screens regenerated. Board + ruin APPROVED by the user 2026-12-10. Open: mountains look flat/grey, polish
  them when the board is built for real.
- DECIDED 2026-12-10: energy max 3 (sheet value), +1 per hour (by the UTC wall clock, so it refills while the game is closed -- checked 2026-12-11 on the user's ask), a run costs 1; the «Нет энергии» window keeps «+1 за рекламу».
- 2026-12-10: the other 6 games are NOT made for now (the user). Ideas offered, not chosen: ship runner, block
  stacking, ore match-3, wall archer, hunting, camp raid (spares: bakery orders, fire buckets, river crossing).

## BUILT 2026-12-10 (not seen by the user)
- **Menu**: «Игра дня» card top-left of the main screen (`DailyGameMenu.Create`, called in `MainMenuController.Start`),
  energy pill under it, red «!» when energy is full. Start window: 3 rules, record, crystals total, «Играть ⚡1»
  -> `TdEnergy.Spend()` + `LoadingScreen.Load("TowerDefense", true, td_loading_sec)`. «Нет энергии» window: timer +
  «+1 за рекламу» (`RewardedAds.Show("td_energy")`). The week strip of concept D is LEFT OUT until there are 7 games.
- **Scene** `Scenes/TowerDefense.unity` (in the build list), made by `Editor/SetupProjectTowerDefense.cs`; the board is
  laid out at run time by `MiniGames/TowerDefenseGame.cs` from `MiniGame/TdBoard.json` (written by
  `Tools/minigame/td_board.py` from the approved Blender board: road points, ruins, forest, mountains, camera).
  Scenery is merged into a few meshes per material (mobile).
- **Code** `Scripts/MiniGames/`: `TdRules` (all numbers via `BalanceConfig.Td(key)`), `TdEnergy` (PlayerPrefs
  `minigame.energy` / `minigame.energy_at`, refill settled on read), `TowerDefenseGame` (+ `TdStats`: record / total in
  `minigame.td_record` / `minigame.td_total`), `TdHud` (HUD, tower wheel, tower menu + range ring, chief banner +
  red flash, crystal fly, orc hp bars, pause, defeat + «Удвоить» by `RewardedAds.Show("td_double")`), `TdUi`, `TdArt`
  (`Resources/MiniGameArt.asset`, filled by setup).
- **Crystals** go into `Wallet.UpgradeCrystals` the moment a chief dies; the ad double adds the run's crystals again.
- **Numbers**: `Balance/minigametd.csv` = sheet tab «Мини-игра: оборона башнями» (gid 2000093; in sheet_tabs.csv,
  «Оглавление», verify_sheet key `minigametd`). Texts `#td_*` (38) on «Тексты: интерфейс и меню».
- **Models** `Models/MiniGame/` (1.1 MB, install): TdRuin-1..3, TdArcher/Cannon/Mage/Ballista-lvl1..3, TdFir, TdLeafy,
  TdBush, TdMountain-1..3 -- `Tools/blender/td_export.py` (run in a copy of Buildings-Size1-Models.blend with
  td_towers.py). Tower icons `UI/MiniGame/Tower_*.png` by `Tools/blender/td_icons.py`; `UI/MiniGame/Bolt.png`. Cannon
  barrel is near-black now. Orcs = the game's OrcGrunt/Thrower/Brute/Chief, portal OrcPortal1, hall Castle1-lvl1.

### Traps
- In batchmode PlayMode `WaitForEndOfFrame` never comes: a photo probe must render the camera into a RenderTexture.
  Even then the sprite Images of the HUD came out blank on the probe picture while their state was correct (sprite,
  colour, enabled, size) -- a capture artefact; check the UI in the Editor, not by that probe.
- `CityBuilder.Resources` exists: inside `CityBuilder.*` namespaces write `UnityEngine.Resources.Load`.

### Open
- Balance not tuned: a greedy probe bot (builds one tower, upgrades it) fell at wave 5 before the first chief.
  Needs the user's playtest.
- Mountains still look flat/grey; orc facing along the road not checked by eye.

## Board v3: the spiral (the user picked scheme Б, 2026-12-10)
- Asked: «карта слишком маленькая, путь орков длиннее как минимум в 1,5 раза». Schemes А серпантин / Б спираль /
  В длинная долина drawn by `Tools/minigame/td_board_schemes.py` (`Design/concepts/minigame-td/TD_Map_*.png`); the user
  chose **Б**: portal in the top-left corner, the road winds almost twice round the Town Hall in the middle,
  **114 cells (x2.4 of the old 47)**, 13 ruins auto-placed beside the road (`td_board.py` `auto_ruins`, kept 3.4 off
  the hall). Not re-rendered in Blender (the board is built at run time from TdBoard.json).
- Fixed with it (the user's notes): orcs came out of a stray straight piece of road -- `MiniJson` started one
  character early, so the first row of every list (road, ruins, trees...) lost its first number and read 0;
  the cannon's and the ballista's tops turn to their target now (`TdCannonTop-lvlN` / `TdBallistaTop-lvlN`, split
  in `td_towers.py` with `part='base'|'top'`; the weapon's forward is measured by setup, `towerTopYaw`); the Town
  Hall's own grass square is cut off its mesh by setup (`MiniGame/TdHall.prefab` + `TdHallMesh0.asset`).
- Trap: meshes are not readable in the game (Read/Write off) -- any vertex work goes in setup.
- Open: with a road 2.4x longer an orc walks ~70 s to the hall at td_raider_speed 1.6; waves overlap -- tune
  with the user's playtest.

## Playtest fixes 2026-12-10 (round 2, not seen)
- Orcs walked backwards: the model is turned 180 under its root (`Spawn`).
- The cannon fired like a mortar: now a flat shot from the muzzle (setup measures each top's muzzle, `towerMuzzle`),
  the ball dips only 6% of the distance; ball speed 14.
- The Town Hall's gate faced right: hall yaw 90 in `td_board.py` (gate to the left, where the road ends).
- **Mage = chain lightning that slows** (the user's request): instant strike from the orb, then jumps to the nearest
  unhit orc within `td_mage_chain_range` (2,2 cells) `td_mage_chain_1..3` times (2/3/4); each jump does
  `td_mage_chain_falloff` (0,75) of the previous hit; every orc hit is slowed as before. Drawn as a flickering jagged
  LineRenderer (material `TdLightning`) for 0.22 s. New sheet rows on the mini-game tab.

## Playtest fixes 2026-12-10 (round 3, in the code, setup NOT run -- the user asked)
- Orcs still walked backwards: `Walk` sets the body's localRotation every frame (bob, death fall) and wiped the
  180 from `Spawn` -- the 180 is now in those rotations too.
- Mage: one tower keeps at most `td_mage_slow_max_1..3` (3/4/5, the user's numbers) orcs slowed at once
  (`Orc.SlowedBy`); the lightning still damages every orc in the chain, only the slow is capped.

## More boards (the user, 2026-12-10: «больше вариаций карт, чтобы не наскучил режим») -- BUILT 2026-12-10 (the user: «все эти карты, чередовать рандомно»)
- `Tools/minigame/td_board_variants.py` -> `Design/concepts/minigame-td/TD_Var_*.png` + `TD_Var_All.png`:
  1 Спираль (in the game, summer), 2 Серпантин (autumn, 78), 3 Восьмёрка с мостом round two lakes (winter, 71),
  4 Два портала, two roads in their own halves joining at the hall (desert, 59 per orc, ~118 to guard),
  5 Река и броды (spring, 77; orcs slower in the fords). Each board its own look (palette) so they differ at a glance.
- Proposed rotation (not decided): a new board each run in a fixed order, the record kept per board.

## Five boards at random (BUILT 2026-12-10, setup x2 green, probe photos looked right; the user not seen)
- `Tools/minigame/td_board.py` holds BOARDS (the pictures script imports them) and writes
  `Assets/_Project/MiniGame/TdBoard1..5.json` (old TdBoard.json deleted). Keys: `road`, `road2` (two portals),
  `portals` [[x,y,yaw]], `season` 0-3 (desert = summer, rocks instead of trees), `grass` (ground colour), `lakes`
  [[cx,cy,rx,ry]], `river` + `river_half`, `fords` [[road, from, to]], `bridges` [[x,y,yaw,len,width]].
- `TowerDefenseGame.boards[]` (setup fills 5): one at random, never the last run's (PlayerPrefs `td_last_board`).
  Several roads: orcs take them in turn (`Orc.Road`), towers aim at the orc with the least road LEFT.
  Fords: `td_ford_slow` (0.6 of speed). The season: `SeasonStyle.MapForced` + DressAny on the board and every tower;
  OnDestroy puts MapForced back to null (else the next scene keeps the board's season).
- Hall gate yaw and portal yaw are computed from the road ends. One shared record for all boards (not asked otherwise).
- Photos: `Design/concepts/minigame-td/TD_Boards_InGame.png`.

## Land and water as in the sandbox (BUILT 2026-12-10, setup x2 green, probe photos checked; the user not seen)
The user: «нормальные водоёмы как в песочнице, вода не просто рисунок; земля с разными цветами». `TowerDefenseGame.BuildLand`:
- Ground = a 0.8-cell grid (x -24..24, z -15..16) drawn with the sandbox maps' TERRAIN PALETTE (`terrainMaterial` =
  ModelImportDefaults.TerrainPaletteMaterialPath), flat-coloured faces in calm Perlin zones of 4 greens + rare `_b`
  shades (desert, board `land` = 1: sands/path/dry grass); a sand bank round the water; sand_wet bed. The season's copy
  comes through `SeasonStyle.DressAny` (terrainSummer swap). Outside the grid one forest-floor quad BELOW the deepest bed
  (at -0.03 it covered the water -- trap).
- Water sinks: `HeightAt` lowers the land into lakes (0.6) and the river (0.34); water surface -0.12 drawn with the
  sandbox's living water `CityBuilder/MoatWater` (`TdWaterLiving.mat`): UV0.x = distance from the shore / 2.6 cells,
  UV1.x = bank mask (lake 8, river 2|8). `LakeReach`/`RiverReach` put the foam lip on the shore line.
- Roads follow the land height: a ford dips under the water, orcs wade in it.
- Palette cell indices (terrain.py order) are in the C# as constants: append-only palette, so they stay valid.

## A mode of its own (the user, 2026-12-10: «как отдельный режим, чтобы игрок легче находил его в логичном месте») -- PROPOSED
- Concept: a 7th banner «Мини-игры» on the modes row after «Нашествие» (rose cloth), live line «Энергия: N», motto
  «Новая игра каждый день»; tap «Играть» -> the start window that the «Игра дня» card opens now (later a list of games).
  Emblem variants А dice / Б target / В tower piece on a board: `Tools/ui/minigames_mode_concepts.py` ->
  `Design/ui/MiniGamesMode_Emblems.png`, `MiniGamesMode_Row_A|B|C.png`. BUILT 2026-12-10 (below).

## The «Мини-игры» mode (BUILT 2026-12-10, setup x2 green; NOT seen -- batchmode cannot photograph the menu UI)
- The user picked emblem А (dice) and: «после нажатия Играть сразу загрузочный экран и дальше миниигра без лишних окон».
- `ModeBannersController.MiniGames = 6`, in the row after «Нашествие»; live line `#banner_energy` («Энергия: 3/3»),
  motto `#banner_motto_minigames`, name `#mode_minigames`; analytics `mode_minigames`.
- «Играть» -> `DailyGameMenu.PlayFromModes()`: spends the energy and goes to the loading screen + tower defence at once;
  only without energy the «Нет энергии» window. The main screen's «Игра дня» card and the rules window before a run were REMOVED
  (the user, 2026-12-10: «Убрать»); after the ad's energy the window just closes. Texts #td_daily_title, #td_rules_1-3,
  #td_total, #td_play, #td_energy_full/next are unused now (kept in the sheet in case the rules come back).
- Art: `Tools/ui/make_mode_banners.py` «MiniGames» (rose cloth, `dice()`) -> `UI/MenuArt/Banner_MiniGames.png`;
  setup `BuildModeBanners` names/keys arrays got the 7th entry. When more games come: the banner opens a list then.

## Round 2026-12-11 (BUILT, setup x2 green; the user not seen)
The user: towers stood in a mountain / a portal in trees; portal effects; range per tower+level in the sheet; HUD like the
sandbox; simplest end windows (discuss); 0-energy ad format (propose).
- **Tower spots clear** (`Tools/minigame/td_board.py`): the mountain ring is made first (`MOUNT_R` 4.4), a ruin needs
  `TOWER_R` 1.3 clear of every mountain/rock and tree, >3 from a portal, >2 from a road, >3.4 from the hall; asserts
  per ruin fail the generator. The top mountain row moved up (y 13.6+). Ruins 13/13/12/14/13.
- **Portal life**: the sandbox's OrcPortalFx (whirlpool + runes + glow with embers) on every TD portal
  (`OrcPortalFx.DressLit` takes the materials: no OrcRaidManager in this scene; TowerDefenseGame `portalVortex/Runes/
  HaloMaterial` = Materials/PortalVortex|PortalRunes|PortalHalo.mat). **Spawn effect**: the portal flare
  (`OrcPortalFx.FlareOn(GameObject)`: white flash + shock ring) when a wave starts, and each orc grows out of the
  whirlpool (scale 0.15 -> 1 in 0.4 s, `EmergeSeconds`).
- **Range per tower and level**: the keys `td_<archer|cannon|mage|ballista>_range_1..3` already drove it
  (`TdRules.Range`); their sheet comments now say «радиус атаки (клеток от центра башни)».
- **HUD as in the sandbox** (TdHud, at 2/3 the sandbox's sizes: the canvas is 1280x720): menu round button top left
  (pauses; under it Настройки -> the real SettingsPanel built in the TD scene on its own canvas, and В главное меню ->
  `QuitToMenu`, the run counts as ended); coins + run crystals on two sandbox chips top centre, the wave plaque + next
  chief under them; hall lives top right as «N ♥» chip; ×1 / ×2 tabs bottom centre (the one in use = tab_selected,
  scale 1.08, dark ink; the other greyed). The old pause window, ×2 round button and the hall bar are gone.
  Batchmode photo shows only some UI sprites (chips/tabs/glyph missing in the photo but present with sprites in a
  logged probe) -- check in the Editor.
- **Concepts (not built)**: `Tools/ui/minigame_td_results_concepts.py` -> Design/concepts/minigame-td/TD_End_*.png
  (А small card; Б the same gold «Новый рекорд!»; В no window, ribbon on the field; Г one line + round ×2) and
  TD_Energy_*.png (А the banner's «Играть» turns into «Играть за рекламу», one tap = ad -> game; Б a small window
  «Смотреть и играть»). Note: the game is endless, there is no victory -- the "victory" proposal is the record card.

## The user's picks 2026-12-11
- **0 energy -> format Б BUILT**: «Играть» with no energy opens the small «Нет энергии» window (bolt 0/N, timer, X);
  its one green button «Смотреть и играть» (`#td_watch_and_play`) shows the ad, gives the energy and calls `Play()`
  at once -> loading screen -> game (DailyGameMenu.OpenNoEnergy). Not seen.
- **End window = card Б** (the parchment card, gold ribbon «Новый рекорд!» on a record; assumed: the red «Поражение»
  ribbon otherwise), but the ×2-for-an-ad button needs ANOTHER concept: three sent (TD_X2_1..3 / TD_X2_All.png):
  1 two «Забрать» buttons (green «Забрать 8» + ad badge, wood «Забрать 4»); 2 «4 -> 8» shown + «Удвоить» + quiet
  «Нет, спасибо»; 3 a gold wax seal «×2» by the crystals, tap = ad, then one «Забрать». The user picked **1**.
- **End card BUILT** (TdHud.DefeatLater, not seen): parchment card 420x410, title «Поражение» (`#td_defeat`, was «Деревня пала!») or gold «Новый рекорд!» + «прошлый рекорд: N» (`TdStats.PreviousRecord`); «Волна N»; crystal «+N»; green «Забрать 2N» with a red ad badge (ad -> Double -> menu); wood «Забрать N»; with 0 crystals only «В меню» (`#td_to_menu`). The waves/chiefs rows are gone.

## Editor playtest 2026-12-11 (BUILT, setup green; the user not seen the fixes)
- ×1/×2: round yellow buttons (round_main) the menu's size, bottom centre; the one in use bright and 1.08x, the other
  dimmed and 0.9x.
- The menu button hides the rest of the HUD (TdHud.HideHud/ShowHud; «Волну сейчас» stays off while hidden).
- The wave: bare cream text with a stroke + drop shadow, no plaque; the chief line under it shaded too.
- Coins/crystals chips: icon + number centred together (TdChipCentre, re-laid when the text changes).
- Lives: a round_main button the menu's size, a red heart with the number on it.
- End card: the HUD hides; crystal 64 + «+N» 36 centred; green «Забрать 2N» (ad) -- after the ad the card stays and
  shows +2N; at the bottom «В меню» (wood) and «Ещё раз» (green, `#td_again`) 170x70 side by side. «Ещё раз» =
  DailyGameMenu.PlayFromModes: energy -> loading -> a new run; without energy the same «Нет энергии» window.
  (The wood «Забрать N» went: the crystals are already on the account; «В меню» does it.)
- «Нет энергии» window 380x300: «0/3» + a bright bolt, the timer, «Смотреть и играть», an underlined «Подождать»
  (`#td_wait`) under it instead of the close cross.

## Game 2: ore match-3 (discussion started 2026-12-11)
The user's decisions so far:
- 2D (icons on a board), the game gets HARDER over time.
- Points for matches fill a scale; **a full scale = +1 crystal**, the scale empties and the next one is longer.
- Harder over time = **more ore kinds** on the board (start with fewer).
- Most points for: **long rows**, **cascades** (multiplier), **costly ore** (gold/crystal worth more than stone/coal).
- **A run ends when the TIME BAR runs out**: it drains by itself, every match adds a little time, it drains faster
  as the run goes on (the user, 2026-12-11: «согласен»).
- **No special pieces for now** (dynamite / pick / powder keg) -- maybe later.
- Concept 1 sent 2026-12-11 (`Tools/ui/minigame_match3_concept.py` -> Design/concepts/minigame-match3/M3_A_Play.png):
  mine wall with lanterns, 8x8 board, time bar over it (hourglass), the crystal scale left («840 / 1200», +1 on top),
  points top centre, crystals chip top right, the ore column right (5 in play, crystal ore «скоро»). Pieces drawn with
  the game's resource icons (stone, coal, copper ore, iron, gold, crystal) -- too flat/small and copper vs iron too
  alike: real pieces need own chunky icons. Waiting for the user's word.
- Screen concept 1: the user «Нравится, дальше» (2026-12-11).
- Pieces v1 for approval (2026-12-11, `Tools/minigame/m3_pieces.py` -> Design/concepts/minigame-match3/pieces/M3_*.png,
  sheet M3_Pieces.png, board M3_B_Play_Pieces.png): faceted 2D gems, own colour AND shape each -- stone grey square,
  coal near-black octagon, copper orange triangle, iron steel-blue hexagon, gold yellow rhombus, crystal purple tall
  gem. Waiting for approval; after it: how the mode banner picks between the two games, then the build.
- Pieces v1 APPROVED by the user (2026-12-11: «Подходят, дальше»).
- Game picker on the «Мини-игры» banner, concepts sent 2026-12-11 (`Tools/ui/minigames_picker_concepts.py` ->
  Design/concepts/minigame-match3/Picker_*.png): А «Игра дня» (the banner plays today's game, they alternate by day);
  Б a small window with two game cards after «Играть»; В two round game icons over «Играть», the picked one lit, no
  window (recommended). **The user picked А «Игра дня»** (2026-12-11).

### Game 2 BUILT (2026-12-11), not seen by the user
- **Rotation:** `DailyGameMenu.Games` (TD «td», match-3 «m3»); `TodayIndex` = local date's day number % count, so the
  games alternate by day; the banner motto shows «Сегодня: <name>» (`#banner_today`, ModeBannersController), «Играть»
  (and «Ещё раз» on any end card) loads today's game. One energy pool for all games (TdEnergy).
- **Scene** `Scenes/Match3.unity` (SetupProjectMatch3.BuildMatch3Scene, registered in EditorBuildSettings): camera,
  EventSystem, settings card, `Match3Game` -- the whole game is UI built at run time (canvas 1280x720 reference).
- **Art** `UI/MiniGame/M3_<Stone|Coal|Copper|Iron|Gold|Crystal>.png` (128 px) + `M3_Mine.jpg` (1280x720 wall), ~90 KB,
  in the install; made by `python Tools/minigame/m3_assets.py` (re-run after changing m3_pieces.py or mine()).
- **Rules (code: Match3Game.cs, numbers MatchRules):** 8x8 board, cell 58; swap by swipe or tap-tap; a swap with no
  row goes back; every run of 3+ clears; points = Σ piece points × row mult (4 = row4, 5+ = row5) × cascade mult
  (1 + step × (chain-1)); each cleared piece adds `match_time_per_piece` s (bar capped at time_max); the bar drains
  `drain_start + drain_growth × elapsed` per second; kinds grow by one every `kinds_every_sec` up to kinds_max (order
  stone, coal, copper, iron, gold, crystal); a full scale credits `scale_crystals` at once (Wallet + MatchStats), next
  scale × `scale_growth`; no move left -> «Перемешиваем» reshuffle; time 0 -> end card.
- **HUD:** menu TL (pauses, hides the rest: settings / main menu, as TD), points TC, time bar over the board, crystal
  scale left («N / M очков», +1 crystal on top, pulses on a crystal), ore column right (locked greyed, «скоро» under
  the next), crystals chip TR, popups «+N», «Цепочка ×N!», «Новая руда!».
- **End card** is now shared: `MiniGameEndCard.Show` (TD and match-3): title («Время вышло» / gold «Новый рекорд!»),
  «Очки: N», previous record, +N crystals, green «Забрать 2N» (ad place `match_double` / `td_double`), «В меню» +
  «Ещё раз». Record per game: `MatchStats` (PlayerPrefs minigame.match.record / .crystals).
- **Sheet:** tab «Мини-игра: три в ряд» (gid 2000094) merged into minigametd.csv (sheet_tabs.csv), 22 `match_*`
  keys; 11 texts `#banner_today`, `#match_*` on «Тексты: интерфейс и меню» (prefix `#m3_` is the CAMPAIGN's -- do not
  use it); «Оглавление» row 40.
- **TEMPORARY test switch** (the user, 2026-12-11: «временную заглушку для тестов»): on the modes screen, while the
  «Мини-игры» banner is centred, an IMGUI button at the top «ТЕСТ: по дню (…)» cycles by the day -> Оборона башнями ->
  Три в ряд; «Играть» then starts the picked game (`DailyGameMenu.TestPick`, PlayerPrefs `minigame.test_pick`, -1 = by
  the day). Under `#if !CB_RELEASE` -- not in a release build. Remove it before release with the rest of the stubs.
- **Open:** balance untuned (the probe bot, picking the first move it found, made 3 crystals in 25 moves with the time
  held full); the user's playtest; special pieces maybe later.

### Match-3 look rework (2026-12-11, asked, waiting for the user's pick)
The user disliked the plain vertical crystal scale and asked for another background. Concepts
(`Tools/ui/minigame_match3_look_concepts.py` -> `Design/concepts/minigame-match3/Look_*.png`):
scales А growing crystal cluster lit from the bottom, Б mine cart on switchback rails to the crystal, В round ring
around the crystal + crystals won this run; backgrounds 1 crystal cave, 2 mine tunnel into the depth, 3 open quarry by day.
Then the user asked for the SAME vertical scale, only prettier: `Tools/ui/minigame_match3_bar_concepts.py` ->
`Bar_1..3.png` + `Bar_All.png`: 1 glass tube in a gold frame with a glowing potion and bubbles, 2 wooden gauge with iron
bands and 10 gem sockets lighting up, 3 the bar is a long faceted crystal lit from inside. Waiting for the pick.
**Picked + BUILT 2026-12-11: «Колба» (1)**, the user's tweaks: the crystal smaller (46 units) and floating a little above
the gold cup, no «+1» label. Layers from `Tools/minigame/m3_tube.py` (M3_TubeBack/Liquid/Front/Surface + M3_Bubble,
~11 KB, install): the potion is a vertical Filled image mapped onto the glass (LiqBottom..LiqTop of the 176x760 canvas),
the bright surface rides the level, 5 bubbles rise and restart at the bottom (stop on pause). Points labels moved 20 lower.
Background: replaced by the 3D mine render (below).

### 3D mine background (2026-12-11, APPROVED and IN THE GAME as M3_Mine.jpg, ~85 KB install)
The user: «сделай красивую 3д шахту, отрендерим и поставим на фон». `Tools/blender/m3_mine_bg.py` builds it procedurally
(faceted rock tunnel into the depth, timber frames, rails, warm lanterns, violet/blue crystal clusters with lights, a cart
of ore left, crates + barrel + pickaxe right, a warm glow at the far end, Eevee + compositor bloom) and saves
`Blender/MiniGames/M3_Mine.blend`. Render `Design/concepts/minigame-match3/Mine3D_Render.png`, over the game screen
`Mine3D_Game.png` (`Tools/ui/minigame_match3_mine3d_preview.py`). On approval: render 1280x720 into
`Assets/_Project/UI/MiniGame/M3_Mine.jpg` (same file, the scene already uses it -- no code change).
Render: `blender --background --python Tools/blender/m3_mine_bg.py -- <out.png> 1920 1080 [blend]`.
2026-12-11 fixes (code only, NO setup yet): the tube's gold cup removed (with the crystal floating above it, it read as a
stray ring; crystal lowered 10 to sit just over the tube); «Нет энергии» window 340 tall with more room under
«Подождать» (like the rate-us banner), «0/3» moved left of the bolt (they overlapped).

## Game 3: sea run «Морской забег» (discussion started 2026-12-11)
The user's decisions: 3D, camera behind the ship (our sandbox ship); three lanes, swipe left/right; 3 hull holes (3 hearts,
a hit on a reef/ship takes one; a chest of planks sometimes mends one); crystals by a scale like the match-3 (miles +
chests give points, full scale = +1 crystal, the next longer).
Round 2: obstacles = reefs and rocks, cannonballs from the shore (a red circle on the water first, the ball lands a
second later), a sea serpent across two lanes / a whirlpool (rare, big). On the water only gold chests (points) -- no
planks, so the 3 hearts do NOT mend; no wind/magnet bonuses. Harder over time = obstacles come denser (speed stays).
Camera (the user, 2026-12-11): NOT behind the ship but the sandbox's third-person view -- pitch 50, yaw 0, vertical FOV 60,
the ship low on the screen sailing up. Concept: `Tools/blender/searun_concept.py` (scene: our ShipWar.fbx with the
building palette, faceted sea, cliff shores with cannon towers, reefs, a red landing circle + falling ball, serpent humps,
gold chests, foam lane marks) -> `Design/concepts/minigame-searun/SeaRun_Render.png`; HUD over it by
`Tools/ui/minigame_searun_concept.py` -> `SeaRun_A_Play.png` (menu TL, points + metres TC, 3 hearts + crystals TR,
the game's «Колба» tube left). Sent for approval.
Round 3 (the user, 2026-12-11): NO points scale and NO distance. Crystals simply turn up now and then on one of the three
lanes; sailing through one = +1 crystal. Hearts stay top right. The sea looks like the sandbox's (same water), the reefs
too; full islands with mountains and forests on both sides. Build a short stretch of the route and repeat it one after
another for the whole way. (Gold chests have nothing to give now -- dropped.)

### Sea run stage 1 BUILT (2026-12-11, look for approval; user not seen in the game)
- Scene `SeaRun` (SetupProjectSeaRun.cs, in the build list), `Scripts/MiniGames/SeaRunGame.cs` (+ SeaRunRules, SeaRunStats);
  in the «Игра дня» rotation as the 3rd game (`#searun_name`) and in the test switch.
- The route = ONE stretch built at start from install library islands, laid end to end per shore with
  `searun_island_overlap` (30): left Isl-start4 (turn 0) + Isl-bot1 (turn 2), right Isl-bot1 (0) + Isl-start4 (2) --
  the pairs/quarter-turns with the straightest shores, found by a search over the library's land cells (islands are round
  blobs: one island per shore left open sea). The stretch is cloned 3x and moved ahead. Sandbox Ground/Relief/Water prefabs
  (water through LightenCoast), trees on Forest cells (TdFir/TdLeafy merged per material), island decor merged.
- Camera = sandbox angle (pitch 50, FOV 60), `searun_camera_distance` 26, looks `searun_camera_ahead` 8 ahead.
- Gameplay already in: 3 lanes (swipe / arrows), reefs (DecorRocks on a turquoise disc), shore cannonball (red ring, ball
  falls in the last `searun_cannon_warn_sec`), serpent across 2 lanes (after 15 s), crystals (+1 at once), 3 hearts, denser
  over time (`searun_gap_*`). HUD is a placeholder (♥ text + «+N»); end card, menu button, pause NOT yet.
- Sheet: tab «Мини-игра: морской забег» (gid 2000095), 16 `searun_*` keys.
- Known: crystal and red ring are too small on screen; channel narrow (shallows reach the lanes).
- Probe photos: Design/concepts/minigame-searun/SeaRun_Unity_*.png (the probe test was deleted).

### Sea run stage 2 BUILT (2026-12-11; the user approved the look: «да, доделывай» + crystal effects, rock break)
- HUD as the other mini-games: menu top left (pause, settings, main menu), the run's crystals in a chip top centre (pops
  on a pick-up), three heart icons top right (a lost one greys out with a pop). End: the ship lists and sinks, then
  MiniGameEndCard («Корабль разбит», «Кристаллов: N», record = crystals in one run, ad place `searun_double`).
- Crystals: 2.6x gem 1.3 above the water, bobbing, swaying ±0.3 sideways, turning, pulsing; an additive violet glow
  disc on the water (SeaRunGlow) and rising sparkles; a pick-up = a burst of sparkles.
- A hit: the reef's rocks shatter into spinning pieces that fly up and drop into the sea with small splashes, rock dust,
  a big splash, camera shake 0.35 s, the ship jolts and blinks while safe. Cannonball landing = a splash.
- Effects are three shared runtime ParticleSystems (Emit, no per-object systems: mobile); materials SeaRunSpark/
  Splash/Dust/Glow from ParticleMaterial + SoftDot. Red ring bigger (1.5) and pulsing. Channel half 8.
- Texts #searun_wrecked, #searun_crystals_n. Photos: SeaRun_Unity_2.png, SeaRun_Unity_Hit.png.
- Not seen by the user in the game; balance untuned.

### Sea run obstacles rework (2026-12-11; the user: no cannonballs, no serpent; «что-то уникальное», picked current + kraken)
- Cannonballs and the serpent REMOVED (code, keys searun_cannon_*/serpent_*, materials SeaRunBall/SeaRunDanger).
- **Current** (`searun_current_chance/length/push_sec`): a band across all three lanes with white chevron streaks drifting
  sideways; inside it the ship drifts one lane the current's way every push_sec; past the outer lane it scrapes the shore
  (a heart, dust). A reef waits on the downstream lane at 0.7 of the band. From 8 s.
- **Kraken's tentacle** (`searun_tentacle_*`): procedural low-poly arm (plum skin SeaRunTentacle, pale suckers
  SeaRunSucker, curls forward at the top) on one lane, rhythm down `down_sec` (bubbles in the last `warn_sec`) / up
  `up_sec`; hits only while up (rise > 0.45): pass when it is down. From 15 s.
  NEW MODEL -> `searun_tentacle_chance` = 0 until the user approves its render.
- BUILT (setup x2 green), probe photos Design/concepts/minigame-searun/Current_Tentacle_Top.png and
  Tentacle_Approval.png (tentacle close-ups) sent for approval; probe deleted.
- Tentacle water rings (the user, 2026-12-11): 3 thin rings per arm (RippleMesh, SeaRunRipple soft particle material,
  alpha per ring by MaterialPropertyBlock) spread 0.6 -> 2.6 and fade over 1.5 s while the arm is up; small quick rings
  (0.3 -> 1.1, 0.6 s) while the water boils before it rises. Photo Tentacle_Ripples.png. Tentacle still chance 0.
- 2026-12-11: the user APPROVED the tentacle -> `searun_tentacle_chance` 0,15 (CSV + sheet; rides with the next setup).

### Sea run fixes 2026-12-11 (the user's playtest; code only, NO setup -- rides with the next one)
- Ship wake: foam particles left at the bow spreading sideways (a V behind the ship), a stern trail, bow spray
  (4th shared system `_wake`, gravity 0, SeaRunSplash material).
- Ground flicker / «double texture»: overlapping islands of one shore were coplanar. The second island of each shore now
  lies +0.025 higher; all island waters sit 0.03 low (+0.012 more for the second) so a neighbour's beach never z-fights.
  Not verified on screen.
- End card: MiniGameEndCard with mainLine null shows only the crystal row, bigger (gem 84, «+N» 50) and centred higher;
  the sea run passes null (no «Кристаллов: N», no previous record). #searun_crystals_n is unused now (kept in the sheet).
- 2026-12-11: open water first: `searun_start_clear` 70 cells (~8 s) before the first obstacle (the user: no instant hits at the start). Code only, no setup.

## Mini-tutorials (discussion 2026-12-11)
The user's decisions: the game WAITS for the action (a hand shows the gesture + a short line; the game goes on only after the
player did it), 2-4 steps per game; shown in each game's first run (that run costs no energy) and again via a «?» button in
the game's menu. Sea run: ONE step only (the user: no current/tentacle steps) -- swipe to change lanes.
Proposed steps: TD 4 (tap a ruin / pick a tower / upgrade / don't let orcs reach the hall), match-3 3 (swap two pieces /
time bar / flask). Concepts: Design/concepts/minigame-tutorials/Tut_*.png (Tools/ui/minigame_tutorial_concepts.py):
darkened screen with a gold-rimmed hole, a cartoon pointing hand with tap rings or a dotted swipe trail, a parchment plaque.

### Mini-tutorials BUILT (2026-12-11, setup x2 green, photos Tut_InGame.png; not played by the user)
- Glove approved (the 3D render, Tools/blender/tutorial_hand.py -> Tools/minigame/tutorial_sprites.py makes
  UI/MiniGame/Tut_Hand/Tut_Hole/Tut_Ring.png, TdArt.tutHand/tutHole/tutRing).
- `MiniTutorial` (Scripts/MiniGames/MiniTutorial.cs): dim of 4 sides + soft hole sprite + gold ring, glove tap/swipe
  animation (unscaled time), parchment plaque next to the hole, optional «tap to continue» catcher; `Done/MarkDone(id)`
  in Prefs `minigame_tut_done_<td|m3|sea>`; `MarkHelp` turns a menu round into the «?» entry.
- First run of each game is FREE (DailyGameMenu.Play skips TdEnergy.Spend while the game's tutorial is not done).
- Sea run: the run waits (ship rocks) until the first lane change; one step «#mtut_sea_1». Done on the swipe.
- Match-3: time frozen until done; step 1 hole round a real move (FindMove), swipe; after the first row -> step 2 time
  bar, step 3 flask (tap each). Done after step 3.
- TD: `HoldWaves` until the tower: 1 ruin nearest the portal (tap), 2 the archer slot of the wheel, 3 the hall's lives
  (tap; waves start, done marked), 4 later when coins pay: game stops (timeScale 0), tap the tower, then «Улучшить».
  The hole follows its slot every frame (MiniTutorial.Move).
- «?» third entry in each game's menu: replays the steps as tap-to-continue over the paused game.
- Texts #mtut_* (11) in «Тексты: интерфейс и меню». Dim alpha 0.75 (linear colour: 0.58 looked too weak).
- Trap: a PlayMode photo that sets camera.targetTexture changes the camera's pixel size -> screen-space holes drift on
  the photo only (TD refits its FOV each frame). A sprite-less Image dim looked absent on probe photos: it was the probe's
  "off" frame reading the same RT; the dims draw.
- Editor: toolbar «Аккаунт» -> «Мини-игры: показать обучение заново» deletes minigame_tut_done_* only.

### Tutorial round 2 (the user's playtest, 2026-12-11)
- No «шаг N из M» marks; TD lives step dropped; match-3 = ONE step (only the shown swap is taken, rounded-RECT frame
  Tut_HoleRect/Tut_RingRect, 9-sliced border 40); sea run ring centred on the ship's renderer bounds.
- TD blocks everything else: step 1 only the shown ruin answers, step 2 only the archer (others greyed), upgrade step
  only the tower then «Улучшить» (sell blocked). TD now: ruin -> archer (waves start, done) -> later the upgrade.
- «?» now works: TD reruns ruin+archer with the time stopped (if an archer is affordable and a ruin is free, else the
  ruin shown, a tap closes); match-3 reruns the swap step; sea run waits for a lane change again.
- TD board: the flat «Bridge» quad at the road's self-crossing removed (it drew a brown square on the winter map).
- Unused now: #mtut_td_3, #mtut_m3_2/3, #mtut_step (kept in the sheet).

### Round 3 (2026-12-11, code only, NO setup yet)
- Tutorial: no plaque at all (the glove only); the texts stay unused in the sheet.
- Sea run: tutorial ring from the ship's MeshRenderers only (the wake particles had pulled the centre behind the stern).
- Kraken tentacle surfaces somewhere else every time: once under (0.3 s into its down time) it moves to another lane and
  up to 3 cells along the path (never closer than 8 cells to the ship), can hit again; boiling water is the warning.

## Game 4: memory pairs «Найди пару» with sandbox buildings (discussion started 2026-12-11)
The user's decisions so far:
- Rounds that grow: 3x4 (6 pairs), then 4x4, 4x5, 5x6...; a cleared round starts the next, bigger one.
- The run ends on HEARTS for mistakes (a wrong pair costs a heart), no time limit.
- +1 crystal for every cleared round (more on late rounds), no scale.
- Cards: a sandbox building (the ready level icons) on a coloured background per building kind; parchment back with a crest; 3D flip.
- 5 hearts at the start, +1 back per cleared round (cap 5).
- Start peek: every card face up for 2-3 s at each round start (a bit longer on big rounds), then flips down in a wave.
- A heart is lost only for a FORGETFUL miss: the first card's twin had already been seen and the player opened another card. A miss on unseen cards is free.
- Concept screens Design/concepts/minigame-pairs/Pairs_*.png (Tools/ui/minigame_pairs_concept.py): oak table with a map scroll, 4x4 round, colour per building kind, parchment back with a red tower crest, faded found pair with a green check, peek bar under «Раунд N», 5 red hearts top right.
- Card back CHOSEN «Корона» (2026-12-11, after the red tower crest and 4 backs were rejected): deep red velvet, gold corner fittings, a gold wax seal with a crown (Tools/ui/minigame_pairs_seals.py seal_crown). Homes' face colour moved red -> rose so no face reads as a back. Screens: Pairs_C_Crown.png.
- BUILT 2026-12-11 (setup x2 green, probe photos Design/concepts/minigame-pairs/Pairs_InGame.png; the user has not played it):
  Scripts/MiniGames/PairsGame.cs (PairsRules, PairsStats, PairsGame), Editor/SetupProjectPairs.cs (scene Scenes/Pairs.unity,
  in the build list; the 27 face buildings and their kind colours live HERE), pictures Tools/minigame/pairs_assets.py ->
  UI/MiniGame/Pairs_Back.png, Pairs_Inner.png (tinted by kind), Pairs_Frame.png, Pairs_Table.jpg (~73 KB, INSTALL; the
  faces are the sandbox's UI/Icons level-1 pictures, already in the install). Banner rotation id «pairs» (4th game).
  Sheet tab «Мини-игра: найди пару» (gid 2000096, merged into minigametd.csv, keys pairs_*): hearts 5, +1 back a round,
  crystals 1 a round (+1 from round 4), peek 2 s + 0,05 s a card, flip 0,22 s, miss shown 0,8 s, rounds 4x3, 4x4, 5x4,
  6x4, 6x5, 6x6 (the last repeats). Texts #pairs_name/_round_n/_over/_rounds_n, #mtut_pairs_1.
  - «Seen» = opened by the player's tap this round; the start peek does NOT count (else every miss after it would cost a heart).
  - Opening a KNOWN wrong card second (seen before, not the pair) costs nothing: only the first card's twin is checked (the user, 2026-12-11: «оставить так»).
  - Tutorial (one step, no words): after the first peek the glove taps one card of a pair, then its twin; no other card
    is taken; «?» in the menu shows it again on a pair still face down. The first run is free (energy) like the others.
  - End card: «Сердца кончились» / record by rounds cleared, «Раундов: N», crystals, ×2 for an ad, «В меню», «Ещё раз».
  - Round sizes REDONE (the user, 2026-12-11: too hard): 2x2, 3x2, 3x3, 4x3, 4x4, 5x4, 5x5, 6x5, 6x6 (pairs_rounds 9); an
    odd field (3x3, 5x5) leaves its CENTRE cell empty (PairsGame.StartRound). Code + CSV + sheet, setup green.
  - Background: the oak table + parchment REJECTED (2026-12-11). Three 3D renders offered (Tools/blender/pairs_bg.py
    tavern/square/royal; screens Design/concepts/minigame-pairs/Bg_*.png): А таверна, Б площадь, В королевский стол.
    PICKED «А. Таверна» (2026-12-11): rendered 1920x1080 by pairs_bg.py tavern (more props: pewter plate with cheese,
    knife, pipe, loaf with cuts, coins on the planks) and scaled to UI/MiniGame/Pairs_Table.jpg 1280x720 (65 KB,
    install). pairs_assets.py no longer writes the table. Setup green with it and the new rounds; NOT photographed in the
    game (the user opened Unity during the run).
  - Open: balance (peek length) after the user plays; a «found» check mark was in the concept, the game only fades the pair.

## Mini-games picker + energy shop (discussion 2026-12-12)
The user: «при нажатии на мини-игры открывался экран выбора миниигры и он сам решал куда тратить свою энергию,
при этом у него должна быть возможность купить энергию». Decisions:
- A picker SCREEN: four game cards in a row (picture, name, record, «Играть ⚡1»); energy + timer on top with «+».
  «Играть» -> loading -> the game at once (no more windows).
- «Игра дня» stays as a BONUS: one card a day wears the «Игра дня» ribbon (bonus to settle: crystals x2 proposed).
- Energy: by ad (as now) AND for real money -- both packs of energy and UNLIMITED energy for a time.
- Bought energy goes OVER the max (e.g. 18/3); the timer stands while above the max; nothing burns.
- Concepts drawn (Tools/ui/minigames_picker_screen_concepts.py -> Design/concepts/minigame-picker/Picker_A/B/C.png):
  A the picker (back button, energy pill 3/3 with «+», timer, crystals, «Мини-игры» band, 4 cards, «Игра дня» ribbon
  with «сегодня кристаллы ×2»); B the «Энергия» window (ad +1 «ещё 3 сегодня», packs ×5/×15/×40 for 0,99/1,99/3,99 $,
  unlimited 1 day 2,99 $ / 7 days 7,99 $ -- placeholder prices); C the picker during an unlimited pass (∞, timer of the
  pass, «Играть» without the cost).
- 2026-12-12 verdict: the «Игра дня» ribbon over the card top clashes with the band -> three markings INSIDE the card
  (Today_1_Gold / Today_2_Corner / Today_3_Seal, Today_All.png). The ENERGY WINDOW is postponed: discuss and build it
  only after the picker screen is built and approved.

### Picker screen BUILT (2026-12-12, «Игра дня» variant 1 picked)
- DailyGameMenu.PlayFromModes now opens the picker (canvas MiniGamesPicker, order 40): dark veil, back button, energy
  chip «N/max» with a green «+», «+1 через ММ:СС» under it, crystals chip, the red band «Мини-игры», 4 cards (picture
  TdArt.gameCards = UI/MiniGame/Card_<id>.jpg from Tools/minigame/picker_cards.py, ~155 KB install; name; record line
  #minigames_rec_*; «Играть ⚡1», free (no bolt) while the game's tutorial is not done).
- Today's game (by the date, rotating) wears a breathing gold panel behind the card, a gold picture frame and the plate
  «Игра дня ×N»; N = minigame_today_crystals (2, TD tab of the sheet). DailyGameMenu.CrystalFactor multiplies every
  payout of the run started from today's card (TD chiefs, match-3 scale, sea pickups, pairs rounds); the sea run's
  record still counts pickups (_picked), not the multiplied crystals.
- End card «Ещё раз» = DailyGameMenu.PlayAgain (the same game). The TEMPORARY «ТЕСТ» switch is GONE (the picker does it).
- «+» opens the old ad window titled «Энергия» (#minigames_energy, «Смотреть» = +1 energy) -- TEMPORARY until the
  energy shop window, which is discussed and built only after the user approves this screen.
- Trap: the photo helper (ShootThrough/ShootWithUiAt) loses a translucent veil -- the in-game photo
  Design/concepts/minigame-picker/Picker_InGame.png is composited from two shots (menu alone + opaque black veil).
- APPROVED by the user 2026-12-12 («Утверждаю»). Next: the energy shop window (discussion).

## Energy shop window (discussion 2026-12-12, after the picker was approved)
The user's decisions: ad +1 energy up to 3 times a day; unlimited passes for 1 hour, 1 day, 7 days; with no energy
«Играть» opens the SAME «Энергия» window (after an ad/purchase the game starts at once). Packs: priced from «a run ~10
crystals for 1 energy» -- energy must be cheaper than buying those crystals in the shop (store ≈200 crystals per
0,99 $), and the window must push the unlimited passes. AGREED 2026-12-12: packs ⚡25 = 0,99 $, ⚡60 = 1,99 $;
unlimited 1 hour 0,99 $, 1 day 2,99 $, 7 days 7,99 $ (prices live in Google Play, the sheet holds amounts/durations);
NO cap on crystals during an unlimited pass (the user: «без предела»). Layout (concept Energy_A.png): passes on top,
big, gold; «Выгоднее всего» ribbon on 7 days; packs smaller below; the ad row (3 a day) at the bottom; NO close
cross and NO per-day price line (the user, 2026-12-12) -- an underlined «Закрыть» under the content instead, with room
below it (as «Подождать» in the «Нет энергии» window).

### Energy window BUILT (2026-12-12)
- DailyGameMenu.OpenEnergy(index) replaces the old «Нет энергии» window: opened by the picker's «+» (index -1) and by
  «Играть» without energy (index = the game; after an ad or a purchase that game starts at once, AfterEnergy). Layout as
  concept Energy_A (photo Design/concepts/minigame-picker/Energy_InGame.png): status line, 3 passes (gold, «Выгоднее
  всего» on the last), 2 packs (the second with a computed «+N%» = energy per dollar vs pack 1, nearest 5), ad row with
  «ещё N сегодня» / «на сегодня всё», underlined «Закрыть».
- TdEnergy: GiveBought (over the max, the refill clock stands above it -- Settle already did), AddPass/Unlimited/
  PassSecondsLeft (pref minigame.energy_pass_until, UTC; a new pass adds after a running one), TakeAd + AdsLeftToday
  (td_energy_ad_per_day, local date). Spend() is free while Unlimited; the picker shows «∞», «Безлимит: ещё …» and
  «Играть» without the bolt.
- EnergyProducts (TdEnergy.cs): energy_pack_1/2, energy_pass_1/2/3, all consumable; in Store.Catalog, Store.UsdOf
  (energy_*_usd stand-ins) and Store.Grant. Sheet keys on the TD tab: td_energy_ad_per_day, energy_pack_N_amount/usd,
  energy_pass_N_hours/usd. 12 texts #energy_* + #minigames_pass_left.
- Google Play: the five products appended to Design/store/play_products.tsv + product_ids.txt (prices 0.99/1.99/0.99/
  2.99/7.99; 1.99 and 2.99 added to Tools/store/regional_prices.py PRICES). CREATED + ACTIVATED in Play Console
  2026-12-12 by Claude through the built-in browser (the Play API still answers 403 on writes): each has en-US + ru-RU
  listings, purchase option «buy» ACTIVE, 174 regions, USD price as above (checked by an API GET).
- Checked by a probe: ad count 3 -> 2, a pass spends nothing, a pack goes over the max (0+1 ad +25 = 26). Not seen by the user.
