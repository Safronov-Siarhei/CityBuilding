# Analytics (Firebase Analytics + Crashlytics)

> Status 2026-12-06: Firebase IN THE PROJECT (packages + Android setup + `GameAnalytics`), setup GREEN 2026-12-06
> (0 compile errors, Firebase.App.Internal built); no APK yet. Stage 1 events placed in the code 2026-12-06; stage 2 (Invasion) 2026-12-07; stage 3 (sandbox + ads/offers/bonuses) 2026-12-07, setup green. Provider chosen 2026-12-05 (the user): Firebase Analytics +
> Crashlytics, Firebase project `citycraft-game`. Introduced in stages; stage 1 below is agreed with the user.
> Read with: release (`Design/RELEASE_PLAN.md` C, ANALYTICS), main-menu (buttons), tutorial (the steps),
> download-size (install under 99 MB), monetization (the ad-consent window).

## Rules the user decided (2026-12-06)
- **One event per button** (the user's call, over my «one `ui_click` event with screen/button fields»): the
  console's Events list then shows each button's count straight away, no custom dimensions to register. Stage 1 is
  ~50 events, far below Firebase's 500 names. Names: `<screen>_<button>`, snake_case, <= 40 characters, never
  starting with `firebase_`, `google_`, `ga_`.
- **Tutorial = by steps, not by taps:** one event per step finished, sent from `TutorialDirector`'s step change,
  with the step's seconds and its misses (taps refused on that step); plus the standard `tutorial_begin` /
  `tutorial_complete`, and leaving mid-way (the step it was left on).
- **Mode carousel:** which mode CARD was seen (`mode_card_view {mode}`), not the left/right arrows.
- Also in stage 1: the language chosen (with the language; also a user property), the phone's graphics tier as
  a user property, the shop: opened / which item viewed / bought.

## Stage 1 — events IN THE CODE (2026-12-06, not yet seen on a phone)
All through `Core/GameAnalytics.Log`. Menu buttons through `MainMenuController.LogTap(button)` = «<screen>_<button>»
with the screen the menu is on (main / modes / sandbox / invasion); outside the menu LogTap does nothing.
**Main screen:** `main_continue` (OpenModes), `main_shop` (OpenShop), `main_settings` (SettingsPanelController.OpenPanel),
`main_news` (NewsButton.Open), `main_discord`, `main_youtube` (OpenLink), `main_piggy` (PiggyButton), `main_language`
(LanguagePicker.Toggle when it opens); `language_set {lang}` from Localization.SetLanguage (the picker AND the settings).
**Mode choice:** `modes_settings`, `modes_piggy`, `modes_back` (MainMenuController.Back -- also Android's back key and
Escape), `modes_discord`, `modes_youtube`; `mode_card_view {mode}` (ModeBannersController.ShowPicked: every card that
comes to the centre, the locked online/workshop too; a swipe across several logs each); entering a mode =
ModeBannersController.Play: `mode_tutorial`, `mode_sandbox`, `mode_invasion`, `mode_campaign` (a locked mode: none).
Side effects: the sandbox / invasion screens log `sandbox_back`, `invasion_settings` etc. the same way.
**Tutorial** (`Tutorial/TutorialDirector.Analytics.cs`): `tutorial_begin`; per step done `tut_NN_*` with
`sec` (the step's seconds) and `taps` (every screen press during the step; replaces «misses» -- a refused tap has no
single place to count): 01_hall_built, 02_hovel_built, 03_people_seen, 04_person_tap, 05_wood_gathered,
06_person_tap2, 07_stone_gathered, 08_barracks_built, 09_soldier_hired, 10_raid_beaten, 11_shipyard_built,
12_ship_hired, 13_king_tap, 14_king_boarded, 15_soldier_tap, 16_soldier_boarded, 17_ship_sailed, 18_troops_landed,
19_guards_killed, 20_tower_destroyed, 21_portal_destroyed; moments once per run: `tut_05a_tree_tap`,
`tut_07a_stone_tap` (the person took the order), `tut_09a_barracks_tap` (Barracks held), `tut_09b_soldier_hire_tap`,
`tut_12a_ship_hire_tap` (FocusHireBar.Tap), `tut_17a_ship_tap` (ship picked), `tut_17b_point_tap` (sent to the
point); `tutorial_complete`; `tut_to_menu` (GameOverController.ReturnToMenu after the victory), `tutorial_quit {step}`
(GameMenuController.GoToMainMenu midway, step = 1-based). The step list = the `Step` enum: a new step needs its name in
`StepEvents` (same order) or it goes unlogged.
**Shop:** `shop_open {place: menu | mine | sandbox}` (MenuShopWindow.Open, OfferShopWindow.Show), `shop_item_tap
{item}` (Store.Buy -- every real-money button), `shop_buy {item}` (Store.Grant -- also a pending payment completed
later).
**User properties:** `lang` (Localization.Language, re-set on a change), `gfx_tier` (GraphicsQuality.Detect: the
phone's class, not the player's setting).

## Stage 2 — Invasion, IN THE CODE (2026-12-07, the user: «делай события для нашествия»; setup green, not seen on a phone)
**Hall** (LogTap, screen «invasion»): `invasion_fight` («В бой» -- StartInvasion from the hall only), `invasion_back`,
`invasion_settings`, `invasion_info` (ShowInfo; a long press on the modes screen logs `modes_info`), `invasion_rating`
(OpenRating), `invasion_day` / `invasion_week` (the hall's banners, SelectPeriod), `invasion_rating_day` /
`invasion_rating_week` (the rating window's tabs -- SelectTab is the tap only; Open goes through ShowTab, unlogged).
`inv_first_visit` (EnterInvasion: a new player straight into a run). Sign-in banner (InvasionSignInBanner):
`inv_signin_shown`, `inv_signin_tap`, `inv_signin_ok` / `inv_signin_failed`, `inv_signin_later`. Prizes
(InvasionResultsWindow): `inv_results_shown` and `inv_prize_claimed`, both `{week 0/1, rank, prize}`.
**Run** (`Invasion/InvasionAnalytics.cs`, added in InvasionMode.BeginRun): `inv_run_start {theme}`;
`inv_chain_sawmill`, `inv_chain_quarry` `{sec, taps}` (polled until both stand); `inv_wave_done {wave, sec, castle_pct,
gold}` on every InvasionWaves.WaveEnded + `inv_wave_5/10/15/20/30`; `inv_build_first {building}` (each type once, from
ConstructionSite.Finished at level 1), `inv_first_upgrade {wave}` (a Finished at level 2+), `inv_first_soldier`
(ArmyManager.SoldierCount > 0), `inv_first_hero` (HeroRoster.Heroes > 1 -- the King is one), `inv_giant_killed
{wave}` (every giant), `inv_camp_first {wave}` (a scoring camp building), `inv_king_fell {wave, level}` (new static
`Hero.Fell`). Wave in these = the wave being fought (WavesSurvived + 1).
**End:** `inv_run_end {wave, score, sec, record 0/1, fps, bosses, camps}` (new static `InvasionScore.RunFinished(score,
record)` from Finish; fps = frames / played unscaled time); defeat window `inv_new_run`, `inv_end_to_menu`; out through
the game menu midway `inv_quit {wave, sec}` (GameMenuController.GoToMainMenu).
`GameAnalytics.Log(name, params (string key, long value)[])` -- several numbers in one event.
Not logged (no hook worth adding): the boss's blessing (= the giant killed), the hall's theme switch.

## Stage 3 — sandbox, IN THE CODE (2026-12-07, the user: «Всё сразу»; setup green, not seen on a phone)
`Core/SandboxAnalytics.cs`: one runner across scenes (Boot like PiggyRunner). GameSaveController.Awake calls
`Opened(save)`; a frame after the scene loads it is a sandbox town if GameCalendar exists, PiggyTasks.InSandbox and not
DungeonMode. Static `SandboxAnalytics.Log(...)` sends only while a town is on (`Here`); `Died(cause, n)` counts deaths.
**Start:** `sb_game_start {map; new, raids, peace, quiet, fires, storms, plague, goods, build, research, fog}` (the
world settings); a new game's chain `sb_chain_castle`, then `sb_chain_<link>` of `BuildingPlacer.StartChain`
(lighthouse, warehouse, granary, treasury, crystalmine) `{sec, taps}`. Back from a dungeon: `sb_dungeon_back` (no restart).
**Town:** `sb_day` every `analytics_snapshot_days` (sheet, «Время и загрузка», 5) game days `{day, people, buildings,
hall, coins, crystals, happy, research, islands, min, lost, d_hunger, d_sick, d_beasts, d_killed}` (lost/deaths = since
the last snapshot); `sb_people_10/25/50/100/200 {day}`; `sb_build_first {building, day}` (the town's only one of the
type when finished); `sb_level_first {building, level, day}` (no other of the type at that level); `sb_research_done
{count, day}`; `sb_ship {kind}` (ShipManager.TryBuild); `sb_new_island {islands, day}`; `sb_relocate {building}`;
`sb_dungeon_enter {level}`; `sb_save_manual {day}`.
**Disasters:** `sb_raid {level, ships, wave}` (table waves) / `{level, orcs}` (score raids); `sb_tribute {wave}`;
`sb_first_building_lost {building}`; `sb_plague {people}`, `sb_plague_end`, `sb_plague_banner`; `sb_fire {cause:
started | lightning | torch}`, `sb_fire_banner`; `sb_ruin_restore` / `sb_ruin_clear {building}`; `sb_first_death
{cause: hunger | sickness | beasts | killed}` (Died calls in FoodConsumptionManager, SicknessManager, Infirmary,
Hunting, CitizenVisualsManager); `sb_game_over {won, day}`.
**Money (any mode, GameAnalytics directly):** `sb_instant_build {building, crystals}`; `offer_taken {bundle, slot}`,
`offer_shortage_taken {bundle}` (OfferShop); `booster_used {booster}`; ads in RewardedAds.Show: `ad_show`,
`ad_not_ready`, `ad_reward`, `ad_closed`, all `{place}`; `daily_bonus_shown`, `daily_bonus_claim {twice}`;
`devgift_shown {count}`, `devgift_claimed`; `tut_offer_shown` / `tut_offer_play` / `tut_offer_later`. The piggy bank
breaking is `shop_buy` already.
**Session:** `sb_session_end {min, day, how 0 = out of the town, 1 = app to the background}` (played unscaled time;
into a dungeon the session goes on).
**Menu:** `sandbox_map {map}` (a card picked), `sandbox_random_code` (a tap on a filled box), `sandbox_play`, `*_saves`
(OpenSaves), `world_set_<setting> {option, in_game}`, `world_set_locked` (no «Свобода»).
TRAP: campaign levels other than city defence would pass InSandbox if they have a GameCalendar -- check when they log.

## Size check of the official Unity SDK (2026-12-06, before anything went into the project)
- Firebase Unity SDK 14.2.0 (2026-11-19; UPM tarballs from dl.google.com/games/registry/unity/...): App 61 MB,
  Analytics 0.9 MB, Crashlytics 0.3 MB. Their package.json REQUIRES EDM4U (com.google.external-dependency-manager
  1.2.190), and the Android libraries come through EDM's Dependencies.xml (firebase-common 23.0.0,
  firebase-analytics 24.0.0, play-services-base 18.11.1, firebase-crashlytics-ndk 21.1.0, plus the
  firebase-*-unity AARs from the package's own m2repository).
- The App package ships a C++ library per ABI: arm64 `libFirebaseCppApp-14_2_0.so` 6.0 MB (~1.5 MB gzipped).
  With the Java SDKs (measurement, crashlytics-ndk) the install would grow by ~3.5-4 MB -- over the ~2 MB margin.
- The desktop libs for the Editor are 16 MB (Windows) / 79 MB (Linux) / 100 MB (Mac): not for a public repo.
- Alternative proposed to the user: no Unity SDK -- the Firebase ANDROID (Java) SDK in gradle like LevelPlaySetup,
  called from C# through AndroidJavaObject (FirebaseAnalytics.logEvent; Crashlytics recordException for C#
  errors, crashlytics-ndk for native crashes), google-services.json turned into res/values by our own Editor code.
  Saves the 6 MB C++ library and needs no EDM4U.
- **The user's pick (2026-12-06): the OFFICIAL Unity SDK, but without EDM4U and without the Editor libraries.**

## How it is put together (2026-12-06)
- `Packages/com.google.firebase.{app,analytics,crashlytics}` -- EMBEDDED copies of the 14.2.0 tarballs, trimmed:
  no EDM4U dependency in app's package.json, no `Firebase/Editor` (Firebase.Editor.dll and
  Firebase.Crashlytics.Editor.dll reference Google.JarResolver/VersionHandlerImpl = EDM4U, they would not load), no
  m2repository, no desktop (x86_64) / iOS / tvOS libraries, no .pdb. ~0.8 MB in all. Runtime DLLs checked: no EDM
  references.
- `Assets/Plugins/Android/Firebase/firebase-{app,analytics,crashlytics}-unity-14.2.0.aar` -- the bridge AARs from
  the packages' m2repository, repacked with **arm64-v8a only** (the build targets ARM64 only; if ARMv7 is ever
  added, repack them with it). Unity adds them to the build itself.
