# Site and guide (citycraft-game.web.app)

**Status (2026-11-29):** home page BUILT (`docs/index.html`, EN+RU) with a «Путеводитель» button. Guide v1 BUILT
(`docs/guide/`): buildings, army, heroes, search, Sandbox/Invasion switch, RU/EN; checked in a local browser (desktop +
phone width); DEPLOYED 2026-11-29 by the user (`cd G:\Fork\CityBuilding; firebase.cmd deploy --only hosting` --
it must run from the project folder, where firebase.json is) and checked live: https://citycraft-game.web.app/guide/

## What exists
- `docs/` is the Firebase Hosting root (project citycraft-game): `index.html` (home), `privacy-policy.html`,
  `terms.html`, `assets/` (the game's kit: Tools/store/privacy_page_assets.py; mode pictures + feature icons:
  Tools/store/site_assets.py). Local preview: `.claude/launch.json` «site» (python http.server on docs/, port 8765).
- Home page: logo, ribbon, language picker (the menu's list look), «Скоро в Google Play» (set `PLAY_URL` in the script
  when live), 3 mode cards, 6 features, Discord/YouTube/mail, privacy + terms links per language. Language: `#ru`/`#en`
  or the browser's.

## The guide (decided by the user, 2026-11-29)
«хочу чтобы сайт был путеводителем»: everything in the game -- buildings, soldiers, heroes, levels, skills, every nuance.
- **Variant C**: a catalogue GENERATED from the game's data (buildings.csv, units.csv, invasion.csv, sandbox.csv,
  economy.csv, recipes.csv, localization.csv, icons, unit pictures -- the way Tools/docs/reference.py already makes
  Design/Reference.html after every setup), each card with its own address; plus hand-written ARTICLES on mechanics and
  modes whose text lives in a sheet tab (editable without Claude, translated with the game).
- **A Sandbox / Invasion switch** on every page: the numbers of the chosen mode; where Invasion differs, the cell is
  marked (purple in the concept) and the page carries a chip «в Нашествии другие числа».
- **Spoilers** (bosses, the campaign's story, caches) are hidden under a «Показать» button.
- **Languages**: RU + EN now, the other 7 with the game's translation.
- Sections: Здания, Армия, Герои, Ресурсы, Лаборатория, Враги, Режимы, Механики; search over everything.

## Concept (2026-11-29, APPROVED «Утверждаю»)
`Design/site_concepts/guide.css` + `guide_home.html`, `guide_hero.html`, `guide_building.html` (real art, King's numbers
real at level 10, the sawmill's partly made up) → `Guide_home.png`, `Guide_hero.png` (desktop 1440), `Guide_building.png`
(phone 390, rendered at 2x). Render: headless Chrome `--screenshot` (its window is at least 500 wide: the phone page is
held to 390 by `.mobile .wrap` and cropped).

## Guide v1 (how it is made)
- `Tools/docs/guide.py` (imports `Tools/docs/reference.py`) reads the balance CSVs, localization, icons and unit
  pictures and writes `docs/guide/data.js` (`window.GUIDE = {buildings, units, heroes, skills, cats}`) + `docs/guide/img/`
  (WEBP, ~3 MB; the folder is wiped each run). It runs after every `setup` in `Tools/research/run.ps1`, right after
  reference.py -- commit the regenerated `docs/guide/` with the task.
- `docs/guide/index.html` is hand-made, one page, no libraries. Addresses: `#/`, `#/buildings`, `#/b/<Id>`, `#/army`,
  `#/u/<id>`, `#/heroes`, `#/h/<id>`; `?m=sandbox|invasion`, `?l=ru|en`; both remembered in localStorage.
- Mode switch: each item carries `sandbox` and `invasion` rows (`invasion` null = not in the mode → «нет в этом режиме»);
  on Invasion a building's cells that differ from the sandbox are purple + chip «в Нашествии другие числа».
- Heroes: a level slider recomputes health/damage/respawn and the skill texts by the game's formulas (see guide.py's
  hero section); skill texts are the game's own `#skill_*_desc` keys (`_desc_sandbox` override in the sandbox).
- Notes: buildings/units from `Design/buildings/descriptions.tsv` (RU only for now), heroes from
  `Design/reference/heroes.tsv` (RU+EN).
- A building with one model for every level (the crystal mine) shows the level below's picture (guide.py).
- Language picker: the button shows the CURRENT language (flag + name) and opens a list (the user, 2026-11-29: a
  button saying «EN» on a Russian page read as «the language is English»).
- Spoilers: `spoiler(html)` in the page (also `window.guideSpoiler`) -- ready, nothing uses it yet (no bosses section).

## Open
- Sections Ресурсы, Лаборатория, Враги (spoilers), Режимы, Механики (shown as «скоро»); articles in a sheet tab.
- EN notes for buildings/units; the other 7 languages with the game's translation.
- Deploy the home page; the Play listing «Веб-сайт».
