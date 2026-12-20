# Generator Assets/Resources/items_db.json z ByMykel CSGO-API (crates.json)
# Użycie: curl -sLo crates.json https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/crates.json
#         curl -sLo collections.json https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/collections.json
#         python Tools/gen_items_db.py crates.json Assets/Resources/items_db.json collections.json
#
# Kategorie pojemników (WeaponCase.category):
#   case       — skrzynki z bronią (otwarcie wymaga klucza), noże/rękawice = "Gold"
#   collection — kolekcje map i operacji (Gods and Monsters, Dust 2...) jako pojemnik bez klucza;
#                skiny bez StatTraka (noStatTrak), mogą trafić do kontraktów
#   pin      — kapsułki przypinek
#   souvenir — pakiety pamiątkowe (skiny "Souvenir", bez StatTrak, rzadkości od Consumer do Covert)
#   capsule  — kapsułki z naklejkami, autografami i naszywkami
# Naklejki / przypinki / naszywki mają rzadkości High Grade..Extraordinary — w grze mapowane na te same progi
# (i kolory) co Mil-Spec..Covert, z flagą noWear (bez stanu i floatu). Nazwy = market_hash_name bez stanu,
# żeby ceny z rynku Steam pasowały 1:1 ("Sticker | X", "Patch | X", "Souvenir AK-47 | X").
# Ścieżki obrazków z CDN Steama są zapisywane bez wspólnego prefiksu (IMG_PREFIX) — DatabaseManager go dokleja.
import json, sys, hashlib, re

crates = json.load(open(sys.argv[1], encoding='utf-8'))
out_path = sys.argv[2]
collections = json.load(open(sys.argv[3], encoding='utf-8')) if len(sys.argv) > 3 else []

IMG_PREFIX = 'https://community.akamai.steamstatic.com/economy/image/'
TYPES = {'Case': 'case', 'Pins': 'pin', 'Souvenir': 'souvenir', 'Souvenir Highlight': 'souvenir',
         'Sticker Capsule': 'capsule', 'Autograph Capsule': 'capsule', 'Patch Capsule': 'capsule'}
CATEGORY_ORDER = ['case', 'collection', 'pin', 'souvenir', 'capsule']  # kolejność w pliku = kolejność pobierania ikon
START_FREE = {'case': 4, 'collection': 3, 'pin': 1, 'souvenir': 4, 'capsule': 6}  # darmowe (ranga 0) w każdej kategorii

WEAPON_RARITY = {'rarity_common_weapon': 'Consumer', 'rarity_uncommon_weapon': 'Industrial',
                 'rarity_rare_weapon': 'Mil-Spec', 'rarity_mythical_weapon': 'Restricted',
                 'rarity_legendary_weapon': 'Classified', 'rarity_ancient_weapon': 'Covert'}
ITEM_RARITY = {'rarity_rare': 'Mil-Spec', 'rarity_mythical': 'Restricted',
               'rarity_legendary': 'Classified', 'rarity_ancient': 'Covert'}
TIERS = ['Consumer', 'Industrial', 'Mil-Spec', 'Restricted', 'Classified', 'Covert', 'Gold']

# Ikona pojemnika. Unity nie wczytuje SVG (część nowych kolekcji ma tylko ikonę .svg w repo ByMykel):
# najpierw próbujemy wersji PNG z tego samego repo ("<nazwa>_png.png"), a gdy jej nie ma — ikona najrzadszego skina.
_png_exists = {}

def png_variant_exists(url):
    if url not in _png_exists:
        import urllib.request
        try:
            req = urllib.request.Request(url, method='HEAD', headers={'User-Agent': 'cc2-db-gen'})
            _png_exists[url] = urllib.request.urlopen(req, timeout=20).status == 200
        except Exception:
            _png_exists[url] = False
    return _png_exists[url]

def container_image(image, skins):
    if not image or not image.lower().endswith('.svg'):
        return img(image)
    png = image[:-4] + '_png.png'
    if png_variant_exists(png):
        print(f"  ikona SVG -> PNG: {png.rsplit('/', 1)[-1]}")
        return img(png)
    best = max(skins, key=lambda s: (TIERS.index(s['rarity']), s['basePrice'])) if skins else None
    print(f"  ikona SVG bez PNG -> skin: {best['name'] if best else '(brak)'}")
    return best['imageUrl'] if best else ''

