"""Pobiera ceny z oficjalnego rynku Steam (Community Market, priceoverview) dla przedmiotów i pojemników z items_db.json
i zapisuje kompaktowy zrzut prices.json, który gra pobiera raz dziennie.

Uruchamiany 4 razy na dobę przez GitHub Actions (.github/workflows/update-prices.yml), wynik ląduje na gałęzi `prices`.
Można też ręcznie:
    python Tools/fetch_prices.py --db Assets/Resources/items_db.json --prev prev.json --out prices.json

Steam ogranicza priceoverview do ok. 20 zapytań na minutę, więc:
  - jedno zapytanie co --delay sekund (domyślnie 3.2 s), przy HTTP 429 coraz dłuższe odczekanie (do 10 min),
    aż do końca budżetu czasu;
  - aktualizacja "krocząca": najpierw pozycje najdawniej odświeżone, do wyczerpania --budget-min minut.
    Ceny, których nie zdążono odświeżyć, zostają z poprzedniego zrzutu (--prev).

Cena skina to cena odniesienia "Field-Tested" — dokładnie to, czego gra używa jako WeaponSkin.basePrice
(gra sama mnoży ją przez mnożnik stanu i StatTrak). Jeśli skin nie istnieje w FT, bierzemy inny stan
i przeliczamy go na FT tymi samymi mnożnikami, których używa CaseOpener.
"""
import argparse
import json
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime, timezone

PRICE_URL = "https://steamcommunity.com/market/priceoverview/?appid=730&currency=1&market_hash_name="
WEAR_ORDER = ["Field-Tested", "Minimal Wear", "Factory New", "Well-Worn", "Battle-Scarred"]
# Muszą zgadzać się z CaseOpener.GetWearPriceMultiplier
WEAR_MULT = {"Factory New": 2.2, "Minimal Wear": 1.4, "Field-Tested": 1.0, "Well-Worn": 0.8, "Battle-Scarred": 0.65}
KEY_PRICE = 2.49
ODDS = {"Mil-Spec": 0.7992, "Restricted": 0.1598, "Classified": 0.032, "Covert": 0.0064, "Gold": 0.0026}
AVG_WEAR = 0.07 * 2.2 + 0.08 * 1.4 + 0.23 * 1.0 + 0.07 * 0.8 + 0.55 * 0.65  # średni mnożnik stanu przy losowym floacie
AVG_ST = 0.9 + 0.1 * 2.5


class RateLimited(Exception):
    pass


def parse_money(text):
    if not text:
        return None
    cleaned = "".join(ch for ch in text if ch.isdigit() or ch == ".")
    try:
        return float(cleaned) if cleaned else None
    except ValueError:
        return None


def price_overview(hash_name):
    """Zwraca cenę w USD (mediana, a jeśli jej brak — najniższa oferta) albo None, gdy przedmiotu nie ma na rynku."""
    req = urllib.request.Request(PRICE_URL + urllib.parse.quote(hash_name), headers={"User-Agent": "Mozilla/5.0"})
    try:
        with urllib.request.urlopen(req, timeout=20) as resp:
            data = json.loads(resp.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        if e.code == 429:
            raise RateLimited()
        return None  # 500 itp. = brak takiego przedmiotu
    except (urllib.error.URLError, TimeoutError, json.JSONDecodeError):
        return None
    if not data.get("success"):
        return None
    return parse_money(data.get("median_price")) or parse_money(data.get("lowest_price"))


def candidates(name, flat):
    """Kolejne market_hash_name do sprawdzenia + mnożnik przeliczenia na cenę odniesienia (FT)."""
    # pojemnik, naklejka / naszywka / przypinka (noWear) albo nóż "vanilla" — bez stanu
    if flat or (name.startswith("★") and "|" not in name):
        return [(name, 1.0)]
    return [(f"{name} ({wear})", WEAR_MULT[wear]) for wear in WEAR_ORDER]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", required=True)
    ap.add_argument("--prev", default=None)
    ap.add_argument("--out", required=True)
    ap.add_argument("--delay", type=float, default=3.2)
    ap.add_argument("--budget-min", type=float, default=300)
    ap.add_argument("--limit", type=int, default=0, help="test: odśwież tylko N pozycji")
    args = ap.parse_args()

    with open(args.db, encoding="utf-8") as f:
        db = json.load(f)

    targets = {}  # nazwa -> czy przedmiot bez stanu (pojemnik, naklejka, naszywka, przypinka)
    for case in db["cases"]:
        targets[case["name"]] = True
        for skin in case["skins"]:
            targets.setdefault(skin["name"], bool(skin.get("noWear")))

    prev = {}
    if args.prev:
        try:
            with open(args.prev, encoding="utf-8") as f:
                for item in json.load(f).get("items", []):
                    prev[item["n"]] = item
        except (OSError, json.JSONDecodeError):
            pass

    # Najpierw nigdy niepobrane, potem najdawniej odświeżone
    order = sorted(targets, key=lambda n: prev.get(n, {}).get("t", 0))
    if args.limit:
        order = order[: args.limit]

    deadline = time.time() + args.budget_min * 60
    result = dict(prev)
    refreshed = missing = 0
    strikes = 0

    for i, name in enumerate(order):
        if time.time() > deadline:
            print(f"Koniec budżetu czasu po {i} pozycjach.")
            break
        price = None
        for hash_name, mult in candidates(name, targets[name]):
            while True:
                try:
                    found = price_overview(hash_name)
                    strikes = 0
                    break
                except RateLimited:
                    # Nie poddajemy się — czekamy coraz dłużej, aż skończy się budżet czasu
                    strikes += 1
                    wait = min(120 * strikes, 600)
                    if time.time() + wait > deadline:
                        found = None
                        break
                    print(f"429 — czekam {wait}s", flush=True)
                    time.sleep(wait)
            time.sleep(args.delay)
            if time.time() > deadline:
                break
            if found:
                price = round(found / mult, 2)
                break

        if price is not None:
            result[name] = {"n": name, "p": max(price, 0.03), "t": int(time.time())}
            refreshed += 1
        else:
            missing += 1
        if (i + 1) % 50 == 0:
            print(f"{i + 1}/{len(order)} (odświeżone {refreshed}, brak na rynku {missing})", flush=True)

    items = sorted((v for k, v in result.items() if k in targets), key=lambda v: v["n"])
    snapshot = {
        "updatedUtc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "currency": "USD",
        "items": items,
    }
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(snapshot, f, ensure_ascii=False, separators=(",", ":"))
    print(f"Zapisano {len(items)} cen ({refreshed} odświeżonych teraz, {missing} bez oferty) -> {args.out}")

    # Podgląd balansu: zwrot z otwarcia (EV / (cena skrzynki w grze + klucz)) przy cenach rynkowych
    prices = {v["n"]: v["p"] for v in items}
    rtps = []
    for case in db["cases"]:
        if case.get("category", "case") != "case":
            continue  # podgląd RTP tylko dla skrzynek z bronią (klucz + skrzynka)
        ev = 0.0
        for rarity, odds in ODDS.items():
            pool = [prices.get(s["name"], s["basePrice"]) for s in case["skins"] if s["rarity"] == rarity]
            if pool:
                ev += odds * sum(pool) / len(pool)
        rtps.append(ev * AVG_WEAR * AVG_ST / (case["unlockCost"] + KEY_PRICE))
    if rtps:
        print(f"Zwrot z otwarcia przy cenach rynkowych: średnio {sum(rtps) / len(rtps):.0%} "
              f"(min {min(rtps):.0%}, max {max(rtps):.0%})")


if __name__ == "__main__":
    sys.exit(main())
