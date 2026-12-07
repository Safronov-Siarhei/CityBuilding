"""Put the regional prices (Design/store/regional_prices.tsv -> Tools/store/play_plan.json) into the Play one-time
products through the Google Play Developer API (2026-12-07; the Console's bulk dialog needs ~840 clicks).

    python Tools/store/regional_prices.py                    # grid + plan
    python Tools/store/play_api_prices.py show piggy_2       # what Play has now (region, currency, price)
    python Tools/store/play_api_prices.py set piggy_2        # write one product
    python Tools/store/play_api_prices.py set all

Key: a service-account JSON OUTSIDE the repo, path in the env var PLAY_API_KEY (default D:/Keys/citycraft-play-api.json).
The account play-pricing@citycraft-game.iam.gserviceaccount.com has CityCraft access in Play Console (view +
«Управление страницей приложения»).

The API takes the plan's TARGET (the price the player sees, VAT included, like Steam's); the plan's «price» (before
VAT) is only for the Console's bulk dialog. Countries whose Play currency differs from the plan's currency (Europe
outside the euro, the USD region groups) get Play's own conversion (pricing:convertRegionPrices).
"""
import json
import os
import sys

import google.auth.transport.requests
from google.oauth2 import service_account

R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))) + '/'
PKG = 'com.depigogames.citycraft'
API = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications/' + PKG
KEY = os.environ.get('PLAY_API_KEY', 'D:/Keys/citycraft-play-api.json')

ISO = {'Австралия': 'AU', 'Австрия': 'AT', 'Азербайджан': 'AZ', 'Албания': 'AL', 'Алжир': 'DZ', 'Аргентина': 'AR',
       'Армения': 'AM', 'Бангладеш': 'BD', 'Бахрейн': 'BH', 'Беларусь': 'BY', 'Белиз': 'BZ', 'Бельгия': 'BE',
       'Болгария': 'BG', 'Боливия': 'BO', 'Босния и Герцеговина': 'BA', 'Бразилия': 'BR', 'Ватикан': 'VA',
       'Великобритания': 'GB', 'Венгрия': 'HU', 'Венесуэла': 'VE', 'Вьетнам': 'VN', 'Гватемала': 'GT',
       'Германия': 'DE', 'Гибралтар': 'GI', 'Гондурас': 'HN', 'Гонконг': 'HK', 'Греция': 'GR', 'Грузия': 'GE',
       'Дания': 'DK', 'Египет': 'EG', 'Израиль': 'IL', 'Индия': 'IN', 'Индонезия': 'ID', 'Иордания': 'JO',
       'Ирак': 'IQ', 'Ирландия': 'IE', 'Исландия': 'IS', 'Испания': 'ES', 'Италия': 'IT', 'Йемен': 'YE',
       'Казахстан': 'KZ', 'Канада': 'CA', 'Катар': 'QA', 'Кипр': 'CY', 'Киргизия': 'KG', 'Колумбия': 'CO',
       'Коста-Рика': 'CR', 'Латвия': 'LV', 'Ливан': 'LB', 'Ливия': 'LY', 'Литва': 'LT', 'Лихтенштейн': 'LI',
       'Люксембург': 'LU', 'Малайзия': 'MY', 'Мальта': 'MT', 'Марокко': 'MA', 'Мексика': 'MX', 'Молдова': 'MD',
       'Монако': 'MC', 'Непал': 'NP', 'Нидерланды': 'NL', 'Никарагуа': 'NI', 'Новая Зеландия': 'NZ',
       'Норвегия': 'NO', 'ОАЭ': 'AE', 'Оман': 'OM', 'Пакистан': 'PK', 'Панама': 'PA', 'Парагвай': 'PY', 'Перу': 'PE',
       'Польша': 'PL', 'Португалия': 'PT', 'Республика Корея': 'KR', 'Румыния': 'RO', 'Сальвадор': 'SV',
       'Сан-Марино': 'SM', 'Саудовская Аравия': 'SA', 'Северная Македония': 'MK', 'Сербия': 'RS', 'Сингапур': 'SG',
       'Словакия': 'SK', 'Словения': 'SI', 'Суринам': 'SR', 'Таджикистан': 'TJ', 'Таиланд': 'TH', 'Тайвань': 'TW',
       'Тунис': 'TN', 'Туркменистан': 'TM', 'Турция': 'TR', 'Узбекистан': 'UZ', 'Украина': 'UA',
       'Филиппины': 'PH', 'Финляндия': 'FI', 'Франция': 'FR', 'Хорватия': 'HR', 'Чехия': 'CZ', 'Чили': 'CL',
       'Швейцария': 'CH', 'Швеция': 'SE', 'Шри-Ланка': 'LK', 'Эквадор': 'EC', 'Эстония': 'EE',
       'Южно-Африканская Республика': 'ZA', 'Япония': 'JP'}


