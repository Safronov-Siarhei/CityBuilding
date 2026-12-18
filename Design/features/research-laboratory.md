# Research and the Laboratory

> **Status (2026-11-17):** SPLIT BUILT (not seen): round «Прокачка» button LEFT of the held lab's «!» opens
> the research window with CATEGORIES on the left (concept A «Полки», green counts); the «!» opens the lab's own
> card v2 (title «Лаборатория, ур. N», health bar, scientists -/+, busy line, «Улучшить», round hammer, red round
> bin, «Закрыть»; hammer + bin open a confirm). Section «Split + categories» below.
> **Earlier (2026-10-29):** window v2 after the user's final mockup: rows of level pictures, tabs
> Здания/Армия, coins + crystals top centre, PARALLEL research (one per scientist), bubbles, own
> upgrade/repair windows; levels 3-5 cost an UPGRADE CRYSTAL; the Barracks opens soldier tiers.
> **Read with:** [building-levels-and-decay](building-levels-and-decay.md), [army-and-soldiers](army-and-soldiers.md).

## Rules (the user's spec — do not re-ask)
- Tapping the Laboratory opens the RESEARCH WINDOW itself (not the building card). User's sketch
  (2026-10-28): plaque «Лаборатория: уровень N» between tabs «Здания» / «Армия» (chosen tab x1.12 + lit);
  one ROW per building in build-menu order (category, then menu order) / per soldier tier: name plaque,
  level pictures 1..5 (1..3 soldiers) joined by a line, price (coins + crystal) and a button under each.
  Under the title ONLY the coins and upgrade crystals (no status line). States: had = tick; under way =
  its own timer bar + «Отмена»; waits on previous = grey «Прокачать»; lab too small = grey «Лаб. ур. N»;
  next step = green (grey but tappable when blocked). Tap a picture = a BUBBLE over it with what the
  level gives (DescribeGain); a refused start shakes the button and flashes the coins/crystals counter
  red, or says why in the bubble. Foot: scientists -/+, «Улучшить лабораторию» and «Отремонтировать»
  (each opens its own small window: picture, what it gives / health, price, confirm), «Закрыть», «!».
- A building with no research topic has no row: Flag and decor (DecTree/DecBush/DecGarden) had their
  research zeroed (user: not in the lab), so their levels are free; the Laboratory itself has none.
- UPGRADE CRYSTALS (user, 2026-10-28): levels >= `research_crystals_from_level` (3) cost
  `research_crystals` (1) on top of the coins (`ResearchTopic.Crystals`). Account purse
  `Wallet.UpgradeCrystals` (PlayerPrefs, kept between games; the lab is sandbox only);
  cancel / lost lab refund it in full; saved as `currentResearchPaidCrystals`; infinite-resources cheat
  makes them free; cheat GameCheats/Research «+10 кристаллов улучшения». The game's ONE currency since 2026-11-11 (the user: the Invasion's crystals are the same; the blue `Wallet.Crystals` purse and icon are gone; players see plain «Кристаллы», `UpgradeCrystals` is only the code's name). Icon `UI/Icons/Res_UpgradeCrystal.png` (since 2026-11-11 variant 4 of crystal_icons.py, a bright cluster on gold; candidates in Design/art/crystal_icons, see monetization.md).
- Cost in coins (+ crystal from lvl 3), taken at start; time = the topic's own real seconds (floor
  `research_min_seconds`). Cancel refunds 70 % of the coins and the whole crystal.
- PARALLEL (user, 2026-10-28, answer Б): each scientist runs ONE research -- as many at once as
  scientists (`FreeSlots`; blocker `#research_blocked_slots`). Fewer scientists than researches = the
  newest stand still (`IsPaused`), not lost. Scientists no longer speed research up (economy
  `research_seconds_per_worker`/`research_free_workers` are now unused). User's principle: no wall on
  upgrades -- the game is about growing the settlement.
- Lab level gates: L1 opens buildings and soldier types; level N permits level N of anything. Lab's
  own levels are NOT gated.
