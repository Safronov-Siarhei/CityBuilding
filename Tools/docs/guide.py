"""The site's GUIDE (docs/guide/, https://citycraft-game.web.app/guide/; the user approved the concept 2026-11-29, card
Design/features/site-guide.md): buildings, the army and the heroes with every level's numbers, for the SANDBOX and for
the INVASION (a switch on the page), RU + EN. Generated from the game's own data, so it follows every balance change:

  - names: localization.csv (#building_<id>, #unit_<id>, #hero_<id>, #skill_<hero>_<skill>[_desc]);
  - buildings: buildings.csv (+ hidden ones dropped: BuildingIds.Hidden), the sandbox's tables in sandbox.csv (prices,
    build seconds and the columns they carry), the Invasion's table in invasion.csv (its own roster and numbers);
  - units: units.csv (the sandbox, levels 1-3), invasion.csv's unit table (the Invasion's soldiers);
  - heroes: the sandbox's keys in sandbox.csv, the Invasion's in invasion.csv (king_*, queen_*, captain_*, skill_*);
  - notes: Design/buildings/descriptions.tsv, Design/reference/units.tsv (RU), Design/reference/heroes.tsv (RU + EN);
  - pictures: UI/Icons (building levels, resources, portraits), Design/reference/units (soldier levels), UI/Glyphs.

Writes docs/guide/data.js (window.GUIDE) and docs/guide/img/*; the page itself is docs/guide/index.html (hand-made).
Run after every setup (Tools/research/run.ps1) and by hand:  python Tools/docs/guide.py
"""
import csv
import io
import json
import os
import re
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import reference as ref  # noqa: E402  (its readers: per-level cells, hidden ids, sandbox tables)

ROOT = ref.ROOT
BAL = ref.BALANCE
ICONS = ref.ICONS
GLYPHS = os.path.join(ROOT, "Assets", "_Project", "UI", "Glyphs")
OUT = os.path.join(ROOT, "docs", "guide")
IMG = os.path.join(OUT, "img")
HERO_NOTES = os.path.join(ROOT, "Design", "reference", "heroes.tsv")

RES_ICON = {"дерево": "Wood", "камень": "Stone", "железная руда": "Iron", "железо": "Iron", "уголь": "Coal",
            "золото": "Gold", "монеты": "Coins", "железный слиток": "IronBar", "медный слиток": "CopperBar",
            "золотой слиток": "GoldBar", "медная руда": "CopperOre", "wood": "Wood", "stone": "Stone", "iron": "Iron",
            "coal": "Coal", "gold": "Gold", "coins": "Coins", "ironbar": "IronBar"}

# per-level rows of a building card: (column, key of the page's label)
B_STATS = [("housing_capacity", "housing"), ("max_workers", "workers"), ("storage_capacity", "storage"),
           ("harvest_radius", "harvest"), ("service_radius", "radius"), ("beds", "beds"), ("graves", "graves"),
           ("resident_coins", "coins_day"), ("happiness", "happiness"), ("max_health", "health"), ("defense", "defense")]
U_STATS = [("max_health", "health"), ("attack_damage", "damage"), ("attack_interval_sec", "interval"),
           ("attack_range_units", "range"), ("walk_speed", "speed"), ("capacity", "capacity")]
HEROES = [("king", "PortraitKing"), ("queen", "PortraitQueen"), ("captain", "PortraitCaptain")]


def loc():
    out = {}
    for r in ref.read_csv("localization.csv")[1:]:
        if len(r) >= 3 and r[0].startswith("#"):
            out[r[0].strip().lower()] = {"ru": r[1], "en": r[2]}
    return out


def tsv(path, cols=2):
    out = {}
    if not os.path.exists(path):
        return out
    with io.open(path, encoding="utf-8-sig", newline="") as f:
        for r in csv.reader(f, delimiter="\t"):
            if len(r) >= 2 and r[0] != "id":
                out[r[0].strip()] = [c.strip() for c in r[1:cols + 1]]
    return out


