# Feature cards — read this first, then ONLY the cards the task touches

The project is ~50k lines of C# plus Blender/Python tools and a balance sheet. Nobody (human or
Claude) should read all of it to discuss one mechanic. Every feature has a card here: what the
player sees, the rules the user already decided (do not re-ask them), the code/data/tests that
implement it, the traps already paid for, and what is open.

**How to use (for Claude):**
1. Find the feature in the table below (match by keywords). Read that card, plus the cards in its
   «Read with» line only if the task crosses into them.
2. Open code files only from the card's «Code» list, and only the parts you need.
3. When the work is done, UPDATE THE CARD (status line, rules, files, open items). A card that lies
   is worse than none. A new feature gets a new card and a row in this table.
4. Cards hold durable knowledge. Day-by-day history lives in git log and `archive/`.

How to work with the user (every rule): `Design/WORKING_RULES.md`. The AI's memory notes (current
state, latest playtest lists, decisions, references) are in the repo too: `.claude/memory/MEMORY.md`.

A short Russian overview of the whole game (genres, modes, loop, mechanics): `Design/GDD.md` —
keep it in step when a mechanic changes in a way a newcomer would notice.

Shared plumbing almost every feature touches: [balance-and-localization](balance-and-localization.md)
(numbers/text never in C#) and [build-and-test](build-and-test.md) (SetupProject generates the whole
game; batchmode loop). Read those two only when changing data or running Unity.

