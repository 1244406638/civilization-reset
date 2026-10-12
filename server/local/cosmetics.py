"""Authoritative cosmetic transactions; currency and entitlements commit together."""
import json
import re
import uuid

SLOTS=('head','outfit','back')
DEMO=[dict(offer_id='demo-'+key,offer_version=1,item_id=key,name=name,slot='outfit',price='20',base_avatars=['appearance_female_01','appearance_male_01'],asset_id=key,active=True) for key,name in [('star-atlas','星图旅装'),('bronze-watch','青铜守望'),('frost-rover','霜蓝巡游')]]
def pack(v):return json.dumps(v,ensure_ascii=False,sort_keys=True,separators=(',',':'))
def valid_id(v):return isinstance(v,str) and re.fullmatch(r'[A-Za-z0-9_-]{1,128}',v)

def validate_catalog(catalog):
    if not isinstance(catalog,dict):raise ValueError('INVALID_CATALOG')
    for world,offers in catalog.items():
        if not valid_id(world) or not isinstance(offers,list):raise ValueError('INVALID_CATALOG')
        ids=set();items=set()
        for o in offers:
            if not isinstance(o,dict) or set(o)!=set(DEMO[0]) or not valid_id(o['offer_id']) or not valid_id(o['item_id']) or o['offer_id'] in ids or o['item_id'] in items or type(o['offer_version']) is not int or o['offer_version']<1 or o['slot'] not in SLOTS or type(o['active']) is not bool or not isinstance(o['price'],str) or not re.fullmatch(r'(0|[1-9][0-9]{0,17})',o['price']) or not isinstance(o['name'],str) or not 1<=len(o['name'])<=30 or o['asset_id'] not in ('star-atlas','bronze-watch','frost-rover') or o['slot']!='outfit' or not isinstance(o['base_avatars'],list) or not o['base_avatars'] or any(x not in ('appearance_female_01','appearance_male_01') for x in o['base_avatars']):raise ValueError('INVALID_CATALOG')
            ids.add(o['offer_id']);items.add(o['item_id'])
            if o['item_id']!=o['asset_id']:raise ValueError('INVALID_CATALOG')

def check_offer_version(db,world,offer):
    body=pack({k:v for k,v in offer.items() if k!='active'})
    old=db.execute('SELECT version,body FROM cosmetic_catalog_versions WHERE scope=? AND offer=? ORDER BY version DESC LIMIT 1',(world,offer['offer_id'])).fetchone()
    if old and (old[0]>offer['offer_version'] or old[0]==offer['offer_version'] and old[1]!=body):raise ValueError('CATALOG_VERSION_CONFLICT')
    return body