def tables(name, first):
    """invasion.csv / sandbox.csv: stacked tables; returns {header word: [row dicts]} (several «building» tables merge)."""
    rows = ref.read_csv(name)
    out, header = {}, None
    for r in rows:
        if not r or not r[0].strip():
            continue
        if r[0].strip() in ("building", "unit", "key"):
            header = r
            out.setdefault(r[0].strip(), [])
            continue
        if header is not None:
            out[header[0].strip()].append(dict(zip(header, r)))
    return out


def keys(rows):
    return {r["key"].strip(): ref.num(r.get("value", "")) for r in rows if r.get("key")}


def copy_img(src, name, size):
    """A picture into docs/guide/img, shrunk to `size` (the longest side), once per run."""
    dst = os.path.join(IMG, name)
    if not os.path.exists(src):
        return None
    im = Image.open(src).convert("RGBA")
    bb = im.getbbox()
    if bb:
        im = im.crop(bb)
    im.thumbnail((size, size), Image.LANCZOS)
    dst = os.path.splitext(dst)[0] + ".webp"     # webp: a fifth of the PNG's bytes on a phone's connection
    im.save(dst, "WEBP", quality=86, method=4)
    return "img/" + os.path.splitext(name)[0] + ".webp"


def res_icon(label):
    key = RES_ICON.get(label.strip().lower())
    if key is None:
        return None
    return copy_img(os.path.join(ICONS, f"Res_{key}.png"), f"res_{key}.png", 48)


def price_cells(row, lv, cls):
    """[[icon, amount], ...] of a level's price: the base table's cost_<res>/upN_<res>, or the sandbox's four slots."""
    items = []
    prefix = "cost_" if lv == 1 else f"up{lv}_"
    for res, _ in ref.RES:
        v = ref.num(row.get(f"{prefix}{res}", ""))
        if v:
            items.append([res_icon(res), v])
    for k in range(1, 5):
        name = (row.get(f"{prefix}{k}", "") or "").strip()
        v = ref.num(row.get(f"{prefix}{k}_n", ""))
        if name and v:
            items.append([res_icon(name), v])
    return items


def levels_of(row, column):
    return ref.per_level(row, column)


def strip_name(note, *names):
    """«Лесопилка: лесоруб рубит...» -> «Лесоруб рубит...» (the card's title already says the name)."""
    for n in names:
        if n and note.lower().startswith(n.lower() + ":"):
            rest = note[len(n) + 1:].strip()
            return rest[:1].upper() + rest[1:]
    return note


def building_mode(base, over, top):
    """The card's rows in one mode: `over` (the mode's table row) wins over the base row column by column."""
    def col(column):
        if over is not None and any(ref.num(over.get(column if lv == 1 else f"{column}_{lv}", "")) is not None
                                    for lv in range(1, 6)):
            return levels_of(over, column)
        return levels_of(base, column)
    rows = []
    src = over if over is not None else base
    rows.append({"k": "price", "v": [price_cells(src, lv, None) if lv <= top else None for lv in range(1, 6)]})
    secs = levels_of(over, "build_sec") if over is not None else [None] * 5
    if any(secs):
        rows.append({"k": "build", "v": [s if lv <= top else None for lv, s in zip(range(1, 6), secs)]})
    for column, label in B_STATS:
        vals = col(column)
        if all(v in (None, 0) for v in vals):
            continue
        rows.append({"k": label, "v": [v if lv <= top else None for lv, v in zip(range(1, 6), vals)]})
    return rows


