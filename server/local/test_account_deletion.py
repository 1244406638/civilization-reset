import unittest,sqlite3,tempfile,json,os
from pathlib import Path
from unittest.mock import patch
from account_deletion import AccountDeletion
class Tests(unittest.TestCase):
 def setUp(self):
  self.db=sqlite3.connect(':memory:');self.store=AccountDeletion(self.db);self.tmp=tempfile.TemporaryDirectory();self.path=Path(self.tmp.name)/'policy.json';self.p={'version':'fixture-v1','privacy_body':'仅测试','deletion_scope':'测试数据范围','retention_notice':'测试保留说明','cooldown_seconds':100,'withdrawal_seconds':50};self.path.write_text(json.dumps(self.p),encoding='utf-8');self.env=patch.dict(os.environ,{'CR_ACCOUNT_DELETION_POLICY':str(self.path)});self.env.start()
 def tearDown(self):self.env.stop();self.tmp.cleanup();self.db.close()
 def test_idempotent_snapshot_withdraw_and_account_isolation(self):
  data={'policy_version':'fixture-v1','confirmed':True};first=self.store.submit('a',data,0);self.assertEqual(self.store.submit('a',data,10)['request'],first['request']);self.assertIsNone(self.store.get('b',0)['request'])
  self.p['version']='fixture-v2';self.p['withdrawal_seconds']=1;self.path.write_text(json.dumps(self.p),encoding='utf-8');self.assertTrue(self.store.get('a',20)['can_withdraw']);self.assertEqual(self.store.cancel('a',20)['request']['status'],'cancelled');self.store.cancel('a',99)
  self.assertEqual(self.db.execute('SELECT COUNT(*) FROM deletion_audit').fetchone()[0],2)
 def test_missing_corrupt_policy_and_boundaries(self):
  with patch.dict(os.environ,{'CR_ACCOUNT_DELETION_POLICY':''}):
   self.assertFalse(self.store.get('a',0)['available'])
   with self.assertRaisesRegex(ValueError,'DELETION_POLICY_UNAVAILABLE'):self.store.submit('a',{'policy_version':'x','confirmed':True},0)
  self.store.submit('a',{'policy_version':'fixture-v1','confirmed':True},0)
  with self.assertRaisesRegex(ValueError,'WITHDRAWAL_NOT_ALLOWED'):self.store.cancel('a',50)
  self.p['cooldown_seconds']=5;self.path.write_text(json.dumps(self.p),encoding='utf-8');self.assertFalse(self.store.get('a',1)['available']);self.assertEqual(self.store.get('a',1)['request']['eligible_at'],100)
  self.assertEqual(AccountDeletion(self.db).get('a',1)['request']['status'],'requested')
if __name__=='__main__':unittest.main()