- Lose the Lab → nothing researched is lost; an interrupted research refunds in full and resets.
- Two kinds of building gate: built first + levels researched later, or researched before building.
- 18 buildings open from minute one: Ратуша, Колодец, Лачуга, Дорога, Лаборатория, Склад, Кладовая,
  Городская площадь, Декор. дерево, Декор. куст, Флаг, Забор, Ворота, Казарма, Лесопилка, Каменоломня,
  Фруктовый сад, Рыбацкая хижина. Мост and Сокровищница are closed.
- Soldiers: the BARRACKS' level opens each tier (units `barracks_level`), the lab only researches
  levels 2/3 (user, 2026-10-28: no double key -- every tier starts_unlocked=1, no unlock research).
  A researched level upgrades soldiers already recruited. Heroes are NOT in the lab (XP levels).

- Since 2026-11-11 a research-locked building SHOWS in the build menu under a padlock (sandbox); its tap
  leads to its row here -- see [hints](hints.md).

## Code
`Research/ResearchManager.cs`, `Research/ResearchCatalog.cs` (category order, skips orc rows),
`Research/ResearchTopic.cs` (`RequiredLabLevel`, `ResearchKind`, `Crystals`), `UI/ResearchPanelController.cs`, `Core/Wallet.cs`,
`Cheats/ResearchCheat.cs`. Built in `Editor/SetupProjectPanels.cs` (`BuildResearchPanel`).

## Data
buildings/units: `research_coins(_N)`, `research_sec(_N)`, `starts_unlocked`; economy
`research_seconds_per_worker`, `research_free_workers`, `research_cancel_refund_percent`, `research_min_seconds`,
`research_crystals`, `research_crystals_from_level`. Pictures: `UI/Icons/<id>.png`, `<id>_L2..5.png`, `Portrait<SoldierType>.png`.

## Tests
EditMode `ResearchTests` (crystal price, DescribeGain); PlayMode `ResearchGateTests` (`EachScientist_RunsOneResearch_SideBySide`, `ALevelThree_TakesAnUpgradeCrystal_AndCancellingGivesItBack`, `Photograph_TheLaboratoryWindow` -> lab-window-buildings/army/hint/upgrade/bubble).
Save: `GameSaveData.runningResearch` (list); the old single `currentResearch*` fields are read for old saves only.

## Traps
Keys `#research_start/_cost/_cancel/_lab_state/_empty_lab_level` are no longer shown (kept: LocalizationTests
list them). Ships go into the Армия tab later (3 levels, see archipelago memory).

## Fixes 2026-11-17 (the user's playtest) -- BUILT, not seen
- The Lab is NEVER auto-staffed (was: the sandbox's «every workplace» rule filled its 10 places -- all 5 citizens
  became scientists and the «no workers» mark stayed, 5 < 10). It wants ONE scientist until the player uses -/+
  (`ProductionBuilding.IsLaboratory`, `_scientistsSetByHand`; a saved count counts as set by hand).
- Short of coins: starting a research (blocker `#research_blocked_coins`) and the Lab's own upgrade open the
  «Не хватает ресурсов» offer (`OfferShop.ShortageFor` -> `OfferShopWindow.ShowShortage`: crystals or an ad), like a
  building's upgrade. `ResearchManager.CoinCostOf(topic)`.

## Split + categories -- BUILT 2026-11-17 (concepts first, then the user's pick)
The user: the lab's upgrades and its own info window are to be SEPARATE: a second round button left of the held lab's
«!» opens «Прокачка зданий»; the «!» opens the lab itself (level, health, scientists, upgrade, repair). The upgrades
are split by building category (Город, Склады, Развлечения, Оборона, Производство, Еда, Водные + Армия) so the player
does not scroll through everything. Concepts (`Tools/ui/lab_concepts.py`): Design/ui/Lab_Buttons.png, Lab_A.png
(«Полки», categories in a left column), Lab_B1/B2.png («Карточки», a grid of categories first), Lab_C.png
(«Вкладки», picture tabs on top), Lab_Info.png. Green count on a category = what can be researched now. Not built.
- The user's pick (2026-11-17): **A «Полки»** (categories in a left column with green counts, the category's rows on
  the right). The «!» window v2 (`python Tools/ui/lab_concepts.py info2` -> Design/ui/Lab_Info2*.png): «Отремонтировать»
  becomes a round HAMMER, «Снести» a round BIN (red), both between «Улучшить» and «Закрыть», both open a small
  confirm card (repair: health before -> after + price; demolish: the refund + «изученное не пропадёт»). Waiting for
  approval; once approved it becomes the model for EVERY building's info panel (the user's next task).