def collect_buildings(L, notes_b, inv_b, sand_b):
    table = ref.read_csv("buildings.csv")
    header = table[0]
    known = {c for c, _ in ref.CATEGORIES}
    hidden = ref.hidden_ids()
    out = []
    for r in table[1:]:
        if len(r) < 3 or not r[0].strip() or r[2].strip() not in known:
            continue
        row = dict(zip(header, r))
        bid = row["id"]
        if bid in hidden:
            continue
        note = notes_b.get(bid, ["", ""])
        top = int(note[1]) if len(note) > 1 and note[1].isdigit() else 5
        icons = [copy_img(os.path.join(ICONS, f"{bid}.png" if lv == 1 else f"{bid}_L{lv}.png"), f"b_{bid}_{lv}.png", 160)
                 for lv in range(1, top + 1)]
        for i in range(1, len(icons)):           # one model for every level (the crystal mine): the level below's picture
            icons[i] = icons[i] or icons[i - 1]
        name = L.get(f"#building_{bid.lower()}", {"ru": row["display_name"], "en": bid})
        sb = sand_b.get(bid)
        ib = inv_b.get(bid)
        out.append({
            "id": bid, "cat": row["category"], "name": name, "levels": top, "icons": icons,
            "note": {"ru": strip_name(note[0], name["ru"], row["display_name"]), "en": ""},
            "sandbox": building_mode(row, sb, top),
            "invasion": building_mode(row, ib, top) if ib is not None else None,
        })
    return out


def collect_units(L, notes_u, inv_u):
    table = ref.read_csv("units.csv")
    header = table[0]
    rows = {r[0]: dict(zip(header, r)) for r in table[1:] if r and r[0]}
    out = []
    for group, units in ref.ARMY:
        gid = {"Солдаты": "soldiers", "Осадные машины": "siege", "Корабли": "ships"}[group]
        for uid, model in units:
            r = rows.get(uid)
            if r is None:
                continue
            ship = model is None
            top = 1 if ship else ref.UNIT_LEVELS
            pics = []
            for lv in range(1, top + 1):
                src = ref.unit_picture(model, uid, lv)
                pics.append(copy_img(src, f"u_{uid}_{lv}.png", 200) if src else None)
            def stat_rows(row, levels):
                res = []
                for column, label in U_STATS:
                    vals = ref.unit_levels(row, column)[:levels] if levels > 1 else [ref.num(row.get(column, ""))]
                    if column == "attack_interval_sec" and not any(v for v in (ref.unit_levels(row, "attack_damage")[:levels] if levels > 1 else [ref.num(row.get("attack_damage", ""))])):
                        continue
                    if all(v in (None, 0) for v in vals):
                        continue
                    res.append({"k": label, "v": vals})
                coins = ref.unit_levels(row, "recruit_coins")[:levels] if levels > 1 else [ref.num(row.get("recruit_coins", ""))]
                hire = []
                for c in coins:
                    cell = [[res_icon("монеты"), c]] if c else []
                    for col, rname in (("recruit_wood", "дерево"), ("recruit_ironbar", "железный слиток"), ("recruit_copperbar", "медный слиток")):
                        v = ref.num(row.get(col, ""))
                        if v:
                            cell.append([res_icon(rname), v])
                    hire.append(cell)
                res.append({"k": "hire", "v": hire})
                return res
            sandbox = stat_rows(r, top)
            where = (r.get("hired_at") or ("Shipyard" if ship else "Barracks")).strip()
            lvl = ref.num(r.get("shipyard_level" if ship else "barracks_level")) or 1
            ir = inv_u.get(uid)
            out.append({
                "id": uid, "group": gid, "name": L.get(f"#unit_{uid}", {"ru": r["display_name"], "en": uid}),
                "flavour": L.get(f"#unit_{uid}_flavour"), "levels": top, "pics": pics,
                "note": {"ru": strip_name(notes_u.get(uid, [""])[0], r["display_name"]), "en": ""},
                "where": {"id": where, "level": lvl},
                "sandbox": sandbox,
                "invasion": stat_rows(ir, 1) if ir is not None else None,
            })
    return out


