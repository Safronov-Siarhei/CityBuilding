"""Merge translated batches into Assets/_Project/Balance/localization.csv (2026-12-13).

A batch is a TSV: key, de, fr, es, pt, it, pl, tr (one line per key; an empty cell = reads English).
Every cell is checked against the English text before it goes in:
  - the same {N} placeholders,
  - the same number of \\n line breaks,
  - no leading + - = @ (the sheet would read a formula).
Usage: python Tools/loc/merge_translations.py <batch.tsv> [...]   (prints problems, writes only clean cells)
       python Tools/loc/merge_translations.py --check              (checks every cell already in the CSV)
"""
import csv
import re
import sys

CSV = 'Assets/_Project/Balance/localization.csv'
LANGS = ['de', 'fr', 'es', 'pt', 'it', 'pl', 'tr']
PH = re.compile(r'\{\d+[^}]*\}')
TAG = re.compile(r'</?[a-z]+[^>]*>')


def problems(en, text):
    out = []
    if sorted(PH.findall(en)) != sorted(PH.findall(text)):
        out.append(f'placeholders {PH.findall(en)} vs {PH.findall(text)}')
    if en.count('\\n') != text.count('\\n'):
        out.append(f'line breaks {en.count(chr(92) + "n")} vs {text.count(chr(92) + "n")}')
    if sorted(TAG.findall(en)) != sorted(TAG.findall(text)):
        out.append('rich-text tags differ')
    if text[:1] in '+-=@' and en[:1] != text[:1]:
        out.append('starts with + - = @')
    return out


def load():
    with open(CSV, encoding='utf-8', newline='') as f:
        rows = list(csv.reader(f))
    header = rows[0]
    for lang in LANGS:
        if lang not in header:
            header.append(lang)
    for r in rows[1:]:
        while len(r) < len(header):
            r.append('')
    return rows, header


def save(rows):
    with open(CSV, 'w', encoding='utf-8', newline='') as f:
        csv.writer(f, lineterminator='\n').writerows(rows)


def main(args):
    rows, header = load()
    ki, ei = header.index('key'), header.index('en')
    by_key = {r[ki]: r for r in rows[1:] if r[ki]}
    bad = 0
    if args == ['--check']:
        for r in rows[1:]:
            for lang in LANGS:
                t = r[header.index(lang)]
                if t:
                    for p in problems(r[ei], t):
                        bad += 1
                        print(f'{r[ki]} [{lang}]: {p}')
        missing = sum(1 for r in rows[1:] if r[ki] and r[ei] and not r[header.index('de')])
        print(f'problems: {bad}; rows without de: {missing}')
        return
    done = 0
    for path in args:
        with open(path, encoding='utf-8') as f:
            for n, line in enumerate(f, 1):
                line = line.rstrip('\n')
                if not line.strip():
                    continue
                cells = line.split('\t')
                key = cells[0]
                if key not in by_key:
                    print(f'{path}:{n}: unknown key {key}')
                    bad += 1
                    continue
                if len(cells) != 1 + len(LANGS):
                    print(f'{path}:{n}: {key} has {len(cells) - 1} languages')
                    bad += 1
                    continue
                row = by_key[key]
                for lang, text in zip(LANGS, cells[1:]):
                    text = text.strip()
                    issues = problems(row[ei], text) if text else []
                    if issues:
                        bad += 1
                        print(f'{key} [{lang}]: ' + '; '.join(issues))
                        continue
                    row[header.index(lang)] = text
                done += 1
    save(rows)
    print(f'merged rows: {done}; problems: {bad}')


if __name__ == '__main__':
    main(sys.argv[1:])