- `Editor/Android/FirebaseSetup.cs` (IPostGenerateGradleAndroidProject, order 4, like LevelPlaySetup): the Firebase
  Android libraries from the packages' Dependencies.xml into unityLibrary; `res/values/firebase_citybuilder.xml` from
  `Assets/google-services.json` (what the Editor DLL's generator did) + the Crashlytics build id (new per build) and
  Unity version; manifest flags `firebase_analytics_collection_enabled` / `firebase_crashlytics_collection_enabled`
  = false. No google-services.json = no Firebase in the build.
- `Core/GameAnalytics.cs`: `Log(name[, key, value])`, `SetProperty`. Android phone only (Editor/Windows: nothing,
  no desktop library). Firebase types only inside the nested `FirebaseBridge`, so the Editor never loads them.
  Events before Firebase is ready queue (64). Collection ON = `!AdConsent.Required || AdConsent.Consent`, re-applied
  on `AdConsent.Answered`. Uncaught C# exceptions -> Crashlytics as fatal.
- `Assets/google-services.json`: project citycraft-game, package com.depigogames.citycraft (2026-12-06). NOT IN THE
  REPO (gitignored 2026-12-07: it holds the project's API key and the repo is public). On every machine download it
  from the Firebase console (project citycraft-game → settings → Android app → google-services.json) into Assets/.
  TRAP: without it FirebaseSetup quietly builds WITHOUT Firebase -- a build from the second device has no analytics.
- `.gitignore` has `*.app` (macOS builds): `!Packages/com.google.firebase.app/` re-includes the embedded package.
- TRAP: updating Firebase = download the new tarballs, trim the same way, repack the AARs, take the library versions
  from their `Firebase/Editor/*Dependencies.xml` into `FirebaseSetup.Libraries`.

## Before building (open)
- Custom definitions for GA reports: `Design/store/firebase_custom_definitions.tsv` (31 event-scoped dimensions = text
  and yes/no/option params, 29 metrics = counts and seconds; limits 50/50). Register BEFORE release (GA counts a
  parameter only from its registration on): Google Analytics → Admin → Custom definitions. ALL REGISTERED 2026-12-07
  (sec in Seconds, the rest Standard). A NEW parameter in the code = a new row in the tsv AND in GA.
- Native symbols for Crashlytics: build_android.ps1 -Store uploads them (RELEASE_PLAN B).
- An APK on a phone + Firebase DebugView, and the
  install size measured (download-size card).
- CONSENT WINDOW v2 -- the user picked variant B (2026-12-07): one window «Ваши данные», two switches «Статистика игры»
  (Firebase Analytics) and «Персональная реклама» (Unity Ads), both OFF on the first ask (EU rule: nothing pre-ticked),
  buttons «Сохранить выбор» / «Принять всё»; crash reports (Crashlytics) always on, said in the text; settings item
  renamed «Конфиденциальность», ✕ there; outside Europe no window, both on, switchable in settings. No old players
  (not released): no re-ask needed. Concept Design/ui/Consent_v2_*.png APPROVED and BUILT 2026-12-07 (setup green):
  `SimpleDialog.ShowSwitches` (switch cards), `AdConsent.StatsAllowed` (key settings.stats_consent; answered ? it :
  !Required) drives GameAnalytics; texts #consent_* in «Тексты: настройки» rows 69-80. Photo (run.ps1 settingsshot)
  NOT taken yet -- the user stopped it, «сетап позже».
  Privacy policy (docs/privacy-policy.html, EN+RU: Firebase Analytics «Статистика игры», Crashlytics, 14 months /
  90 days) and Data safety answers UPDATED and the site DEPLOYED 2026-12-07; GA event retention set to 14 months (the user, 2026-12-07).
- Install size: ~2 MB left under 99 MB -- measure after adding the SDK (download-size card).
- Consent: asked in the existing ad-consent window, analytics off until given.
- Data safety form in Play Console from `Design/store/play_console_answers.md` §7 (the user).
- Later stages (not discussed yet): campaign levels, retention.
