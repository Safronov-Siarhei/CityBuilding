---
name: project_daily_minigames
description: Daily mini-games -- TD, match-3, sea run, memory pairs «Найди пару» BUILT (own scenes/sheet tabs), banner plays «Игра дня» in turn by day, TEST switch on the modes screen; card daily-minigames.md
metadata:
  type: project
---
The user's idea (2026-12-10): 7 main-menu mini-games, a new one each weekday, to earn free crystals and raise play
time; later a battle pass. No stars -- crystals drop in-game (TD: chiefs drop them). Game 1 = tower defence: endless
waves on one road, towers only on pads, 4 tower kinds, no hero, runs up to 5 min; 1 crystal per chief (sheet), no daily cap, ad doubles the run's crystals after defeat, whole mode on its own sheet tab. DISCUSSION only, nothing built.
Card: Design/features/daily-minigames.md (the decided rules).

**Why:** too few free-crystal sources; daily reason to come back.
**How to apply:** don't re-ask the card's rules; energy: 1 per run, +1 per hour (max 5 proposed); next = concept screen.

2026-12-10: TD concept screens APPROVED; tower models round 2 (chunky mobile-strategy look, archer/cannon/mage/ballista x3, Tools/blender/td_towers.py) APPROVED. Next: build game 1 when the user says, or discuss games 2-7.
2026-12-10: TD core revised + APPROVED: smooth road portal->Town Hall (hall hp; dmg raider1/thrower1/brute3/chief10), ruins = build places (any tower, one price, sold -> ruin), forest+mountains; board v2 + ruin model approved; 8 concept screens in Design/concepts/minigame-td. Energy: max 3, +1/h, +1 for an ad (decided). The other 6 games: NOT for now (the user); only TD.
2026-12-10: TD BUILT («Да, начинай»): scene TowerDefense, Scripts/MiniGames, menu card «Игра дня», sheet tab gid 2000093, 38 #td_ texts; setup green, probe run plays to defeat; NOT seen by the user, balance untuned (dumb bot fell at wave 5). Next: the user's playtest.
2026-12-10: board v3 = SPIRAL (the user picked scheme Б): hall in the centre, road 114 cells, 13 ruins; fixed parser bug (stray road piece), turning cannon/ballista tops, hall lawn cut. Not seen by the user.
2026-12-10 round 2: orcs face forward, flat cannon shot from the muzzle, hall gate left, mage = chain lightning (2/3/4 jumps, slows). Not seen.
2026-12-10 round 3 (code only, setup not run on the user's request): orc facing really fixed (Walk overwrote it), mage slow cap 3/4/5 per tower.
2026-12-10: FIVE boards built (spiral/serpentine/eight+lakes/two portals desert/river+fords), random each run, own season each; setup green, not seen by the user.
2026-12-10: land = terrain palette colour zones, sunk lakes/river with MoatWater living water (sandbox look); not seen by the user.
2026-12-10: «Мини-игры» is a MODE: 7th banner (dice) after Нашествие, «Играть» goes straight to loading + game (user's rule: no windows between); main-screen card kept. Not seen.
2026-12-10: main-screen «Игра дня» card + rules window REMOVED (user: «Убрать»); the mode banner is the only way in.
2026-12-11: BUILT (not seen): tower spots clear of mountains/trees, portal whirlpool+flare per wave, orcs grow out, sandbox-style HUD (menu TL, coins/crystals TC, lives «N♥» TR, ×1/×2 tabs BC). Concepts sent, waiting: end windows А/Б(record)/В/Г, 0-energy А (Играть за рекламу) / Б (small window).
2026-12-11 picks: 0-energy window Б BUILT («Смотреть и играть» -> ad -> game at once); end window = card Б, ×2 button concepts 1/2/3 sent (TD_X2_All.png), waiting for the pick.
2026-12-11: ×2 format 1 picked and BUILT: end card «Поражение»/gold «Новый рекорд!», wave, +N, green «Забрать 2N»+ad badge, wood «Забрать N». Not seen.
2026-12-11 Editor playtest fixes BUILT (not seen): round yellow ×1/×2, menu hides HUD, wave text shaded, chips centred, lives round heart, end card В меню + Ещё раз (energy or the no-energy window), small no-energy window with «Подождать».
2026-12-11 game 2 = ore match-3 (discussion): 2D, draining time bar refilled by matches, points fill a scale (full = +1 crystal, next longer), more ore kinds over time, points for long rows/cascades/costly ore, no special pieces for now. Concept M3_A_Play.png sent, waiting.

2026-12-11: pieces approved, picker А «Игра дня» picked; match-3 BUILT (Match3Game.cs, scene Match3, tab gid 2000094, shared MiniGameEndCard), rotation by day on the banner; setup x2 green, probe plays; NOT seen, balance untuned.
2026-12-11: TEMP test switch on the modes screen over the banner («ТЕСТ: по дню/Оборона/Три в ряд»), !CB_RELEASE only.

- 2026-12-11: match-3 crystal scale redone as the gold-framed glass tube «Колба» (crystal smaller, above the cup, no +1); background = the approved 3D mine render (Tools/blender/m3_mine_bg.py) in the game.

- 2026-12-11: «Морской забег» stage 1 BUILT (scene SeaRun, SeaRunGame.cs, sheet tab gid 2000095): sandbox islands turned for straight shores, sandbox camera; look sent for approval; HUD/end card/menu still to do. Card daily-minigames.md.
- 2026-12-11: sea run stage 2 BUILT (HUD, menu, hearts, end card, crystal glow/sparkles, reef shatter + splash + shake); not seen by the user.
- 2026-12-11: sea run obstacles = reefs + current + kraken tentacle (approved, chance 0,15); cannonballs/serpent removed.
- 2026-12-11: mini-tutorials BUILT (glove approved; first run free; «?» in game menus); sea run 1 step, m3 3, TD 4. Not played by the user.
- 2026-12-11 round 2: tutorials block other taps, no step marks, m3 one step rect frame, «?» replays work, TD crossing square removed.

- 2026-12-11: game 4 «Найди пару» BUILT (sandbox building icons, «Корона» back, rounds grow, 5 hearts, forgetful-miss rule, peek). Not played by the user. Next after it: the user picks another genre (list: башня из этажей, кузнец, слияние...).

- 2026-12-12: the «Мини-игры» banner opens a PICKER SCREEN (4 cards, energy chip with «+», «Игра дня» gold frame = crystals x minigame_today_crystals); test switch removed; energy shop window postponed until the user approves the picker. Card daily-minigames.md «Picker screen BUILT».
- 2026-12-12: «Энергия» window BUILT (passes 1h/1d/7d, packs 25/60, ad 3/day, «Закрыть»); 5 Play products energy_* in Design/store/play_products.tsv -- CREATED + ACTIVE in Play Console 2026-12-12 (Claude, built-in browser; API writes still 403).
