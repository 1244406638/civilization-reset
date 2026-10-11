"""Private suggestions only: no reward or runtime director dependency."""
import json,re,uuid
from datetime import datetime,timezone,timedelta
from codex_catalog_generated import CATALOG

class Wishes:
 def __init__(self,db):
  self.db=db
  db.executescript('CREATE TABLE IF NOT EXISTS wishes(account TEXT,operation TEXT,id TEXT UNIQUE,day TEXT,body TEXT,status TEXT,PRIMARY KEY(account,operation));CREATE TABLE IF NOT EXISTS wish_audit(id TEXT,previous TEXT,status TEXT,release TEXT,at REAL);')
  db.commit()
 def submit(self,account,key,data,now):
  if not isinstance(key,str) or not re.fullmatch('[a-f0-9]{32}',key):raise ValueError('INVALID_ARGUMENT')
  if not isinstance(data,dict) or not {'text','category'}<=set(data)<={'text','category','related_entry_id','match_id'}:raise ValueError('INVALID_ARGUMENT')
  text=data['text']
  if not isinstance(text,str) or not 1<=len(text.strip())<=100 or any(ord(c)<32 or 0xD800<=ord(c)<=0xDFFF for c in text) or data['category'] not in ('exhibit','story','item','npc','experience'):raise ValueError('INVALID_ARGUMENT')
  if 'related_entry_id' in data and (not isinstance(data['related_entry_id'],str) or data['related_entry_id'] not in {e['entry_id'] for e in CATALOG['entries']}):raise ValueError('INVALID_ARGUMENT')
  if 'match_id' in data and (not isinstance(data['match_id'],str) or not re.fullmatch('[A-Za-z0-9_-]{1,128}',data['match_id'])):raise ValueError('INVALID_ARGUMENT')
  body=json.dumps({**data,'text':text.strip()},ensure_ascii=False,sort_keys=True,separators=(',',':'))
  day=datetime.fromtimestamp(now,timezone(timedelta(hours=8))).date().isoformat()
  with self.db:
   self.db.execute('BEGIN IMMEDIATE')
   old=self.db.execute('SELECT id,body,status FROM wishes WHERE account=? AND operation=?',(account,key)).fetchone()
   count=self.db.execute('SELECT COUNT(*) FROM wishes WHERE account=? AND day=?',(account,day)).fetchone()[0]
   if old:
    if old[1]!=body:raise ValueError('IDEMPOTENCY_CONFLICT')
    return {'wish_id':old[0],'status':old[2],'remaining_today':max(0,3-count)}
   if count>=3:raise ValueError('WISH_DAILY_LIMIT')
   identity=uuid.uuid4().hex;self.db.execute('INSERT INTO wishes VALUES(?,?,?,?,?,?)',(account,key,identity,day,body,'received'))
  return {'wish_id':identity,'status':'received','remaining_today':2-count}
 def transition(self,identity,status,now,release=None):
  allowed={'received':['aggregated'],'aggregated':['proposed'],'proposed':['approved','rejected'],'approved':['released']}
  with self.db:
   self.db.execute('BEGIN IMMEDIATE');old=self.db.execute('SELECT status FROM wishes WHERE id=?',(identity,)).fetchone()
   if not old or status not in allowed.get(old[0],[]) or status=='released' and (not isinstance(release,str) or not re.fullmatch('[A-Za-z0-9_.-]{1,128}',release)):raise ValueError('INVALID_TRANSITION')
   self.db.execute('UPDATE wishes SET status=? WHERE id=?',(status,identity));self.db.execute('INSERT INTO wish_audit VALUES(?,?,?,?,?)',(identity,old[0],status,release,now))
