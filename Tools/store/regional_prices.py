"""Regional prices for the Play one-time products (2026-12-07, the user: «взять образец конвертации цен по регионам из
стима»). Steam's «multi-variable conversion» (local purchasing power + comparable goods + exchange rate) gives a local
price for each whole-dollar tier $0.99..$9.99; our USD prices sit between tiers, so the local price is interpolated
linearly between the two neighbouring tiers (below $0.99: scaled), then rounded to the currency's usual price ending.

    python Tools/store/regional_prices.py  ->  Design/store/regional_prices.tsv

Input: Tools/store/steam_snapshot.tsv -- NOT in the repo (the Steamworks page is marked Valve-confidential; the repo is
public). Re-take it from https://partner.steamgames.com/pricing/explorer, column «Multi-variable conversion», tiers
$0.99..$9.99, one row per currency (plain numbers) plus USD_CIS/USD_LATAM/USD_MENA/USD_SASIA.
Countries: Play's list (Design/store/play_countries.tsv). Which country takes which Steam price is GROUPS below;
a country in no group keeps Play's own conversion of the US price (Steam too charges full USD there).
"""
import math
import os

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
TIERS = [k - 0.01 for k in range(1, 11)]
PRICES = [0.89, 0.99, 1.69, 1.99, 2.79, 2.99, 4.19, 4.99, 5.49, 6.49, 7.99, 9.99]   # every price in play_products.tsv

# rounding: (step, offset): value -> nearest step*n + offset
ROUND = {'JPY': (10, 0), 'KRW': (100, 0), 'IDR': (1000, 0), 'VND': (1000, 0), 'INR': (10, -1), 'UAH': (1, 0),
         'TWD': (1, 0), 'PHP': (1, 0), 'THB': (1, 0), 'HKD': (1, 0), 'NOK': (1, 0), 'CLP': (100, -1),
         'COP': (50, -1), 'CRC': (50, 0), 'KZT': (10, 0)}
DEFAULT_ROUND = (0.10, -0.01)                                             # x.x9

EURO_EUROPE = ['Австрия', 'Бельгия', 'Болгария', 'Ватикан', 'Германия', 'Греция', 'Ирландия', 'Исландия', 'Испания',
               'Италия', 'Кипр', 'Латвия', 'Литва', 'Люксембург', 'Мальта', 'Монако', 'Нидерланды', 'Португалия',
               'Сан-Марино', 'Словакия', 'Словения', 'Финляндия', 'Франция', 'Хорватия', 'Эстония',
               # Europe outside the euro: Steam charges euros there; Play converts the euro price to the local money
               'Венгрия', 'Дания', 'Румыния', 'Сербия', 'Чехия', 'Швеция', 'Албания', 'Босния и Герцеговина',
               'Северная Македония']
GROUPS = [  # (Steam row, currency typed into Play, countries)
    ('GBP', 'GBP', ['Великобритания', 'Гибралтар']),
    ('EUR', 'EUR', EURO_EUROPE),
    ('CHF', 'CHF', ['Швейцария', 'Лихтенштейн']),
    ('PLN', 'PLN', ['Польша']), ('BRL', 'BRL', ['Бразилия']), ('JPY', 'JPY', ['Япония']), ('NOK', 'NOK', ['Норвегия']),
    ('IDR', 'IDR', ['Индонезия']), ('MYR', 'MYR', ['Малайзия']), ('PHP', 'PHP', ['Филиппины']),
    ('SGD', 'SGD', ['Сингапур']), ('THB', 'THB', ['Таиланд']), ('VND', 'VND', ['Вьетнам']),
    ('KRW', 'KRW', ['Республика Корея']), ('UAH', 'UAH', ['Украина']), ('MXN', 'MXN', ['Мексика']),
    ('CAD', 'CAD', ['Канада']), ('AUD', 'AUD', ['Австралия']), ('NZD', 'NZD', ['Новая Зеландия']),
    ('INR', 'INR', ['Индия']), ('CLP', 'CLP', ['Чили']), ('PEN', 'PEN', ['Перу']), ('COP', 'COP', ['Колумбия']),
    ('ZAR', 'ZAR', ['Южно-Африканская Республика']), ('HKD', 'HKD', ['Гонконг']), ('TWD', 'TWD', ['Тайвань']),
    ('SAR', 'SAR', ['Саудовская Аравия']), ('AED', 'AED', ['ОАЭ']), ('ILS', 'ILS', ['Израиль']),
    ('KZT', 'KZT', ['Казахстан']), ('QAR', 'QAR', ['Катар']), ('CRC', 'CRC', ['Коста-Рика']),
    ('USD_CIS', 'USD', ['Армения', 'Азербайджан', 'Беларусь', 'Грузия', 'Киргизия', 'Молдова', 'Таджикистан',
                        'Туркменистан', 'Узбекистан']),
    ('USD_LATAM', 'USD', ['Белиз', 'Сальвадор', 'Гватемала', 'Гондурас', 'Никарагуа', 'Панама', 'Аргентина', 'Боливия',
                          'Эквадор', 'Парагвай', 'Суринам', 'Венесуэла']),
    ('USD_MENA', 'USD', ['Бахрейн', 'Египет', 'Ирак', 'Иордания', 'Ливан', 'Оман', 'Турция', 'Йемен', 'Алжир', 'Ливия',
                         'Марокко', 'Тунис']),
    ('USD_SASIA', 'USD', ['Бангладеш', 'Непал', 'Пакистан', 'Шри-Ланка']),
]
# left on Play's conversion: Russia (decided later, the user 2026-12-07), Kuwait and Uruguay (USD in Play, Steam's
# local price there is ~ the US price), and every country Steam charges full USD.


