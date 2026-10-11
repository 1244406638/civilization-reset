"""Policy-driven requests only. Never deletes a profile or wallet."""
import json,os,re,time,uuid
from pathlib import Path

def policy():
 path=os.environ.get('CR_ACCOUNT_DELETION_POLICY')
 if not path:return None
 try:
  with Path(path).open('rb') as f:raw=f.read(65537)
  if len(raw)>65536:raise ValueError()
  p=json.loads(raw)
  if not isinstance(p,dict) or set(p)!={'version','privacy_body','deletion_scope','retention_notice','cooldown_seconds','withdrawal_seconds'}:raise ValueError()
  if not isinstance(p['version'],str) or not re.fullmatch('[A-Za-z0-9_.-]{1,128}',p['version']):raise ValueError()
  if any(not isinstance(p[k],str) or not 1<=len(p[k].strip())<=12000 for k in ('privacy_body','deletion_scope','retention_notice')):raise ValueError()
  if any(type(p[k]) is not int or not 0<=p[k]<=2147483647 for k in ('cooldown_seconds','withdrawal_seconds')):raise ValueError()
  p['privacy_text']=p['privacy_body']+'\n\n账号删除申请\n删除范围：'+p['deletion_scope']+'\n必要保留：'+p['retention_notice']+'\n冷静期：'+str(p['cooldown_seconds'])+'秒。\n'+('提交后'+str(p['withdrawal_seconds'])+'秒内可以撤回。' if p['withdrawal_seconds'] else '本政策不允许撤回申请。')
  return p
 except (OSError,ValueError,TypeError,KeyError):raise ValueError('DELETION_POLICY_UNAVAILABLE') from None

class AccountDeletion:
 def __init__(self,db):
  self.db=db
  db.executescript('CREATE TABLE IF NOT EXISTS deletion_policies(version TEXT PRIMARY KEY,body TEXT);CREATE TABLE IF NOT EXISTS deletion_requests(account TEXT PRIMARY KEY,id TEXT,status TEXT,created REAL,policy TEXT);CREATE TABLE IF NOT EXISTS deletion_audit(account TEXT,id TEXT,status TEXT,at REAL);')
  db.commit()
 def current(self):
  p=policy()
  if p:
   encoded=json.dumps(p,sort_keys=True,ensure_ascii=False)
   old=self.db.execute('SELECT body FROM deletion_policies WHERE version=?',(p['version'],)).fetchone()
   if old and old[0]!=encoded:raise ValueError('DELETION_POLICY_UNAVAILABLE')
  return p
 def get(self,account,now):
  row=self.db.execute('SELECT id,status,created,policy FROM deletion_requests WHERE account=?',(account,)).fetchone()
  try:p=self.current()
  except ValueError:p=None
  result=None;can=False
  if row:
   saved=json.loads(row[3]);can=row[1]=='requested' and saved['withdrawal_seconds']>0 and now<row[2]+saved['withdrawal_seconds']
   result={'request_id':row[0],'status':row[1],'created_at':row[2],'eligible_at':row[2]+saved['cooldown_seconds'],'withdraw_until':row[2]+saved['withdrawal_seconds'],'policy':saved}
  return {'available':p is not None,'policy':p,'request':result,'can_withdraw':can}
 def submit(self,account,data,now):
  if not isinstance(data,dict) or set(data)!={'policy_version','confirmed'} or data['confirmed'] is not True or not isinstance(data['policy_version'],str):raise ValueError('INVALID_ARGUMENT')
  with self.db:
   self.db.execute('BEGIN IMMEDIATE')
   p=self.current()
   if not p:raise ValueError('DELETION_POLICY_UNAVAILABLE')
   if p['version']!=data['policy_version']:raise ValueError('POLICY_CHANGED')
   old=self.db.execute('SELECT status FROM deletion_requests WHERE account=?',(account,)).fetchone()
   if not old or old[0]=='cancelled':
    encoded=json.dumps(p,sort_keys=True,ensure_ascii=False);key=uuid.uuid4().hex
    self.db.execute('INSERT OR IGNORE INTO deletion_policies VALUES(?,?)',(p['version'],encoded))
    self.db.execute('INSERT OR REPLACE INTO deletion_requests VALUES(?,?,?,?,?)',(account,key,'requested',now,encoded))
    self.db.execute('INSERT INTO deletion_audit VALUES(?,?,?,?)',(account,key,'requested',now))
  return self.get(account,now)
 def cancel(self,account,now):
  with self.db:
   self.db.execute('BEGIN IMMEDIATE');v=self.get(account,now);r=v['request']
   if not r:raise ValueError('DELETION_REQUEST_NOT_FOUND')
   if r['status']=='cancelled':return v
   if not v['can_withdraw']:raise ValueError('WITHDRAWAL_NOT_ALLOWED')
   self.db.execute("UPDATE deletion_requests SET status='cancelled' WHERE account=?",(account,));self.db.execute('INSERT INTO deletion_audit VALUES(?,?,?,?)',(account,r['request_id'],'cancelled',now))
  return self.get(account,now)
