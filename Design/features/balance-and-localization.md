# Balance and localization pipeline

> **2026-12-13 -- ALL TEXTS IN 9 LANGUAGES** (ru en + de fr es pt it pl tr, the user: «делай переводы и проверку
> попадания в блоки»). localization.csv header `key,ru,en,comment,de,fr,es,pt,it,pl,tr`; on the 10 «Тексты: …» tabs
> the new columns are E..K (header notes say the language). Per-row text tables carry `<prefix><lang>` columns read
> by `BalanceImporter.LangCells`: boosters name_/desc_, bundles name_, diplomacy text_, piggytasks name_, news
> title_/text_ (added on their tabs right of the old columns). An empty cell falls back to en, then the first column
> (`LocalizationConfig`). 32 language-neutral keys (numbers, «×{0}», glyphs) are blank on purpose. Tools:
> `Tools/loc/merge_translations.py` (TSV -> localization.csv, checks placeholders, \n and tags; `--check` sweeps all),
> `Tools/loc/merge_table_translations.py` (the other tables), `Tools/loc/glossary.md` (term choices per language --
> keep using them). Brazilian Portuguese (você), informal «du/tu» etc. for the player.
> **Fit check:** `run.ps1 -Steps locfit` (`Editor/LocalizationFitCheck.cs`) lays every LocalizedText of every scene
> and prefab out in every language against its own rect -> `RunLogs/locfit.tsv`. First run 50 problems (card names,
> ribbon titles, banners, Invasion end rows); fixed by best-fit shrinking (card name min 9, `Words` best-fit 0.7,
> diplomacy baked text 0.45, shop/daily ribbon titles 34-72, sandbox «Start» 28-46). TRAP: it cannot see texts that
> code writes at run time (counters, windows built from code: mini-games, TdHud...) -- those need eyes on the phone.
>
> **2026-11-12 (the user): the sandbox's buildings are SEVEN tabs by build-menu kind** -- «Песочница: Здания (Город)»
> 2000071, «(Склады)» 2000072, «(Производство)» 2000073, «(Еда)» 2000074, «(Оборона)» 2000075, «(Водные)» 2000076,
> «(Декор)» 2000077 (the old «Песочница: здания» 2000051 hidden as «СТАРЫЙ … (не править)»). Each keeps its OWN
> `building` header (MergeTabs no longer drops a repeated building/unit header) and is laid over the buildings tab
> on its own (`OverlayTab.BuildingTables`, `LayOverBuildings`), so a tab may carry columns the others lack (Декор:
> service_radius, resident_coins). A new building goes on its kind's tab. verify_sheet.py and Tools/docs/reference.py follow.
> **2026-11-11 (the user: «чтобы я понимал без вопросов, где и что менять»):** the sheet is 36 Russian-named tabs with an «Оглавление» first (links, what is where; green = numbers, orange = modes, blue = texts). The 9 repo CSVs and all parsing are unchanged: `Balance/sheet_tabs.csv` (`target,gid,tab`) says which tabs make up which CSV, Pull merges them (`BalanceImporter.MergeTabs`; a tab with the first tab's header loses it, a table with its own header -- `building`/`unit`/`key` -- keeps it after a blank line). A CSV is written only if ALL its tabs came down. `BalanceSheetSettings.publishedUrl` is the one document link (whole document published, so a new tab downloads with no Publish press). Old tabs `economy`, `localization`, `invasion`, `sandbox` are hidden as «СТАРЫЙ … (не править)»: NOT read by anything. Tab order in sheet_tabs.csv decides row order in the CSV, nothing else; a key may live on any tab of its target. New tab = addSheet + one line in sheet_tabs.csv + a row in «Оглавление». «Сводка» formulas point at the new tabs; 4 of its rows show #N/A since long before the split (their keys `coins_per_citizen_per_day_at_max_tax`, `raid_days_per_extra_raider` no longer exist). Since 2026-11-11 a 10th CSV `bundles.csv` (tabs «Песочница (Лавка): Предложения» (was «Наборы») + «Наборы: уровни», the offer shop, see [monetization](monetization.md)). A CALC-ONLY tab «Цены ресурсов» (gid 2000064, 2026-11-11, the user) is in NO CSV on purpose (not in sheet_tabs.csv): each resource's price in crystals per 10 pcs (yellow cells, the user's) + an offer calculator (value, bonus %, in ads). The sheet is ru_RU: formulas written through the API need `;` between arguments (`,` gives #ERROR!), and a repeatCell field mask takes `a.b,a.c`, not `a(b,c)`.
>
> **2026-10-25:** new tab `sandbox` (gid 291742027, `Balance/sandbox.csv`, `BalanceSheetSettings.sandboxCsvUrl`) laid over buildings/units/economy for the SANDBOX config, same shape as `invasion`; made through the Sheets API (connector), published and pulled 2026-10-25 (0 differences) -- [sandbox-run-systems](sandbox-run-systems.md). Sheet edits go through the API/MCP only (the user).

> **Status (2026-10-21):** sheet == repo (verify_sheet: no differences, 2026-10-20). Claude edits the
> Google Sheet DIRECTLY via the `balance-sheet` project skill (`.claude/skills/balance-sheet/`) —
> the user said to stop handing over paste blocks.
> **2026-10-23:** new tab `invasion` (gid 1941808734) -- the Invasion mode's own balance, laid over the
> other tabs for a run (rules in [invasion-mode](invasion-mode.md) «Balance»); its run-only keys moved
> out of economy. The Sheets connector was not in that session; the browser fallback did it.
> **Read with:** whichever feature's numbers/text you are changing.

## Rules
- **No gameplay number and no user-visible string is a literal in C#.** Numbers live in the sheet;
  `BalanceConfig.cs` field initialisers are a fallback only (never tune there).
- **Uploading (the user's question, 2026-10-23):** Unity → CityBuilder → Balance → Pull From Google
  Sheets downloads every published tab into the CSVs and rebuilds both configs; the generated assets
  (BuildingData) need a SetupProject run for the SANDBOX's building numbers, the run's are applied live.
  Since 2026-11-10 it downloads all tabs AT ONCE with UnityWebRequest, 30 s timeout each, behind a
  cancelable progress bar (`BalanceImporter.DownloadAll`). TRAP: the old one-by-one WebClient had no
  timeout and froze the Editor for 4+ minutes (Mono WebClient stalls; the links themselves answer in 1-2 s).
- Chain: Google Sheet `CityBuilding_Balance` (doc `1eroe1LMQCrpFtP4se7Oae4pGv-aOrHiqYAMdWKxxook`) →
  committed `Assets/_Project/Balance/{units,economy,buildings,recipes,localization}.csv` →
  `Editor/BalanceImporter.cs` (run first thing by `SetupProject.Run`) → `Resources/BalanceConfig.asset`
  + `Resources/LocalizationConfig.asset`. Build and tests never touch the network.
- Nothing reads the config per frame: units copy values at Awake/Initialize.
- Columns are matched BY NAME; derived sheet columns (`dps`, `ttk_*`, `per_day`…) and quoted decimal
  commas are expected — don't "clean them up". Notes under a table must sit in ONE cell of column A
  (`IsNoteRow`).
- A new per-level stat = sheet column + `BalanceImporter.ReadLevels` + `SetupProject.CopyLevels`.
- **Languages (2026-11-14):** base = English (`Localization.BaseLanguage`); the main menu picker offers
  more languages than have columns -- a column-less one reads `en` (Localization.ColumnFor); an empty
  cell still falls back to the FIRST column (ru). New language = sheet column (+ flag in language_flags.py).
- **Localization:** tab `localization` = `key`, one column per language (`ru`, `en` — adding a column
  adds a language, zero code), `comment`. Keys `#section_name`, lowercase. Keys derived from ids, never
  stored: `#building_<id>`, `#recipe_<id>`, `#resource_<type>`, `#unit_<type>`, `#tier_<code>`,
  `#map_name_<id>`. `Localization` is static; `Get` returns the key itself when missing.
  Fixed captions carry `LocalizedText`; computed labels call `Localization.Format`. Editor-only
  Russian is deliberately not localized.

## Code / tools
`Core/BalanceConfig.cs`, `Core/Localization.cs`, `Core/LocalizationConfig.cs`, `UI/LocalizedText.cs`,
`Editor/BalanceImporter.cs`, `Editor/BalanceSheetSettings.cs` (+ `Balance/BalanceSheetSettings.asset`
with the document link), `Balance/sheet_tabs.csv` (tab → CSV). `Tools/balance/`: `pull_sheet.py` (2026-11-11: Pull without Unity, the same merge -> the CSVs; `python -I Tools/balance/pull_sheet.py [targets]`), `make_localization.py`, `compare_sheets.py`, `extend_levels_4_5.py`.
`Design/README.md` describes the workbook; `Design/build_balance_xlsx.py` OVERWRITES it (rarely wanted).

## Tests
EditMode `BalanceConfigTests` (sheet-shaped breakage), `LocalizationTests` (placeholders kept across
languages — sweeps every row; no string starts with `= + - @`).

## Traps
- Never a real line break in a cell — write `\n` as two characters.
- A string starting with `=`, `+`, `-`, `@` becomes a formula → `#NAME?`.
- A comma inside an unquoted CSV cell splits the row (English column became half the Russian sentence).
- The sheet's row ORDER is not the CSV's — append, don't match positions. Never paste whole rows over
  formula columns (`total_cost`, `per_day`, `payback_days`, `up*`).
- Google caches published CSVs — cache-bust when diffing. Cyrillic can't be typed via the extension
  (fails silently); Chrome screenshots time out on this machine — read Name Box / formula bar via JS.

## Prices of up to 4 resources (the user, 2026-11-13, layout A)
- The SANDBOX building tabs (gids 2000071-77) hold a price as four slot pairs: `cost_1`/`cost_1_n` ..
  `cost_4`/`cost_4_n` for building, `up2_1`/`up2_1_n` .. `up5_4`/`up5_4_n` for each upgrade. The name
  cell is a dropdown of 11 Russian names (Дерево, Камень, Уголь, Медная руда, Железная руда, Золотая
  руда, Медный слиток, Железный слиток, Золотой слиток, Монеты, Еда); any resource in any slot.
- `BalanceImporter.ReadCost` reads both the old per-resource columns (base `Здания` tab and the
  Invasion tab still use them) and the slots (`TryResourceByName`, `PriceSlots` = 4; more than 4 warns).
  The overlay rule is unchanged: a sandbox table with any `cost_`/`upN_` column is the WHOLE price.
- As the user asked, every sandbox UPGRADE costs only wood and stone for now (2026-11-13); he will set
  the prices himself. Recruiting is coins only (recruit_ironbar/copperbar/wood emptied on «Юниты»).
- `Tools/docs/reference.py` `price()` reads the slots too.


## «Правки на лету» -- numbers changed after release without a build (2026-12-13; IN THE CODE, not compiled, not seen)
- Sheet tab «Правки на лету» (gid 2000100, second tab, red; not in sheet_tabs.csv -- no repo CSV, verify_sheet ignores it):
  key | value | режим (все / песочница / нашествие) | версии (empty = all, else «1.0.3, 1.0.4») | вкл (да / нет) | comment.
  A key starting with `#` is an example and skipped.
- `Core/RemoteTweaks.cs`: at start downloads the published tab (15 s timeout, cache-buster), saves it to
  persistentDataPath/remote_tweaks.csv, uses the saved copy offline. New data on Splash/MainMenu is in force at once,
  otherwise from the next scene load (never mid-fight).
- Keys: any key of the economy set (every key/value tab merged by the importer: economy, sandbox overlay keys, tutorial),
  or `unit.<id>.<column>[.<level>]` for max_health, attack_damage, attack_interval_sec, walk_speed, recruit_coins,
  upkeep_coins_per_day, attack_range_units, attack_range_structures, engage_radius; buildings (added the same day, the
  user asked for upgrade prices): `building.<id>.cost.<resource>` (to build), `building.<id>.up2..up5.<resource>`
  (upgrade into that level), `building.<id>.build_sec[.<level>]`; resource as the sheet writes it (Resources/ResourceNames,
  shared with the importer) or the enum name; 0 takes it out of the price. The config rows are patched (Invasion's
  run copies read them); the sandbox's baked BuildingData assets get `ApplyBalance(patched sandbox row)` in memory on
  every scene load / new data, only for touched ids, and are restored from the asset rows on Application.quitting
  (the Editor). NOT covered: mini-game tabs (minigametd), boosters, texts.
- Safety: not a number, or more than x10 / less than /10 of the built-in value, or the opposite sign -> skipped
  with a warning. A row removed from the tab restores the built-in number (each apply starts from the asset).
- How: `BalanceConfig` in play works on `Instantiate` copies of its assets (`PlayCopy`; the originals are never
  written), `OverwriteFrom` now stores every imported key/value (`economyKeys/economyValues`) so `PatchEconomy`
  re-reads the whole set with the changes; `ReapplyTweaks()` lays new data over both configs in use. An asset
  built before this change has no stored set: economy tweaks are skipped with a warning (unit tweaks still work).
- After the next build carries a tweak in the normal tabs, switch it off here (вкл = нет).
- Tab «Правки на лету: FAQ» (gid 2000101, third tab): questions, every key format, worked examples by situation
  (fire, raids, king price, units by level/mode, building prices/times, versions), troubleshooting. The game never reads it.