def num(s):
    return float(''.join(c for c in s if c.isdigit() or c in '.,').replace(',', '.'))


def local(row, usd):
    if usd <= TIERS[0]:
        return row[0] * usd / TIERS[0]
    for i in range(len(TIERS) - 1):
        if usd <= TIERS[i + 1]:
            f = (usd - TIERS[i]) / (TIERS[i + 1] - TIERS[i])
            return row[i] + f * (row[i + 1] - row[i])
    return row[-1] * usd / TIERS[-1]


def rounded(cur, v):
    step, off = ROUND.get(cur, DEFAULT_ROUND)
    n = max(1, round((v - off) / step))
    return round(n * step + off, 2), step


def main():
    steam = {}
    for line in open(R + 'Tools/store/steam_snapshot.tsv', encoding='utf-8'):
        p = line.rstrip('\n').split('\t')
        if len(p) == 11:
            steam[p[0]] = [num(x) for x in p[1:]]
    countries = {l.split('\t')[0] for l in open(R + 'Design/store/play_countries.tsv', encoding='utf-8').read().splitlines()[1:]}
    out = ['group\tcurrency\t' + '\t'.join('%.2f' % p for p in PRICES) + '\tcountries']
    for key, cur, names in GROUPS:
        missing = [n for n in names if n not in countries]
        assert not missing, (key, missing)
        vals, last = [], 0
        for p in PRICES:
            v, step = rounded(cur, local(steam[key], p))
            if v <= last:                     # keep the order of our prices (a sale stays cheaper)
                v = round(last + step, 2)
            vals.append(v)
            last = v
        fmt = (lambda v: '%d' % v) if cur in ROUND and ROUND[cur][0] >= 1 else (lambda v: '%.2f' % v)
        out.append('\t'.join([key, cur] + [fmt(v) for v in vals] + [', '.join(names)]))
    open(R + 'Design/store/regional_prices.tsv', 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
    play_plan(out)


WHOLE = {'JPY', 'KRW', 'IDR', 'VND', 'CLP', 'COP'}    # Play takes these without decimals


def net_price(cur, target, tax):
    """What to type into Play so that the price the player sees (Play adds the tax on top) is the target."""
    if tax == 0:
        return target
    unit = 1 if cur in WHOLE else 0.01
    n = round(target / (1 + tax / 100) / unit) * unit
    for d in (0, 1, -1, 2, -2):
        c = round(n + d * unit, 2)
        if round(c * (1 + tax / 100) / unit) * unit == round(target / unit) * unit:
            return c
    return round(n, 2)


def play_plan(rows):
    """Tools/store/play_plan.json: per product, the bulk edits to make in Play (currency, price typed, countries) --
    one per group and tax rate. Read by the browser script that fills Play Console."""
    import json
    tax = {}
    for l in open(R + 'Design/store/play_countries.tsv', encoding='utf-8').read().splitlines()[1:]:
        c, _, t = l.split('\t')
        tax[c] = float(t)
    products = [l.split('\t')[:2] for l in open(R + 'Design/store/play_products.tsv', encoding='utf-8').read().splitlines()[1:] if l.strip()]
    plan = {}
    for pid, usd in products:
        col = PRICES.index(float(usd))
        edits = []
        for row in rows[1:]:
            p = row.split('\t')
            key, cur, target, names = p[0], p[1], float(p[2 + col]), p[-1].split(', ')
            by_tax = {}
            for n in names:
                by_tax.setdefault(tax[n], []).append(n)
            for t, ns in sorted(by_tax.items()):
                edits.append({'group': key, 'cur': cur, 'price': net_price(cur, target, t), 'target': target, 'tax': t,
                              'countries': ns})
        plan[pid] = edits
    json.dump(plan, open(R + 'Tools/store/play_plan.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
    print(len(plan), 'products,', sum(len(v) for v in plan.values()), 'bulk edits')


if __name__ == '__main__':
    main()