# Ceny zastępcze (do czasu pobrania cen z rynku Steam) — przedziały wg rzadkości
CASE_RANGES = {'Mil-Spec': (0.05, 0.40), 'Restricted': (0.40, 2.50), 'Classified': (2.50, 12.0),
               'Covert': (12.0, 90.0), 'Gold': (100.0, 800.0)}
SOUVENIR_RANGES = {'Consumer': (0.03, 0.50), 'Industrial': (0.05, 1.50), 'Mil-Spec': (0.30, 5.0),
                   'Restricted': (1.0, 20.0), 'Classified': (5.0, 80.0), 'Covert': (20.0, 500.0)}
STICKER_RANGES = {'Mil-Spec': (0.03, 0.50), 'Restricted': (0.10, 3.0), 'Classified': (0.50, 15.0), 'Covert': (2.0, 80.0)}
PIN_RANGES = {'Mil-Spec': (3.0, 8.0), 'Restricted': (5.0, 15.0), 'Classified': (10.0, 40.0), 'Covert': (20.0, 120.0)}

# Szanse skrzynek z bronią (CaseOpener.BaseRareChances) — reszta pojemników: każda wyższa rzadkość 5x rzadsza
CASE_ROLL = {'Mil-Spec': 0.7992, 'Restricted': 0.1598, 'Classified': 0.032, 'Covert': 0.0064, 'Gold': 0.0026}
WEAR_AVG = 0.07 * 2.2 + 0.08 * 1.4 + 0.23 * 1.0 + 0.07 * 0.8 + 0.55 * 0.65  # jak w fetch_prices.py
WEAR_ST = 0.91 * 1.15  # skrzynki: średni mnożnik zużycia x StatTrak (historyczna wartość — nie zmieniamy balansu skrzynek)
KEY = 2.49; RTP = 0.70; RANKS = 18
# Kolekcje: minimalna cena pakietu rośnie z rangą ($1 na starcie, ok. $5 na końcu) — ceny skinów są skalowane
# w górę, a nie sama cena pakietu, więc zwrot dalej wynosi RTP. Musi zgadzać się z CaseOpener.CollectionMinCost.
COLLECTION_MIN_BASE = 1.00; COLLECTION_MIN_PER_RANK = 0.25


def h(s):
    return int(hashlib.md5(s.encode()).hexdigest()[:8], 16) / 0xffffffff


def price(name, r, m, ranges):
    lo, hi = ranges[r]
    return round(lo * (hi / lo) ** h(name) * m, 2)


def slug(s):
    return 'case_' + re.sub(r'[^a-z0-9]+', '_', s.lower()).strip('_')


def img(url):
    return url[len(IMG_PREFIX):] if url and url.startswith(IMG_PREFIX) else (url or '')


def def_index(c):
    m = re.match(r'\d+', str(c.get('def_index') or '0'))
    return int(m.group()) if m else 0


def tier_odds(tiers_present):
    """Szanse rzadkości dla pojemnika bez noży: najniższa obecna rzadkość 1, każda kolejna 5x rzadsza."""
    present = [t for t in TIERS if t in tiers_present]
    w = {t: 5.0 ** -i for i, t in enumerate(present)}
    s = sum(w.values())
    return {t: v / s for t, v in w.items()}


def item_name(category, s):
    if category == 'souvenir':
        return 'Souvenir ' + s['name']
    if s['id'].startswith('sticker-'):
        return 'Sticker | ' + s['name']
    if s['id'].startswith('patch-'):
        return 'Patch | ' + s['name']
    return s['name']


# Kolekcje map / operacji: tylko skiny broni, poza kolekcjami skrzynek; min. 3 skiny
case_skins = {s['name'] for c in crates if c.get('type') == 'Case' for s in c['contains']}
map_collections = []
for col in collections:
    items = col.get('contains') or []
    if len(items) < 3 or not all(s['id'].startswith('skin-') for s in items): continue
    if col['name'] == 'Limited Edition Item': continue  # zbiór pojedynczych przedmiotów, nie kolekcja
    if any(s['name'] in case_skins for s in items): continue
    map_collections.append(dict(name=col['name'], image=col.get('image') or '', contains=items, contains_rare=[],
                                def_index=(col.get('release_date') or '0000-00-00').replace('-', '')))

