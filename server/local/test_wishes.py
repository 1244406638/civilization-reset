import unittest,sqlite3,tempfile,threading
from pathlib import Path
from wishes import Wishes
class Tests(unittest.TestCase):
 def setUp(self):self.db=sqlite3.connect(':memory:');self.w=Wishes(self.db);self.data={'text':'给我金币','category':'experience'}
 def test_quota_idempotency_day_restart_and_unicode(self):
  for i in range(3):self.assertEqual(self.w.submit('a',str(i)*32,self.data,0)['remaining_today'],2-i)
  self.assertEqual(self.w.submit('a','0'*32,self.data,0)['remaining_today'],0)
  with self.assertRaisesRegex(ValueError,'WISH_DAILY_LIMIT'):self.w.submit('a','4'*32,self.data,0)
  with self.assertRaisesRegex(ValueError,'IDEMPOTENCY_CONFLICT'):self.w.submit('a','0'*32,{'text':'不同','category':'story'},0)
  self.assertEqual(Wishes(self.db).submit('a','4'*32,{'text':'😀'*100,'category':'story'},57600)['remaining_today'],2)
  with self.assertRaisesRegex(ValueError,'INVALID_ARGUMENT'):self.w.submit('b','4'*32,{'text':'😀'*101,'category':'story'},0)
  self.assertEqual(self.w.submit('b','4'*32,self.data,0)['remaining_today'],2)
 def test_state_cannot_skip_approval(self):
  key=self.w.submit('a','1'*32,self.data,0)['wish_id']
  with self.assertRaisesRegex(ValueError,'INVALID_TRANSITION'):self.w.transition(key,'released',1,'v1')
  for state in ['aggregated','proposed','approved']:self.w.transition(key,state,1)
  with self.assertRaisesRegex(ValueError,'INVALID_TRANSITION'):self.w.transition(key,'released',1)
  self.w.transition(key,'released',1,'v1');self.assertEqual(self.db.execute('SELECT COUNT(*) FROM wish_audit').fetchone()[0],4)
 def test_parallel_daily_quota(self):
  with tempfile.TemporaryDirectory() as td:
   path=Path(td)/'db';db=sqlite3.connect(path);Wishes(db);db.close();results=[]
   def send(i):
    conn=sqlite3.connect(path,timeout=10)
    try:Wishes(conn).submit('a',format(i,'032x'),self.data,0);results.append(True)
    except ValueError as e:results.append(str(e))
    finally:conn.close()
   ts=[threading.Thread(target=send,args=(i,)) for i in range(8)]
   for t in ts:t.start()
   for t in ts:t.join()
   self.assertEqual(results.count(True),3);self.assertEqual(results.count('WISH_DAILY_LIMIT'),5)
if __name__=='__main__':unittest.main()
