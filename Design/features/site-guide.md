# Site and guide (citycraft-game.web.app)

**Status (2026-11-29):** home page BUILT (`docs/index.html`, EN+RU, not deployed yet -- the user deploys with
`firebase.cmd deploy --only hosting`). Guide: concept made, waiting for the user's approval; nothing generated yet.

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

## Concept (2026-11-29, not approved yet)
`Design/site_concepts/guide.css` + `guide_home.html`, `guide_hero.html`, `guide_building.html` (real art, King's numbers
real at level 10, the sawmill's partly made up) → `Guide_home.png`, `Guide_hero.png` (desktop 1440), `Guide_building.png`
(phone 390, rendered at 2x). Render: headless Chrome `--screenshot` (its window is at least 500 wide: the phone page is
held to 390 by `.mobile .wrap` and cropped).

## Open
- The user's verdict on the concept; then the generator (Tools/docs/ → docs/guide/), the articles tab, the search index.
- Deploy the home page; the Play listing «Веб-сайт».
