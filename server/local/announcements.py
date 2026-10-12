"""FD24 plain-text announcements, independently configured from reward notifications."""
import hashlib
import json
import os
import re
from datetime import datetime, timezone
from pathlib import Path

FIELDS={'announcement_id','title','body','priority','starts_at','ends_at','min_client_build','version'}
def stamp(value):
    if not isinstance(value,str):raise ValueError('Invalid time')
    parsed=datetime.fromisoformat(value.replace('Z','+00:00'))
    if parsed.tzinfo is None or parsed.utcoffset().total_seconds()!=0:raise ValueError('UTC required')
    return parsed.timestamp()

def catalog():
    path=os.environ.get('CR_ANNOUNCEMENTS_CONFIG')
    if not path:return False,[]
    with Path(path).open('rb') as source:raw=source.read(262145)
    if len(raw)>262144:raise ValueError('Catalog too large')
    items=json.loads(raw.decode('utf-8'))
    validate_items(items)
    return True,items

def validate_items(items):
    if not isinstance(items,list) or len(items)>200:raise ValueError('Invalid list')
    ids=set()
    for item in items:
        if not isinstance(item,dict) or set(item)!=FIELDS:raise ValueError('Invalid fields')
        key=item['announcement_id']
        if not isinstance(key,str) or not re.fullmatch(r'[A-Za-z0-9_-]{1,64}',key) or key in ids:raise ValueError('Invalid ID')
        ids.add(key)
        for name,limit in [('title',80),('body',8000)]:
            value=item[name]
            if not isinstance(value,str) or not value.strip() or len(value)>limit or any(ord(c)<32 and c not in '\n\r\t' for c in value):raise ValueError('Invalid text')
        for name,low,high in [('priority',0,100),('min_client_build',1,2147483647),('version',1,2147483647)]:
            if type(item[name]) is not int or not low<=item[name]<=high:raise ValueError('Invalid integer')
        if stamp(item['starts_at'])>=stamp(item['ends_at']):raise ValueError('Invalid interval')

class Announcements:
    def __init__(self,db):
        self.db=db
        with db:db.execute('CREATE TABLE IF NOT EXISTS announcement_reads(account_id TEXT NOT NULL, announcement_id TEXT NOT NULL, version INTEGER NOT NULL, PRIMARY KEY(account_id,announcement_id,version))')

    def active(self,build,now):
        configured,items=catalog()
        items=[i for i in items if i['min_client_build']<=build and stamp(i['starts_at'])<=now<stamp(i['ends_at'])]
        items.sort(key=lambda i:(-i['priority'],-stamp(i['starts_at']),i['announcement_id']))
        return configured,items

    def page(self,account,build,now,cursor=None):
        configured,items=self.active(build,now)
        digest=hashlib.sha256(json.dumps([build,items],sort_keys=True).encode()).hexdigest()[:24]
        offset=0
        if cursor:
            match=re.fullmatch(r'([a-f0-9]{24}):([0-9]{1,3})',cursor)
            if not match:raise ValueError('Invalid cursor')
            offset=int(match[2])
            if match[1]!=digest or offset<=0 or offset>=len(items) or offset%20:raise LookupError('Cursor expired')
        read={(r[0],r[1]) for r in self.db.execute('SELECT announcement_id,version FROM announcement_reads WHERE account_id=?',(account,))}
        return {'configured':configured,'items':[{**i,'read':(i['announcement_id'],i['version']) in read} for i in items[offset:offset+20]],'unread_count':sum((i['announcement_id'],i['version']) not in read for i in items),'next_cursor':f'{digest}:{offset+20}' if offset+20<len(items) else None}

    def mark_read(self,account,identity,version,build,now):
        _,items=self.active(build,now)
        item=next((i for i in items if i['announcement_id']==identity),None)
        if item is None:return None
        if item['version']!=version:raise LookupError('Announcement changed')
        with self.db:self.db.execute('INSERT OR IGNORE INTO announcement_reads VALUES(?,?,?)',(account,identity,version))
        return {'announcement_id':identity,'version':version,'read':True}
