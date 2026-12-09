# Island portals: guarded orc portals on the islands near the player's (sandbox archipelago)

> **Status (2026-12-09): BUILT (setup x2 green; a PlayMode probe on archipelago seed 7: 3 portals with their
> towers and guards, a house on a portal island woke it, wave 1 broke the house, the portal fell asleep, the wave
> went home). The user has not seen it. No tests.**
> **Read with:** [archipelago-and-ships](archipelago-and-ships.md), [orc-camps-and-main-base](orc-camps-and-main-base.md),
> [orc-tribute-and-table-waves](orc-tribute-and-table-waves.md), [predators](predators.md).

## Rules the user decided (2026-12-09; do not re-ask)
- Replaces the earlier idea of small orc camps: on the islands next to the player's there are **3 portals**, guarded
  by **towers and orcs**. Goal: a reason to explore islands and to land soldiers.
- A portal **sleeps** while the player has no building on its island. Build there and it **wakes** and sends waves at
  the island **periodically**; the player has to break the portal first to settle in peace.
- When the player has no building left on the island, the portal **falls asleep again**; the next building wakes it
  and the waves **start over from wave 1**.
- Waves go **only for that island's** buildings. If the player does not beat a wave, its orcs break the island's
  buildings and soldiers, then **go back into the portal**.
- The waves are easier than the main portal's but **nagging**: the next comes **2 minutes after the previous wave is
  destroyed**. Their make-up is **a table the user tunes himself** (like the campaign's wave table).
- The **three portals are alike**; only their **guards differ**. One wave table for all.

## How it is built
- `Scripts/Maps/IslePortals.cs` (on the managers object, made in SetupProjectCityScene). Works when `Infirmary.Active`
  and `Hunting.Active` (sandbox on an island map). Once the Town Hall stands: the land islands sorted by distance from
  the player's (centre to centre), never the orcs' or the bot's; the n-th nearest with a spot gets portal n with guard
  row n. Spot: a random free 2x2 on flat land, `ring` = tower_cells+2 cells of open land of the same island all round,
  far from buildings, on the NavMesh. The arch faces the camera.
- The portal is an `OrcCampBuilding` of the new kind **IslandPortal = 13** (`OrcRaidManager.SpawnIslePortal`): health
  `isle_portal_health`, both level-1 portal looks (asleep = passive, awake = active, `OrcPortalFx.Dress`), the closed
  portal's ruin when it falls. So the army, towers and tap orders treat it like any camp building. It is NOT an
  `OrcPortal` (those drive raid sources, victory and the old saves).
- Guards (tab «Песочница: охрана порталов», `portalguards.csv`, a row per portal): `towers` watchtowers of
  `tower_level` (1-3) evenly round it at `isle_portal_tower_cells` (`SpawnLooseCampBuilding`, cells occupied);
  raiders/throwers/brutes/chiefs of `level` on posts in an arc before the arch (`SetGuardPost`, radius
  `isle_portal_guard_cells`). Guards are not topped up.
- Waves (tab «Песочница: волны порталов», `portalwaves.csv`): `wave, delay_sec, raiders, throwers, brutes, chiefs,
  level`; past the last row the last repeats. Wave 1 `delay_sec` after waking; wave N+1 `delay_sec` after the last orc of
  wave N died or went home. A wave orc carries `IslePortalErrand`: every 1 s `OnlyTarget` = the player's nearest
  non-ground-work building on the island (the ordinary orc fight); none -> `Steered`, fights back (DefendSelf), walks at
  the island's nearest soldier; none -> back to the portal's door and gone.
- Awake check every 1 s: any player building (not roads etc.) on the island. Notices `#log_isle_portal_awake`,
  `_wave`, `_asleep`, `_closed` (loot `isle_portal_loot_coins/_wood/_stone/_crystals`, popups).
- Saved (`SaveData.islePortals`): island, place, yaw, guard row, broken. On a load a standing portal's towers and
  guards come back whole, it starts asleep (wakes at once if built on) and its count starts over.
- Importer: `BalanceImporter.ReadIslePortalWaves/Guards` -> `BalanceConfig.IslePortalWave(n)`, `IslePortalGuards`;
  verify_sheet keys `wave` / `guard`; sheet_tabs gids 2000091/2000092; «Оглавление» rows added.

## Traps
- A portal island may also hold a predators' cave, a dungeon mouth or a tide cache: they took their cells first.
- Broken towers come back after a load (not saved), on purpose kept simple.
- The first table numbers are guesses; the user tunes them.

## Open
- Not seen by the user; not on a phone. Whether the portals should show on the minimap.
