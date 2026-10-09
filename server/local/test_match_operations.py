import json,os,sqlite3,tempfile,unittest
from pathlib import Path
from unittest.mock import patch
from match_operations import MatchOperations
from room_bridge import RoomBridge,RoomError

@unittest.skipUnless(os.environ.get('CR_ROOM_NODE'),'pinned Node required')
class JoinReceipts(unittest.TestCase):
 def setUp(self):
  self.db=sqlite3.connect(':memory:');self.store=MatchOperations(self.db)
  self.bridge=RoomBridge(os.environ['CR_ROOM_NODE'],Path(os.environ.get('CR_ROOM_SCRIPT',str(Path(__file__).resolve().parents[1]/'room/host.ts'))))
  self.payload=dict(operation_id='a'*32,source_navigation_id='b'*32,map_id='M001',content_version='c',protocol_version='p')
  self.request=dict(pool=dict(worldId='w',mapId='M001',clientCompatibility='editor',protocolVersion='p',rulesVersion='r',contentVersion='c'),appearance={})
 def tearDown(self):self.bridge.close();self.db.close()
 def begin(self,payload=None):return self.store.begin('player',payload or self.payload,self.bridge,self.request)
 def test_duplicate_cancelled_ticket_and_conflicts(self):
  first=self.begin();ticket=first['ticket']['ticket_id'];self.assertEqual(first['state'],'committed')
  self.bridge.call('cancel',player='player',ticket=ticket)
  self.assertEqual(self.begin()['ticket']['ticket_id'],ticket);self.assertIsNone(self.bridge.call('current',player='player'))
  with self.assertRaisesRegex(ValueError,'OPERATION_CONFLICT'):self.begin(dict(self.payload,source_navigation_id='c'*32))
  with self.assertRaisesRegex(ValueError,'NAVIGATION_CONSUMED'):self.begin(dict(self.payload,operation_id='d'*32))
  self.assertEqual(self.store.read('other','a'*32,self.bridge)['state'],'not_received')
 def test_lost_create_response_queries_original(self):
  original=self.bridge.call;dropped=[]
  def call(op,**kwargs):
   value=original(op,**kwargs)
   if op=='create_operation' and not dropped:dropped.append(True);raise RoomError('MATCH_SERVICE_UNAVAILABLE')
   return value
  with patch.object(self.bridge,'call',side_effect=call):self.assertEqual(self.begin()['state'],'pending')
  active=original('current',player='player')['ticket_id'];receipt=self.store.read('player','a'*32,self.bridge)
  self.assertEqual(receipt['ticket']['ticket_id'],active)
 def test_pending_restart_explicit_failure(self):
  with patch.object(self.bridge,'call',side_effect=RoomError('MATCH_SERVICE_UNAVAILABLE')):self.assertEqual(self.begin()['state'],'pending')
  self.bridge.close();self.bridge=RoomBridge(os.environ['CR_ROOM_NODE'],Path(os.environ.get('CR_ROOM_SCRIPT',str(Path(__file__).resolve().parents[1]/'room/host.ts'))))
  self.assertEqual(self.store.read('player','a'*32,self.bridge)['code'],'MATCH_OPERATION_INTERRUPTED')
  self.assertIsNone(self.bridge.call('current',player='player'))
 def test_committed_restart_keeps_original_expired_receipt(self):
  first=self.begin()['ticket']['ticket_id'];self.bridge.close();self.bridge=RoomBridge(os.environ['CR_ROOM_NODE'],Path(os.environ.get('CR_ROOM_SCRIPT',str(Path(__file__).resolve().parents[1]/'room/host.ts'))))
  result=self.begin();self.assertEqual(result['ticket'],dict(ticket_id=first,status='expired'));self.assertIsNone(self.bridge.call('current',player='player'))
 def test_sqlite_reopen_and_storage_failure_before_dispatch(self):
  with tempfile.TemporaryDirectory() as folder:
   path=Path(folder)/'test.sqlite';db=sqlite3.connect(path);store=MatchOperations(db)
   first=store.begin('player',self.payload,self.bridge,self.request)['ticket']['ticket_id'];db.close()
   db=sqlite3.connect(path);store=MatchOperations(db);self.assertEqual(store.read('player','a'*32,self.bridge)['ticket']['ticket_id'],first);db.close()
   with patch.object(self.bridge,'call',wraps=self.bridge.call) as call:
    with self.assertRaises(sqlite3.Error):store.begin('player',self.payload,self.bridge,self.request)
    call.assert_not_called()
 def test_receipt_commit_failure_recovers_host_result(self):
  db=self.db
  class FailingUpdate:
   def execute(self,sql,args=()):
    if sql.startswith('UPDATE match_operations'):raise sqlite3.OperationalError('receipt write injected failure')
    return db.execute(sql,args)
   def __enter__(self):db.__enter__();return self
   def __exit__(self,*args):return db.__exit__(*args)
  self.store.db=FailingUpdate()
  with self.assertRaises(sqlite3.OperationalError):self.begin()
  ticket=self.bridge.call('current',player='player')['ticket_id']
  self.store.db=db
  self.assertEqual(self.store.read('player','a'*32,self.bridge)['ticket']['ticket_id'],ticket)
 def test_pending_not_received_reuses_operation(self):
  original=self.bridge.call
  with patch.object(self.bridge,'call',side_effect=RoomError('MATCH_SERVICE_UNAVAILABLE')):self.begin()
  self.assertEqual(self.store.read('player','a'*32,self.bridge)['state'],'committed')
  self.assertEqual(self.db.execute('SELECT count(*) FROM match_operations').fetchone()[0],1)

if __name__=="__main__":unittest.main()
