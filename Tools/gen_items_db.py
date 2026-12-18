# Generator Assets/Resources/items_db.json z ByMykel CSGO-API (crates.json)
# Użycie: curl -sLo crates.json https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/crates.json
#         python Tools/gen_items_db.py crates.json Assets/Resources/items_db.json
import json,sys,hashlib,re
crates=json.load(open(sys.argv[1],encoding='utf-8'))
out_path=sys.argv[2]
cases=[c for c in crates if c.get('type')=='Case']
cases.sort(key=lambda c:(c.get('first_sale_date') or '0000'), reverse=True)  # najnowsze najpierw
rmap={'rarity_rare_weapon':'Mil-Spec','rarity_mythical_weapon':'Restricted','rarity_legendary_weapon':'Classified','rarity_ancient_weapon':'Covert'}
ranges={'Mil-Spec':(0.05,0.40),'Restricted':(0.40,2.50),'Classified':(2.50,12.0),'Covert':(12.0,90.0),'Gold':(100.0,800.0)}
roll={'Mil-Spec':0.7992,'Restricted':0.1598,'Classified':0.032,'Covert':0.0064,'Gold':0.0026}
WEAR_ST=0.91*1.15  # średni mnożnik zużycia x StatTrak
KEY=2.49; RTP=0.70; RANKS=18; START_CASES=4
def h(s): return int(hashlib.md5(s.encode()).hexdigest()[:8],16)/0xffffffff
def price(name,r,m):
    lo,hi=ranges[r]; return round(lo*(hi/lo)**h(name)*m,2)
def slug(s): return 'case_'+re.sub(r'[^a-z0-9]+','_',s.lower()).strip('_')
out={'cases':[]}; n=len(cases)
for i,c in enumerate(cases):
    t=i/(n-1)
    m=1+4*t                                  # skiny w starszych skrzynkach są cenniejsze
    req=0 if i<START_CASES else min(RANKS-1, 1+(i-START_CASES)*(RANKS-1)//(n-START_CASES))
    skins=[];seen=set()
    for s in c['contains']:
        r=rmap.get(s['rarity']['id'])
        if r is None or s['name'] in seen: continue
        seen.add(s['name']); skins.append(dict(id=s['id'],name=s['name'],rarity=r,basePrice=price(s['name'],r,m),imageUrl=s['image']))
    for s in c['contains_rare']:
        if s['name'] in seen: continue
        seen.add(s['name']); skins.append(dict(id=s['id'],name=s['name'],rarity='Gold',basePrice=price(s['name'],'Gold',m),imageUrl=s['image']))
    ev=0
    for r,p in roll.items():
        g=[s['basePrice'] for s in skins if s['rarity']==r]
        assert g, (c['name'],r)
        ev+=p*sum(g)/len(g)
    ev*=WEAR_ST
    cost=round(max(0.10, ev/RTP-KEY),2)
    out['cases'].append(dict(id=slug(c['name']),name=c['name'],unlockCost=cost,requiredRank=req,imageUrl=c['image'],skins=skins))
    print(f"{i:2} r{req:2} ${cost:6.2f} EV ${ev:6.2f} RTP {ev/(cost+KEY):.0%} {len(skins):3} {c['name']}")
json.dump(out,open(out_path,'w',encoding='utf-8'),ensure_ascii=False,separators=(',',':'))