class Cosmetics:
    def __init__(self,db,catalog=None):
        self.db=db;self.catalog={'development-main':DEMO} if catalog is None else catalog
        validate_catalog(self.catalog)
        db.executescript('''CREATE TABLE IF NOT EXISTS cosmetic_owned(scope TEXT,player TEXT,item TEXT,body TEXT,PRIMARY KEY(scope,player,item));
CREATE TABLE IF NOT EXISTS cosmetic_appearance(scope TEXT,player TEXT,revision INTEGER,slots TEXT,PRIMARY KEY(scope,player));
CREATE TABLE IF NOT EXISTS cosmetic_purchases(scope TEXT,player TEXT,item TEXT,transaction_id TEXT UNIQUE,offer TEXT,version INTEGER,amount TEXT,PRIMARY KEY(scope,player,item));
CREATE TABLE IF NOT EXISTS cosmetic_catalog_versions(scope TEXT,offer TEXT,version INTEGER,body TEXT,PRIMARY KEY(scope,offer,version));''')
        with db:
            db.execute('BEGIN IMMEDIATE')
            for world,offers in self.catalog.items():
                for o in offers:
                    body=check_offer_version(db,world,o)
                    db.execute('INSERT OR IGNORE INTO cosmetic_catalog_versions VALUES(?,?,?,?)',(world,o['offer_id'],o['offer_version'],body))
    def table(self,c):return ('development_wallets','player_id') if c['world']=='development-main' else ('fw_wallets','player')
    def balance(self,c):
        table,key=self.table(c);r=self.db.execute(f'SELECT balance FROM {table} WHERE {key}=?',(c['player'],)).fetchone();v=r[0] if r else '0'
        if not isinstance(v,str) or not re.fullmatch(r'(0|[1-9][0-9]*)',v):raise ValueError('WALLET_UNAVAILABLE')
        return v
    def owned(self,c):return {r[0]:json.loads(r[1]) for r in self.db.execute('SELECT item,body FROM cosmetic_owned WHERE scope=? AND player=?',(c['world'],c['player']))}
    def appearance(self,c):
        row=self.db.execute('SELECT revision,slots FROM cosmetic_appearance WHERE scope=? AND player=?',(c['world'],c['player'])).fetchone()
        return dict(scope='development' if c['world']=='development-main' else 'formal',role_id=c['role'],player_id=c['player'],display_name=c['name'],base_avatar_id=c['avatar'],revision=row[0] if row else c['revision'],slots=json.loads(row[1]) if row else c['slots'],entitlements=sorted(set(c['owned'])|set(self.owned(c))),owned_items=list(self.owned(c).values()))
    def has_saved(self,c):return self.db.execute('SELECT 1 FROM cosmetic_appearance WHERE scope=? AND player=?',(c['world'],c['player'])).fetchone() is not None
    def offers(self,c,cursor=0,limit=20):
        if type(cursor) is not int or cursor<0 or type(limit) is not int or not 1<=limit<=20:raise ValueError('INVALID_ARGUMENT')
        owned=set(c['owned'])|set(self.owned(c));items=sorted((o for o in self.catalog.get(c['world'],[]) if o['active']),key=lambda o:o['offer_id'])
        with self.db:
            self.db.execute('BEGIN')
            return dict(scope='development' if c['world']=='development-main' else 'formal',display_name=c['name'],player_id=c['player'],collection_coin=self.balance(c),items=[dict(o,owned=o['item_id'] in owned) for o in items[cursor:cursor+limit]],next_cursor=cursor+limit if cursor+limit<len(items) else None)
    def purchase(self,c,data):
        if not isinstance(data,dict) or set(data)!={'offer_id','offer_version'} or not valid_id(data['offer_id']) or type(data['offer_version']) is not int:raise ValueError('INVALID_ARGUMENT')
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            o=next((o for o in self.catalog.get(c['world'],[]) if o['offer_id']==data['offer_id'] and o['active']),None)
            if not o or o['offer_version']!=data['offer_version']:raise ValueError('OFFER_CHANGED')
            if o['item_id'] in set(c['owned'])|set(self.owned(c)):raise ValueError('ALREADY_OWNED')
            if c['avatar'] not in o['base_avatars']:raise ValueError('APPEARANCE_INCOMPATIBLE')
            balance=int(self.balance(c));price=int(o['price'])
            if balance<price:raise ValueError('INSUFFICIENT_BALANCE')
            table,key=self.table(c);balance=str(balance-price);tx=uuid.uuid4().hex
            self.db.execute(f'INSERT INTO {table}({key},balance) VALUES(?,?) ON CONFLICT({key}) DO UPDATE SET balance=excluded.balance',(c['player'],balance))
            self.db.execute('INSERT INTO cosmetic_owned VALUES(?,?,?,?)',(c['world'],c['player'],o['item_id'],pack(o)))
            self.db.execute('INSERT INTO cosmetic_purchases VALUES(?,?,?,?,?,?,?)',(c['world'],c['player'],o['item_id'],tx,o['offer_id'],o['offer_version'],o['price']))
            return dict(entitlement=o['item_id'],collection_coin=balance,transaction_id=tx)
    def save(self,c,data):
        if not isinstance(data,dict) or set(data)!={'slots','expected_revision'} or type(data['expected_revision']) is not int or not isinstance(data['slots'],dict) or set(data['slots'])!=set(SLOTS):raise ValueError('INVALID_ARGUMENT')
        with self.db:
            self.db.execute('BEGIN IMMEDIATE');old=self.appearance(c)
            if data['expected_revision']!=old['revision']:raise ValueError('REVISION_CONFLICT')
            owned=self.owned(c)
            for slot,item in data['slots'].items():
                if item is None and slot!='outfit':continue
                if slot=='outfit' and item in c['owned']:continue
                o=owned.get(item) if isinstance(item,str) else None
                if not o or o['slot']!=slot or c['avatar'] not in o['base_avatars']:raise ValueError('APPEARANCE_INCOMPATIBLE')
            revision=old['revision']+(data['slots']!=old['slots'])
            self.db.execute('INSERT INTO cosmetic_appearance VALUES(?,?,?,?) ON CONFLICT(scope,player) DO UPDATE SET revision=excluded.revision,slots=excluded.slots',(c['world'],c['player'],revision,pack(data['slots'])))
            return self.appearance(c)
