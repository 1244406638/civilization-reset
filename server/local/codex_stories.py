"""Read-only reward projection; acknowledgements never issue economic rewards."""
from codex_catalog_generated import CATALOG


class CodexStories:
    def __init__(self, db, published=()):
        self.db = db
        # Explicit operator publication keys: C006:fd22-draft-1, etc.
        if not isinstance(published, (list, tuple)) or any(not isinstance(v, str) for v in published):
            raise ValueError('Invalid codex publication configuration')
        known = {e['entry_id']+':'+e['content_version'] for e in CATALOG['entries']}
        if set(published)-known: raise ValueError('Unknown published content version')
        self.published = set(published)
        db.execute('CREATE TABLE IF NOT EXISTS codex_read(world TEXT, player TEXT, entry TEXT, version TEXT, PRIMARY KEY(world,player,entry,version))')
        db.execute('CREATE TABLE IF NOT EXISTS story_read(world TEXT, player TEXT, trigger_id TEXT, version TEXT, PRIMARY KEY(world,player,trigger_id,version))')
        db.commit()

    def owned(self, c):
        sql = 'SELECT codex_id FROM development_codex WHERE player_id=?' if c['world']=='development-main' else 'SELECT entry FROM fw_codex WHERE player=?'
        return {r[0] for r in self.db.execute(sql, (c['player'],))}

    def entry(self, key):
        e = next((e for e in CATALOG['entries'] if e['entry_id']==key), None)
        if e is None: raise ValueError('CODEX_NOT_FOUND')
        return e

    def available(self, c, e):
        return c['world']=='development-main' or e['entry_id']+':'+e['content_version'] in self.published

    def read(self, c, e):
        return bool(self.db.execute('SELECT 1 FROM codex_read WHERE world=? AND player=? AND entry=? AND version=?', (c['world'], c['player'], e['entry_id'], e['content_version'])).fetchone())

    def page(self, c, category=None, cursor=0, limit=20):
        if type(cursor)!=int or cursor<0 or type(limit)!=int or not 1<=limit<=100: raise ValueError('INVALID_ARGUMENT')
        entries=[e for e in CATALOG['entries'] if category is None or e['category']==category]
        if cursor>len(entries): raise ValueError('INVALID_ARGUMENT')
        owned=self.owned(c)
        items=[{**{k:e[k] for k in ('entry_id','title','category','era_id')}, 'unlocked':e['entry_id'] in owned, 'story_available':self.available(c,e), 'read':self.read(c,e)} for e in entries[cursor:cursor+limit]]
        return dict(scope='development' if c['world']=='development-main' else 'formal', catalog_version=CATALOG['catalog_version'], items=items, next_cursor=str(cursor+limit) if cursor+limit<len(entries) else None)

    def detail(self, c, key):
        e=self.entry(key);available=self.available(c,e)
        return {**e, 'story_available':available, 'sources_available':bool(e['sources']), 'cards':e['cards'] if available else [], 'media':[], 'unlocked':key in self.owned(c), 'read':self.read(c,e), 'catalog_version':CATALOG['catalog_version'], 'trigger_id':'codex-'+key, 'trigger_version':e['content_version'], 'trigger_read':bool(self.db.execute('SELECT 1 FROM story_read WHERE world=? AND player=? AND trigger_id=? AND version=?',(c['world'],c['player'],'codex-'+key,e['content_version'])).fetchone())}

    def spirits(self, c):
        e=self.entry('C006')
        era=c['world']!='development-main' and bool(self.db.execute('SELECT 1 FROM fw_era_opened WHERE world=? AND era=?',(c['world'],'E005')).fetchone())
        owned=c['world']!='development-main' and 'C006' in self.owned(c)
        read=self.read(c,e) and self.available(c,e)
        return {'items':[{'spirit_id':'H001','name':'关羽','unlocked':bool(era and owned and read),'era_open':bool(era),'codex_owned':bool(owned),'category_acknowledged':bool(read),'combat_effects':[]}]}

    def ack(self, c, key, data):
        e=self.entry(key)
        if not isinstance(data,dict) or set(data)!={'content_version'} or not isinstance(data['content_version'],str) or not 1<=len(data['content_version'])<=128: raise ValueError('INVALID_ARGUMENT')
        if not self.available(c,e): raise ValueError('CONTENT_NOT_PUBLISHED')
        if data['content_version']!=e['content_version']: raise ValueError('CONTENT_VERSION_CHANGED')
        if key not in self.owned(c): raise ValueError('CODEX_LOCKED')
        with self.db:
            self.db.execute('INSERT OR IGNORE INTO codex_read VALUES(?,?,?,?)',(c['world'],c['player'],key,e['content_version']))
        return {'entry_id':key,'content_version':e['content_version'],'acknowledged':True,'spirits':self.spirits(c)['items']}

    def ack_trigger(self, c, key, data):
        # Only configured codex replay prompts exist; no invented match triggers.
        if not key.startswith('codex-'): raise ValueError('STORY_TRIGGER_NOT_FOUND')
        e=self.entry(key[6:])
        if not isinstance(data,dict) or set(data)!={'trigger_version'} or data['trigger_version']!=e['content_version']: raise ValueError('INVALID_ARGUMENT')
        if not self.available(c,e): raise ValueError('CONTENT_NOT_PUBLISHED')
        if e['entry_id'] not in self.owned(c): raise ValueError('CODEX_LOCKED')
        with self.db:self.db.execute('INSERT OR IGNORE INTO story_read VALUES(?,?,?,?)',(c['world'],c['player'],key,e['content_version']))
        return {'trigger_id':key,'trigger_version':e['content_version'],'acknowledged':True}