- APPROVED and BUILT 2026-11-17. Code: `ResearchPanelController` (Show = research, ShowInfo = the «!» card,
  SelectCategory(0..6 = BuildingCategory, 7 = ArmyCategory, kept between openings), RefreshCategories counts topics
  not done, not running, prerequisite done, lab level enough, `DescribeBlocker == null`; DialogKind Upgrade/Repair/
  Demolish, the dialog now sits on the panel root over both cards); builder `SetupProjectPanels.BuildResearchPanel`
  (left column x -718, list at (150,-8) 1420x720, InfoCard 1200x780); `BuildingFocus.researchButton` +
  `OpenResearch` (built in `SetupProjectHud` right before the «!», glyph Upgrade.png). The research card's foot has
  only scientists, «Закрыть» and the hint «!». Texts `#lab_*` (localization tab, 2026-11-17).
- TRAP: the font has no «→» (the concept's repair line showed a box) -- never use arrows in game texts.
- Test: `ResearchGateTests` walks every category (>20 rows in all, >=4 categories filled) and checks ShowInfo vs Show.
- NEXT (the user): the same v2 card for EVERY building, each shown for approval first.
- 2026-11-17: the «!» card's health bar fill is a plain UISprite (the stretched round knob made an oval).

**2026-11-19:** the Town Hall's levels are researched but it had NO row in the Laboratory (it is not in the build menu): `ResearchPanelController.BuildMenuOrder`/`CategoryOf` add `BuildingPlacer.MandatoryFirstBuilding` first. Checked: every other building with topics is in the menu (hidden ones have none). «Уровень N ещё не изучен» on a building card leads here (`BuildHints.LeadToResearch`; no Laboratory -> the way to build it).

**2026-11-19 (playtest):** a locked level's label says what opens it (`BuildHints.UpgradeLockText`): no Laboratory -> `#research_blocked_no_lab`; Laboratory too small -> `#research_blocked_lab_level`; otherwise «Изучите {0} уровень в лаборатории» (`#building_upgrade_locked`, reworded). The tap leads to the same thing. A started Laboratory upgrade closes the Laboratory's window too, like any building's card.

**2026-11-20 (the user):** the Crystal Mine's levels cannot be researched before it is bought (`ResearchManager.DescribeBlocker` -> `#crystal_mine_in_shop`). Chain again («нужна лаборатория 2» on a lab already level 2): the code path is consistent; the one case found is a lab UNDER UPGRADE (its Level is the old one): `BuildHints.UpgradeLockText` now says `#research_lab_upgrading` («Лаборатория улучшается до {0} уровня», new key, sheet «Тексты: исследования» row 45) and `LeadToResearch` no longer points at «Улучшить» then. If the user still sees it with a finished lab: ask for a screenshot of the card.


## Playtest 2026-12-09 (built, setup x2 green, not seen)
- `UI/LabBubble.cs` (wired in SetupProjectCityScene with Icons/Laboratory.png): a round bubble over the player's Laboratory while research runs -- green ring fills with progress (grey when paused), lab icon, time left; tap opens the lab window. Hidden under ModalGate and for the bot's lab.
- «В лаборатории нет лесопилки и каменоломни» NOT reproduced (fresh archipelago sandbox shows them); the user: probably a very old save -- closed, reopen only if it repeats in a new game.

## 2026-12-18 (the user's phone playtest; in code, not built)
- Research times: research_sec 10 / 20 / 30 / 45 / 60 s for levels 1-5 (buildings.csv, units.csv, sheet «Здания», «Юниты»).
- «Завершить N [crystal]» under the running research: research_instant_crystals 1 (ResearchManager.FinishNow,
  ResearchPanelController); short of crystals -> the shop.
- One Laboratory only: BuildingIds.OnlyOne; the build card shows «1/1» (BuildingCategoryPanel.ShowLimit).
- One-only buildings in the town (the user, 2026-12-18): Town Hall, Tax House, Diplomacy Hall, Crystal Mine, Laboratory
  (BuildingIds.OnlyOne; the bot's buildings are not counted).
