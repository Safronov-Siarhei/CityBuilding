---
name: project-pending-2026-12-13
description: The user's Windows playtest 2026-12-13 -- problems found and the decisions; DO THESE when limits refresh.
metadata:
  type: project
---

Windows playtest 2026-12-13 (build with cheats, D:\Builds CB).

1. **Wood and stone are the bottleneck in the SANDBOX** -- the game stalls on them without spending crystals.
   DONE 2026-12-13 (sheet + sandbox.csv, sheet == repo; setup not run yet): halve every wood and stone cost of building AND upgrading, all levels, on the 7 sandbox
   building tabs («Песочница: Здания (Город/Склады/Производство/Еда/Оборона/Водные/Декор)», gids 2000071-77), round up.
   Do NOT touch coins/iron/coal/bars, the Invasion/campaign tabs, lab crystal prices, or shop bundle prices.
   Then verify_sheet + setup. If the late game feels empty, raise only levels 4-5 later.
   **Why:** the user's main finding; simplest fix, numbers only.

More items from this playtest will follow in the same discussion -- append them here.

2. Squad window: concept A BUILT (columns strip); then squads limited to 3 (+ Garrison = 4 columns, all fit). Not built after the limit change -- the user wants one general build after more fixes.
3. Chosen squad button looked off-style (flat yellow disc covering the wooden button): now a gold rim (select_ring.png) in SetupProjectHud.RingBehind. Not built (general build later; Editor code -> setup twice).
4. Booster shop: untaken places auto-reroll every 10 min (booster_slot_reroll_sec 600) + «Новые бустеры через 9:59» label on the boosters tab. Not built.
5. Army row: the corner «✕» now shows while the row is open and closes it (ArmyBar.CloseRow). Not built.
6. Building «+/−» = wanted workers, shown «3 (2)»; empty-radius gatherers take nobody (wanted kept). Not built.
7. Sandbox soldier cap: % of people set in «Жители» (−/+, step 5, default 20, max 50); hire takes idle then a worker; excess cheapest soldiers go back to work. BUILT in code, not built.
8. Crossbowman portrait re-shot (variant A approved), trimmed to the button disc. Done.
9. Fire spread slowed: fire_spread_every_sec 10 -> 30 (sheet + economy.csv). Done.
10. Garrison v2 IN THE CODE (GarrisonBrain.cs, SoldierUnitGarrison.cs; whole-town zone, hall ring in peace, gather then strike, wounded heal at hall, melee inside walls), sheet rows 8-15 of «Армия и отряды»; NOT compiled, not seen. Card army-control.md «Garrison v2».
12. «Правки на лету» (live number patches from the sheet tab gid 2000100) IN THE CODE: Core/RemoteTweaks.cs + BalanceConfig PlayCopy/PatchEconomy; card balance-and-localization.md. Not compiled, not seen.
13. Combat feel IN THE CODE (not compiled, not seen): HitFx.cs (jolt+flash+sparks/dust, damage numbers, crits 10%% x2), fall dust, King/Captain every 3rd blow swings an arc + knockback, Queen 3rd bolt pierces (SoldierUnitFeel.cs); 8 keys on «Армия и отряды»; weapon fly-off NOT done (weapon merged into arm mesh). FAQ tab «Правки на лету: FAQ» (gid 2000101) added.
