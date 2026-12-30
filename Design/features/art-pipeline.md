# Art pipeline: Blender models, icons, UI sprites

> **Status (2026-10-21):** all 44 roster buildings + 8 fence pieces modelled in levels 1–5 and in the
> game; orc faction (camps L1–3, main-base stone set, units, cages, treasury) in the game; trees 1–10,
> stones 1–10, roads L1–2. Blender `.blend` files are OUTSIDE git.
> Deep detail (every helper, every level concept, every trap): `archive/project_blender_modeling.md`
> and `archive/project_orc_faction.md`.
> **Read with:** [performance-mobile](performance-mobile.md) (triangle budget), [buildings-catalog](buildings-catalog.md).

## Restyle: soft, cartoon, juicy (started 2026-12-26, the user: players call the graphics ugly; «мягкий, мультяшный, сочный»)
- Style is agreed on a few BUILDING models first. PILOT, WAITING for the user's word: Hovel, Sawmill, Tower (level 1) by
  `Tools/blender/soft_pilot.py -- <out> [new|old|all]` (render only, saves no .blend) + `Tools/ui/soft_pilot_sheet.py <out>` ->
  `Design/concepts/soft-style/`. Nothing is in the game.
- Round 2 (the user: «ещё варианты, возможно меньше скруглений и добавить чёрные линии обводки»): `soft_pilot.py -- <out> new 1|2|3`
  + `Tools/ui/soft_pilot_variants.py` -> Variants_Rows/Close.png. 1 = soft shapes + thin dark-brown line; 2 = hewn beams, chamfers,
  straighter roofs + black line; 3 = shapes of 2, thick black line, two-tone cel shading. WAITING for the pick. The line is an
  inverted hull (a second draw of the mesh = about twice the triangles in the game); small gaps at the tiles' tips and the
  footing are to be cleaned on the chosen one. The Sawmill's roof went from blue back to grey-blue (blue = defence).
- Round 3 (the user: «предложи ещё стили, хочу больше выбора»): styles 4 toy plastic, 5 hand-painted tale, 6 crooked houses, 7 pastel,
  8 clean minimalism (3.1-3.6k tris, half of the others) by `soft_pilot.py -- <out>/v<N> new <N>` + `Tools/ui/soft_pilot_styles.py <out>` ->
  Styles_Rows/Close.png. WAITING for the pick among 1-8 and the first pilot (mixing is offered).
- Round 4, MOBILE-FIRST (the user: «ещё стили, которые бы подошли под мобильную игру, учитывая оптимизацию»): tiles, logs, doors and
  lines are PAINTED in one shared texture, the mesh stays simple: Hovel 602 / Sawmill 626 / Tower 381 tris (now 1046 / 1010 / 482),
  one mesh + one material a building. `Tools/ui/soft_mobile_atlas.py <dir>` (6x6 cells, skins ink/soft/flat/cel) ->
  `Tools/blender/soft_mobile.py -- <out> <dir> <skin|old>` -> `Tools/ui/soft_mobile_sheet.py <out>` -> Mobile_Rows/Town.png.
  9 = black lines in the texture, 10 = soft painting, 11 = big geometry tiles, no drawing (993/1002/750), 12 = brown lines + two-tone
  light. WAITING for the pick. A skin swap = another texture, same meshes (building skins, seasons). Not measured on a phone;
  the texture must be packed for real (1536 px master) and needs mip care for the thin lines.
- Round 5 (the user: «мне нравятся варианты 5 и 11», then «больше разных зданий ... сравнение на карте»): eleven kinds (+ Castle, Church,
  Barracks, Cottage, Warehouse, Tavern, Well, Farm) in both looks on Map 3's start meadow, same light and camera, next to the current ones.
  5 = the `paint` atlas skin on the lean meshes (the first pilot of 5 was 5-8k tris, too heavy). `Tools/blender/soft_town.py -- <out>
  <atlas dir> paint|flat|old` on Map-3-Summer.blend -> `Tools/ui/soft_town_sheet.py <out>` -> Town_Wide/Near/Kinds.png.
  Town of 30: now 32 957 tris, style 5 16 282, style 11 26 550 (one pass, level 1). WAITING: 5, 11 or a mix. Not measured on a phone.
