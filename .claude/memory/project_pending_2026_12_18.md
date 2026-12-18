---
name: project-pending-2026-12-18
description: The user's playtest list of 2026-12-18 (14 items: daily calendar, shop balance, food auto-workers, camera sensitivity, cancel placement on hero tap, lab times + instant, hard tutorial, cemetery role/demolish price, unique buildings 1/1, animals under fog, sawmill with nothing to cut).
metadata:
  type: project
---
The user's notes of 2026-12-18 («правки по проекту, некоторые требуют обсуждения»):
1. Daily login: day 1 gives 25 crystals, day 2 gives 10, but the calendar says yesterday gave 10 -- wrong.
2. Balance the shop offers (discuss).
3. Citizens should be reassigned to food buildings automatically when food income is short (discuss).
4. Settings: touch sensitivity for camera flight.
5. Building placement: tapping the King overlaps the build UI and the King's -- cancel the placement then.
6. Lab research time per level: 10 s, 20 s, 30 s, 45 s, 1 min.
7. Finish a research instantly for a crystal.
8. A HARD tutorial that quickly builds a first town with all infrastructure (discuss).
9. Cemetery feels useless early -- discuss its role.
10. Several Laboratories can be built: show 1/1; decide which other buildings are limited.
11. Animal spots are visible under the fog on the map -- hide them there.
12. Sawmill with no trees in reach still keeps workers (we discussed a fix for sawmills and quarries).
13. Demolishing the Cemetery costs 50 crystals in small print -- feels like a scam; discuss.

**Why:** the user's phone playtest of the 2026-12-17 APK.
**How to apply:** do every item ([[feedback-do-every-item]]); the discuss ones go to the user first.

**Status 2026-12-18 (in code, NO build, sheet synced -- verify_sheet 0 differences):**
1 DONE (DailyBonus pref daily.first_chain). 2 the user balances the shop himself. 3 DONE: Citizens/FoodStaffing.cs,
food_reassign_every_sec 5 -- no on/off switch in «Жители» yet. 4 DONE: settings slider «Скорость камеры»
(camera_sensitivity_min/max 0,5..2,5). 5 DONE (ArmyManager.SelectGroup clears the placement). 6 DONE (research_sec
columns). 7 DONE (research_instant_crystals 1, button under the running research). 8 POSTPONED by the user (needs its
own clear discussion). 9+13 DONE: cemetery demolish 25, shown as «25 + crystal», no words; card line removed.
10 DONE for the Laboratory (OnlyOne + «1/1»); other one-only buildings not decided. 11 DONE (herds FogCulling).
12 DONE (ProductionBuilding.Update stands down an empty-radius gatherer).