| Card | Covers | Keywords |
|---|---|---|
| **Economy** | | |
| [resources-and-storage](resources-and-storage.md) | resource types, storage families, capacity, coins, flat tax + Tax House, lifetime produced | ресурсы, склад, вместимость, налог, налоговый дом, монеты |
| [building-relocation](building-relocation.md) | moving a building (sandbox): a four-arrows button right of the «!», placing again with ✕/✓, 1 crystal, rebuilt in build time, same island (BUILT 2026-11-17, not seen) | перенести здание, перенос, переместить |
| [news](news.md) | main-menu news: a button with a red dot, dated items from a config tab, icons + rewards (boosters, crystals), opens itself from the 3rd entry (BUILT 2026-11-17, not seen: sheet tab «Новости», numbers not dates, auto-open after 6 h of play) | новости, обновления, что нового, летопись |
| [studio-splash](studio-splash.md) | Depigo Games logo kit + launch: «Made with Unity» off, studio splash «Чернильное перо» (7.6 s, no sound) = first scene Splash.unity, built from the preview's generator (not seen) | логотип, заставка, сплэш, студия, Depigo |
| [production-chains](production-chains.md) | workshops, recipes, grain→flour→bread, ore→bars, Smelter bar buttons (minting removed) | производство, рецепт, плавильня, пекарня, чеканка |
| [gathering](gathering.md) | trees/rocks stock per node, ore veins, harvest radius, gatherer walk, manual tap-to-gather | лес, камень, сбор, радиус, лесопилка, жила, рудник |
| [food-and-hunger](food-and-hunger.md) | eating, diet, starvation deaths, food variety | еда, голод, рацион |
| [hunting](hunting.md) | sandbox herds (hares/deer/boars) on the islands, Hunter's Hut, bow hunting by chance, food + hides; BUILT 2026-11-21 (Maps/Hunting.cs), not seen | охота, стая, охотник, хижина охотника, шкуры, олени, кабаны, зайцы |
| [predators](predators.md) | sandbox wolves/bears on 3 cave islands: wound/kill citizens, eat food stores by hp damage, back to the cave; hunters fight them (hides); BUILT 2026-11-22 (Maps/Predators.cs, OrcKind.PredatorWolf/Bear), not seen | хищники, волки, медведь, пещера, нападение зверей |
| [builders-house](builders-house.md) | sandbox Builder's House: 5 levels, +1 builder per level, builders repair damaged buildings free but slowly (5/7/9/11/13 hp/s); BUILT 2026-12-09 (Buildings/Builders.cs), not seen | дом строителя, строители, ремонт, починка |
| [island-portals](island-portals.md) | sandbox: 3 guarded orc portals on the nearest islands wake when the player builds there and send waves (portalwaves/portalguards tabs); BUILT 2026-12-09, not seen |
| [daily-minigames](daily-minigames.md) | 7 daily main-menu mini-games for free crystals (+ battle pass later); game 1 = tower defence «Оборона башнями», game 2 = ore match-3 «Три в ряд» BUILT 2026-12-11 (not seen); the mode banner plays «Игра дня», alternating by day; own scenes + sheet tabs |
| [swamp-island](swamp-island.md) | IDEA, parked 2026-11-22: a swamp island with its own resource; proposed herbs+moss → Apothecary potions (dungeon, plague, infirmary, soldiers, bites, tribute); open: island, direction | болото, болотный остров, травы, зелья, аптекарь, травник |
| **Population** | | |
| [citizens-and-workforce](citizens-and-workforce.md) | headcount, workers, workforce panel, citizen agents, tiers | жители, рабочие, назначить |
| [happiness-and-migration](happiness-and-migration.md) | 6-factor happiness, arrivals/departures | довольство, миграция |
| [hazards-fire-sickness](hazards-fire-sickness.md) | fire from decay, brigade, illness, well, healer, plague, cemetery, the dead | пожар, болезнь, колодец, лекарь, чума, кладбище |
| **Buildings** | | |
| [decor-bonus](decor-bonus.md) | decor gives coins a day to residents of houses in its radius (adds up), gift bubbles over decorated houses; sheet tab «Песочница: Здания (Декор)» (2026-11-12) | декор, украшения, уют, подарки, пузыри, бонус жителям |
| [buildings-catalog](buildings-catalog.md) | the 49-building roster, categories, ids, BuildingData, model contract | здания, ростер, категории |
| [building-placement](building-placement.md) | placing, pen-sketch ghost, rotation, roads/fences piece by piece, gates on roads, demolition, no-build, start zone | установка, призрак, вид на телефоне, клетки, точка в центре, забор, дорога, ворота, снос |
| [building-levels-and-decay](building-levels-and-decay.md) | levels 1–5, upgrade rules, level models, decay, repair | уровни, улучшение, ветхость, ремонт |
| [research-laboratory](research-laboratory.md) | tech tree, scientists, lab levels gate, research window | лаборатория, исследования |
| **War** | | |
| [army-and-soldiers](army-and-soldiers.md) | soldier tiers, groups, orders, recruitment, move-order flag; roster widening 2026-11-05: crossbowman, knight (Stable), monk IN THE CODE; Workshop + 4 machines + siege rules IN THE CODE; bot mirror next | армия, солдаты, казарма, приказ |
| [army-control](army-control.md) | squads concept 2026-11-05: army icon, 5 player squads + Garrison, squad window (pause), behaviours, formations, ship capacity 8-16; ALL 5 STAGES BUILT 2026-11-05 (Garrison, squads, window, behaviours, formations, ship levels/places, crests), user not played | управление армией, отряды, гарнизон, построение |
| [combat-core](combat-core.md) | damage targets, towers, projectiles, NavRoute, wall breaching | бой, башня, стрелы, урон |
| [moat](moat.md) | the Moat: wadeable water that slows, orcs in it don't fight units, lab-opened for crystals | ров, вода, замедление |
| [combat-sound](combat-sound.md) | shots (bow/crossbow/javelin), arrow thuds, blade clashes, hero skill sound, wood/stone building hits, UI button click in every mode; voice pool, screen/range cull, sheet combat_sfx_* (2026-11-15) | звуки боя, выстрел, лук, арбалет, мечи |
| [bot](bot.md) | the bot kingdom: castle scheme v2, garrison, Diplomacy Hall relations (peace/trade/war), WAR built 2026-11-04; DIPLOMACY REWORK in the code 2026-11-17 (gifts, help, trade, bot gifts, banners; not set up yet) | бот, дипломатия, война, торговля |
| [ruins](ruins.md) | ruins of the player's destroyed buildings: restore for a share of the price / demolish / later; sandbox only; burnt-shell shader; BUILT 2026-11-05, untested | руины, восстановить, снести, обломки |
| [orc-raids-and-portals](orc-raids-and-portals.md) | raids, progression score, portals, orc kinds, win/lose | орки, набег, портал, победа, поражение |
| [orc-tribute-and-table-waves](orc-tribute-and-table-waves.md) | sandbox raids by the «Орки: волны» table, the chief's tribute scroll + badge, siege machines off the moat, help after a heavy wave | дань, волны орков, таран, осадная башня, свиток |
| [orc-camps-and-main-base](orc-camps-and-main-base.md) | walled camps L1–3, spawners, totems, cages, treasury, main base, boss; the gloomy SWAMP orc island + beast skeleton; LIVING base A with patrols (2026-11-06) | лагерь, база орков, вождь, клетки, сокровищница |
| **World** | | |
| [maps-and-terrain](maps-and-terrain.md) | map pipeline, Maps 3–5 + Inv1, picker, decor, fords/bridges, map spots, Vikings/dungeons plans | карта, рельеф, мост, брод, выбор карты |
| [dungeon](dungeon.md) | dungeon: Blender labyrinth (88x88 cells), in the game as DungeonMode (heroes walk, town paused in a hidden slot, chunk streaming), entrance, camp, plans | подземелье, шахта, вход, босс, герой |
| [archipelago-and-ships](archipelago-and-ships.md) | sandbox archipelago: seed generator, Blender island library, map code, Shipyard and ships | архипелаг, острова, сид, код карты, верфь, корабли |
| [fog-of-war](fog-of-war.md) | exploration, parchment/cloud looks | туман, разведка |
| [camera-and-input](camera-and-input.md) | RTS camera, touch gestures, input routing | камера, тач, жесты, управление |
| [../store/PUBLISHING](../store/PUBLISHING.md) | Google Play publishing: everything learned (account, upload key, AAB, policy/terms site + deploy, ads, what is filled in Play Console and why, when forms must change, traps); details in RELEASE_PLAN + store/play_console_answers | публикация, Google Play, Play Console, релиз, магазин, анкеты |
| [download-size](download-size.md) | small first download: what goes into the install (tutorial, Invasion, campaign level 1, archipelago start layout + 1 dungeon) and what downloads right after (fast-follow); UI 6x6 done; STEP 2 BUILT 2026-11-28 (dungeons, islands, campaign 2-3, sandbox-only building levels 3-5): DONE: install 96.9 MB (Google MB), six on-demand packs by mode, phone-tested 1644 | размер, загрузка, скачивание, PAD, Addressables, докачка |
| [../PRE_RELEASE](../PRE_RELEASE.md) | the pre-release checklist: everything to check before shipping | перед релизом, релиз, чеклист |
| **Modes** | | |
| [invasion-mode](invasion-mode.md) | «Нашествие»: endless waves, the King hero, run economy, Dota-like map (log: `Design/Invasion.md`) | нашествие, король, герой, волны, забег, рейтинг |
| [sandbox-run-systems](sandbox-run-systems.md) | the sandbox on the run's systems (2026-10-25): houses make people, heroes for coins, timed build/upgrade, repair by damage, no decay/happiness/migration, run card + minimap, the `sandbox` sheet tab | песочница, жители из домов, герои, стройка по таймеру, ремонт, лист sandbox |
| [tutorial](tutorial.md) | the tutorial scenario (agreed 2026-11-05; map Isl-tutorial1; DONE 2026-11-06 after 5 playtests; how it is offered to the player left for the pre-release pass; numbers on the sheet's `tutorial` tab): two tiny islands, Town Hall -> King + 3 people, gather, Barracks, orc landing, Shipyard, ship, orc portal; hints from the King | обучение, туториал, подсказки |
| [construction-look](construction-look.md) | the building wrapped in a construction net inside scaffolding while building/upgrading, the dust finish | стройка, леса, сетка, стройплощадка, пыль, эффект окончания стройки |
| [invasion-newyear](invasion-newyear.md) | the New Year Invasion map: winter fir map, tree, gifts and the Thief, blizzard, midnight salute, Ice Shaman | новогодняя карта, подарки, воришка, метель, куранты, шаман |
| **Interface & meta** | | |
| [hints](hints.md) | sandbox «what is missing»: padlock on build cards, arrow + blink leading to the needed building, its «Улучшить», or the Laboratory's research; chains to the first doable step; BUILT 2026-11-11, not played | подсказки, замок, стрелка, не хватает здания, нужно исследование |
| [hud-and-ui](hud-and-ui.md) | HUD layout, skins/looks, event feed, panels, main menu (modes, live scene), settings | интерфейс, HUD, лента событий, главное меню, экран режимов, знамёна |
| [save-load](save-load.md) | save format, autosave, restore order | сохранение, автосейв |
| [monetization](monetization.md) | direction decided; «Подарок от разработчиков» banner BUILT 2026-11-19; paid Crystal Mine BUILT (lvl 1-2 models approved, 3-5 shown); sandbox offer shop BUILT: 4 offers (2 goods, crystals for an ad, crystals for money -- a stand-in), bundles sheet by family x 5 levels, bonus % badge; REWARDED ADS (LevelPlay 9.6.0 + Unity Ads) IN THE CODE 2026-11-28, ids file empty until the LevelPlay app exists; ideas: paid looks | монетизация, реклама, покупки, LevelPlay, Unity Ads |
| [analytics](analytics.md) | Firebase Analytics + Crashlytics: official Unity SDK 14.2.0 WITHOUT EDM4U/Editor libs IN THE PROJECT 2026-12-06 (setup green, no APK; stage 1 events IN THE CODE 2026-12-06, stage 2 Invasion + stage 3 sandbox/ads/offers 2026-12-07 (SandboxAnalytics); GameAnalytics.Log); stage 1 agreed -- one event per button on the main screen and the mode choice, tutorial by steps (time + misses), mode card views, language, shop; open: APK + DebugView, size, consent texts | аналитика, события, Firebase, Crashlytics, воронка |
| [piggy-bank](piggy-bank.md) | «Копилка»: BUILT 2026-11-16 (not seen): 5 levels 300..3000, +50 % full, 1/min active play + 40 tasks (3 per 8 h), button on menus, window, «!», shatter, Store piggy_1..5 | копилка, свинка, задания дня |
| [sandbox-freedom](sandbox-freedom.md) | «Свобода песочницы»: paid ($0.99 once) world settings -- raids, neighbour peace, quiet start, fires/storms/plague, start goods, build/research speed, fog; what changes in game; piggy tasks off in an easier world; BUILT 2026-11-17 (new sandbox screen A3, in-game scroll, banner), not seen | свобода песочницы, настройки мира, покупка |
| [ideas](ideas.md) | the user's PARKED ideas (PvP raids, lane mode, whirlpool, water tower, roulette…) — not to be built until asked | идеи, PvP, тракт, водоворот, водная башня, рулетка |
| [site-guide](site-guide.md) | the site citycraft-game.web.app: home page (docs/index.html), the generated guide (buildings, army, heroes, Sandbox/Invasion switch, spoilers) | сайт, путеводитель, вики, справочник, docs, firebase hosting |
| [store-listing](store-listing.md) | Google Play icon candidates (orc over the wall, builder king), Tools/store/make_icons.py; the rate-us window concept (king + orc over a blurred town) | иконка, гугл плей, стор, листинг, оценка, отзыв, окно оценки |
| **Pipelines** | | |
| [balance-and-localization](balance-and-localization.md) | Google Sheet → CSV → BalanceConfig; localization keys | баланс, таблица, локализация |
| [art-pipeline](art-pipeline.md) | Blender models, standard, levels, export, icons, UI sprites | Blender, модели, иконки |
| [performance-mobile](performance-mobile.md) | measured CPU/draw budget, triangle budget, device fleet, quality tiers | производительность, FPS, draw calls, качество графики, уровни Низкая/Средняя/Высокая, прозрачность на телефоне |
| [campaign](campaign.md) | campaign mode: story, cutscenes, mission 1 (Ардан flees the village), mission 2 «Оборона города» (CityDefenceMode, map Mission2), cinematic model set | кампания, катсцены, сюжет, Ардан, миссия 1, миссия 2, оборона города |
| [build-and-test](build-and-test.md) | SetupProject, batchmode loop, tests, APK/Windows builds, cheats | сборка, тесты, APK, читы |

`archive/` holds the long chronological notes these cards were distilled from (2026-10-21). Read an
archive file only when a card points at it for a specific detail.
