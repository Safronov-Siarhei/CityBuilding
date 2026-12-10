#!/usr/bin/env python3
"""Diff the published CityBuilding balance sheet against the repo CSVs.

Run this after every sheet edit. Asking the user whether the paste landed is not
verification -- a row can go in with one cell silently empty (Cyrillic typed into the
Sheets canvas does that) or shifted a column (a block built from the repo header rather
than the sheet's), and both look fine on screen.

    python .claude/skills/balance-sheet/scripts/verify_sheet.py
    python .claude/skills/balance-sheet/scripts/verify_sheet.py recipes localization

Compares numerically where it can: '', '0', '1' and '1,0' all read differently as strings
while meaning the same number, so a plain text diff drowns in false positives and the real
difference hides among them.

Exit code 0 when the only differences are the known permanent ones, 1 otherwise.
"""

import csv
import io
import os
import sys
import time
import urllib.request

# The Windows console is not UTF-8 by default, and every label in this sheet is Russian --
# without this the differences print as mojibake and are unreadable exactly when they matter.
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

REPO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "..")
BALANCE = os.path.normpath(os.path.join(REPO, "Assets", "_Project", "Balance"))

PUBLISHED = (
    "https://docs.google.com/spreadsheets/d/e/2PACX-1vSZ1UnjqdmTaPue3aALGzUU9r0Uh"
    "XNGt-B8qes16Z8FpnxVy3vLdukeqWnAZsbRCG3ayHa8i21wuiCh/pub"
    "?gid={gid}&single=true&output=csv&cb={cb}"
)

# The column whose value identifies a row, per tab. economy and localization are key/value
# tabs; buildings, units and recipes are keyed on an id (recipes needs two columns, since
# the Smelter owns four rows).
TABS = {
    "units": {"key": ["id"]},
    "economy": {"key": ["key"]},
    "buildings": {"key": ["id"]},
    "recipes": {"key": ["building", "recipe_id"]},
    "localization": {"key": ["key"]},
    # tables with their own headers (building / unit / key): compared by first cell, cell by cell
    "invasion": {"stacked": True},
    "sandbox": {"stacked": True},
    # the sandbox offer shop (2026-11-11): «Наборы» (bundle) and «Наборы: уровни» (level) tables
    "bundles": {"stacked": True},
    # the bot's raid waves at war (2026-11-04): a row per unit type in a wave
    "botwaves": {"key": ["wave", "unit"]},
    "m2waves": {"key": ["part", "wave"]},
    # the sandbox orc raids + tribute (2026-11-22): a row per wave
    "orcwaves": {"key": ["wave"]},
    # the sandbox's island portals (2026-12-09): their waves and their guards, a row each
    "portalwaves": {"key": ["wave"]},
    "portalguards": {"key": ["guard"]},
    # the piggy bank's tasks (2026-11-16): a row per task
    "piggytasks": {"key": ["id"]},
    # the Diplomacy Hall's lists (2026-11-17): help requests, the bot's gifts, trade offers
    "diplomacy": {"key": ["kind", "id"]},
    "storage": {"key": ["building", "resources"]},
    # the main menu's news (2026-11-17): a row per item
    "news": {"key": ["number"]},
    # every number of the tutorial (2026-11-05): key/value like economy
    "tutorial": {"key": ["key"]},
    # the daily mini-game «Оборона башнями» (2026-12-10): key/value like economy
    "minigametd": {"key": ["key"]},
}

# Differences that are correct and permanent. Reported as a note, not as a failure.
IGNORED_COLUMNS = {
    "id_check",   # a sheet-side formula check; the CSV has no such column
    "comment",    # recipes: the repo CSV carries one, the published tab does not
}
IGNORED_CELLS = {
    # (tab, column): the repo writes 0 where the sheet leaves the cell empty
    ("buildings", "cost_ironbar"),
}


def fetch(gid):
    url = PUBLISHED.format(gid=gid, cb=int(time.time()))
    return urllib.request.urlopen(url, timeout=60).read().decode("utf-8-sig")


def sheet_tabs():
    """Balance/sheet_tabs.csv: each repo CSV with the gids of the sheet tabs it is made of (2026-11-11)."""
    out = {}
    with io.open(os.path.join(BALANCE, "sheet_tabs.csv"), encoding="utf-8") as handle:
        for row in list(csv.reader(handle))[1:]:
            if row:
                out.setdefault(row[0], []).append(row[1])
    return out


def fetch_target(name):
    """The rows of a repo CSV as the sheet has them: its tabs one after another, as BalanceImporter.MergeTabs does."""
    merged = []
    for gid in sheet_tabs()[name]:
        table = rows(fetch(gid))
        # a building/unit table keeps its header (the sandbox's buildings are several tabs since 2026-11-12)
        if merged and table and table[0][0] == merged[0][0] and table[0][0] not in ("building", "unit"):
            table = table[1:]
        merged.extend(table)
    return merged


def rows(text):
    return list(csv.reader(io.StringIO(text)))


def read_repo(name):
    path = os.path.join(BALANCE, name + ".csv")
    with io.open(path, encoding="utf-8-sig", newline="") as handle:
        return list(csv.reader(handle))