out = {'cases': []}
used_ids = set()
for category in CATEGORY_ORDER:
    group = map_collections if category == 'collection' else [c for c in crates if TYPES.get(c.get('type')) == category]
    if category == 'case':
        group.sort(key=lambda c: (c.get('first_sale_date') or '0000'), reverse=True)  # najnowsze najpierw (jak dotąd)
    else:
        group.sort(key=def_index, reverse=True)  # def_index rośnie z czasem (daty bywają puste)
    group = [c for c in group if c.get('contains')]
    n = len(group); start = START_FREE[category]

    for i, c in enumerate(group):
        t = i / max(1, n - 1)
        req = 0 if i < start else min(RANKS - 1, 1 + (i - start) * (RANKS - 1) // max(1, n - start))
        skins = []; seen = set()

        if category == 'case':
            m = 1 + 4 * t  # skiny w starszych skrzynkach są cenniejsze
            for s in c['contains']:
                r = WEAPON_RARITY.get(s['rarity']['id'])
                if r not in CASE_RANGES or s['name'] in seen: continue
                seen.add(s['name'])
                skins.append(dict(id=s['id'], name=s['name'], rarity=r, basePrice=price(s['name'], r, m, CASE_RANGES), imageUrl=img(s['image'])))
            for s in c['contains_rare']:
                if s['name'] in seen: continue
                seen.add(s['name'])
                skins.append(dict(id=s['id'], name=s['name'], rarity='Gold', basePrice=price(s['name'], 'Gold', m, CASE_RANGES), imageUrl=img(s['image'])))
            ev = 0
            for r, p in CASE_ROLL.items():
                g = [s['basePrice'] for s in skins if s['rarity'] == r]
                assert g, (c['name'], r)
                ev += p * sum(g) / len(g)
            ev *= WEAR_ST
            cost = round(max(0.10, ev / RTP - KEY), 2)
        else:
            # Kolekcje map: starsze = rzadsze i cenniejsze skiny (jak przy skrzynkach), x1 .. x5
            m = 1 + 4 * t if category == 'collection' else 1.0
            for s in c['contains'] + c['contains_rare']:
                name = item_name(category, s)
                if name in seen: continue
                if category in ('souvenir', 'collection'):
                    r = WEAPON_RARITY.get(s['rarity']['id']); ranges = SOUVENIR_RANGES
                else:
                    r = ITEM_RARITY.get(s['rarity']['id'])
                    ranges = PIN_RANGES if category == 'pin' else STICKER_RANGES
                if r is None: continue
                seen.add(name)
                entry = dict(id=s['id'], name=name, rarity=r, basePrice=price(name, r, m, ranges), imageUrl=img(s['image']))
                if category == 'souvenir': entry['souvenir'] = True
                elif category == 'collection': entry['noStatTrak'] = True
                else: entry['noWear'] = True
                skins.append(entry)
            if not skins: continue
            odds = tier_odds({s['rarity'] for s in skins})
            ev = 0
            for r, p in odds.items():
                g = [s['basePrice'] for s in skins if s['rarity'] == r]
                ev += p * sum(g) / len(g)
            if category in ('souvenir', 'collection'): ev *= WEAR_AVG
            floor = COLLECTION_MIN_BASE + COLLECTION_MIN_PER_RANK * req
            if category == 'collection' and ev / RTP < floor:
                f = floor / (ev / RTP)  # podnosimy ceny skinów, a nie samą cenę pakietu — zwrot bez zmian
                for sk in skins: sk['basePrice'] = round(sk['basePrice'] * f, 2)
                ev *= f
            cost = round(max(0.10, ev / RTP), 2)

        cid = slug(c['name'])
        while cid in used_ids: cid += '_2'
        used_ids.add(cid)
        entry = dict(id=cid, name=c['name'], unlockCost=cost, requiredRank=req, imageUrl=container_image(c['image'], skins), skins=skins)
        if category != 'case': entry['category'] = category
        out['cases'].append(entry)
        if category == 'case' or i % 25 == 0:
            print(f"{category:8} {i:3} r{req:2} ${cost:7.2f} EV ${ev:7.2f} {len(skins):3} {c['name']}")

    print(f"== {category}: {n} pojemników")

json.dump(out, open(out_path, 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
total = sum(len(c['skins']) for c in out['cases'])
uniq = len({s['name'] for c in out['cases'] for s in c['skins']})
print(f"Zapisano {len(out['cases'])} pojemników, {total} pozycji ({uniq} unikalnych nazw) -> {out_path}")
