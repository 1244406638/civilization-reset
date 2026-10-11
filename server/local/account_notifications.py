"""Materialized private inbox. Never calls settlement or reward APIs."""
import json,uuid

class AccountNotifications:
 def __init__(self,db):
  self.db=db
  db.executescript('CREATE TABLE IF NOT EXISTS account_notices(id TEXT UNIQUE,account TEXT,world TEXT,event TEXT,type TEXT,title TEXT,body TEXT,read INTEGER DEFAULT 0,UNIQUE(account,world,event));CREATE TABLE IF NOT EXISTS feedback_resolutions(feedback_id TEXT PRIMARY KEY,body TEXT);')
  db.commit()
 def put(self,account,world,event,kind,title,body):
  self.db.execute('INSERT OR IGNORE INTO account_notices(id,account,world,event,type,title,body) VALUES(?,?,?,?,?,?,?)',(str(uuid.uuid4()),account,world,event,kind,title,body))
 def resolve_feedback(self,feedback_id,text):
  if not isinstance(text,str) or not 1<=len(text.strip())<=500:raise ValueError('INVALID_ARGUMENT')
  with self.db:
   if not self.db.execute('SELECT 1 FROM feedback WHERE feedback_id=?',(feedback_id,)).fetchone():raise ValueError('FEEDBACK_NOT_FOUND')
   old=self.db.execute('SELECT body FROM feedback_resolutions WHERE feedback_id=?',(feedback_id,)).fetchone()
   if old and old[0]!=text:raise ValueError('RESOLUTION_CONFLICT')
   self.db.execute('INSERT OR IGNORE INTO feedback_resolutions VALUES(?,?)',(feedback_id,text))
 def sync(self,account,c):
  player,world=c['player'],c['world']
  with self.db:
   query='SELECT match_id,body FROM development_outbox WHERE player_id=?' if world=='development-main' else 'SELECT match,body FROM fw_outbox WHERE player=?'
   for match,body in self.db.execute(query,(player,)).fetchall():
    r=json.loads(body)['result'];delta=r['collection_coin_delta']
    self.put(account,world,'result:'+match,'result_committed','对局奖励已入账',('测试收藏币' if world=='development-main' else '收藏币')+' +'+str(delta)+'；综合分 '+str(r['score'])+'。查看通知不会再次发奖。')
   if world!='development-main':
    for era, in self.db.execute("SELECT era FROM fw_era_opened WHERE world=? AND era!='E000'",(world,)).fetchall():self.put(account,world,'era:'+era,'world_opened','全服新展区开放','文明阶段 '+era+' 已开放，请查看文明长卷。')
   for key,state in self.db.execute("SELECT id,status FROM wishes WHERE account=? AND status IN ('approved','released')",(account,)).fetchall():self.put(account,'','wish:'+key+':'+state,'wish_adopted','愿望已加入版本' if state=='released' else '愿望已采纳','愿望编号：'+key+'。原文不会自动公开。')
   for key,body in self.db.execute('SELECT f.feedback_id,r.body FROM feedback f JOIN feedback_resolutions r ON f.feedback_id=r.feedback_id WHERE f.account_id=?',(account,)).fetchall():self.put(account,'','feedback:'+key,'feedback_resolved','反馈处理结果',body)
 def page(self,account,c,cursor=None):
  self.sync(account,c);where="account=? AND (world='' OR world=?)"
  unread=self.db.execute('SELECT count(*) FROM account_notices WHERE '+where+' AND read=0',(account,c['world'])).fetchone()[0]
  rows=self.db.execute('SELECT rowid,id,type,title,body,read FROM account_notices WHERE '+where+' AND (? IS NULL OR rowid<?) ORDER BY rowid DESC LIMIT 21',(account,c['world'],cursor,cursor)).fetchall()
  return dict(available=True,scope='account',items=[dict(notification_id=i,type=t,title=title,body=body,read=bool(read)) for _,i,t,title,body,read in rows[:20]],unread_count=unread,next_cursor=str(rows[19][0]) if len(rows)>20 else None)
 def read(self,account,key):
  with self.db:
   found=self.db.execute('SELECT 1 FROM account_notices WHERE account=? AND id=?',(account,key)).fetchone()
   if not found:return None
   self.db.execute('UPDATE account_notices SET read=1 WHERE account=? AND id=?',(account,key))
  return dict(notification_id=key,read=True)