def same(a, b):
    """True when two cells mean the same thing.

    Numbers first: the sheet writes decimals with a comma, the repo may write a dot, and
    an empty cell and a zero are the same quantity to the importer. Falls back to an exact
    string comparison, which is what matters for labels -- including their leading spaces,
    since those are load-bearing in suffix strings like ' x{0}'.
    """
    a = "" if a is None else a
    b = "" if b is None else b
    if a == b:
        return True
    try:
        fa = float((a or "0").replace(",", ".").strip())
        fb = float((b or "0").replace(",", ".").strip())
        return abs(fa - fb) < 1e-9
    except ValueError:
        return False


def is_note_row(row):
    """The footnotes under the data, by the same rule the game uses.

    Mirrors BalanceImporter.IsNoteRow: an id never contains a space and a note always does.
    The comma inside a Russian sentence makes Google split the note across two cells, so
    "everything after the first cell is empty" alone would let it through as a row whose id
    is a paragraph -- which is how these first showed up here as three missing recipes.
    """
    if row and row[0] and " " in row[0].strip():
        return True
    return not any(cell.strip() for cell in row[1:])


def index(table, header, key_columns):
    out = {}
    for row in table:
        if not row or is_note_row(row):
            continue
        record = dict(zip(header, row))
        key = tuple(record.get(c, "") for c in key_columns)
        if not any(key):
            continue
        out[key] = record
    return out


def compare_stacked(name, spec):
    """The invasion tab: every row by its first cell (an id, a key or a table's header), its cells in order."""
    sheet, repo = fetch_target(name), read_repo(name)
    if not sheet or not repo:
        print("%-13s COULD NOT READ" % name)
        return 1

    def by_first(table):
        out = {}
        for row in table:
            if not row or not row[0].strip() or is_note_row(row):
                continue
            out[row[0].strip()] = row
        return out

    s_rows, r_rows = by_first(sheet), by_first(repo)
    problems = []
    for k in sorted(set(s_rows) | set(r_rows)):
        if k not in s_rows:
            problems.append("  MISSING IN SHEET: %s" % k)
            continue
        if k not in r_rows:
            problems.append("  MISSING IN REPO:  %s" % k)
            continue
        a, b = s_rows[k], r_rows[k]
        for i in range(max(len(a), len(b))):
            x, y = (a[i] if i < len(a) else ""), (b[i] if i < len(b) else "")
            if not same(x, y):
                problems.append("  DIFF %s [col %d]: sheet=%r repo=%r" % (k, i + 1, x, y))
    print("%-13s %d rows compared, %d differences" % (name, len(set(s_rows) | set(r_rows)), len(problems)))
    for line in problems:
        print(line)
    return len(problems)


def compare(name, spec):
    if spec.get("stacked"):
        return compare_stacked(name, spec)
    sheet = fetch_target(name)
    repo = read_repo(name)
    if not sheet or not repo:
        print("%-13s COULD NOT READ" % name)
        return 1

    sheet_head, repo_head = sheet[0], repo[0]
    key = spec["key"]
    if any(c not in sheet_head for c in key):
        print("%-13s the sheet has no %s column -- was the tab reordered?" % (name, key))
        return 1

    sheet_rows = index(sheet[1:], sheet_head, key)
    repo_rows = index(repo[1:], repo_head, key)

    shared = [c for c in sheet_head
              if c in repo_head and c not in IGNORED_COLUMNS
              and (name, c) not in IGNORED_CELLS]

    problems = []
    for k in sorted(set(sheet_rows) | set(repo_rows)):
        label = "/".join(x for x in k if x)
        if k not in sheet_rows:
            problems.append("  MISSING IN SHEET: %s  <- the next Pull would drop it" % label)
            continue
        if k not in repo_rows:
            problems.append("  MISSING IN REPO:  %s  <- the next Pull would add it" % label)
            continue
        for column in shared:
            a, b = sheet_rows[k].get(column, ""), repo_rows[k].get(column, "")
            if not same(a, b):
                problems.append("  DIFF %s [%s]: sheet=%r repo=%r" % (label, column, a, b))

    skipped = [c for c in sheet_head if c in IGNORED_COLUMNS or (name, c) in IGNORED_CELLS]
    note = (" (ignored: %s)" % ", ".join(skipped)) if skipped else ""
    print("%-13s %d rows, %d columns compared, %d differences%s"
          % (name, len(set(sheet_rows) | set(repo_rows)), len(shared), len(problems), note))
    for line in problems:
        print(line)
    return len(problems)


def main():
    wanted = sys.argv[1:] or list(TABS)
    unknown = [t for t in wanted if t not in TABS]
    if unknown:
        print("unknown tab(s): %s; known: %s" % (", ".join(unknown), ", ".join(TABS)))
        return 2

    total = 0
    for name in wanted:
        total += compare(name, TABS[name])

    print()
    print("no differences -- the sheet and the repo agree" if total == 0
          else "%d difference(s): fix them before committing, or the next Pull decides for you" % total)
    return 0 if total == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
