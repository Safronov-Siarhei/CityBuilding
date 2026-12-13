"""Merge translations into the per-language columns of the smaller text tables
(boosters name_/desc_, bundles name_, diplomacy text_, piggytasks name_, news title_/text_).

Input TSV, one line per cell group:
    file<TAB>row_id<TAB>occurrence<TAB>prefix<TAB>de<TAB>fr<TAB>es<TAB>pt<TAB>it<TAB>pl<TAB>tr
`occurrence` counts rows with the same first cell (diplomacy has several `help` rows), from 0.
Missing <prefix><lang> columns are appended to the first table's header (the importer reads
every <prefix><lang> column, BalanceImporter.LangCells). Each cell is checked against the
English one: same {N} placeholders, same literal \\n count, same rich-text tags.

    python Tools/loc/merge_table_translations.py <file.tsv>
"""
import csv
import io
import re
import sys
from collections import defaultdict

BAL = 'Assets/_Project/Balance/'
LANGS = ['de', 'fr', 'es', 'pt', 'it', 'pl', 'tr']
PH = re.compile(r'\{\d+\}')
TAG = re.compile(r'</?[a-z]+[^>]*>')


def check(en, text):
    out = []
    if sorted(PH.findall(en)) != sorted(PH.findall(text)):
        out.append('placeholders')
    if en.count('\\n') != text.count('\\n'):
        out.append('line breaks')
    if sorted(TAG.findall(en)) != sorted(TAG.findall(text)):
        out.append('tags')
    return out


def main(path):
    jobs = defaultdict(list)
    with open(path, encoding='utf-8') as f:
        for line in f:
            line = line.rstrip('\n')
            if not line.strip():
                continue
            parts = line.split('\t')
            jobs[parts[0]].append(parts)
    bad = 0
    for name, items in jobs.items():
        p = BAL + name
        with open(p, encoding='utf-8', newline='') as f:
            rows = list(csv.reader(f))
        header = rows[0]
        # the first table ends at the next header-looking row ("key,...")
        end = next((i for i in range(1, len(rows)) if rows[i] and rows[i][0] == 'key'), len(rows))
        for it in items:
            prefix = it[3]
            for lang in LANGS:
                col = prefix + lang
                if col not in header:
                    header.append(col)
        seen = defaultdict(int)
        index = {}
        for i in range(1, end):
            r = rows[i]
            if not r:
                continue
            index[(r[0], seen[r[0]])] = i
            seen[r[0]] += 1
        for it in items:
            rid, occ, prefix, cells = it[1], int(it[2]), it[3], it[4:]
            i = index.get((rid, occ))
            if i is None:
                print(f'{name}: no row {rid}#{occ}')
                bad += 1
                continue
            r = rows[i]
            while len(r) < len(header):
                r.append('')
            en = r[header.index(prefix + 'en')]
            for lang, text in zip(LANGS, cells):
                pr = check(en, text)
                if pr:
                    print(f'{name} {rid}#{occ} {prefix}{lang}: {pr}')
                    bad += 1
                    continue
                r[header.index(prefix + lang)] = text
        out = io.StringIO()
        csv.writer(out, lineterminator='\n').writerows(rows)
        with open(p, 'w', encoding='utf-8', newline='') as f:
            f.write(out.getvalue())
        print(f'{name}: {len(items)} rows')
    print(f'problems: {bad}')


if __name__ == '__main__':
    main(sys.argv[1])