def hero_mode(k, hid):
    """A hero's numbers in one mode (None: not in it): base + per level, the max level, the skills."""
    if k.get(f"{hid}_max_health") is None:
        return None
    g = lambda name, d=0: k.get(f"{hid}_{name}") if k.get(f"{hid}_{name}") is not None else d
    skills = []
    pattern = re.compile(rf"^skill_{hid}_([a-z]+)_level$")
    for key in k:
        m = pattern.match(key)
        if not m:
            continue
        sid = f"{hid}_{m.group(1)}"
        s = lambda name, d=0: k.get(f"skill_{sid}_{name}") if k.get(f"skill_{sid}_{name}") is not None else d
        skills.append({"id": sid, "unlock": s("level", 1), "cooldown": s("cooldown_sec"), "duration": s("duration_sec"),
                       "durationPer": s("duration_per_level"), "power": s("power"), "powerPer": s("power_per_level"),
                       "tier": s("tier"), "radius": s("radius")})
    skills.sort(key=lambda x: x["unlock"])
    king = hid == "king"
    return {
        "health": g("max_health"), "healthPer": g("health_per_level"), "damage": g("attack_damage"),
        "damagePer": g("damage_per_level"), "interval": g("attack_interval_sec"), "range": g("attack_range"),
        "speed": g("walk_speed"), "maxLevel": k.get("king_max_level") or 1, "xp": k.get("king_xp_per_level"),
        "respawn": k.get("king_respawn_base_sec"), "respawnPer": k.get("king_respawn_per_level_sec"),
        "price": g("price"), "castleLevel": g("castle_level", 1) if not king else None,
        "skills": skills,
    }


def collect_heroes(L, sand_k, inv_k):
    notes = tsv(HERO_NOTES, 2)
    out = []
    for hid, portrait in HEROES:
        s, i = hero_mode(sand_k, hid), hero_mode(inv_k, hid)
        if s is None and i is None:
            continue
        n = notes.get(hid, ["", ""])
        out.append({"id": hid, "name": L.get(f"#hero_{hid}", {"ru": hid, "en": hid}),
                    "pic": copy_img(os.path.join(ICONS, portrait + ".png"), f"h_{hid}.png", 360),
                    "note": {"ru": n[0], "en": n[1] if len(n) > 1 else ""},
                    "sandbox": s, "invasion": i})
    return out


def skill_texts(L, heroes):
    out = {}
    for h in heroes:
        for mode in ("sandbox", "invasion"):
            m = h.get(mode)
            if not m:
                continue
            for sk in m["skills"]:
                sid = sk["id"]
                out[sid] = {"name": L.get(f"#skill_{sid}"), "desc": L.get(f"#skill_{sid}_desc"),
                            "descSandbox": L.get(f"#skill_{sid}_desc_sandbox"),
                            "icon": copy_img(os.path.join(GLYPHS, f"Skill_{sid}.png"), f"s_{sid}.png", 96)}
    return out


def main():
    import shutil
    shutil.rmtree(IMG, ignore_errors=True)   # pictures of removed buildings go too
    os.makedirs(IMG, exist_ok=True)
    L = loc()
    inv = tables("invasion.csv", "building")
    sand = tables("sandbox.csv", "building")
    inv_b = {r["building"]: r for r in inv.get("building", [])}
    inv_u = {r["unit"]: r for r in inv.get("unit", [])}
    sand_b = {r["building"]: r for r in sand.get("building", [])}
    data = {
        "buildings": collect_buildings(L, tsv(ref.NOTES, 2), inv_b, sand_b),
        "units": collect_units(L, tsv(ref.UNIT_NOTES, 1), inv_u),
    }
    data["heroes"] = collect_heroes(L, keys(sand.get("key", [])), keys(inv.get("key", [])))
    data["skills"] = skill_texts(L, data["heroes"])
    data["cats"] = {c: L.get(f"#build_tab_{c.lower()}", {"ru": ru, "en": c}) for c, ru in ref.CATEGORIES}
    path = os.path.join(OUT, "data.js")
    with io.open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("// GENERATED by Tools/docs/guide.py -- do not edit by hand\nwindow.GUIDE = ")
        json.dump(data, f, ensure_ascii=False, separators=(",", ":"))
        f.write(";\n")
    print(f"guide: {len(data['buildings'])} buildings, {len(data['units'])} units, {len(data['heroes'])} heroes -> {path}")


if __name__ == "__main__":
    main()
