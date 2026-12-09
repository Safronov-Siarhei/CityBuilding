# Store listing (Google Play)

**Status (2026-11-10):** two icon candidates, each as a flat drawing (king corrected once by the
user) and as a 3D render from the game's models; waiting for the user's corrections and pick. Not yet uploaded anywhere; no store screenshots yet. Rate-us window: concept + mock-up only.

## Store graphics (2026-12-07: icon (orc) + siege banner with logo UPLOADED to the default listing draft)
- `Tools/store/make_feature_graphic.py` -> `Design/store/Store_Icon_512.png` (the launcher icon AppIcon.png, 3D orc,
  at 512, no alpha: the store icon must match the launcher one), `Feature_A.png` (1024x500: summer loading picture +
  menu logo, dark oval behind the logo, vignette), `Feature_B.png` (same + the rate-us orc chief on the right,
  facing the King already in the picture), `Feature_Sheet.png` (both + the middle a narrow header keeps).
- **Siege banner (the user, 2026-12-07: «сделай штурм стены орками»)**: `Design/store/Feature_Siege.png`, rendered by
  `render_icons_3d.py -- siege <abs out> 2048` (2048x1000, downscaled to 1024x500): linked copies (`copy_of`) of the
  game's models -- Fence1-lvl5 wall (straight pieces turned 90), Gate1-lvl5 (yaw 90, env SIEGE_GATE_YAW), two
  WallTower-lvl5, archers/crossbowmen lvl2-3 on the walk, SiegeRam at the gate, SiegeTower at the wall, OrcChief x1.25 in
  front, ~70 orcs (grunts, brutes, throwers, torchbearers with point lights), a lvl4 town + Castle behind, three
  fires with smoke puffs, sunset sky.
  Round 2 (the user: barbican, walls not joined, few defenders, siege bridge + fight on the wall, arrows, dead orcs):
  the wall is laid like the capital cutscene (`Tools/blender/cinematic/capital.py`): FortifiedGate1-lvl5 (Barbican,
  3 cells, yaw 90 when the wall runs along X), FortifiedTower1-lvl5 (2x2) on half cells +-5.5, straight pieces at
  every whole cell outside them; walk at z 1.3 (walls_walk.HEIGHT[5]); a plank bridge from the siege tower's top
  (z 1.5) to the walk, orcs on it and on the walk fighting men-at-arms/knights; archers every 0.6 cell on the walk
  (NOT on the Barbican/towers: their tops are pointed roofs); 60 arrows in flight on arcs, arrows stuck in the
  ground; dead orcs (`lie()`: turned over, lowest point on the ground) under the wall and in a foreground clearing.
  Round 3 (the user): fewer arrows (18 in flight, 12 in the ground, 0-2 per dead); walls and Barbican are GREY at
  every level and FortifiedTower LIGHT at every level (lineup render) -> the towers are now the wall's grey
  `WallFortTower-lvl5`, yaw 180 (door to the town); only small orcs on the wall (OrcGrunt/OrcThrower), two more
  climbing INSIDE the siege tower; fighters and nearby archers turned to the fight (a model faces -Y: yaw =
  atan2(dx, -dy)).
  Round 4 (the user: «остальное норм»): dead orcs sink by a third of their lying thickness (horns/weapons made them
  float); the climbing orc stands on the tower's middle floor (z 0.8, x0.85 so his horns clear the top floor 1.35) --
  at z 0.55 he cut through the floors.
  **Logo (the user, 2026-12-07, after a look at 12 top games' banners: 9 of 12 carry their name):** the menu logo at
  the TOP MIDDLE over the Barbican's spires, 40 % of the width, dark glow: `make_feature_graphic.py siege` composes it
  on `Design/store/Feature_Siege_Raw2048.png` (the raw render, kept so the logo can move without re-rendering) ->
  `Feature_Siege.png` = THE store banner.
- **Uploaded 2026-12-07** to Play Console → Привлечение пользователей → Страницы приложения → «Стандартная страница»
  (created that day, saved as a DRAFT «Сохранить как проект»; en-US; name «CityCraft», short/full description and
  screenshots still empty): «Значок приложения» = Store_Icon_512.png, «Картинка для описания» = Feature_Siege.png.
  How (the built-in browser has no file upload): in the Console tab, `fetch` the file from the PUBLIC repo's
  raw.githubusercontent.com URL (CORS allowed), wrap it in a File, put it into the asset library's
  `input[type=file]` via DataTransfer + a `change` event; then «Открыть библиотеку объектов» on the slot, pick the
  asset, «Добавить на страницу приложения». The file must be pushed first.
- Trap: Load_summer.png already has the King in the middle -- do not paste another King (first try had two).

## Screenshots (2026-12-09: look chosen, 5 of 8 made, NOT uploaded)
- **The template** (the user asked for one so new frames are swapped in fast): raw 1920x1080 frames in
  `Design/store/screenshots/raw/`, one row each in `Design/store/screenshots/screenshots.tsv` (order, raw file,
  EN caption, RU caption as "Title | line under it"), `python Tools/store/make_screenshots.py build [orders]`
  writes `Design/store/screenshots/en|ru/NN.png`.
- **Screenshot Studio** (the user's idea, 2026-12-09): a small Windows window, `Tools/store/ScreenshotStudio.bat`
  (= `pythonw Tools/store/screenshot_studio.pyw`, tkinter + Pillow, uses make_screenshots.render). Load any
  screenshots (any size; a two-monitor 3840-wide shot is cut to the left/right monitor, «Авто» = left when wider
  than 3:1; other sizes cut to 16:9), pick a caption template (`Design/store/screenshots/templates.tsv`, en<TAB>ru)
  or type one, preview EN/RU, «Сохранить этот / все» = <name>_en.png + <name>_ru.png in a chosen folder,
  «Сохранить как шаблон» appends to templates.tsv, «Положить в набор» №N = raw/store_N.png + its row in
  screenshots.tsv + rebuild en|ru/NN.png. Not seen by the user yet.
  **LATER (the user, 2026-12-09): make it a separate full application with wide features** -- not now. Ideas
  offered: styles A-F per shot, a character cut-out to place, caption position/size/gradient sliders, crop/zoom with
  the mouse, before/after split, all 9 languages + a fit check, tablet 7"/10" + portrait + banner/icon sizes (later
  App Store/Steam), an 8-slot store set with drag-to-reorder, a «как в Google Play» page preview, Google rule check
  (sizes, banned words), saved projects, «Снять из игры» (StoreShots), upload to Play Console by the API, one .exe
  (PyInstaller) with drag-and-drop and the game's dark skin. My first five: crop/zoom, Play preview, style+hero per
  shot, the 8-slot set, the .exe.
- **Look = style E, gradient 1** (the user, 2026-12-09), after the top city builders' pages (Township, Clash of Clans,
  Rise of Kingdoms, Forge of Empires, SimCity, Pocket City 2, City Island 5 -- most hide the HUD, big chunky capitals,
  two lines, a character, split frames): the frame full-bleed, a tall smooth warm-brown band at the bottom, the
  title in gold-gradient capitals with a thick dark edge and an extrusion, the line under it in cream capitals.
  Rejected/kept for comparison in the script: A frame, B scroll ribbon, C wooden plaque, D Township plank,
  F hero cut-out (Peek_King), E gradients 2 (dark cloud) and 3 (glow only).
- **Shots** (the user's own, taken in the Windows build with Win+PrtScn): 1 city (raw 1), 2 islands (raw 2),
  3 dungeon (raw 4), 4 campaign (raw 5), 5 modes/Invasion (raw 6). Raw 3 (dungeon pond) and 7 (Invasion wave 3)
  judged weak. Captions are the user's ideas ("построй свой город", "открывай новые острова", "исследуй
  подземелья", "проходи сюжетные миссии", "играй в разные режимы").
- **Open:** 3 more shots (proposed: «управляй своей армией» -- a fight at the walls, the strongest missing one;
  «улучшай здания»; «играй без интернета» = the top search term). Frames 2/4/5 are far: heroes tiny at store size,
  closer re-shoots proposed. The RU listing shows the English in-game interface -- re-shoot in Russian for it.
  Whether to hide the HUD (most top pages do; no hide-HUD key in the game yet).
- Google rules: PNG/JPEG no alpha, 320..3840 px, long side <= 2x short (Pixel 6 Pro 3120x1440 is too wide: crop),
  2-8 shots, 4+ at >=1080 px for featuring; no "best/#1/free/sale", no Play badges, no rankings.
- Scripted frames: `Assets/_Project/Tests/PlayMode/StoreShots.cs` ([Explicit], `run.ps1 -Steps playmode -Filter
  StoreShots -Graphics`, raw to playtest_shots/store/): builds a town round the castle on Map3, ends the start chain
  (TryBeginChain by reflection), fills the houses, store-capped resource numbers, EN+RU HUD. The user preferred
  their own frames; kept for the battle shot.
- Competitor screenshots were downloaded only for a comparison sheet in the scratchpad, never committed.

## Texts / ASO (2026-12-07)
- `Design/store/ASO.md`: Google Play search suggestions (EN+RU) for ~30 seeds each, the top 8 per key query with
  installs, the ranking rules, the recommended title/short/full description EN+RU (title EN (the user picked) «City Craft: Medieval
  Builder», RU «CityCraft: Средневековый город»; «offline / без интернета» in the short one). Waiting for the user.
- How the data was taken (no paid tool): play.google.com in the built-in browser -- the search box's suggestions
  (set the input's value + an input event, read `[role=option]`), and `fetch('/store/search?q=..&c=apps&hl=..&gl=..')`
  -> app ids -> each details page's <title> + installs.

## Icon
- **The game's icon NOW = the 3D orc** (the user, 2026-11-10: «поставь пока что орка, оставим вопрос
  открытым»): `Assets/_Project/UI/AppIcon.png` (1024, rendered straight there by
  `render_icons_3d.py -- orc <abs path>/AppIcon.png 1024`); SetupProject sets it as the default icon.
  Replacing the file keeps its GUID, so no setup is needed to switch. 2026-12-07 the user: «иконку я уже утверждал» -- the orc is THE icon (store icon = Store_Icon_512.png).
- Concepts proposed: island diorama, orc over the wall, builder king, banner crest, galleon. The user
  picked **2 (orc)** and **3 (king)**; both polished, to be A/B tested later with Play Console store
  listing experiments.
- `Tools/store/make_icons.py` (PIL, no inputs) draws both and writes `Design/store/`:
  `Icon_Orc_512.png`, `Icon_King_512.png` (the store needs 512x512 PNG, no alpha) and
  `Icons_Sheet.png` (Google Play's rounded mask, at 512/192/96/48 px: 48 is the size in search).
- Style: flat cartoon, thick dark outline, cel shading via `clipped()` (shade polygons masked to a
  shape), `soft()` glows, vignette. Orc: sunset, smoke, embers, mossy wall, iron axe. King: town,
  scaffolding, red cloak with ermine, crown, hammer, sparkles.
- **3D versions** (the user asked, 2026-11-10): `Tools/store/render_icons_3d.py` renders the same two
  ideas in Blender from the game's own models (opens Buildings-Size1-Models.blend, never saves):
  `orc` = OrcChief behind a stone wall built from boxes, sunset backdrop plane, fire lights, embers;
  `king` = HeroKing with BOTH arm meshes hidden (ArmSword/ArmShield are single meshes with their
  weapon) and box-built arms + a hammer -- the parts are CHILDREN of HeroKing placed in his own frame
  (`part()`/`arm()`: a straight block from the shoulder at an angle from hanging down; the user
  rejected skewed world-space beams as crooked), the handle upright through the fist, the head
  straight across. The user disliked the hammer version: now a BIG PORTRAIT, head and shoulders,
  no hammer, both arms hanging (lens 172), on a plain sky gradient like the orc (the user: stands out
  better; the town and the depth of field are gone),
  `retouch_king()` (icon only, the file is never saved) answers the user's «корона кривая, треугольники,
  глаза чёрные не живые, чёрные штуки на плечах»: deletes the head's crown faces by palette cell
  (gold 0.69/0.5, gems 0.06/0.9 + 0.81/0.9, purple cap 0.56/0.9 + 0.69/0.9), builds a block crown
  (band, velvet cap, five tall points with pearls, ruby + sapphires); eyes = white + brown iris turned
  to the camera + pupil + glint over the black blocks (local x +-0.025, z 0.092, front y -0.06); the
  collar's black ermine tails (cell 0.81/0.5, the SAME cell as the eyes) recoloured cream; rosy cheeks.
  Gold must stay low-metal (0.25) or it renders olive. Cottage1-lvl3 / FortifiedTower1-lvl2 / Hovel1-lvl2 behind in
  depth of field. Output -> `Design/store/Icon3D_<Orc|King>_512.png` + `Icons3D_Sheet.png`.
  Trap: give Blender an ABSOLUTE output path (a relative one lands next to the .blend).
  Run per scene: `blender --background <Models.blend> --python Tools/store/render_icons_3d.py -- orc D:/Fork/CityBuilding/Design/store/Icon3D_Orc_1024.png 1024`,
  then downscale to 512 and build the sheet with `make_icons.masked`.
- Rules: no text and no badges (Google forbids "#1", "free"...); keep the subject in the middle ~80%
  (the mask rounds the corners); judge it at 48 px.

## Rate-us window (BUILT 2026-11-10, mock-up v6 approved; the user to try it; WHEN it shows: the user will say)
- **TEMPORARY test hook:** `SettingsPanelController.OpenPanel` calls `RateUsWindow.Show()` -- the window
  comes up every time the settings open (the user, 2026-11-10: «для теста ... при открытии настроек»).
  REMOVE it when the real show rule goes in.
- The user's rules: a POPUP that can be shown at any moment over whatever the game shows (not a screen
  of its own); the King and the orc chief stand either side and ask to support the project with a
  rating; the King is the GAME'S OWN HeroKing model (the user rejected the icon's retouched king:
  "a model we use nowhere"); the orc chief a head taller, measured FEET TO HEAD (never by his flag or
  axe); the window ~1.5x the first mock-up (1800x820 of the 1920x1080 reference); the blurred summer
  town as the window's picture (background A of A-D); the ribbon reaches down to the parchment, its
  dark folds go along the band's bottom edge from each end inward down to the tail's inner corner;
  NO close X -- «Позже», or a tap OUTSIDE the frame, closes it.
- Art: `Tools/store/rate_window_art.py <folder with figure_king.png/figure_orc.png>` draws every piece on
  its own layer and writes `Assets/_Project/UI/RateUs/` (Window = shadow+frame+town+parchment+heroes'
  ground shadows, one per theme under Resources/RateUs, Tails, King, Orc, Band = folds+band, Stars, Button) + `layout.json` (piece/text/frame
  rects in reference px, y down) + the mock-up `Design/store/RateWindow_Mockup.png` with Russian words.
  Heroes from `render_icons_3d.py -- figure_king|figure_orc <abs out> 1200` (whole figure, transparent,
  ortho camera fitted to bounds; plain HeroKing). Scale from measured pixels (king feet 1170 / head top
  under the crown 270, orc feet 1090 / head top under the spikes 490, in the 900x1200 renders); the
  orc's banner above his skull staff is erased (`no_flag`). Draw order: tails, heroes, band.
- Game: `UI/RateUsWindow.cs` -- `RateUsWindow.Show()` from anywhere (prefab `Resources/RateUsWindow`
  built by `Editor/SetupProjectRateUs.cs` from layout.json; canvas order 900, under the loading screen);
  pops in (unscaled time); «Оценить» opens `market://details?id=com.depigogames.citycraft` (the Android identifier SetupProject sets; the game's own page once it is published) (https Play link off
  Android) and sets `Rated`; «Позже»/shade tap count `LaterCount` + `LastLaterUtc` -- all PlayerPrefs
  (device, not the save) for the future show rule. Art imported as UI art (`UiTextureImport.RateUsFolder`,
  ASTC on Android), unloaded after the window closes. Words: `#rateus_title/_body/_rate/_later`
  (sheet + csv). Cheat: Сервис -> «Окно оценки игры».
- Trap (2026-11-10, white boxes in the editor): PNGs imported BEFORE `UiTextureImport.RateUsFolder` existed stay
  plain textures (LoadAssetAtPath<Sprite> = null); `BuildRateUsWindow` re-imports any piece that is not a Sprite.
  Seasons (the user, 2026-11-10): the framed town follows the map's theme -- `Resources/RateUs/Window_<spring|summer|
  autumn|winter|newyear>.png` (same rect; crop of each `Load_<theme>.png`), loaded by `RateUsWindow` as it comes up
  (the prefab holds none): New Year Invasion map -> newyear, else `SeasonStyle.Current`; in the menu, the last
  game's season (summer at start). Preview of all five: `Design/store/RateWindow_Seasons.png`.
  Behind it: EVERY other screen-space root canvas under its order is switched off while it is up and back
  on as it closes (the user, 2026-11-10: «скрывать весь задний интерфейс везде»); world-space canvases and
  the loading screen (order 1000) stay.
  Size: the window shows at HALF the art's reference size (the user, 2026-11-10; `RateUsSize` 0.5 ->
  `RateUsWindow.size`, multiplied into the pop scale); its art is capped at 1024 on Android (UiTextureImport).
  Body text: 3 lines of 46 did not fit Rubik's line box (third line lost) -> 42, vertical overflow allowed.
- Google Play rules that shape it: our stars are decoration only (the real rating is Google's In-App
  Review sheet or the store page); NO «do you like it?» gating, NO reward for rating; the In-App Review
  sheet has a quota and may silently not show, so a button should open the store page (or our window
  calls the review flow by itself, not from a button).
- **WHEN it shows -- the user's rules (2026-11-11, decided; BUILT 2026-11-11 in `UI/RateUsDirector.cs`, numbers and event switches on «Наборы: настройки» rateus_*, not yet seen on a phone):** only on an EVENT from a
  list (each its own sheet row, can be switched off), never in the tutorial, a fight, placement, or over
  another window. First show after 20 min of PLAY time, then at most once per 20-25 min of play.
  After «Оценить» (opens the store page, not the in-app review sheet -- that one silently skips): at most
  ONCE A DAY, on an event 10-15 min into a session, and the window's «Позже» becomes «Уже оценил».
  «Уже оценил» does NOT stop it (the user: once a day does not annoy, it closes at once) -- it keeps
  the once-a-day rhythm. Invasion: only on a NEW RECORD (a run cannot be won). The user's events: Town
  Hall L3, bot destroyed, orc portal base destroyed, each dungeon cleared, 100 people, Laboratory L4,
  a ship built (not the tutorial's), campaign mission 1, Invasion record, the second day's login. The
  user asked for a LONGER list so a session is never without one (Claude's proposal pending).
- Old proposal, superseded: only after a happy moment (raid won, portal closed, tutorial
  done, Town Hall up), never after a defeat, not before N sessions; «Позже» = again in N days, gone after
  two refusals or after «Оценить».

## Open
- Rate window: see the WHEN rules working on a phone (RateUsDirector; the cheat «Окно оценки игры» still forces it).
- The user's corrections to both icons.
- The king is not a character in the game yet (if he wins, he may need to appear in the menu/tutorial).
- Feature graphic 1024x500 and screenshots.

**Rate-us timing v2 (the user, 2026-11-19), in the code, NOT through setup yet, not seen:**
- Never inside an Invasion run or the tutorial (`RateUsDirector.Note` drops a run's in-game events; `Calm()` false there). A run's record still waits for the main menu, as before.
- The game is PAUSED under the window (`RateUsWindow.Pause/Unpause`; not in the main menu). The HUD behind was already hidden (`HideTheInterfaceBehind`).
- Sandbox: the window keeps off a town in trouble (`RateUsDirector.Troubled`):
  - a plague (`Plague.Anywhere`) or a fire (`FireManager.Burning`), now or less than `rateus_after_hazard_sec` 300 ago;
  - short of food (`FoodConsumptionManager.Hungry/Starving`);
  - people leaving (`HousePeople.Overcrowded`, migration Leaving/Deserted);
  - enemies took more than `rateus_loss_share` 0.1 of its buildings in the last `rateus_loss_window_sec` 120 (`BuildingInstance.OnDestroyedInCombat`, the player's only).
- The keys are on «Наборы: настройки».