def session():
    creds = service_account.Credentials.from_service_account_file(
        KEY, scopes=['https://www.googleapis.com/auth/androidpublisher'])
    return google.auth.transport.requests.AuthorizedSession(creds)


def money(cur, v):
    units = int(v)
    return {'currencyCode': cur, 'units': str(units), 'nanos': int(round((v - units) * 1e9))}


def val(m):
    return int(m.get('units', 0)) + m.get('nanos', 0) / 1e9


def get(s, pid):
    r = s.get(API + '/oneTimeProducts/' + pid)
    r.raise_for_status()
    return r.json()


def convert(s, cur, v, cache):
    k = (cur, v)
    if k not in cache:
        r = s.post(API + '/pricing:convertRegionPrices', json={'price': money(cur, v)})
        r.raise_for_status()
        cache[k] = r.json()['convertedRegionPrices']
    return cache[k]


def show(s, pid):
    p = get(s, pid)
    for po in p['purchaseOptions']:
        for c in po['regionalPricingAndAvailabilityConfigs']:
            print(po['purchaseOptionId'], c['regionCode'], c['price']['currencyCode'], round(val(c['price']), 2))
    print('regionsVersion:', p.get('regionsVersion'))


def set_product(s, pid, plan, cache, dry=False):
    p = get(s, pid)
    po = next(o for o in p['purchaseOptions'] if o['purchaseOptionId'] == 'buy')
    by_region = {c['regionCode']: c for c in po['regionalPricingAndAvailabilityConfigs']}
    changed = []
    for e in plan[pid]:
        for name in e['countries']:
            reg = ISO[name]
            c = by_region.get(reg)
            if not c:
                print('  no region in Play:', name, reg)
                continue
            have = c['price']['currencyCode']
            # the API stores the price the player sees (VAT included: GB read 1.59 here and in the Console's table),
            # unlike the Console's bulk dialog, which takes the price before VAT -- so the API gets the target
            if have == e['cur']:
                new = money(have, e['target'])
            else:
                conv = convert(s, e['cur'], e['target'], cache)[reg]['price']
                new = conv
            if new != c['price']:
                changed.append((reg, have, round(val(c['price']), 2), round(val(new), 2)))
                c['price'] = new
    print(pid, len(changed), 'regions changed')
    if dry or not changed:
        return changed
    r = s.patch(API + '/onetimeproducts/' + pid,
                params={'updateMask': 'purchaseOptions', 'regionsVersion.version': p.get('regionsVersion', {}).get('version', '2022/02')},
                json=p)
    if not r.ok:
        print(r.status_code, r.text[:2000])
        r.raise_for_status()
    return changed


def main():
    s = session()
    cmd, pid = sys.argv[1], sys.argv[2]
    if cmd == 'show':
        show(s, pid)
        return
    plan = json.load(open(R + 'Tools/store/play_plan.json', encoding='utf-8'))
    cache = {}
    for p in (plan if pid == 'all' else [pid]):
        ch = set_product(s, p, plan, cache, dry=(cmd == 'dry'))
        for x in ch[:6]:
            print('  ', *x)


if __name__ == '__main__':
    main()