- Round 6 (the user: «покажи мне первый уровень всех зданий в стиле 11»): all 57 level-1 buildings the player can place, modelled in
  `Tools/blender/soft_buildings.py` (table `ALL`: id, function, Russian name, by group); not done: Windmill, Barn, BigBarn, WaterMill,
  Dock (hidden in the game), the orc buildings, the fence's corner/T/cross, levels 2-5. `Tools/blender/soft_all.py -- <out> <atlas dir>
  flat|paint <part> <parts> [names]` + `Tools/ui/soft_all_sheet.py <out> flat` -> All_flat_1..5.png. Atlas now 7x7 cells.
  Total 69 522 tris against 75 063 now; heavier than now: BigTreasury 3767 (1394), FortifiedGate 2838 (886), FortifiedTower 2012 (715),
  Church 2620 (1337), FireBrigade 1922 (1177) -- the corner stones and pyramid tiles; thin them before the game. WAITING for approval.
- Round 7 (the user: «предложи в целом новые модели для каких-нибудь 5 зданий, я хочу сравнить твоё моделирование на опус 5.5 и 5.6»):
  new DESIGNS, not repaints: Town Hall (clock tower, arcade, jettied hall), Laboratory (crooked round tower, orangery, still), Tavern
  (half of it a giant barrel with a terrace), Smelter (bottle kiln, iron channel, ore ramp), Fisher's Hut (upturned boat as the roof).
  `Tools/blender/soft_five.py -- <out> <atlas dir> flat [names]` (round `shingles`, stone arches, shade baked into the vertex colours
  by `Rich.bake`) + `Tools/ui/soft_five_sheet.py <out>` -> Five_1/2.png. TOO HEAVY as they are: 12 300 / 9 395 / 3 523 / 4 380 / 1 979 tris
  against 4 207 / 3 084 / 1 304 / 1 407 / 832; most of it is the shingles, which can be painted. the user's word
  2026-12-30: «Прежние формы» -- the new designs are DROPPED; the restyle keeps the current building forms in style 11 (round 6,
  `soft_buildings.py`). Next: thin the heavy ones, level 1 into the game with the new light, phone check; then levels 2-5.
  Later 2026-12-30: PARKED -- «пока что оставляем стиль который и так в игре»; the user turned to the release. Nothing of it goes into the game.
- Pilot language: swooping sagging roofs of fat scalloped tiles in 3 tones, thick ridge + cream barge boards, fat round
  logs with pale ends, lilac round stones, oversized arched doors, warm lit windows, warm sun + lilac ambient, light rim.
- Not solved: 4.7-6.5k tris against 0.5-1k now (must come down before the game; phones + install < 99 MB); the new light
  is Blender's, the game needs it in BuildingDetail.shader + the scene's light.
- Seen in the game's own frames: hard-edged grass patches, flat water, faceted thin trees, near-black hard shadows; no
  post in the city, HDR off. Proposed order: light/colour -> ground/water -> trees/rocks -> buildings -> figures.

## The user's brief
Do NOT copy Kingdoms & Castles: take its SIMPLICITY and JUICY saturated colour. Mobile first. Chunky
blocks with small chamfers, ribbed roofs of geometry, dark timber on cream walls, flat colour + a soft
detail atlas (2026-10-14, "variant 3"; a desaturated palette was REJECTED). Everything must read as ONE
set. Models go to the user for approval as renders BEFORE they enter the game; pilot-of-four
(Hovel, Cottage, Warehouse, Sawmill) → approval → the rest.

## Files and tools
- The `.blend` sources are IN THE REPO since 2026-11-11: `Blender/` at the root (outside Assets/: Unity
  never imports it, nothing reaches a build; ~207 MB, Blender's *.blend1 backups left out). The WORKING
  copy stays the user's Google Drive folder; after Blender work run `python Tools/blend_sync.py`
  (Drive -> repo, changed files only) and commit `Blender/` with the task; on a machine without the
  Drive, `python Tools/blend_sync.py --to-drive --source <folder>` makes a working folder from the repo.
- The working folder: the user's Google Drive, synced to every device —
  `H:\Другие компьютеры\Ноутбук\blender projects\Buildings3D\` (on SAFRON_AI_BOOK:
  `G:\Other computers\Ноутбук\...`; blend_sync.py tries both) (~227 MB:
  Buildings-Size1.blend, Buildings-Size1-Models.blend, Map-*/Inv-*/Dungeon-*.blend, Water.png…).
  Placeholder boxes `Buildings-Size1.blend` — READ-ONLY for the AI, the user's own, NOT regenerable.
  `Buildings-Size1-Models.blend` and the map/dungeon `.blend` files are BUILT by the scripts in
  `Tools/blender/` (a model script builds into the Models file; map generators write their `.blend`),
  so they can be rebuilt; hand edits made in Blender would be lost. Without the Drive, ask the user.
- Blender 5.2.2: `G:\SteamLibrary\steamapps\common\Blender\blender.exe --background <Models.blend> --python <script>`
  (on SAFRON_AI_BOOK it is `D:\SteamLibrary\...`; machine paths: `.claude/memory/reference_machine_paths.md`);
  scripts print `MODEL … tris=` and `FITS` / `DOES NOT FIT`.
- `Tools/blender/`: `kit.py` (palette 40 cells — FULL; primitives; `kit.run`, `kit.borrow`),
  `details.py` (THE STANDARD sizes + shared details), `detail.py` (detail atlas, `OVERRIDE`),
  one script per model `<id>1.py`, `<id>1_lvl2..5.py` (lvl4/5 GENERATED by `gen_lvl4.py`/`gen_lvl5.py` —
  edit the tables), `orcs.py` + `orc*.py`, `trees1.py`, `stones1.py`, `road1.py`, map generators,
  `render_preview.py`, `render_lineup.py`, `render_icons.py`, `export_fbx.py`, `export_map.py`.
- Standard (details.py): 1 unit = 1 m = 1 cell; storey 0.56; door 0.26×0.50; window 0.20×0.24; roof
  45°; citizen 0.45 m. Footprint may NOT exceed the box; height may. Roof colour by category: City
  terracotta, Town Hall/Defence blue, Storage red, Entertainment violet, Production slate, Food straw.
- Levels: L2 «развитие того же здания»; L3 crowned (finials, turrets, gold); L4 glazed diamond roofs +
  gilded crest; L5 golden roofs (Food red-orange — gold vanishes on straw). L(N) borrows L(N−1): rerun
  higher levels after editing a lower one.
- Export: `export_fbx.py -- D:/Fork/CityBuilding [Name ...]` → `Models/Buildings|Terrain|Orcs`; pass
  names to avoid exporting everything. Origin = plot centre, Blender (x,y,z) = Unity (x,z,y).
  Material `Buildings` remapped at import (`Editor/ModelImportDefaults.cs`) onto
  `Models/Palette/BuildingsPalette.mat` (shader `Shaders/BuildingDetail.shader`) — updated IN PLACE,
  never deleted (remaps are by GUID).
- The Invasion round orc camps: `orcringcamp1.py` builds OrcRingWall (one 3.9 m ring section, lean:
  401 tris), OrcRingWall-Ruin, OrcRingGate (open arch); everything else is the camps' existing models.
- The Invasion jungle: `wild.py` builds WildWolf/WildBear (four legs LegFL/FR/BL/BR), WildTroll/WildGiant
  (LegL/R, ArmStrike, ArmOff), WildShrine; `export_fbx` sends `Wild*` to `Models/Wild`; `render_lineup.py`
  now shows a jointed figure's parts too.
- Figures: `heroking.py` builds the King JOINTED (legs, arms, head as child parts with origins at the
  joints); `export_fbx` sends `Hero*` with its parts to `Models/Heroes`; animation is code
  (`Combat/FigureAnimator.cs`), no rigs. `soldiers.py` builds the army the same way (`Soldier*` →
  `Models/Soldiers`, parts excluded like Hero's); `render_figures.py -- <out> Name...` renders jointed
  figures side by side at one scale. `orevein1.py` (4 vein models); gates remodelled 1×1 / 1×3 in
  all levels (`gate1*.py`, `fortifiedgate1*.py`).
- Icons: `render_icons.py -- <out> 192` → `Assets/_Project/UI/Icons` (re-render after model changes).
- App icon: placeholder village-with-windmill `UI/AppIcon.png`; a final icon is open.

## Traps
- The palette image must be RECREATED every run; palette cells are append-only.
- The detail atlas picks its pattern BY COLOUR (rust roof → town tiles; orc models override).
- `Orchard*` starts with `Orc` → export once routed it to Models/Orcs (fixed). `glob("*_lvl4.py")`
  matched the generator itself — glob `*1_lvl4.py`.
- A roof over the defining prop hides it from the 50° camera — put props in the open yard.
- Never `cat > file` without a heredoc; a scratchpad `inspect.py` shadows the stdlib (`python -I`).
- Delete `Tools/blender/__pycache__/`; never commit it.

## Open (asked, never answered)
Manor 2214 tris (trim?); Laboratory dome violet clashes with Entertainment; Treasury roofs red vs blue;
Hovel thatch exception; Town Hall courtyard; housing L2/L3 over the 500–1000 budget (Cottage3 3006).
